using System.Collections.Generic;

using Cysharp.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Database;
using UnityEngine;

/// <summary>
/// 게임 계정/기록을 관리하는 싱글톤 매니저.
/// </summary>
public sealed class AccountManager : Singleton<AccountManager>
{
    private const string UsersPath = "users";
    private const string PlayRecordsPath = "playRecords";

    private bool isReady;
    private AuthManager authService;
    private RealtimeDbService dbService;

    /// <summary>Firebase 초기화가 끝나 사용 가능한지 여부.</summary>
    public bool IsReady => isReady;

    /// <summary>로그인된 사용자의 캐시된 프로필. 없으면 null.</summary>
    public UserAccount CurrentAccount { get; private set; }

    /// <summary>캐시된 개인 최고 층.</summary>
    public int CachedHighestFloor { get; private set; }

    private async UniTaskVoid Start()
    {
        FirebaseResult init = await InitializeFirebaseAsync();
        if (!init.Success)
        {
            GameLog.LogError("[Account] Firebase 초기화 실패. 계정 기능 사용 불가: " + init.Error);
            return;
        }

        isReady = true;
        GameLog.Log("[Account] 초기화 완료");

        if (authService.IsLoggedIn)
        {
            await LoadAccountAsync();
            await LoadHighestFloorAsync();
        }
    }

    private async UniTask<FirebaseResult> InitializeFirebaseAsync()
    {
        try
        {
            DependencyStatus status = await FirebaseApp.CheckAndFixDependenciesAsync().AsUniTask();
            if (status != DependencyStatus.Available)
            {
                return FirebaseResult.Fail("Firebase 의존성 오류: " + status);
            }

            FirebaseApp app = FirebaseApp.DefaultInstance;
            authService = new AuthManager(FirebaseAuth.GetAuth(app), true);
            dbService = new RealtimeDbService(FirebaseDatabase.GetInstance(app), true);
            return FirebaseResult.Ok();
        }
        catch (System.Exception ex)
        {
            return FirebaseResult.Fail(ex.Message);
        }
    }

    /// <summary>이메일/비밀번호/닉네임으로 회원가입하고 users/{uid} 프로필을 생성한다.</summary>
    public async UniTask<FirebaseResult> RegisterAsync(string email, string password, string nickname)
    {
        if (!isReady)
        {
            return FirebaseResult.Fail("초기화가 끝나지 않았습니다.");
        }

        AuthManager auth = authService;
        FirebaseResult<Firebase.Auth.FirebaseUser> signUp = await auth.CreateUserWithEmailAsync(email, password);
        if (!signUp.Success)
        {
            return FirebaseResult.Fail(signUp.Error);
        }

        UserAccount account = new UserAccount(email, nickname, TimeUtil.NowIso());
        FirebaseResult save = await dbService.SetJsonAsync($"{UsersPath}/{auth.UserId}", account);
        if (!save.Success)
        {
            return FirebaseResult.Fail($"프로필 저장 실패: {save.Error}");
        }

        CurrentAccount = account;
        GameLog.Log($"[Account] 회원가입 완료: {nickname}");
        return FirebaseResult.Ok();
    }

    /// <summary>이메일/비밀번호로 로그인하고 lastLoginAt 갱신 + 프로필 캐시를 채운다.</summary>
    public async UniTask<FirebaseResult> LoginAsync(string email, string password)
    {
        if (!isReady)
        {
            return FirebaseResult.Fail("초기화가 끝나지 않았습니다.");
        }

        AuthManager auth = authService;
        FirebaseResult<Firebase.Auth.FirebaseUser> signIn = await auth.SignInUserWithEmailAsync(email, password);
        if (!signIn.Success)
        {
            return FirebaseResult.Fail(signIn.Error);
        }

        await TouchLastLoginAsync();
        await LoadAccountAsync();
        await LoadHighestFloorAsync();

        GameLog.Log("[Account] 로그인 완료");
        return FirebaseResult.Ok();
    }

    /// <summary>익명으로 로그인한다. 프로필은 만들지 않는다.</summary>
    public async UniTask<FirebaseResult> SignInAnonymouslyAsync()
    {
        if (!isReady)
        {
            return FirebaseResult.Fail("초기화가 끝나지 않았습니다.");
        }

        FirebaseResult<Firebase.Auth.FirebaseUser> result = await authService.SignInAnonymouslyAsync();
        if (!result.Success)
        {
            return FirebaseResult.Fail(result.Error);
        }

        return FirebaseResult.Ok();
    }

    /// <summary>로그아웃하고 캐시를 비운다.</summary>
    public void LogOut()
    {
        if (!isReady)
        {
            return;
        }

        authService.SignOut();
        CurrentAccount = null;
        CachedHighestFloor = 0;
    }

    /// <summary>users/{uid} 프로필을 로드해 캐시에 담는다.</summary>
    public async UniTask<FirebaseResult<UserAccount>> LoadAccountAsync()
    {
        AuthManager auth = authService;
        if (!auth.IsLoggedIn)
        {
            return FirebaseResult<UserAccount>.Fail("로그인이 필요합니다.");
        }

        FirebaseResult<UserAccount> result = await dbService.GetJsonAsync<UserAccount>($"{UsersPath}/{auth.UserId}");
        if (result.Success)
        {
            CurrentAccount = result.Value;
        }

        return result;
    }

    /// <summary>닉네임을 수정한다.</summary>
    public async UniTask<FirebaseResult> UpdateNicknameAsync(string nickname)
    {
        AuthManager auth = authService;
        if (!auth.IsLoggedIn)
        {
            return FirebaseResult.Fail("로그인이 필요합니다.");
        }

        FirebaseResult result = await dbService.SetValueAsync($"{UsersPath}/{auth.UserId}/nickname", nickname);
        if (result.Success && CurrentAccount != null)
        {
            CurrentAccount.nickname = nickname;
        }

        return result;
    }

    /// <summary>
    /// 현재 런의 HighestFloor 를 읽어 저장된 기록보다 높으면 playRecords/{uid} 를 갱신한다.
    /// firebaseplan.md 의 "Highest Floor Update Flow" 구현.
    /// 전투 진입/승리 저장/런 종료 같은 체크포인트에서 호출하면 된다.
    /// </summary>
    public async UniTask<FirebaseResult> ReportHighestFloorAsync()
    {
        AuthManager auth = authService;
        if (!isReady || !auth.IsLoggedIn)
        {
            return FirebaseResult.Fail("로그인이 필요합니다.");
        }

        if (!GameSystemManager.TryGetInstance(out GameSystemManager gsm) || gsm.CurrentRun == null)
        {
            return FirebaseResult.Fail("진행 중인 런이 없습니다.");
        }

        int currentFloor = gsm.CurrentRun.HighestFloor;
        int storedFloor = await LoadHighestFloorValueAsync();

        if (currentFloor <= storedFloor)
        {
            return FirebaseResult.Ok();
        }

        Dictionary<string, object> fields = new Dictionary<string, object>
        {
            { "highestFloor", currentFloor },
            { "updatedAt", TimeUtil.NowIso() }
        };

        FirebaseResult result = await dbService.UpdateChildrenAsync($"{PlayRecordsPath}/{auth.UserId}", fields);
        if (result.Success)
        {
            CachedHighestFloor = currentFloor;
            GameLog.Log($"[Account] 최고 층 갱신: {currentFloor}");
        }

        return result;
    }

    /// <summary>저장된 개인 최고 층을 로드해 캐시에 담는다.</summary>
    public async UniTask<int> LoadHighestFloorAsync()
    {
        CachedHighestFloor = await LoadHighestFloorValueAsync();
        return CachedHighestFloor;
    }

    private async UniTask<int> LoadHighestFloorValueAsync()
    {
        AuthManager auth = authService;
        if (!auth.IsLoggedIn)
        {
            return 0;
        }

        FirebaseResult<Firebase.Database.DataSnapshot> snap =
            await dbService.GetSnapshotAsync($"{PlayRecordsPath}/{auth.UserId}/highestFloor");

        if (!snap.Success || snap.Value == null || !snap.Value.Exists)
        {
            return 0;
        }

        return FirebaseValue.ToInt(snap.Value.Value);
    }

    private async UniTask TouchLastLoginAsync()
    {
        AuthManager auth = authService;
        Dictionary<string, object> fields = new Dictionary<string, object>
        {
            { "lastLoginAt", TimeUtil.NowIso() }
        };

        await dbService.UpdateChildrenAsync($"{UsersPath}/{auth.UserId}", fields);
    }
}
