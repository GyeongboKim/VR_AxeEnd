using System.Runtime.CompilerServices;
using UnityEngine;

public class SiameseAxe : AxeBase
{
    [SerializeField] Transform _siameseBladePointA;
    [SerializeField] Transform _siameseBladePointB;

    public override Define.AxeType DefaultAxeType => Define.AxeType.Siamese;
    public Transform BladePointA => _siameseBladePointA;
    public Transform BladePointB => _siameseBladePointB;
    public BladeHitResult SecondaryBladeHit { get; private set; }

    public override float PhysicalMass => 1.30f;
    public override Vector3 CenterOfMassLocalOffset => new Vector3(0f, 0.080f, 0.015f);

    protected override Vector3 BladeEmbedLocalPoint => new Vector3(0f, 0.114f, 0.045f);
    protected override bool CanStickHandleFirst => false;
    protected override float MaxStuckRollDegrees => 30f;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        EnsureBladePoints();
        return true;
    }

    public void SetBladePoints(Transform bladeA, Transform bladeB)
    {
        _siameseBladePointA = bladeA;
        _siameseBladePointB = bladeB;
    }

    public override int ResolveHitOnTarget(
        TargetBase target,
        BladeContactInfo contact,
        bool isDualSimultaneousHit = false)
    {
        EnsureBladePoints();
        if (_siameseBladePointA != null && _siameseBladePointB != null)
        {
            BladeContactInfo contactA = new BladeContactInfo(
                _siameseBladePointA.position,
                contact.Stickers | DetectStickersAtPoint(_siameseBladePointA.position));
            BladeContactInfo contactB = new BladeContactInfo(
                _siameseBladePointB.position,
                DetectStickersAtPoint(_siameseBladePointB.position));
            return ResolveDualBladeHitOnTarget(target, contactA, contactB, isDualSimultaneousHit);
        }

        return base.ResolveHitOnTarget(target, contact, isDualSimultaneousHit);
    }

    public int ResolveDualBladeHitOnTarget(
        TargetBase target,
        BladeContactInfo contactA,
        BladeContactInfo contactB,
        bool isDualSimultaneousHit = false)
    {
        if (target == null)
            return 0;

        BladeHitResult hitA = new BladeHitResult(contactA, target.EvaluateZone(contactA.WorldPoint));
        BladeHitResult hitB = new BladeHitResult(contactB, target.EvaluateZone(contactB.WorldPoint));
        Vector3 midpoint = (contactA.WorldPoint + contactB.WorldPoint) * 0.5f;
        Define.TargetZone primaryZone = hitA.IsHit ? hitA.Zone : hitB.Zone;
        BladeHitResult combinedFeedback = new BladeHitResult(midpoint, primaryZone, contactA.Stickers | contactB.Stickers);

        if (target.TryHandleBossGimmick(this, midpoint, primaryZone))
            return 0;

        if (primaryZone == Define.TargetZone.Miss)
        {
            BeginMissSequence(Define.MISS_NEXT_AXE_DELAY);
            target.NotifyHitFeedback(this, combinedFeedback, 0);
            return 0;
        }

        int scoreA = Managers.Game != null
            ? Managers.Game.CalculateHitScore(hitA, AxeType, isDualSimultaneousHit)
            : 0;
        int scoreB = Managers.Game != null
            ? Managers.Game.CalculateHitScore(hitB, AxeType, isDualSimultaneousHit)
            : 0;

        int totalScore = scoreA + scoreB;
        int dualBonus = Managers.Game != null
            ? Managers.Game.EvaluateDualHandSameZoneBonus(
                ThrownHand,
                RuntimeHelpers.GetHashCode(target),
                primaryZone,
                totalScore)
            : 0;
        totalScore += dualBonus;

        target.CommitZoneScore(hitA.Zone, scoreA);
        target.CommitZoneScore(hitB.Zone, scoreB);

        if (dualBonus > 0)
        {
            target.CommitZoneScore(primaryZone, dualBonus);
            TargetBase.RaiseSpecialActionFeedback(
                $"제 손 아닌데요! 동일 {(int)primaryZone}구역 양손 적중 x2 (+{dualBonus}점)",
                new Color(1f, 0.8f, 0.35f));
        }

        StuckInfo = new AxeStuckInfo(target, hitA);
        SecondaryBladeHit = hitB;
        OnStickToTarget(target.TargetCenter, midpoint, primaryZone);

        if (Managers.Game == null || Managers.Game.State == Define.GameState.Playing)
            TriggerPhantomFollowUpHits(target, hitA.IsHit ? hitA : hitB);

        Managers.Game?.NotifyThrownWeaponResolved(AxeType);
        target.NotifyHitFeedback(this, combinedFeedback, totalScore);
        return totalScore;
    }

    public override void OnRelocatedOnTarget(Transform targetTransform, Vector3 newWorldPosition, Define.TargetZone newZone)
    {
        base.OnRelocatedOnTarget(targetTransform, newWorldPosition, newZone);
        EnsureBladePoints();

        TargetBase host = StuckInfo.Target;
        if (host != null && _siameseBladePointA != null && _siameseBladePointB != null)
        {
            BladeHitResult hitA = new BladeHitResult(
                _siameseBladePointA.position,
                host.EvaluateZone(_siameseBladePointA.position),
                DetectStickersAtPoint(_siameseBladePointA.position));
            BladeHitResult hitB = new BladeHitResult(
                _siameseBladePointB.position,
                host.EvaluateZone(_siameseBladePointB.position),
                DetectStickersAtPoint(_siameseBladePointB.position));

            StuckInfo = new AxeStuckInfo(host, hitA);
            SecondaryBladeHit = hitB;
        }
    }

    public override int ReapplyStuckScore(TargetBase fallbackHost)
    {
        if (!CanReapplyStuckScore || Managers.Game == null)
            return 0;

        TargetBase host = StuckInfo.Target != null ? StuckInfo.Target : fallbackHost;
        if (host == null)
            return 0;

        int totalScore = 0;
        if (StuckInfo.PrimaryBlade.IsHit)
        {
            int sA = Managers.Game.CalculateHitScore(StuckInfo.PrimaryBlade, AxeType);
            host.CommitZoneScore(StuckInfo.PrimaryBlade.Zone, sA);
            totalScore += sA;
        }

        if (SecondaryBladeHit.IsHit)
        {
            int sB = Managers.Game.CalculateHitScore(SecondaryBladeHit, AxeType);
            host.CommitZoneScore(SecondaryBladeHit.Zone, sB);
            totalScore += sB;
        }

        OnLightningReapplied();
        return totalScore;
    }

    protected override void OnCollideWithTarget(TargetBase target, Collision collision)
    {
        if (!TryClassifyAndHandleTargetCollision(target, collision, out Vector3 fallbackPoint))
            return;

        EnsureBladePoints();
        if (_siameseBladePointA != null && _siameseBladePointB != null)
        {
            Vector3 worldA = ProjectPointOntoTargetFace(target, _siameseBladePointA.position);
            Vector3 worldB = ProjectPointOntoTargetFace(target, _siameseBladePointB.position);
            BladeContactInfo contactA = new BladeContactInfo(
                worldA,
                DetectStickersAtPoint(worldA));
            BladeContactInfo contactB = new BladeContactInfo(
                worldB,
                DetectStickersAtPoint(worldB));
            ResolveDualBladeHitOnTarget(target, contactA, contactB);
            return;
        }

        Define.StickerHitFlags stickers = DetectStickersAtPoint(fallbackPoint);
        ResolveHitOnTarget(target, new BladeContactInfo(fallbackPoint, stickers));
    }

    static Vector3 ProjectPointOntoTargetFace(TargetBase target, Vector3 worldPoint)
    {
        if (target == null || target.TargetCenter == null)
            return worldPoint;

        Vector3 local = target.TargetCenter.InverseTransformPoint(worldPoint);
        local.z = 0f;
        return target.TargetCenter.TransformPoint(local);
    }

    protected override void ResetState()
    {
        base.ResetState();
        SecondaryBladeHit = default;
    }

    void EnsureBladePoints()
    {
        if (_siameseBladePointA == null)
            _siameseBladePointA = Utils.FindChild<Transform>(gameObject, "SiameseBladePointA", recursive: true, includeInactive: true);
        if (_siameseBladePointB == null)
            _siameseBladePointB = Utils.FindChild<Transform>(gameObject, "SiameseBladePointB", recursive: true, includeInactive: true);
    }
}
