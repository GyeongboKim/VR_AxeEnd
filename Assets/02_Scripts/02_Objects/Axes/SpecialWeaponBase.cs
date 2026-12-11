using UnityEngine;

public abstract class SpecialWeaponBase : AxeBase
{
    public override bool CanReapplyStuckScore => false;
    public override float PhysicalMass => 0.75f;
    public override Vector3 CenterOfMassLocalOffset => new Vector3(0f, 0.03f, 0.01f);
    public override Vector3 HandGripLocalOffset => new Vector3(0f, 0.04f, 0.02f);
    public override bool RequiresBladeAlignmentToStick => false;

    public override int ResolveHitOnTarget(
        TargetBase target,
        BladeContactInfo contact,
        bool isDualSimultaneousHit = false)
    {
        if (target == null)
            return 0;

        BladeHitResult hitResult = new BladeHitResult(contact, target.EvaluateZone(contact.WorldPoint));

        if (target.TryHandleBossGimmick(this, hitResult.WorldPoint, hitResult.Zone))
            return 0;

        if (!hitResult.IsHit)
        {
            BeginMissSequence(Define.MISS_NEXT_AXE_DELAY);
            target.NotifyHitFeedback(this, hitResult, 0);
            return 0;
        }

        int specialScore = ExecuteSpecialHit(target, hitResult);
        ResolveSpecialHitAndDespawn();
        target.NotifyHitFeedback(this, hitResult, specialScore);
        return specialScore;
    }

    protected abstract int ExecuteSpecialHit(TargetBase target, BladeHitResult hitResult);
}
