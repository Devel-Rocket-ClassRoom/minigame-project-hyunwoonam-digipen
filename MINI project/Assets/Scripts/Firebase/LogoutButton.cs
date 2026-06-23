using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 클릭 시 게임을 초기화하고 로그아웃 후 로그인 씬으로 돌아가는 버튼 컴포넌트.
/// </summary>
public sealed class LogoutButton : MonoBehaviour
{
    [Tooltip("로그아웃을 트리거할 버튼. 비우면 같은 GameObject 의 Button 을 사용.")]
    [SerializeField]
    private Button button;

    [Tooltip("로그아웃 후 불러올 로그인 씬 이름. Build Settings 에 포함되어야 한다.")]
    [SerializeField]
    private string loginSceneName = "LoginScene";

    [Tooltip("체크 시 로컬 이어하기(Continue) 저장도 삭제한다(완전 초기화).")]
    [SerializeField]
    private bool clearSavedGame = true;

    private void Awake()
    {
        if (button == null)
        {
            button = GetComponent<Button>();
        }
    }

    private void OnEnable()
    {
        if (button != null)
        {
            button.onClick.AddListener(OnClick);
        }
    }

    private void OnDisable()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(OnClick);
        }
    }

    private void OnClick()
    {
        if (GlobalOverlayController.TryGetInstance(out GlobalOverlayController overlay))
        {
            overlay.HideQuitConfirm();
        }

        if (GameSystemManager.TryGetInstance(out GameSystemManager gsm))
        {
            gsm.ResetSession(clearSavedGame);
        }

        if (AccountManager.TryGetInstance(out AccountManager account))
        {
            account.LogOut();
        }

        if (string.IsNullOrEmpty(loginSceneName))
        {
            GameLog.LogWarning("[Logout] loginSceneName 이 비어 있어 씬 전환을 건너뜁니다.");
            return;
        }

        GameLog.Log($"[Logout] 게임 초기화 + 로그아웃 → {loginSceneName} 로드");
        SceneManager.LoadScene(loginSceneName);
    }
}
