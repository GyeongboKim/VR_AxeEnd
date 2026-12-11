[BossTarget(Define.BossType.Twin)]
public class TwinBossTarget : TargetBase
{
    public int ExpectedTargetCount { get; private set; } = 2;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        BossType = Define.BossType.Twin;
        return true;
    }

    public override void InitBossData(Data.BossData bossData, int round = 0)
    {
        base.InitBossData(bossData, round);
        if (bossData == null)
            return;

        int effectiveRound = round > 0 ? round : (Managers.Game != null ? Managers.Game.CurrentRound : 1);
        bool phase2 = GameManagerEx.IsPhase2Round(effectiveRound);
        ExpectedTargetCount = phase2
            ? (bossData.phase2TargetCount > 0 ? bossData.phase2TargetCount : Define.TWIN_BOSS_PHASE2_TARGET_COUNT)
            : (bossData.targetCount > 0 ? bossData.targetCount : 2);
    }
}
