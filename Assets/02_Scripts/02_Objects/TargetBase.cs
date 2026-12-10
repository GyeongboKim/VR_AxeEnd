using System;
using System.Collections.Generic;
using UnityEngine;

public class TargetBase : BaseController
{
    [SerializeField] protected Transform _targetCenter;
    [SerializeField] protected float[] _zoneRadii = new float[Define.TARGET_ZONE_COUNT] { 0.12f, 0.24f, 0.36f, 0.48f, 0.60f };
    [SerializeField] protected Transform[] _zoneVisualRings = new Transform[Define.TARGET_ZONE_COUNT];
    [SerializeField] protected Collider _hitSurfaceCollider;
    [SerializeField] protected int _twinTargetIndex = -1;

    public Define.BossType BossType { get; protected set; } = Define.BossType.None;
    public int TwinTargetIndex => _twinTargetIndex;
    public TargetZoneRuntimeData[] ZoneSpecs { get; protected set; }
    public Transform TargetCenter => _targetCenter != null ? _targetCenter : transform;

    public static event Action<Define.TargetZone, int, bool, bool> OnAnyTargetHit;

    readonly List<TargetSticker> _spawnedStickers = new List<TargetSticker>();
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
        ClearSpawnedStickers();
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

        float prevBaseRadius = 0f;
        float cumulativeRadius = 0f;
        int count = Mathf.Min(specs.Length, Define.TARGET_ZONE_COUNT);

        for (int i = 0; i < count; i++)
        {
            TargetZoneRuntimeData spec = specs[i];
            float baseRadius = spec != null && spec.BaseRadius > prevBaseRadius
                ? spec.BaseRadius
                : prevBaseRadius + 0.12f;
            float baseThickness = Mathf.Max(0.02f, baseRadius - prevBaseRadius);
            prevBaseRadius = baseRadius;

            float scale = spec != null ? Mathf.Max(0.1f, spec.RangeScale) : 1.0f;
            cumulativeRadius += baseThickness * scale;
            _zoneRadii[i] = cumulativeRadius;
        }

        RefreshVisualRings();
        RefreshGoldenStickers();
    }

    public virtual Vector3 EvaluateBestHitPoint(Collision collision, float touchPadding = 0.015f)
    {
        Transform center = TargetCenter;
        if (collision == null || collision.contactCount == 0)
            return center.position;

        float bestRadial = float.MaxValue;
        Vector3 bestLocal = Vector3.zero;

        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact = collision.GetContact(i);
            EvaluateLocalCandidate(center, contact.point, ref bestRadial, ref bestLocal);

            if (contact.thisCollider != null)
            {
                Vector3 closestToCenter = contact.thisCollider.ClosestPoint(center.position);
                Vector3 closestLocal = center.InverseTransformPoint(closestToCenter);
                if (Mathf.Abs(closestLocal.z) <= 0.12f)
                    EvaluateLocalCandidate(center, closestToCenter, ref bestRadial, ref bestLocal);
            }
        }

        // Boundary-touch priority: nudge inward by touchPadding so grazing an inner ring counts as that inner zone.
        Vector2 radialXY = new Vector2(bestLocal.x, bestLocal.y);
        float len = radialXY.magnitude;
        if (len > 0.0001f && touchPadding > 0f)
        {
            float shift = Mathf.Min(len, touchPadding);
            radialXY = radialXY.normalized * (len - shift);
            bestLocal.x = radialXY.x;
            bestLocal.y = radialXY.y;
        }

        return center.TransformPoint(bestLocal);
    }

    static void EvaluateLocalCandidate(Transform center, Vector3 worldPoint, ref float bestRadial, ref Vector3 bestLocal)
    {
        Vector3 localPoint = center.InverseTransformPoint(worldPoint);
        float radial = new Vector2(localPoint.x, localPoint.y).magnitude;
        if (radial < bestRadial)
        {
            bestRadial = radial;
            bestLocal = localPoint;
        }
    }

    public virtual Define.TargetZone EvaluateZone(Vector3 worldHitPoint)
    {
        Transform center = TargetCenter;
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
                OnHitFeedback(axe, worldHitPoint, zone, 0, hitGoldenSticker, hitTrapSticker);
                return 0;
            }
        }

        if (zone == Define.TargetZone.Miss)
        {
            if (axe != null)
                axe.BeginMissSequence(Define.MISS_NEXT_AXE_DELAY);
            else
                Managers.Game?.NotifyThrownWeaponResolved(Define.AxeType.Basic);

            OnHitFeedback(axe, worldHitPoint, zone, 0, hitGoldenSticker, hitTrapSticker);
            return 0;
        }

        if (axe != null && axe.DealsNoScore)
        {
            Managers.Game?.NotifyThrownWeaponResolved(axe.AxeType);
            OnHitFeedback(axe, worldHitPoint, zone, 0, hitGoldenSticker, hitTrapSticker);
            return 0;
        }

        Define.AxeType axeType = axe != null ? axe.AxeType : Define.AxeType.Basic;
        int earnedScore = Managers.Game != null
            ? Managers.Game.CalculateHitScore(zone, axeType, hitGoldenSticker, hitTrapSticker, isDualSimultaneousHit)
            : 0;

        ApplyEarnedScore(zone, earnedScore);

        if (axe != null)
            axe.OnStickToTarget(TargetCenter, worldHitPoint, zone);

        Managers.Game?.NotifyThrownWeaponResolved(axeType);
        OnHitFeedback(axe, worldHitPoint, zone, earnedScore, hitGoldenSticker, hitTrapSticker);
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

        if (primaryZone == Define.TargetZone.Miss)
        {
            if (axe != null)
                axe.BeginMissSequence(Define.MISS_NEXT_AXE_DELAY);
            else
                Managers.Game?.NotifyThrownWeaponResolved(Define.AxeType.Siamese);

            OnHitFeedback(axe, midpoint, primaryZone, 0, hitGoldenSticker, hitTrapSticker);
            return 0;
        }

        int scoreA = Managers.Game != null
            ? Managers.Game.CalculateHitScore(zoneA, Define.AxeType.Siamese, hitGoldenSticker, hitTrapSticker, isDualSimultaneousHit)
            : 0;
        int scoreB = Managers.Game != null
            ? Managers.Game.CalculateHitScore(zoneB, Define.AxeType.Siamese, false, false, isDualSimultaneousHit)
            : 0;

        ApplyEarnedScore(zoneA, scoreA);
        ApplyEarnedScore(zoneB, scoreB);

        int totalScore = scoreA + scoreB;

        if (axe != null)
            axe.OnStickToTarget(TargetCenter, midpoint, primaryZone);

        Managers.Game?.NotifyThrownWeaponResolved(Define.AxeType.Siamese);
        OnHitFeedback(axe, midpoint, primaryZone, totalScore, hitGoldenSticker, hitTrapSticker);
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

    protected void RefreshVisualRings()
    {
        if (_zoneRadii == null)
            return;

        if (_zoneVisualRings != null)
        {
            int ringCount = Mathf.Min(_zoneVisualRings.Length, _zoneRadii.Length);
            for (int i = 0; i < ringCount; i++)
            {
                Transform ring = _zoneVisualRings[i];
                if (ring == null)
                    continue;

                float diameter = _zoneRadii[i] * 2f;
                Vector3 currentScale = ring.localScale;
                ring.localScale = new Vector3(diameter, currentScale.y, diameter);
            }
        }

        float outerRadius = _zoneRadii[_zoneRadii.Length - 1];
        if (_hitSurfaceCollider is BoxCollider box)
            box.size = new Vector3(outerRadius * 2f, outerRadius * 2f, Mathf.Max(0.08f, box.size.z));
        else if (_hitSurfaceCollider is SphereCollider sphere)
            sphere.radius = outerRadius;
    }

    protected void RefreshGoldenStickers()
    {
        ClearSpawnedStickers();

        if (ZoneSpecs == null)
            return;

        GameObject stickerPrefab = Managers.Resource != null
            ? Managers.Resource.Load<GameObject>("Target_Sticker_Golden.prefab")
            : null;

        for (int i = 0; i < ZoneSpecs.Length && i < _zoneRadii.Length; i++)
        {
            TargetZoneRuntimeData spec = ZoneSpecs[i];
            if (spec == null || spec.GoldenStickerCount <= 0)
                continue;

            float innerR = i == 0 ? 0f : _zoneRadii[i - 1];
            float outerR = _zoneRadii[i];
            float midR = (innerR + outerR) * 0.5f;

            for (int s = 0; s < spec.GoldenStickerCount; s++)
            {
                float angle = (i * 1.3f + s * 2.1f);
                Vector3 localPos = new Vector3(Mathf.Cos(angle) * midR, Mathf.Sin(angle) * midR, -0.025f);

                TargetSticker stickerComp = null;
                if (stickerPrefab != null)
                {
                    GameObject go = Managers.Resource.Instantiate("Target_Sticker_Golden.prefab", TargetCenter);
                    if (go != null)
                    {
                        go.transform.localPosition = localPos;
                        go.transform.localRotation = Quaternion.identity;
                        stickerComp = go.GetOrAddComponent<TargetSticker>();
                    }
                }

                if (stickerComp == null)
                {
                    GameObject fallbackGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    fallbackGo.name = $"GoldenSticker_Z{i + 1}_{s}";
                    fallbackGo.transform.SetParent(TargetCenter, false);
                    fallbackGo.transform.localPosition = localPos;
                    fallbackGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    fallbackGo.transform.localScale = new Vector3(0.07f, 0.006f, 0.07f);
                    Collider col = fallbackGo.GetComponent<Collider>();
                    if (col != null)
                        col.isTrigger = true;
                    Renderer rend = fallbackGo.GetComponent<Renderer>();
                    if (rend != null)
                        rend.material.color = new Color(1f, 0.85f, 0.1f, 1f);
                    stickerComp = fallbackGo.AddComponent<TargetSticker>();
                }

                stickerComp.Setup(Define.StickerType.GoldenBonus, (Define.TargetZone)(i + 1));
                _spawnedStickers.Add(stickerComp);
            }
        }
    }

    void ClearSpawnedStickers()
    {
        for (int i = 0; i < _spawnedStickers.Count; i++)
        {
            if (_spawnedStickers[i] != null)
                Destroy(_spawnedStickers[i].gameObject);
        }
        _spawnedStickers.Clear();
    }

    protected virtual bool HandleBossGimmickOnHit(AxeBase axe, Vector3 worldHitPoint, Define.TargetZone zone)
    {
        return false;
    }

    protected virtual void OnHitFeedback(AxeBase axe, Vector3 worldHitPoint, Define.TargetZone zone, int earnedScore, bool hitGolden, bool hitTrap)
    {
        OnAnyTargetHit?.Invoke(zone, earnedScore, hitGolden, hitTrap);
    }
}
