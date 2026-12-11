using UnityEngine;

public class PhantomAxe : AxeBase
{
    public override Define.AxeType DefaultAxeType => Define.AxeType.Phantom;

    protected override void NotifyGameOnGrab()
    {
    }

    protected override void NotifyGameOnThrow()
    {
    }

    public void LaunchAsCompanion(Vector3 velocity, Vector3 angularVelocity)
    {
        State = Define.AxeState.Thrown;
        ThrowTimestamp = Time.time;
        LastThrowSpeed = velocity.magnitude;

        transform.SetParent(null, true);
        SetCollidersEnabled(true);
        SetCollidersTrigger(true);

        if (Rb != null)
        {
            Rb.isKinematic = false;
            Rb.useGravity = true;
            Rb.linearVelocity = velocity;
            Rb.angularVelocity = angularVelocity;
        }
    }

    public int ExecuteSameZoneStrike(TargetBase target, BladeHitResult sourceHit, int cloneIndex = 0)
    {
        if (target == null || !sourceHit.IsHit)
        {
            DespawnSelf();
            return 0;
        }

        int score = Managers.Game != null
            ? Managers.Game.CalculateHitScore(sourceHit, Define.AxeType.Phantom)
            : 0;

        target.CommitZoneScore(sourceHit.Zone, score);

        Transform center = target.TargetCenter;
        Vector3 offset = center != null
            ? center.right * (0.04f * (cloneIndex + 1)) + center.up * 0.025f
            : Vector3.right * (0.04f * (cloneIndex + 1));

        transform.position = sourceHit.WorldPoint + offset;
        StuckInfo = new AxeStuckInfo(target, sourceHit);
        OnStickToTarget(center, transform.position, sourceHit.Zone);
        target.NotifyHitFeedback(this, sourceHit, score);
        return score;
    }
}
