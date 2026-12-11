public class GlassAxe : AxeBase
{
    public override Define.AxeType DefaultAxeType => Define.AxeType.Glass;
    public override float PhysicalMass => 0.85f;

    protected override bool OnBeforeZoneScoreResolved(TargetBase target, BladeHitResult hitResult)
    {
        if (!hitResult.IsHit || (int)hitResult.Zone > (int)Define.TargetZone.Zone2)
        {
            OnShatter();
            target?.NotifyHitFeedback(this, hitResult, 0);
            return false;
        }

        return true;
    }

    public override void OnMiss()
    {
        OnShatter();
    }

    public override void OnHitGoose()
    {
        OnShatter();
    }

    protected override void OnShatterSideEffect()
    {
        Managers.Game?.BreakGlassAxe();
    }
}
