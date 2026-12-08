using UnityEngine;

public class TargetBase : BaseController
{
    [SerializeField] protected Transform _targetCenter;
    [SerializeField] protected float[] _zoneRadii = new float[Define.TARGET_ZONE_COUNT] { 0.12f, 0.24f, 0.36f, 0.48f, 0.60f };
    [SerializeField] protected int _twinTargetIndex = -1;

    public Define.BossType BossType { get; protected set; } = Define.BossType.None;
    public int TwinTargetIndex => _twinTargetIndex;
    public TargetZoneRuntimeData[] ZoneSpecs { get; protected set; }

    Vector3 _stageInitialPosition;
    Quaternion _stageInitialRotation;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        ObjectType = Define.GameObjectType.Target;
        if (_targetCenter == null)
            _targetCenter = transform;

        _stageInitialPosition = transform.position;
        _stageInitialRotation = transform.rotation;
        return true;
    }

    public void SetTwinTargetIndex(int index)
    {
        _twinTargetIndex = index;
    }

    public virtual void OnStageStart()
    {
        _stageInitialPosition = transform.position;
        _stageInitialRotation = transform.rotation;
    }

    public virtual void OnStageEnd()
    {
        transform.position = _stageInitialPosition;
        transform.rotation = _stageInitialRotation;
    }

    /// <summary>
    /// Wizard's Left Hand effect: pulls the target closer by 1/4 of the current distance to the player (current stage only).
    /// </summary>
    public virtual void PullCloserToward(Transform playerTransform, float pullRatio = Define.WIZARD_LEFT_HAND_PULL_RATIO)
    {
        if (playerTransform == null)
            return;

        float clampedRatio = Mathf.Clamp(pullRatio, 0f, 0.9f);
        Vector3 toPlayer = playerTransform.position - transform.position;
        toPlayer.y = 0f;
        transform.position += toPlayer * clampedRatio;
    }

    public virtual void ApplyZoneSpecs(TargetZoneRuntimeData[] specs)
    {
        ZoneSpecs = specs;
        if (specs == null)
            return;

        if (_zoneRadii == null || _zoneRadii.Length != Define.TARGET_ZONE_COUNT)
            _zoneRadii = new float[Define.TARGET_ZONE_COUNT];

        int count = Mathf.Min(specs.Length, Define.TARGET_ZONE_COUNT);
        for (int i = 0; i < count; i++)
        {
            if (specs[i] != null)
                _zoneRadii[i] = specs[i].GetEffectiveRadius();
        }
    }

    public virtual Define.TargetZone EvaluateZone(Vector3 worldHitPoint)
    {
        Transform center = _targetCenter != null ? _targetCenter : transform;
        Vector3 localPoint = center.InverseTransformPoint(worldHitPoint);
        float radialDistance = new Vector2(localPoint.x, localPoint.y).magnitude;

        if (_zoneRadii == null)
            return Define.TargetZone.Miss;

        for (int i = 0; i < _zoneRadii.Length; i++)
        {
            if (radialDistance <= _zoneRadii[i])
                return (Define.TargetZone)(i + 1);
        }

        return Define.TargetZone.Miss;
    }

    public virtual int OnAxeHit(
        AxeBase axe,
        Vector3 worldHitPoint,
        bool hitGoldenSticker = false,
        bool hitTrapSticker = false,
        bool isDualSimultaneousHit = false)
    {
        if (axe != null && axe.IsSiamese && axe.SiameseBladePointA != null && axe.SiameseBladePointB != null)
        {
            return OnSiameseAxeHit(
                axe,
                axe.SiameseBladePointA.position,
                axe.SiameseBladePointB.position,
                hitGoldenSticker,
                hitTrapSticker,
                isDualSimultaneousHit);
        }

        Define.TargetZone zone = EvaluateZone(worldHitPoint);

        if (HandleBossGimmickOnHit(axe, worldHitPoint, zone))
            return 0;

        if (axe != null && axe.AxeData != null && axe.AxeData.breaksOutsideInnerZones)
        {
            if (zone == Define.TargetZone.Miss || (int)zone > (int)Define.TargetZone.Zone2)
            {
                axe.OnShatter();
                OnHitFeedback(axe, worldHitPoint, zone, 0);
                return 0;
            }
        }

        if (axe != null && axe.DealsNoScore)
        {
            Managers.Game?.NotifyThrownWeaponResolved(axe.AxeType);
            OnHitFeedback(axe, worldHitPoint, zone, 0);
            return 0;
        }

        Define.AxeType axeType = axe != null ? axe.AxeType : Define.AxeType.Basic;
        int earnedScore = Managers.Game != null
            ? Managers.Game.CalculateHitScore(zone, axeType, hitGoldenSticker, hitTrapSticker, isDualSimultaneousHit)
            : 0;

        ApplyEarnedScore(zone, earnedScore);

        if (axe != null && zone != Define.TargetZone.Miss)
        {
            Transform parent = _targetCenter != null ? _targetCenter : transform;
            axe.OnStickToTarget(parent, worldHitPoint, zone);
        }

        Managers.Game?.NotifyThrownWeaponResolved(axeType);
        OnHitFeedback(axe, worldHitPoint, zone, earnedScore);
        return earnedScore;
    }

    public virtual int OnSiameseAxeHit(
        AxeBase axe,
        Vector3 bladeHitPointA,
        Vector3 bladeHitPointB,
        bool hitGoldenSticker = false,
        bool hitTrapSticker = false,
        bool isDualSimultaneousHit = false)
    {
        Define.TargetZone zoneA = EvaluateZone(bladeHitPointA);
        Define.TargetZone zoneB = EvaluateZone(bladeHitPointB);
        Vector3 midpoint = (bladeHitPointA + bladeHitPointB) * 0.5f;
        Define.TargetZone primaryZone = zoneA != Define.TargetZone.Miss ? zoneA : zoneB;

        if (HandleBossGimmickOnHit(axe, midpoint, primaryZone))
            return 0;

        int scoreA = Managers.Game != null
            ? Managers.Game.CalculateHitScore(zoneA, Define.AxeType.Siamese, hitGoldenSticker, hitTrapSticker, isDualSimultaneousHit)
            : 0;
        int scoreB = Managers.Game != null
            ? Managers.Game.CalculateHitScore(zoneB, Define.AxeType.Siamese, false, false, isDualSimultaneousHit)
            : 0;

        ApplyEarnedScore(zoneA, scoreA);
        ApplyEarnedScore(zoneB, scoreB);

        int totalScore = scoreA + scoreB;

        if (axe != null && primaryZone != Define.TargetZone.Miss)
        {
            Transform parent = _targetCenter != null ? _targetCenter : transform;
            axe.OnStickToTarget(parent, midpoint, primaryZone);
        }

        Managers.Game?.NotifyThrownWeaponResolved(Define.AxeType.Siamese);
        OnHitFeedback(axe, midpoint, primaryZone, totalScore);
        return totalScore;
    }

    protected void ApplyEarnedScore(Define.TargetZone zone, int earnedScore)
    {
        if (Managers.Game == null || zone == Define.TargetZone.Miss)
            return;

        if (BossType == Define.BossType.Twin && _twinTargetIndex >= 0)
        {
            Managers.Game.RegisterTwinHit(_twinTargetIndex, zone, earnedScore);
        }
        else if (earnedScore != 0)
        {
            Managers.Game.AddScore(earnedScore);
        }
    }

    protected virtual bool HandleBossGimmickOnHit(AxeBase axe, Vector3 worldHitPoint, Define.TargetZone zone)
    {
        return false;
    }

    protected virtual void OnHitFeedback(AxeBase axe, Vector3 worldHitPoint, Define.TargetZone zone, int earnedScore)
    {
    }
}
