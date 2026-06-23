using System;

using Cysharp.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Database;
using UnityEngine;

/// <summary>
/// Firebase 초기화와 인스턴스 노출을 담당하는 MonoBehaviour 싱글톤.
/// </summary>
public sealed class FirebaseInitializer : MonoBehaviour
{
    private static FirebaseInitializer instance;

    /// <summary>활성 인스턴스. 씬에 배치되어 있어야 한다.</summary>
    public static FirebaseInitializer Instance => instance;

    /// <summary>초기화 진행 상태.</summary>
    public enum InitState
    {
        Pending,
        Ready,
        Failed,
    }

    /// <summary>현재 초기화 상태.</summary>
    public InitState State { get; private set; } = InitState.Pending;

    /// <summary>초기화가 끝나 사용 가능한지 여부.</summary>
    public bool IsReady => State == InitState.Ready;

    /// <summary>초기화 실패 시 마지막 에러 메시지.</summary>
    public string LastError { get; private set; }

    /// <summary>초기화된 FirebaseApp.</summary>
    public FirebaseApp App { get; private set; }

    /// <summary>raw Realtime Database 인스턴스(EX 와 동일하게 노출).</summary>
    public FirebaseDatabase Database { get; private set; }

    /// <summary>raw Auth 인스턴스(EX 와 동일하게 노출).</summary>
    public FirebaseAuth Auth { get; private set; }

    /// <summary>[추가] 인증 매니저 래퍼.</summary>
    public AuthManager AuthService { get; private set; }

    /// <summary>[추가] DB 접근 매니저 래퍼.</summary>
    public RealtimeDbService DbService { get; private set; }

    private FirebaseConfig config;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        config = Resources.Load<FirebaseConfig>(FirebaseConfig.ResourceName);
        InitializeFirebaseAsync().Forget();
    }

    private async UniTaskVoid InitializeFirebaseAsync()
    {
        Log("초기화 시작");

        try
        {
            DependencyStatus status = await FirebaseApp.CheckAndFixDependenciesAsync().AsUniTask();
            if (status != DependencyStatus.Available)
            {
                Fail($"의존성 오류: {status}");
                return;
            }

            App = FirebaseApp.DefaultInstance;
            Database = ResolveDatabase(App);
            Auth = FirebaseAuth.GetAuth(App);

            bool verbose = config == null || config.VerboseLogging;
            AuthService = new AuthManager(Auth, verbose);
            DbService = new RealtimeDbService(Database, verbose);

            State = InitState.Ready;
            Log($"초기화 성공 (app={App.Name})");
        }
        catch (Exception ex)
        {
            Fail(ex.Message);
        }
    }

    /// <summary>초기화가 끝날 때까지 대기한다. 성공이면 true.</summary>
    public async UniTask<bool> WaitForInitializationAsync()
    {
        await UniTask.WaitUntil(() => State != InitState.Pending);
        return State == InitState.Ready;
    }

    private FirebaseDatabase ResolveDatabase(FirebaseApp app)
    {
        if (config != null && config.HasDatabaseUrl)
        {
            return FirebaseDatabase.GetInstance(app, config.DatabaseUrl);
        }

        return FirebaseDatabase.GetInstance(app);
    }

    private void Fail(string error)
    {
        LastError = error;
        State = InitState.Failed;
        Debug.LogError($"[Firebase] 초기화 실패: {error}");
    }

    private void OnDestroy()
    {
        if (instance != this)
        {
            return;
        }

        AuthService?.Dispose();
        instance = null;
    }

    private void Log(string message)
    {
        if (config == null || config.VerboseLogging)
        {
            Debug.Log($"[Firebase] {message}");
        }
    }
}
