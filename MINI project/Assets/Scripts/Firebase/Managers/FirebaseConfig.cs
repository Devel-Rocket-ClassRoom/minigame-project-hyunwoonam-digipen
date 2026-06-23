using UnityEngine;

/// <summary>
/// FirebaseInitializer 초기화 시 참조하는 선택적 설정 에셋.
/// 없으면 google-services.json 기반 기본 인스턴스를 사용한다.
/// </summary>
[CreateAssetMenu(fileName = "FirebaseConfig", menuName = "Firebase/Firebase Config")]
public sealed class FirebaseConfig : ScriptableObject
{
    /// <summary>Resources 에서 자동 로드할 때 사용하는 파일 이름.</summary>
    public const string ResourceName = "FirebaseConfig";

    [Tooltip("Realtime Database URL 직접 지정(선택). 비우면 google-services.json 의 값을 사용.")]
    [SerializeField]
    private string databaseUrl;

    [Tooltip("초기화/요청 로그를 콘솔에 출력할지 여부.")]
    [SerializeField]
    private bool verboseLogging = true;

    /// <summary>명시적으로 지정된 Database URL. 지정 안 했으면 빈 문자열.</summary>
    public string DatabaseUrl => databaseUrl;

    /// <summary>상세 로그 출력 여부.</summary>
    public bool VerboseLogging => verboseLogging;

    /// <summary>Database URL 이 명시적으로 지정되었는지 여부.</summary>
    public bool HasDatabaseUrl => !string.IsNullOrEmpty(databaseUrl);
}
