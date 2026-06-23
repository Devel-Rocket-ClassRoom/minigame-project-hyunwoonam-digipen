using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Boot 씬에서 전역 시스템/Overlay 초기화가 끝난 뒤 첫 진입 씬으로 이동한다.
/// </summary>
public sealed class BootSceneBootstrap : MonoBehaviour
{
    [SerializeField] 
    private GameSystemManager gameSystemManager;
    [SerializeField] 
    private bool loadMainMenuOnStart = true;
    [SerializeField]
    private string firstSceneName = "LoginScene";

    private void Awake()
    {
        // Guid5 §10.B 2026-05-29 — Singleton fallback 폐기로 Boot 직렬화 참조를 강제 검증.
        if (gameSystemManager == null)
        {
            GameLog.LogError("[BootSceneBootstrap] gameSystemManager 직렬화 누락 — Boot 씬의 GameObject가 손상되었을 가능성.");
            enabled = false;
            return;
        }

        if (gameSystemManager.gameObject.scene != gameObject.scene)
        {
            GameLog.LogError("[BootSceneBootstrap] gameSystemManager가 Boot 씬이 아닌 다른 씬의 인스턴스를 참조합니다.");
            enabled = false;
        }
    }

    private void Start()
    {
        if (!loadMainMenuOnStart)
        {
            return;
        }

        if (gameSystemManager.Scenes == null)
        {
            GameLog.LogError("[BootSceneBootstrap] GameSystemManager.Scenes 가 초기화되지 않았습니다.");
            enabled = false;
            return;
        }

        if (!string.IsNullOrEmpty(firstSceneName) && Application.CanStreamedLevelBeLoaded(firstSceneName))
        {
            SceneManager.LoadScene(firstSceneName);
            return;
        }

        gameSystemManager.Scenes.LoadMainMenu();
    }
}
