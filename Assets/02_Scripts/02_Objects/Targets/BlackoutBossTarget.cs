using UnityEngine;

[BossTarget(Define.BossType.Blackout)]
public class BlackoutBossTarget : TargetBase
{
    public float BlackoutDelay { get; private set; } = Define.BLACKOUT_BOSS_DELAY;

    bool _subscribed;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        BossType = Define.BossType.Blackout;
        return true;
    }

    public override void InitBossData(Data.BossData bossData, int round = 0)
    {
        base.InitBossData(bossData, round);
        if (bossData == null)
            return;

        int effectiveRound = round > 0 ? round : (Managers.Game != null ? Managers.Game.CurrentRound : 1);
        bool phase2 = GameManagerEx.IsPhase2Round(effectiveRound);
        BlackoutDelay = phase2
            ? (bossData.phase2BlackoutDelay > 0f ? bossData.phase2BlackoutDelay : Define.BLACKOUT_BOSS_PHASE2_DELAY)
            : (bossData.blackoutDelay > 0f ? bossData.blackoutDelay : Define.BLACKOUT_BOSS_DELAY);
    }

    void OnEnable()
    {
        SubscribeBlackoutEvent();
    }

    void OnDisable()
    {
        UnsubscribeBlackoutEvent();
    }

    public override void OnStageStart()
    {
        base.OnStageStart();
        SubscribeBlackoutEvent();

        bool blackout = Managers.Game != null && Managers.Game.IsBlackoutActive;
        SetTargetVisualsVisible(!blackout);
    }

    public override void OnStageEnd()
    {
        UnsubscribeBlackoutEvent();
        SetTargetVisualsVisible(true);
        base.OnStageEnd();
    }

    void SubscribeBlackoutEvent()
    {
        if (_subscribed || Managers.Game == null)
            return;

        _subscribed = true;
        Managers.Game.OnBlackoutStateChanged += HandleBlackoutStateChanged;
    }

    void UnsubscribeBlackoutEvent()
    {
        if (!_subscribed || Managers.Game == null)
            return;

        _subscribed = false;
        Managers.Game.OnBlackoutStateChanged -= HandleBlackoutStateChanged;
    }

    void HandleBlackoutStateChanged(bool isBlackout)
    {
        SetTargetVisualsVisible(!isBlackout);
    }
}
