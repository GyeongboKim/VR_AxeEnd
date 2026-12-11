using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[BossTarget(Define.BossType.Mirror)]
public class MirrorBossTarget : TargetBase
{
    [SerializeField] GameObject _mirrorSurfaceObject;
    [SerializeField] Renderer _mirrorSurfaceRenderer;
    [SerializeField] Material _mirrorMaterial;
    [SerializeField] Material _telegraphMaterial;
    [SerializeField] Material _warningRedMaterial;
    [SerializeField] float _reflectWarningDuration = Define.MIRROR_BOSS_REFLECT_WARNING_DELAY;

    struct PendingReflection
    {
        public AxeBase Axe;
        public Vector3 TargetHeadPoint;
        public float Speed;
        public float RemainingDelay;
    }

    public bool IsMirrorActive { get; private set; }
    public bool IsTelegraphing { get; private set; }
    public bool IsWarningRed => _warningRemaining > 0f;
    public int PendingReflectionCount => _pendingReflections.Count;
    public float CycleInterval { get; private set; } = Define.MIRROR_BOSS_CYCLE_INTERVAL;
    public float TelegraphDuration { get; private set; } = Define.MIRROR_BOSS_TELEGRAPH_TIME;

    float _stateElapsed;
    float _warningRemaining;
    Material _runtimeMirrorMat;
    Material _runtimeTelegraphMat;
    Material _runtimeWarningRedMat;
    readonly List<PendingReflection> _pendingReflections = new List<PendingReflection>();

    public override bool Init()
    {
        if (!base.Init())
            return false;

        BossType = Define.BossType.Mirror;
        EnsureMirrorSurface();
        UpdateMirrorVisual(0f);
        return true;
    }

    public override void InitBossData(Data.BossData bossData, int round = 0)
    {
        base.InitBossData(bossData, round);
        if (bossData == null)
            return;

        int effectiveRound = round > 0 ? round : (Managers.Game != null ? Managers.Game.CurrentRound : 1);
        bool phase2 = GameManagerEx.IsPhase2Round(effectiveRound);
        CycleInterval = phase2
            ? (bossData.phase2GimmickInterval > 0f ? bossData.phase2GimmickInterval : Define.MIRROR_BOSS_PHASE2_CYCLE_INTERVAL)
            : (bossData.gimmickInterval > 0f ? bossData.gimmickInterval : Define.MIRROR_BOSS_CYCLE_INTERVAL);
        TelegraphDuration = phase2
            ? (bossData.phase2TelegraphDuration >= 0f ? bossData.phase2TelegraphDuration : Define.MIRROR_BOSS_PHASE2_TELEGRAPH_TIME)
            : (bossData.telegraphDuration >= 0f ? bossData.telegraphDuration : Define.MIRROR_BOSS_TELEGRAPH_TIME);
    }

    public override void OnStageStart()
    {
        ClearPendingReflections(cancelAxes: false);
        base.OnStageStart();

        int round = Managers.Game != null ? Managers.Game.CurrentRound : 1;
        if (Managers.Game != null)
        {
            Managers.Game.GetEffectiveMirrorCycle(round, out float interval, out float telegraph);
            CycleInterval = interval;
            TelegraphDuration = telegraph;
        }
        else if (BossData != null)
        {
            InitBossData(BossData, round);
        }
        else
        {
            bool phase2 = GameManagerEx.IsPhase2Round(round);
            CycleInterval = phase2 ? Define.MIRROR_BOSS_PHASE2_CYCLE_INTERVAL : Define.MIRROR_BOSS_CYCLE_INTERVAL;
            TelegraphDuration = phase2 ? Define.MIRROR_BOSS_PHASE2_TELEGRAPH_TIME : Define.MIRROR_BOSS_TELEGRAPH_TIME;
        }

        _stateElapsed = 0f;
        IsMirrorActive = false;
        IsTelegraphing = false;
        UpdateMirrorVisual(0f);
    }

    public override void OnStageEnd()
    {
        ClearPendingReflections(cancelAxes: true);
        base.OnStageEnd();
    }

    public override void UpdateController()
    {
        if (Managers.Game != null && (Managers.Game.State != Define.GameState.Playing || Managers.Game.IsWeaponTimerPaused))
            return;

        AdvanceGimmickTimer(Time.deltaTime);
    }

    public void AdvanceGimmickTimer(float deltaTime)
    {
        if (deltaTime <= 0f)
            return;

        if (_warningRemaining > 0f)
            _warningRemaining = Mathf.Max(0f, _warningRemaining - deltaTime);

        for (int i = _pendingReflections.Count - 1; i >= 0; i--)
        {
            PendingReflection item = _pendingReflections[i];
            item.RemainingDelay -= deltaTime;
            if (item.RemainingDelay <= 0f)
            {
                _pendingReflections.RemoveAt(i);
                if (item.Axe != null &&
                    item.Axe.State == Define.AxeState.Reflected &&
                    item.Axe.IsReflectionPending &&
                    (Managers.Game == null || Managers.Game.State == Define.GameState.Playing))
                {
                    item.Axe.OnReflectedTowardPoint(item.TargetHeadPoint, item.Speed);
                }
            }
            else
            {
                _pendingReflections[i] = item;
            }
        }

        if (_warningRemaining <= 0f && _pendingReflections.Count == 0 && CycleInterval > 0.05f)
        {
            _stateElapsed += deltaTime;
            while (_stateElapsed >= CycleInterval)
            {
                _stateElapsed -= CycleInterval;
                IsMirrorActive = !IsMirrorActive;
            }

            IsTelegraphing = !IsMirrorActive &&
                             TelegraphDuration > 0f &&
                             (CycleInterval - _stateElapsed) <= TelegraphDuration;
        }

        UpdateMirrorVisual(Time.time);
    }

    public void ForceSetMirrorState(bool mirrorActive, bool telegraphing = false)
    {
        ClearPendingReflections(cancelAxes: false);
        IsMirrorActive = mirrorActive;
        IsTelegraphing = !mirrorActive && telegraphing;
        _stateElapsed = 0f;
        UpdateMirrorVisual(Time.time);
    }

    protected override void RefreshVisualRings()
    {
        base.RefreshVisualRings();
        SyncMirrorSurfaceScale();
    }

    protected override bool HandleBossGimmickOnHit(AxeBase axe, Vector3 worldHitPoint, Define.TargetZone zone)
    {
        if (!IsMirrorActive || zone == Define.TargetZone.Miss)
            return false;

        Transform head = GetPlayerHeadOrCameraTransform();
        Vector3 aimHeadPoint = head != null
            ? head.position
            : (transform.position - transform.forward * 4.0f + Vector3.up * 1.6f);
        float speed = axe != null ? axe.LastThrowSpeed : -1f;
        float delay = Mathf.Max(0.05f, _reflectWarningDuration);
        _warningRemaining = Mathf.Max(_warningRemaining, delay);

        if (axe != null)
        {
            axe.HoldForReflectionWarning(TargetCenter, worldHitPoint);
            _pendingReflections.Add(new PendingReflection
            {
                Axe = axe,
                TargetHeadPoint = aimHeadPoint,
                Speed = speed,
                RemainingDelay = delay
            });
        }

        UpdateMirrorVisual(Time.time);
        RaiseSpecialActionFeedback("거울 반사 경고! 0.5초 후 도끼가 날아옵니다!", new Color(1f, 0.2f, 0.2f));
        return true;
    }

    void ClearPendingReflections(bool cancelAxes)
    {
        _warningRemaining = 0f;
        if (cancelAxes)
        {
            for (int i = 0; i < _pendingReflections.Count; i++)
            {
                if (_pendingReflections[i].Axe != null)
                    _pendingReflections[i].Axe.CancelPendingReflection();
            }
        }
        _pendingReflections.Clear();
    }

    void EnsureMirrorSurface()
    {
        if (_mirrorSurfaceObject == null && TargetCenter != null)
        {
            Transform existing = TargetCenter.Find("MirrorSurfaceDisc");
            if (existing != null)
                _mirrorSurfaceObject = existing.gameObject;
        }

        if (_mirrorSurfaceObject == null && TargetCenter != null)
        {
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "MirrorSurfaceDisc";
            disc.transform.SetParent(TargetCenter, false);
            disc.transform.localPosition = new Vector3(0f, 0f, -0.008f);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            float diameter = _defaultOuterRadius * 2f;
            disc.transform.localScale = new Vector3(diameter, 0.004f, diameter);

            Collider col = disc.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying)
                    Destroy(col);
                else
                    DestroyImmediate(col);
            }

            _mirrorSurfaceObject = disc;
        }

        if (_mirrorSurfaceRenderer == null && _mirrorSurfaceObject != null)
            _mirrorSurfaceRenderer = _mirrorSurfaceObject.GetComponent<Renderer>();

        SyncMirrorSurfaceScale();
    }

    void SyncMirrorSurfaceScale()
    {
        if (_mirrorSurfaceObject == null || _zoneRadii == null || _zoneRadii.Length == 0)
            return;

        float diameter = _zoneRadii[_zoneRadii.Length - 1] * 2f;
        Vector3 s = _mirrorSurfaceObject.transform.localScale;
        _mirrorSurfaceObject.transform.localScale = new Vector3(diameter, s.y > 0.0001f ? s.y : 0.004f, diameter);
    }

    void UpdateMirrorVisual(float timeNow)
    {
        if (_mirrorSurfaceObject == null)
            return;

        if (IsWarningRed)
        {
            _mirrorSurfaceObject.SetActive(true);
            if (_mirrorSurfaceRenderer != null)
                _mirrorSurfaceRenderer.sharedMaterial = GetOrCreateWarningRedMaterial();
        }
        else if (IsMirrorActive)
        {
            _mirrorSurfaceObject.SetActive(true);
            if (_mirrorSurfaceRenderer != null)
                _mirrorSurfaceRenderer.sharedMaterial = GetOrCreateMirrorMaterial();
        }
        else if (IsTelegraphing)
        {
            bool pulseVisible = Mathf.Sin(timeNow * 24f) >= 0f;
            _mirrorSurfaceObject.SetActive(pulseVisible);
            if (_mirrorSurfaceRenderer != null)
                _mirrorSurfaceRenderer.sharedMaterial = GetOrCreateTelegraphMaterial();
        }
        else
        {
            _mirrorSurfaceObject.SetActive(false);
        }
    }

    Material GetOrCreateWarningRedMaterial()
    {
        if (_warningRedMaterial != null)
            return _warningRedMaterial;

        if (_runtimeWarningRedMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _runtimeWarningRedMat = new Material(shader);
            Color crimson = new Color(1.0f, 0.12f, 0.12f, 1f);
            if (_runtimeWarningRedMat.HasProperty("_BaseColor"))
                _runtimeWarningRedMat.SetColor("_BaseColor", crimson);
            _runtimeWarningRedMat.color = crimson;
            if (_runtimeWarningRedMat.HasProperty("_Metallic"))
                _runtimeWarningRedMat.SetFloat("_Metallic", 0.65f);
            if (_runtimeWarningRedMat.HasProperty("_Smoothness"))
                _runtimeWarningRedMat.SetFloat("_Smoothness", 0.90f);
            if (_runtimeWarningRedMat.HasProperty("_EmissionColor"))
            {
                _runtimeWarningRedMat.EnableKeyword("_EMISSION");
                _runtimeWarningRedMat.SetColor("_EmissionColor", new Color(0.85f, 0.08f, 0.08f, 1f));
            }
        }

        return _runtimeWarningRedMat;
    }

    Material GetOrCreateMirrorMaterial()
    {
        if (_mirrorMaterial != null)
            return _mirrorMaterial;

        if (_runtimeMirrorMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _runtimeMirrorMat = new Material(shader);
            Color silver = new Color(0.86f, 0.92f, 0.98f, 1f);
            if (_runtimeMirrorMat.HasProperty("_BaseColor"))
                _runtimeMirrorMat.SetColor("_BaseColor", silver);
            _runtimeMirrorMat.color = silver;
            if (_runtimeMirrorMat.HasProperty("_Metallic"))
                _runtimeMirrorMat.SetFloat("_Metallic", 1.0f);
            if (_runtimeMirrorMat.HasProperty("_Smoothness"))
                _runtimeMirrorMat.SetFloat("_Smoothness", 0.98f);
        }

        return _runtimeMirrorMat;
    }

    Material GetOrCreateTelegraphMaterial()
    {
        if (_telegraphMaterial != null)
            return _telegraphMaterial;

        if (_runtimeTelegraphMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _runtimeTelegraphMat = new Material(shader);
            Color glow = new Color(0.75f, 0.95f, 1f, 0.55f);
            if (_runtimeTelegraphMat.HasProperty("_BaseColor"))
                _runtimeTelegraphMat.SetColor("_BaseColor", glow);
            _runtimeTelegraphMat.color = glow;
            if (_runtimeTelegraphMat.HasProperty("_Surface"))
                _runtimeTelegraphMat.SetFloat("_Surface", 1f);
            if (_runtimeTelegraphMat.HasProperty("_SrcBlend"))
                _runtimeTelegraphMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (_runtimeTelegraphMat.HasProperty("_DstBlend"))
                _runtimeTelegraphMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            if (_runtimeTelegraphMat.HasProperty("_ZWrite"))
                _runtimeTelegraphMat.SetInt("_ZWrite", 0);
            _runtimeTelegraphMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _runtimeTelegraphMat.renderQueue = 3000;
        }

        return _runtimeTelegraphMat;
    }
}
