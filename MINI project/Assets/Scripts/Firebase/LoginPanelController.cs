using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// LoginPanel 의 입력/버튼을 처리하고 인증 성공 시 게임으로 진입시키는 컨트롤러.
/// </summary>
public sealed class LoginPanelController : MonoBehaviour
{
    [Header("Inputs")]
    [SerializeField]
    private TMP_InputField emailInput;

    [SerializeField]
    private TMP_InputField passwordInput;

    [SerializeField]
    private TMP_InputField nicknameInput;

    [Header("Buttons")]
    [SerializeField]
    private Button loginButton;

    [SerializeField]
    private Button signupButton;

    [SerializeField]
    private Button anonymousButton;

    [Header("Feedback")]
    [SerializeField]
    private TextMeshProUGUI errorText;

    [Header("Flow")]
    [Tooltip("인증 성공 후 진입할 씬 이름. Build Settings 에 포함되어 있어야 한다.")]
    [SerializeField]
    private string nextSceneName = "MainMenu";

    private async UniTaskVoid Start()
    {
        SetButtonsInteractable(false);
        SetStatus("초기화 중...", false);

        await UniTask.WaitUntil(() => AccountManager.TryGetInstance(out AccountManager account) && account.IsReady);

        if (loginButton != null)
        {
            loginButton.onClick.AddListener(() => OnLoginClicked().Forget());
        }
        if (signupButton != null)
        {
            signupButton.onClick.AddListener(() => OnSignupClicked().Forget());
        }
        if (anonymousButton != null)
        {
            anonymousButton.onClick.AddListener(() => OnAnonymousClicked().Forget());
        }

        SetButtonsInteractable(true);
        SetStatus(string.Empty, false);
    }

    private async UniTaskVoid OnLoginClicked()
    {
        string email = GetTrimmed(emailInput);
        string password = GetRaw(passwordInput);

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            SetStatus("이메일과 비밀번호를 입력하세요.", true);
            return;
        }

        SetButtonsInteractable(false);
        FirebaseResult result = await AccountManager.Instance.LoginAsync(email, password);
        HandleAuthResult(result);
    }

    private async UniTaskVoid OnSignupClicked()
    {
        string email = GetTrimmed(emailInput);
        string password = GetRaw(passwordInput);
        string nickname = GetTrimmed(nicknameInput);

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            SetStatus("이메일과 비밀번호를 입력하세요.", true);
            return;
        }

        if (string.IsNullOrEmpty(nickname))
        {
            SetStatus("닉네임을 입력하세요.", true);
            return;
        }

        SetButtonsInteractable(false);
        FirebaseResult result = await AccountManager.Instance.RegisterAsync(email, password, nickname);
        HandleAuthResult(result);
    }

    private async UniTaskVoid OnAnonymousClicked()
    {
        SetButtonsInteractable(false);
        FirebaseResult result = await AccountManager.Instance.SignInAnonymouslyAsync();
        HandleAuthResult(result);
    }

    private void HandleAuthResult(FirebaseResult result)
    {
        if (result.Success)
        {
            GoToNextScene();
            return;
        }

        SetStatus(result.Error, true);
        SetButtonsInteractable(true);
    }

    private void GoToNextScene()
    {
        if (string.IsNullOrEmpty(nextSceneName))
        {
            GameLog.LogWarning("[Login] nextSceneName 이 비어 있어 씬 전환을 건너뜁니다.");
            return;
        }

        GameLog.Log($"[Login] 인증 성공 → {nextSceneName} 로드");
        if (nextSceneName == "MainMenu"
            && GameSystemManager.TryGetInstance(out GameSystemManager gsm)
            && gsm.Scenes != null)
        {
            gsm.Scenes.LoadMainMenu();
            return;
        }

        SceneManager.LoadScene(nextSceneName);
    }

    private void SetButtonsInteractable(bool interactable)
    {
        if (loginButton != null)
        {
            loginButton.interactable = interactable;
        }
        if (signupButton != null)
        {
            signupButton.interactable = interactable;
        }
        if (anonymousButton != null)
        {
            anonymousButton.interactable = interactable;
        }
    }

    private void SetStatus(string message, bool isError)
    {
        if (errorText == null)
        {
            return;
        }

        errorText.text = message;
        errorText.color = isError ? Color.red : Color.gray;
    }

    private string GetTrimmed(TMP_InputField field)
    {
        return field != null ? field.text.Trim() : string.Empty;
    }

    private string GetRaw(TMP_InputField field)
    {
        return field != null ? field.text : string.Empty;
    }
}
