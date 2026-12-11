using System;
using System.Collections.Generic;
using UnityEngine;

public class TargetBase : BaseController
{
    [SerializeField] protected Transform _targetCenter;
    [SerializeField] protected float[] _zoneRadii = new float[Define.TARGET_ZONE_COUNT] { 0.12f, 0.24f, 0.36f, 0.48f, 0.60f };
    [SerializeField] protected Transform[] _zoneVisualRings = new Transform[Define.TARGET_ZONE_COUNT];
    [SerializeField] protected Transform _scalableTargetVisual;
    [SerializeField] protected float _defaultOuterRadius = 0.60f;
    [SerializeField] protected Collider _hitSurfaceCollider;
    [SerializeField] protected int _twinTargetIndex = -1;

    public Define.BossType BossType { get; protected set; } = Define.BossType.None;
    public Data.BossData BossData { get; protected set; }
    public int TwinTargetIndex => _twinTargetIndex;
    public TargetZoneRuntimeData[] ZoneSpecs { get; protected set; }
    public Transform TargetCenter => _targetCenter != null ? _targetCenter : transform;

    public static event Action<BladeHitResult, int> OnAnyTargetHit;
    public static event Action<string, Color> OnSpecialActionFeedback;

    public static void RaiseSpecialActionFeedback(string message, Color color)
    {
        OnSpecialActionFeedback?.Invoke(message, color);
    }

    readonly List<TargetSticker> _spawnedStickers = new List<TargetSticker>();
    Vector3 _stageInitialPosition;
    Quaternion _stageInitialRotation;
    Vector3 _initialVisualScale = Vector3.one;
    bool _capturedInitialVisualScale;
    bool _visualsVisible = true;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        ObjectType = Define.GameObjectType.Target;
        if (_targetCenter == null)
        {
            Transform foundCenter = transform.Find("TargetCenter") ?? transform.Find("TiltPivot/TargetCenter");
            _targetCenter = foundCenter != null ? foundCenter : transform;
        }

        if (_hitSurfaceCollider == null)
            _hitSurfaceCollider = _targetCenter.GetComponent<Collider>() ?? GetComponentInChildren<Collider>(true);

        if (_scalableTargetVisual == null)
            _scalableTargetVisual = Utils.FindChild<Transform>(gameObject, "Target", recursive: true, includeInactive: true);

        if (_scalableTargetVisual != null && !_capturedInitialVisualScale)
        {
            _initialVisualScale = _scalableTargetVisual.localScale;
            _capturedInitialVisualScale = true;
        }

        _stageInitialPosition = transform.position;
        _stageInitialRotation = transform.rotation;
        return true;
    }

    public virtual void InitBossData(Data.BossData bossData, int round = 0)
    {
        BossData = bossData;
        if (bossData != null)
            BossType = bossData.bossType;
    }

    public void CopyConfigurationFrom(TargetBase other)
    {
        if (other == null || other == this)
            return;

        _targetCenter = other._targetCenter;
        if (other._zoneRadii != null)
            _zoneRadii = (float[])other._zoneRadii.Clone();
        if (other._zoneVisualRings != null)
            _zoneVisualRings = (Transform[])other._zoneVisualRings.Clone();
        _scalableTargetVisual = other._scalableTargetVisual;
        _defaultOuterRadius = other._defaultOuterRadius;
        _hitSurfaceCollider = other._hitSurfaceCollider;
        _twinTargetIndex = other._twinTargetIndex;
    }

    public float GetZoneOuterRadius(Define.TargetZone zone)
    {
        int idx = (int)zone - 1;
        if (_zoneRadii != null && idx >= 0 && idx < _zoneRadii.Length)
            return _zoneRadii[idx];

        return idx >= 0 ? 0.12f * (idx + 1) : 0f;
    }

    public virtual void SetTargetVisualsVisible(bool visible)
    {
        _visualsVisible = visible;
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].enabled = visible;
        }
    }

    public void SetTwinTargetIndex(int index)
    {
        _twinTargetIndex = index;
    }

    public virtual void OnStageStart()
    {
        _stageInitialPosition = transform.position;
        _stageInitialRotation = transform.rotation;
        RefreshAllStickers();
    }

    public virtual void OnStageEnd()
    {
        ClearSpawnedStickers();
        transform.position = _stageInitialPosition;
        transform.rotation = _stageInitialRotation;
    }

    /// <summary>
    /// Wizard's Left Hand effect: pulls the target closer by 1/5 of the current distance to the player (current stage only).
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
        RefreshAllStickers();
    }

    public virtual Vector3 EvaluateBestHitPoint(Collision collision, float touchPadding = 0.015f)
    {
        return EvaluateBestHitPoint(collision, Vector3.zero, Vector3.zero, includeBladeSegment: false, touchPadding: touchPadding);
    }

    public virtual Vector3 EvaluateBestHitPoint(
        Collision collision,
        Vector3 bladeEdgeTopWorld,
        Vector3 bladeEdgeBottomWorld,
        bool includeBladeSegment,
        float touchPadding = 0.015f)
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
        }

        if (includeBladeSegment)
        {
            Vector3 topLocal = center.InverseTransformPoint(bladeEdgeTopWorld);
            Vector3 botLocal = center.InverseTransformPoint(bladeEdgeBottomWorld);
            if (Mathf.Min(Mathf.Abs(topLocal.z), Mathf.Abs(botLocal.z)) <= 0.12f)
            {
                Vector2 a = new Vector2(botLocal.x, botLocal.y);
                Vector2 b = new Vector2(topLocal.x, topLocal.y);
                Vector2 ab = b - a;
                float lenSq = ab.sqrMagnitude;
                float t = lenSq > 0.000001f ? Mathf.Clamp01(Vector2.Dot(-a, ab) / lenSq) : 0f;
                Vector3 closestBladeLocal = Vector3.Lerp(botLocal, topLocal, t);
                EvaluateLocalCandidate(center, center.TransformPoint(closestBladeLocal), ref bestRadial, ref bestLocal);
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
        Define.StickerHitFlags stickers = Define.StickerHitFlags.None,
        bool isDualSimultaneousHit = false)
    {
        BladeContactInfo contact = new BladeContactInfo(worldHitPoint, stickers);
        if (axe != null)
            return axe.ResolveHitOnTarget(this, contact, isDualSimultaneousHit);

        Define.TargetZone zone = EvaluateZone(worldHitPoint);
        BladeHitResult fallbackHit = new BladeHitResult(contact, zone);

        if (HandleBossGimmickOnHit(null, worldHitPoint, zone))
            return 0;

        if (!fallbackHit.IsHit)
        {
            Managers.Game?.NotifyThrownWeaponResolved(Define.AxeType.Basic);
            OnHitFeedback(null, fallbackHit, 0);
            return 0;
        }

        int score = Managers.Game != null
            ? Managers.Game.CalculateHitScore(fallbackHit, Define.AxeType.Basic, isDualSimultaneousHit)
            : 0;

        ApplyEarnedScore(zone, score);
        Managers.Game?.NotifyThrownWeaponResolved(Define.AxeType.Basic);
        OnHitFeedback(null, fallbackHit, score);
        return score;
    }

    public int TriggerLightningReapply(out int reappliedCount)
    {
        reappliedCount = 0;
        if (Managers.Game == null || Managers.Object == null)
            return 0;

        List<AxeBase> stuckSnapshot = new List<AxeBase>();
        foreach (AxeBase active in Managers.Object.ActiveAxes)
        {
            if (active != null && active.CanReapplyStuckScore)
                stuckSnapshot.Add(active);
        }

        int totalScore = 0;
        for (int i = 0; i < stuckSnapshot.Count; i++)
        {
            if (Managers.Game == null || Managers.Game.State != Define.GameState.Playing)
                break;

            AxeBase stuckAxe = stuckSnapshot[i];
            if (stuckAxe == null)
                continue;

            totalScore += stuckAxe.ReapplyStuckScore(this);
            reappliedCount++;
        }

        return totalScore;
    }

    public static Transform GetPlayerHeadOrCameraTransform()
    {
        if (Managers.Object != null && Managers.Object.PlayerRig != null && Managers.Object.PlayerRig.HeadTransform != null)
            return Managers.Object.PlayerRig.HeadTransform;

        Camera cam = Camera.main;
        return cam != null ? cam.transform : null;
    }

    public bool TryHandleBossGimmick(AxeBase axe, Vector3 worldHitPoint, Define.TargetZone zone)
    {
        return HandleBossGimmickOnHit(axe, worldHitPoint, zone);
    }

    public void CommitZoneScore(Define.TargetZone zone, int earnedScore)
    {
        ApplyEarnedScore(zone, earnedScore);
    }

    public void NotifyHitFeedback(AxeBase axe, BladeHitResult hitResult, int earnedScore)
    {
        OnHitFeedback(axe, hitResult, earnedScore);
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

    protected virtual void RefreshVisualRings()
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
        if (_scalableTargetVisual != null)
        {
            if (!_capturedInitialVisualScale)
            {
                _initialVisualScale = _scalableTargetVisual.localScale;
                _capturedInitialVisualScale = true;
            }

            float ratio = _defaultOuterRadius > 0.001f ? outerRadius / _defaultOuterRadius : 1f;
            _scalableTargetVisual.localScale = new Vector3(
                _initialVisualScale.x * ratio,
                _initialVisualScale.y * ratio,
                _initialVisualScale.z);
        }

        if (_hitSurfaceCollider is BoxCollider box)
            box.size = new Vector3(outerRadius * 2f, outerRadius * 2f, Mathf.Max(0.08f, box.size.z));
        else if (_hitSurfaceCollider is SphereCollider sphere)
            sphere.radius = outerRadius;
    }

    protected void RefreshAllStickers()
    {
        ClearSpawnedStickers();
        SpawnGoldenStickers();
        SpawnTrapStickers();
    }

    protected void SpawnGoldenStickers()
    {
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
                Vector3 localPos = new Vector3(Mathf.Cos(angle) * midR, Mathf.Sin(angle) * midR, -0.010f);
                SpawnStickerInstance(
                    stickerPrefab,
                    "Target_Sticker_Golden.prefab",
                    $"GoldenSticker_Z{i + 1}_{s}",
                    Define.StickerType.GoldenBonus,
                    (Define.TargetZone)(i + 1),
                    localPos,
                    new Color(0.15f, 0.88f, 0.32f, 1f));
            }
        }
    }

    protected void SpawnTrapStickers()
    {
        if (Managers.Game == null ||
            Managers.Game.CurrentStageType != Define.StageType.Boss ||
            Managers.Game.CurrentCommonPattern != Define.BossCommonPattern.TrapSticker ||
            _zoneRadii == null ||
            _zoneRadii.Length == 0)
            return;

        int trapCount = 1;
        if (BossData != null && BossData.trapStickerCount > 0)
        {
            trapCount = BossData.trapStickerCount;
        }
        else if (Managers.Data != null &&
                 Managers.Data.BossDict.TryGetValue(Managers.Game.CurrentBossType, out Data.BossData bossData) &&
                 bossData.trapStickerCount > 0)
        {
            trapCount = bossData.trapStickerCount;
        }

        GameObject trapPrefab = Managers.Resource != null
            ? Managers.Resource.Load<GameObject>("Target_Sticker_Trap.prefab")
            : null;

        for (int t = 0; t < trapCount; t++)
        {
            int zoneIdx = UnityEngine.Random.Range(0, Mathf.Min(Define.TARGET_ZONE_COUNT, _zoneRadii.Length));
            float innerR = zoneIdx == 0 ? 0f : _zoneRadii[zoneIdx - 1];
            float outerR = _zoneRadii[zoneIdx];
            float midR = (innerR + outerR) * 0.5f;
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 localPos = new Vector3(Mathf.Cos(angle) * midR, Mathf.Sin(angle) * midR, -0.011f);

            SpawnStickerInstance(
                trapPrefab,
                "Target_Sticker_Trap.prefab",
                $"TrapSticker_Z{zoneIdx + 1}_{t}",
                Define.StickerType.Trap,
                (Define.TargetZone)(zoneIdx + 1),
                localPos,
                new Color(0.62f, 0.18f, 0.92f, 1f));
        }
    }

    void SpawnStickerInstance(
        GameObject prefab,
        string prefabKey,
        string fallbackName,
        Define.StickerType stickerType,
        Define.TargetZone assignedZone,
        Vector3 localPos,
        Color fallbackColor)
    {
        TargetSticker stickerComp = null;
        if (prefab != null && Managers.Resource != null)
        {
            GameObject go = Managers.Resource.Instantiate(prefabKey, TargetCenter);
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
            fallbackGo.name = fallbackName;
            fallbackGo.transform.SetParent(TargetCenter, false);
            fallbackGo.transform.localPosition = localPos;
            fallbackGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            fallbackGo.transform.localScale = new Vector3(0.07f, 0.006f, 0.07f);
            Collider col = fallbackGo.GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
            Renderer rend = fallbackGo.GetComponent<Renderer>();
            if (rend != null)
                rend.material.color = fallbackColor;
            stickerComp = fallbackGo.AddComponent<TargetSticker>();
        }

        stickerComp.Setup(stickerType, assignedZone);
        if (!_visualsVisible)
        {
            Renderer[] stickerRenderers = stickerComp.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < stickerRenderers.Length; i++)
            {
                if (stickerRenderers[i] != null)
                    stickerRenderers[i].enabled = false;
            }
        }
        _spawnedStickers.Add(stickerComp);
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

    protected virtual void OnHitFeedback(AxeBase axe, BladeHitResult hitResult, int earnedScore)
    {
        OnAnyTargetHit?.Invoke(hitResult, earnedScore);
    }
}
