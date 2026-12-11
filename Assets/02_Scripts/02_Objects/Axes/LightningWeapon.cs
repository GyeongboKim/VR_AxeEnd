using UnityEngine;

public class LightningWeapon : SpecialWeaponBase
{
    public override Define.AxeType DefaultAxeType => Define.AxeType.Lightning;

    protected override int ExecuteSpecialHit(TargetBase target, BladeHitResult hitResult)
    {
        int lightningScore = target.TriggerLightningReapply(out int reappliedCount);
        string msg = reappliedCount > 0
            ? $"번개 발동! 박힌 도끼 {reappliedCount}개 재적용 (+{lightningScore}점)"
            : "번개 발동! (박힌 도끼 없음)";
        TargetBase.RaiseSpecialActionFeedback(msg, new Color(1f, 0.92f, 0.3f));
        return lightningScore;
    }
}
