using System;

using Cysharp.Threading.Tasks;
using Firebase.Auth;
using UnityEngine;

/// <summary>
/// Firebase Authentication 래퍼. 인증 비동기 작업과 로그인 상태 알림을 담당한다.
/// </summary>
public sealed class AuthManager
{
    private readonly FirebaseAuth auth;
    private readonly bool verbose;

    private FirebaseUser currentUser;
    private bool lastNotifiedSignedIn;

    /// <summary>로그인 상태가 바뀌면 호출된다(true = 로그인됨).</summary>
    public event Action<bool> LoginStateChanged;

    /// <summary>현재 로그인된 사용자. 없으면 null.</summary>
    public FirebaseUser CurrentUser => currentUser;

    /// <summary>로그인 여부.</summary>
    public bool IsLoggedIn => currentUser != null;

    /// <summary>현재 사용자 고유 ID(uid). 비로그인 시 빈 문자열.</summary>
    public string UserId => currentUser?.UserId ?? string.Empty;

    /// <summary>현재 사용자 이메일. 익명/없음이면 빈 문자열.</summary>
    public string Email => currentUser?.Email ?? string.Empty;

    /// <summary>
    /// 생성자. FirebaseInitializer 가 초기화 완료 후 호출한다.
    /// 생성 시점에 StateChanged 를 구독하고 현재 사용자 상태를 캐시한다.
    /// </summary>
    public AuthManager(FirebaseAuth auth, bool verbose)
    {
        this.auth = auth;
        this.verbose = verbose;

        currentUser = auth.CurrentUser;
        lastNotifiedSignedIn = IsLoggedIn;

        auth.StateChanged += OnAuthStateChanged;
    }

    /// <summary>이메일/비밀번호로 회원가입한다. 성공 시 생성된 FirebaseUser 를 함께 반환.</summary>
    public async UniTask<FirebaseResult<FirebaseUser>> CreateUserWithEmailAsync(string email, string password)
    {
        try
        {
            Log("회원가입 시도");
            AuthResult result = await auth.CreateUserWithEmailAndPasswordAsync(email, password);
            currentUser = result.User;
            NotifyLoginState();
            Log($"회원가입 성공: {currentUser.UserId}");
            return FirebaseResult<FirebaseUser>.Ok(currentUser);
        }
        catch (Exception ex)
        {
            LogError($"회원가입 실패: {ex.Message}");
            return FirebaseResult<FirebaseUser>.Fail(ParseError(ex));
        }
    }

    /// <summary>이메일/비밀번호로 로그인한다. 성공 시 로그인된 FirebaseUser 를 함께 반환.</summary>
    public async UniTask<FirebaseResult<FirebaseUser>> SignInUserWithEmailAsync(string email, string password)
    {
        try
        {
            Log("로그인 시도");
            AuthResult result = await auth.SignInWithEmailAndPasswordAsync(email, password);
            currentUser = result.User;
            NotifyLoginState();
            Log($"로그인 성공: {currentUser.UserId}");
            return FirebaseResult<FirebaseUser>.Ok(currentUser);
        }
        catch (Exception ex)
        {
            LogError($"로그인 실패: {ex.Message}");
            return FirebaseResult<FirebaseUser>.Fail(ParseError(ex));
        }
    }

    /// <summary>익명으로 로그인한다. 성공 시 익명 FirebaseUser 를 함께 반환.</summary>
    public async UniTask<FirebaseResult<FirebaseUser>> SignInAnonymouslyAsync()
    {
        try
        {
            Log("익명 로그인 시도");
            AuthResult result = await auth.SignInAnonymouslyAsync();
            currentUser = result.User;
            NotifyLoginState();
            Log($"익명 로그인 성공: {currentUser.UserId}");
            return FirebaseResult<FirebaseUser>.Ok(currentUser);
        }
        catch (Exception ex)
        {
            LogError($"익명 로그인 실패: {ex.Message}");
            return FirebaseResult<FirebaseUser>.Fail(ParseError(ex));
        }
    }

    /// <summary>로그아웃한다.</summary>
    public void SignOut()
    {
        if (auth == null)
        {
            return;
        }

        Log("로그아웃");
        auth.SignOut();
        currentUser = null;
        NotifyLoginState();
    }

    /// <summary>StateChanged 구독을 해제한다. 소유자(FirebaseInitializer) 파괴 시 호출.</summary>
    public void Dispose()
    {
        if (auth != null)
        {
            auth.StateChanged -= OnAuthStateChanged;
        }
    }

    private void OnAuthStateChanged(object sender, EventArgs args)
    {
        currentUser = auth.CurrentUser;
        NotifyLoginState();
    }

    private void NotifyLoginState()
    {
        bool signedIn = IsLoggedIn;
        if (signedIn == lastNotifiedSignedIn)
        {
            return;
        }

        lastNotifiedSignedIn = signedIn;
        Log(signedIn ? $"로그인 상태: {UserId}" : "로그아웃 상태");
        LoginStateChanged?.Invoke(signedIn);
    }

    private string ParseError(Exception ex)
    {
        string lower = ex.Message.ToLowerInvariant();

        if (lower.Contains("already in use") || lower.Contains("email-already"))
        {
            return "이미 사용 중인 이메일입니다.";
        }
        if (lower.Contains("at least 6") || lower.Contains("weak") || lower.Contains("password is invalid"))
        {
            return "비밀번호는 6자 이상이어야 합니다.";
        }
        if (lower.Contains("badly formatted") || lower.Contains("invalid-email"))
        {
            return "이메일 형식이 올바르지 않습니다.";
        }
        if (lower.Contains("no user record") || lower.Contains("wrong-password"))
        {
            return "이메일 또는 비밀번호를 확인해주세요.";
        }
        if (lower.Contains("network"))
        {
            return "네트워크 연결을 확인해주세요.";
        }

        return "인증 처리 중 오류가 발생했습니다.";
    }

    private void Log(string message)
    {
        if (verbose)
        {
            Debug.Log($"[Auth] {message}");
        }
    }

    private void LogError(string message)
    {
        Debug.LogError($"[Auth] {message}");
    }
}
