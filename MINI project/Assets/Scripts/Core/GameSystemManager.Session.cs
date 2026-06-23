public sealed partial class GameSystemManager
{
    /// <summary>
    /// 진행 중인 게임 세션을 비운다(로그아웃 등).
    /// CurrentRun/CombatContext 를 null 로 되돌린다.
    /// clearSavedGame 이 true 면 이어하기(Continue) 저장도 삭제한다.
    /// </summary>
    /// <param name="clearSavedGame">true 면 로컬 이어하기 저장까지 삭제(다른 계정 로그인 대비).</param>
    public void ResetSession(bool clearSavedGame)
    {
        CombatContext = null;
        CurrentRun = null;

        if (clearSavedGame && Save != null)
        {
            Save.ClearContinue();
        }
    }
}
