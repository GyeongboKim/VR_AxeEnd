using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

public class AxeBase : BaseController, IPoolable
{
    [SerializeField] protected float _embedDepth = 0.04f;
    [SerializeField] protected float _maxFlightSeconds = 3.5f;
    [SerializeField] protected float _fallOutY = -5.0f;
    [SerializeField] protected float _boundaryTouchPadding = 0.015f;
    [SerializeField] protected float _reflectedHeadHitRadius = 0.22f;
    [SerializeField] protected float _stickWobbleDuration = 0.12f;
    [SerializeField] protected float _stickWobbleDegrees = 5.5f;
    [SerializeField] protected float _minStickNormalSpeed = 1.5f;
    [SerializeField] protected float _spinPlaneStabilizeRate = 7.5f;

    public virtual Define.AxeType DefaultAxeType => Define.AxeType.Basic;
    public Define.AxeType AxeType { get; protected set; } = Define.AxeType.Basic;
    public Data.AxeData AxeData { get; protected set; }
    public Rigidbody Rb { get; protected set; }
    public Define.AxeState State { get; protected set; } = Define.AxeState.Idle;
    public Define.HandSide HeldHand { get; protected set; } = Define.HandSide.None;
    public Define.HandSide ThrownHand { get; protected set; } = Define.HandSide.None;
    public float ThrowTimestamp { get; protected set; }
    public float LastThrowSpeed { get; protected set; }
    public AxeStuckInfo StuckInfo { get; protected set; }

    public virtual bool RequiresTwoHands => AxeData != null && AxeData.requiresTwoHands;
    public virtual bool AllowsInfiniteThrows => AxeData != null && AxeData.isInfiniteThrows;
    public virtual bool CanReapplyStuckScore => State == Define.AxeState.Stuck;
    public bool IsReflectionPending { get; private set; }

    public virtual float PhysicalMass => 1.05f;
    public virtual Vector3 CenterOfMassLocalOffset => new Vector3(0f, 0.075f, 0.018f);
    public virtual Vector3 HandGripLocalOffset => new Vector3(0f, 0.105f, 0.015f);
    public virtual Quaternion HandGripLocalRotation => Quaternion.Euler(10f, 0f, 0f);
    public virtual bool RequiresBladeAlignmentToStick => true;

    protected virtual Vector3 BladeEmbedLocalPoint => new Vector3(0f, 0.115f, 0.045f);
    protected virtual Vector3 HandleEmbedLocalPoint => new Vector3(0f, -0.18f, 0.0f);
    protected virtual Vector3 BladeEdgeTopLocal => BladeEmbedLocalPoint + new Vector3(0f, 0.055f, -0.005f);
    protected virtual Vector3 BladeEdgeBottomLocal => BladeEmbedLocalPoint + new Vector3(0f, -0.055f, -0.010f);
    protected virtual bool CanStickHandleFirst => true;
    protected virtual float MaxStuckRollDegrees => 14f;

    public event Action<AxeBase, bool> OnResolved;

    Collider[] _colliders;
    Renderer[] _renderers;
    Vector3 _initialScale = Vector3.one;
    Vector3 _lastFlightDir = Vector3.forward;
    Vector3 _preImpactVelocity;
    Vector3 _preImpactAngularVelocity;
    bool _hasDynamicImpactSpeed;
    float _lastNormalImpactSpeed;
    float _missTimer;
    float _reflectTimestamp;
    Vector3 _reflectDir = -Vector3.forward;
    Vector3 _prevReflectPos;
    bool _isStickWobbling;
    float _stickWobbleElapsed;
    float _activeStickWobbleDegrees;
    Vector3 _stuckBaseLocalPos;
    Quaternion _stuckBaseLocalRot = Quaternion.identity;
    Vector3 _stuckPivotLocal;
    readonly List<PhantomAxe> _companionPhantoms = new List<PhantomAxe>();
    readonly List<Collider> _ignoredTargetColliders = new List<Collider>();

    bool ShouldTriggerPhantomRelic =>
        AxeType != Define.AxeType.Phantom &&
        !(this is SpecialWeaponBase) &&
        Managers.Game != null &&
        Managers.Game.ActiveRelics.Contains(Define.BossRelicType.PhantomAxe);

    public override bool Init()
    {
        if (!base.Init())
            return false;

        ObjectType = Define.GameObjectType.Axe;
        AxeType = DefaultAxeType;
        Rb = gameObject.GetOrAddComponent<Rigidbody>();
        ApplyRigidbodyProfile();
        _colliders = GetComponentsInChildren<Collider>(true);
        _renderers = GetComponentsInChildren<Renderer>(true);
        _initialScale = transform.localScale;
        return true;
    }

    public void SetVisualsVisible(bool visible)
    {
        if (_renderers == null || _renderers.Length == 0)
            _renderers = GetComponentsInChildren<Renderer>(true);

        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null)
                _renderers[i].enabled = visible;
        }
    }

    public virtual void SetInfo(Data.AxeData data)
    {
        AxeData = data;
        if (data != null)
            AxeType = data.axeType;
    }

    public void SetAxeTypeFallback(Define.AxeType axeType)
    {
        AxeType = axeType;
    }

    public void IgnoreCollisionsWith(AxeBase other)
    {
        if (other == null || other == this)
            return;

        if (_colliders == null)
            _colliders = GetComponentsInChildren<Collider>(true);
        if (other._colliders == null)
            other._colliders = other.GetComponentsInChildren<Collider>(true);

        if (_colliders == null || other._colliders == null)
            return;

        for (int i = 0; i < _colliders.Length; i++)
        {
            Collider colA = _colliders[i];
            if (colA == null)
                continue;

            for (int j = 0; j < other._colliders.Length; j++)
            {
                Collider colB = other._colliders[j];
                if (colB != null)
                    Physics.IgnoreCollision(colA, colB, true);
            }
        }
    }

    public virtual void OnGrab(Define.HandSide hand)
    {
        HeldHand = hand;
        ThrownHand = hand;
        State = Define.AxeState.Grabbed;
        _missTimer = 0f;
        StuckInfo = default;

        if (Rb != null)
        {
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
            Rb.interpolation = RigidbodyInterpolation.None;
            Rb.isKinematic = true;
        }

        SetCollidersEnabled(true);
        SetCollidersTrigger(true);

        NotifyGameOnGrab();
    }

    public virtual void OnReleaseThrow(Vector3 linearVelocity, Vector3 angularVelocity)
    {
        State = Define.AxeState.Thrown;
        _missTimer = 0f;
        StuckInfo = default;
        ThrowTimestamp = Time.time;
        LastThrowSpeed = linearVelocity.magnitude;
        _lastFlightDir = linearVelocity.sqrMagnitude > 0.0001f ? linearVelocity.normalized : transform.forward;
        _preImpactVelocity = linearVelocity;
        _preImpactAngularVelocity = angularVelocity;
        _hasDynamicImpactSpeed = false;
        _lastNormalImpactSpeed = 0f;

        transform.SetParent(null, true);

        if (Rb != null)
        {
            ApplyRigidbodyProfile();
            Rb.isKinematic = false;
            Rb.useGravity = true;
            Rb.interpolation = RigidbodyInterpolation.Interpolate;
            Rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Rb.linearVelocity = linearVelocity;
            Rb.angularVelocity = angularVelocity;
        }

        SetCollidersTrigger(false);
        SetCollidersEnabled(true);

        SpawnCompanionPhantomsIfNeeded(linearVelocity, angularVelocity);
        NotifyGameOnThrow();
    }

    void FixedUpdate()
    {
        if (State != Define.AxeState.Thrown || Rb == null || Rb.isKinematic)
            return;

        _preImpactVelocity = Rb.linearVelocity;
        _preImpactAngularVelocity = Rb.angularVelocity;

        if (_preImpactVelocity.sqrMagnitude > 0.04f)
            _lastFlightDir = _preImpactVelocity.normalized;

        if (RequiresBladeAlignmentToStick && _preImpactVelocity.sqrMagnitude > 2.25f)
        {
            float pitchSpin = Vector3.Dot(Rb.angularVelocity, transform.right);
            Vector3 offAxis = Rb.angularVelocity - transform.right * pitchSpin;
            Vector3 stabilizedAngVel = transform.right * pitchSpin +
                                       offAxis * Mathf.Exp(-_spinPlaneStabilizeRate * Time.fixedDeltaTime);

            Vector3 velDir = _preImpactVelocity.normalized;
            Vector3 desiredRight = Vector3.ProjectOnPlane(transform.right, velDir);
            if (desiredRight.sqrMagnitude > 0.01f)
            {
                Vector3 alignAxis = Vector3.Cross(transform.right, desiredRight.normalized);
                stabilizedAngVel += alignAxis * (5.5f * Time.fixedDeltaTime);
            }

            Rb.angularVelocity = stabilizedAngVel;
        }
    }

    public override void UpdateController()
    {
        if (State == Define.AxeState.Stuck && _isStickWobbling)
        {
            UpdateStickWobble(Time.deltaTime);
            return;
        }

        if (State == Define.AxeState.Reflected)
        {
            EvaluateReflectedFlightStep();
            return;
        }

        if (State == Define.AxeState.MissPending)
        {
            _missTimer -= Time.deltaTime;
            if (_missTimer <= 0f)
                OnMiss();
            return;
        }

        if (State == Define.AxeState.Thrown)
        {
            if (Time.time - ThrowTimestamp >= _maxFlightSeconds || transform.position.y < _fallOutY)
                BeginMissSequence(Define.MISS_NEXT_AXE_DELAY);
        }
    }

    public virtual void BeginMissSequence(float delay = Define.MISS_NEXT_AXE_DELAY)
    {
        if (State == Define.AxeState.MissPending ||
            State == Define.AxeState.Stuck ||
            State == Define.AxeState.Reflected ||
            State == Define.AxeState.Resolved)
            return;

        State = Define.AxeState.MissPending;
        _missTimer = Mathf.Max(0f, delay);

        if (_missTimer <= 0f)
            OnMiss();
    }

    public virtual int ResolveHitOnTarget(
        TargetBase target,
        BladeContactInfo contact,
        bool isDualSimultaneousHit = false)
    {
        if (target == null)
            return 0;

        BladeHitResult hitResult = new BladeHitResult(contact, target.EvaluateZone(contact.WorldPoint));

        if (target.TryHandleBossGimmick(this, hitResult.WorldPoint, hitResult.Zone))
            return 0;

        if (!OnBeforeZoneScoreResolved(target, hitResult))
            return 0;

        if (!hitResult.IsHit)
        {
            BeginMissSequence(Define.MISS_NEXT_AXE_DELAY);
            target.NotifyHitFeedback(this, hitResult, 0);
            return 0;
        }

        int earnedScore = Managers.Game != null
            ? Managers.Game.CalculateHitScore(hitResult, AxeType, isDualSimultaneousHit)
            : 0;

        int dualBonus = Managers.Game != null
            ? Managers.Game.EvaluateDualHandSameZoneBonus(
                ThrownHand,
                RuntimeHelpers.GetHashCode(target),
                hitResult.Zone,
                earnedScore)
            : 0;
        int finalScore = earnedScore + dualBonus;

        target.CommitZoneScore(hitResult.Zone, finalScore);
        StuckInfo = new AxeStuckInfo(target, hitResult);
        OnStickToTarget(target.TargetCenter, hitResult.WorldPoint, hitResult.Zone);

        if (dualBonus > 0)
            TargetBase.RaiseSpecialActionFeedback($"제 손 아닌데요! 동일 {(int)hitResult.Zone}구역 양손 적중 x2 (+{dualBonus}점)", new Color(1f, 0.8f, 0.35f));

        if (Managers.Game == null || Managers.Game.State == Define.GameState.Playing)
            TriggerPhantomFollowUpHits(target, hitResult);

        Managers.Game?.NotifyThrownWeaponResolved(AxeType);
        target.NotifyHitFeedback(this, hitResult, finalScore);
        return finalScore;
    }

    public virtual void OnStickToTarget(Transform targetTransform, Vector3 hitPoint, Define.TargetZone zone)
    {
        if (Rb != null)
        {
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
            Rb.interpolation = RigidbodyInterpolation.None;
            Rb.isKinematic = true;
        }

        // Trigger mode lets subsequent axes overlap at the same spot without bouncing off.
        SetCollidersTrigger(true);
        ApplyEmbeddedPose(targetTransform, hitPoint, forceBladeFirst: false, playWobble: true);

        if (Application.isPlaying && ThrownHand != Define.HandSide.None && _hasDynamicImpactSpeed)
        {
            float speedT = Mathf.InverseLerp(2.0f, 15.0f, _lastNormalImpactSpeed);
            Managers.Object?.PlayerRig?.TriggerHaptic(ThrownHand, 0.7f, Mathf.Lerp(0.45f, 0.9f, speedT), 0.09f);
        }

        if (Managers.Game != null && Managers.Game.IsBlackoutActive)
            SetVisualsVisible(false);

        if (StuckInfo.PrimaryZone != zone)
        {
            TargetBase host = StuckInfo.Target != null
                ? StuckInfo.Target
                : (targetTransform != null ? targetTransform.GetComponentInParent<TargetBase>() : null);
            StuckInfo = new AxeStuckInfo(host, new BladeHitResult(hitPoint, zone, StuckInfo.PrimaryBlade.Stickers));
        }

        TryCompleteResolution(Define.AxeState.Stuck, true);
    }

    public virtual void OnRelocatedOnTarget(Transform targetTransform, Vector3 newWorldPosition, Define.TargetZone newZone)
    {
        ApplyEmbeddedPose(targetTransform, newWorldPosition, forceBladeFirst: true, playWobble: true);

        TargetBase host = targetTransform != null
            ? (targetTransform.GetComponentInParent<TargetBase>() ?? StuckInfo.Target)
            : StuckInfo.Target;
        StuckInfo = new AxeStuckInfo(host, new BladeHitResult(newWorldPosition, newZone, DetectStickersAtPoint(newWorldPosition)));
    }

    public virtual int ReapplyStuckScore(TargetBase fallbackHost)
    {
        if (!CanReapplyStuckScore || Managers.Game == null)
            return 0;

        TargetBase host = StuckInfo.Target != null ? StuckInfo.Target : fallbackHost;
        BladeHitResult primary = StuckInfo.PrimaryBlade;
        int score = 0;

        if (host != null && primary.IsHit)
        {
            score = Managers.Game.CalculateHitScore(primary, AxeType);
            host.CommitZoneScore(primary.Zone, score);
        }

        OnLightningReapplied();
        return score;
    }

    public virtual void OnLightningReapplied()
    {
    }

    public void ResolveSpecialHitAndDespawn()
    {
        StuckInfo = default;
        TryCompleteResolution(Define.AxeState.Resolved, true);
        Managers.Game?.NotifyThrownWeaponResolved(AxeType);
        DespawnSelf();
    }

    public virtual void HoldForReflectionWarning(Transform targetTransform, Vector3 hitPoint)
    {
        DespawnUncommittedPhantoms();
        RestoreIgnoredTargetCollisions();

        State = Define.AxeState.Reflected;
        IsReflectionPending = true;
        StuckInfo = default;
        _isStickWobbling = false;

        if (Rb != null)
        {
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
            Rb.interpolation = RigidbodyInterpolation.None;
            Rb.isKinematic = true;
        }

        SetCollidersEnabled(false);
        Vector3 outward = targetTransform != null ? -targetTransform.forward : -_lastFlightDir;
        transform.position = hitPoint + outward * 0.06f;
        if (targetTransform != null)
            transform.SetParent(targetTransform, true);
    }

    public virtual void OnReflectedTowardHead(Transform headTarget, float reflectSpeed = -1f)
    {
        Vector3 targetPoint = headTarget != null
            ? headTarget.position
            : (transform.position - transform.forward * 4.0f);
        OnReflectedTowardPoint(targetPoint, reflectSpeed);
    }

    public virtual void OnReflectedTowardPoint(Vector3 targetWorldPoint, float reflectSpeed = -1f)
    {
        DespawnUncommittedPhantoms();
        RestoreIgnoredTargetCollisions();

        State = Define.AxeState.Reflected;
        IsReflectionPending = false;
        StuckInfo = default;
        _isStickWobbling = false;

        transform.SetParent(null, true);
        SetCollidersTrigger(false);
        SetCollidersEnabled(true);
        IgnoreTargetCollisionsForReflection();

        float speed = reflectSpeed > 0f ? reflectSpeed : Mathf.Max(1f, LastThrowSpeed);
        Vector3 reflectDir = -transform.forward;
        Vector3 toTarget = targetWorldPoint - transform.position;
        if (toTarget.sqrMagnitude > 0.0001f)
            reflectDir = toTarget.normalized;

        transform.rotation = Quaternion.LookRotation(reflectDir, Vector3.up);
        transform.position += reflectDir * 0.15f;
        _reflectDir = reflectDir;
        _reflectTimestamp = Time.time;
        _prevReflectPos = transform.position;

        if (Rb != null)
        {
            ApplyRigidbodyProfile();
            Rb.isKinematic = false;
            Rb.useGravity = false;
            Rb.interpolation = RigidbodyInterpolation.Interpolate;
            Rb.linearVelocity = reflectDir * speed;
            Rb.angularVelocity = transform.right * 20f;
        }
    }

    public void CancelPendingReflection()
    {
        if (State == Define.AxeState.Reflected && IsReflectionPending)
        {
            IsReflectionPending = false;
            CompleteFailureResolution();
        }
    }

    public bool EvaluateReflectedFlightStep(Transform headOverride = null)
    {
        if (State != Define.AxeState.Reflected || IsReflectionPending)
            return false;

        Transform head = headOverride != null ? headOverride : TargetBase.GetPlayerHeadOrCameraTransform();
        if (head != null)
        {
            float distToHead = ShortestDistanceToSegment(head.position, _prevReflectPos, transform.position);
            _prevReflectPos = transform.position;

            if (distToHead <= _reflectedHeadHitRadius)
            {
                Managers.Object?.PlayerRig?.TriggerHaptic(Define.HandSide.Both, 1f, 1f, 0.35f);
                CompleteFailureResolution();
                Managers.Game?.TriggerInstantGameOver("거울 과녁 반사 도끼에 피격!");
                return true;
            }

            if (Vector3.Dot(transform.position - head.position, _reflectDir) > 1.5f)
            {
                CompleteFailureResolution();
                return true;
            }
        }
        else
        {
            _prevReflectPos = transform.position;
        }

        if (Time.time - _reflectTimestamp >= _maxFlightSeconds || transform.position.y < _fallOutY)
        {
            CompleteFailureResolution();
            return true;
        }

        return false;
    }

    public virtual void OnMiss()
    {
        CompleteFailureResolution();
    }

    public virtual void OnHitGoose()
    {
        CompleteFailureResolution();
    }

    public virtual void OnShatter()
    {
        DespawnUncommittedPhantoms();
        StuckInfo = default;
        NotifyDualHandResetOnFailure();
        TryCompleteResolution(Define.AxeState.Resolved, false);
        OnShatterSideEffect();
        Managers.Game?.NotifyThrownWeaponResolved(AxeType);
        DespawnSelf();
    }

    public virtual void OnPop()
    {
        ResetState();
    }

    public virtual void OnPush()
    {
        ResetState();
    }

    protected virtual void NotifyGameOnGrab()
    {
        Managers.Game?.NotifyWeaponGrabbed(AxeType);
    }

    protected virtual void NotifyGameOnThrow()
    {
        Managers.Game?.RegisterThrow(AxeType);
    }

    protected virtual bool OnBeforeZoneScoreResolved(TargetBase target, BladeHitResult hitResult)
    {
        return true;
    }

    protected virtual void OnShatterSideEffect()
    {
    }

    protected virtual void OnCollisionEnter(Collision collision)
    {
        if (collision == null)
            return;

        if (State == Define.AxeState.Reflected)
        {
            if (IsReflectionPending)
                return;

            if (collision.gameObject.GetComponentInParent<AxeBase>() != null ||
                collision.gameObject.GetComponentInParent<TargetBase>() != null ||
                collision.gameObject.GetComponentInParent<VRPlayerRig>() != null)
                return;

            CompleteFailureResolution();
            return;
        }

        if (State != Define.AxeState.Thrown)
            return;

        if (collision.gameObject.GetComponentInParent<AxeBase>() != null ||
            collision.gameObject.GetComponentInParent<VRPlayerRig>() != null)
            return;

        GooseObstacle goose = collision.gameObject.GetComponentInParent<GooseObstacle>();
        if (goose != null && goose.IsAlive)
        {
            goose.OnHitByAxe(this);
            return;
        }

        TargetBase target = collision.gameObject.GetComponentInParent<TargetBase>();
        if (target != null)
        {
            OnCollideWithTarget(target, collision);
            return;
        }

        BeginMissSequence(Define.MISS_NEXT_AXE_DELAY);
    }

    protected virtual void OnCollideWithTarget(TargetBase target, Collision collision)
    {
        if (!TryClassifyAndHandleTargetCollision(target, collision, out Vector3 bestHitPoint))
            return;

        Define.StickerHitFlags stickers = DetectStickersAtPoint(bestHitPoint);
        ResolveHitOnTarget(target, new BladeContactInfo(bestHitPoint, stickers));
    }

    protected bool TryClassifyAndHandleTargetCollision(TargetBase target, Collision collision, out Vector3 bestHitPoint)
    {
        Vector3 intoBoard = target.TargetCenter != null ? target.TargetCenter.forward : Vector3.forward;
        Vector3 incomingVel = _preImpactVelocity.sqrMagnitude > 0.01f
            ? _preImpactVelocity
            : (_lastFlightDir * Mathf.Max(1f, LastThrowSpeed));

        Vector3 bladeLeadDir = (transform.forward * 0.84f + transform.up * 0.54f).normalized;
        float forwardDot = Vector3.Dot(transform.forward, intoBoard);
        float bladeDot = Vector3.Dot(bladeLeadDir, intoBoard);
        bool bladeNearFront = bladeDot >= -0.08f || forwardDot >= -0.22f;

        bestHitPoint = target.EvaluateBestHitPoint(
            collision,
            transform.TransformPoint(BladeEdgeTopLocal),
            transform.TransformPoint(BladeEdgeBottomLocal),
            includeBladeSegment: RequiresBladeAlignmentToStick && bladeNearFront,
            touchPadding: _boundaryTouchPadding);

        Define.TargetZone zone = target.EvaluateZone(bestHitPoint);
        if (zone == Define.TargetZone.Miss)
        {
            ApplyPhysicalBounceOffTarget(intoBoard, incomingVel, showFeedback: false);
            target.NotifyHitFeedback(this, new BladeHitResult(bestHitPoint, Define.TargetZone.Miss, Define.StickerHitFlags.None), 0);
            return false;
        }

        if (target is MirrorBossTarget mirror && mirror.IsMirrorActive)
            return true;

        if (RequiresBladeAlignmentToStick)
        {
            float normalSpeed = Vector3.Dot(incomingVel, intoBoard);
            float flatSlap = Mathf.Abs(Vector3.Dot(transform.right, intoBoard));
            float buttDot = Vector3.Dot(-transform.up, intoBoard);
            bool validBladeBite = forwardDot >= -0.22f || bladeDot >= -0.08f;
            bool validHandleButtSpike = CanStickHandleFirst && buttDot >= 0.68f && forwardDot < -0.12f;

            if (normalSpeed < _minStickNormalSpeed || flatSlap > 0.86f || (!validBladeBite && !validHandleButtSpike))
            {
                ApplyPhysicalBounceOffTarget(intoBoard, incomingVel, showFeedback: true);
                return false;
            }
        }

        _hasDynamicImpactSpeed = _preImpactVelocity.sqrMagnitude > 0.01f;
        _lastNormalImpactSpeed = Mathf.Max(0f, Vector3.Dot(incomingVel, intoBoard));
        return true;
    }

    public void ApplyPhysicalBounceOffTarget(Vector3 intoBoard, Vector3 incomingVel, bool showFeedback = true)
    {
        if (intoBoard.sqrMagnitude < 0.0001f)
            intoBoard = Vector3.forward;
        else
            intoBoard.Normalize();

        if (Rb != null)
        {
            Rb.isKinematic = false;
            Rb.useGravity = true;
            Rb.interpolation = RigidbodyInterpolation.Interpolate;
            float vn = Vector3.Dot(incomingVel, intoBoard);
            Vector3 vNormal = intoBoard * Mathf.Max(0.8f, vn);
            Vector3 vTangent = incomingVel - intoBoard * vn;
            Rb.linearVelocity = -vNormal * 0.28f + vTangent * 0.52f + Vector3.up * 0.35f;
            Rb.angularVelocity = -_preImpactAngularVelocity * 0.35f + transform.right * -4.5f;
        }

        SetCollidersTrigger(false);
        if (Application.isPlaying && ThrownHand != Define.HandSide.None)
            Managers.Object?.PlayerRig?.TriggerHaptic(ThrownHand, 0.25f, 0.35f, 0.07f);

        if (showFeedback)
            TargetBase.RaiseSpecialActionFeedback("도끼 날이 빗맞아 튕겨나갔습니다!", new Color(0.95f, 0.65f, 0.35f));

        BeginMissSequence(Define.MISS_NEXT_AXE_DELAY);
    }

    protected Define.StickerHitFlags DetectStickersAtPoint(Vector3 hitPoint)
    {
        Define.StickerHitFlags flags = Define.StickerHitFlags.None;

        Collider[] overlaps = Physics.OverlapSphere(hitPoint, 0.05f, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < overlaps.Length; i++)
        {
            if (overlaps[i] == null)
                continue;

            TargetSticker sticker = overlaps[i].GetComponentInParent<TargetSticker>();
            if (sticker == null)
                continue;

            if (sticker.StickerType == Define.StickerType.GoldenBonus)
                flags |= Define.StickerHitFlags.GoldenBonus;
            else if (sticker.StickerType == Define.StickerType.Trap)
                flags |= Define.StickerHitFlags.Trap;
        }

        return flags;
    }

    protected void NotifyDualHandResetOnFailure()
    {
        if (ThrownHand != Define.HandSide.None)
            Managers.Game?.EvaluateDualHandSameZoneBonus(ThrownHand, 0, Define.TargetZone.Miss, 0);
    }

    protected bool TryCompleteResolution(Define.AxeState terminalState, bool hitTarget)
    {
        if (State == Define.AxeState.Stuck || State == Define.AxeState.Resolved)
            return false;

        State = terminalState;
        OnResolved?.Invoke(this, hitTarget);
        return true;
    }

    protected void DespawnSelf()
    {
        if (!Application.isPlaying)
        {
            if (Managers.Object != null)
                Managers.Object.ActiveAxes.Remove(this);
            DestroyImmediate(gameObject);
            return;
        }

        if (Managers.Object != null)
            Managers.Object.DespawnAxe(this);
        else
            Destroy(gameObject);
    }

    protected virtual void ResetState()
    {
        DespawnUncommittedPhantoms();
        RestoreIgnoredTargetCollisions();
        SetVisualsVisible(true);

        HeldHand = Define.HandSide.None;
        ThrownHand = Define.HandSide.None;
        State = Define.AxeState.Idle;
        IsReflectionPending = false;
        _isStickWobbling = false;
        _stickWobbleElapsed = 0f;
        _activeStickWobbleDegrees = _stickWobbleDegrees;
        _missTimer = 0f;
        _reflectTimestamp = 0f;
        _reflectDir = -Vector3.forward;
        _prevReflectPos = Vector3.zero;
        ThrowTimestamp = 0f;
        LastThrowSpeed = 0f;
        _lastFlightDir = Vector3.forward;
        _preImpactVelocity = Vector3.zero;
        _preImpactAngularVelocity = Vector3.zero;
        _hasDynamicImpactSpeed = false;
        _lastNormalImpactSpeed = 0f;
        StuckInfo = default;
        OnResolved = null;

        if (_initialScale != Vector3.zero)
            transform.localScale = _initialScale;

        if (Rb != null)
        {
            ApplyRigidbodyProfile();
            Rb.interpolation = RigidbodyInterpolation.None;
            Rb.isKinematic = false;
            Rb.useGravity = true;
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
        }

        SetCollidersTrigger(false);
        SetCollidersEnabled(true);
    }

    protected void SetCollidersEnabled(bool enabled)
    {
        if (_colliders == null)
            return;

        for (int i = 0; i < _colliders.Length; i++)
        {
            if (_colliders[i] != null)
                _colliders[i].enabled = enabled;
        }
    }

    protected void SetCollidersTrigger(bool isTrigger)
    {
        if (_colliders == null)
            return;

        for (int i = 0; i < _colliders.Length; i++)
        {
            if (_colliders[i] != null)
                _colliders[i].isTrigger = isTrigger;
        }
    }

    protected int TriggerPhantomFollowUpHits(TargetBase target, BladeHitResult hitResult)
    {
        if (!ShouldTriggerPhantomRelic || target == null || !hitResult.IsHit || Managers.Object == null)
        {
            DespawnUncommittedPhantoms();
            return 0;
        }

        int count = Mathf.Max(1, Managers.Game.GetRelicCount(Define.BossRelicType.PhantomAxe));
        while (_companionPhantoms.Count < count)
        {
            AxeBase spawned = Managers.Object.SpawnAxe(Define.AxeType.Phantom, hitResult.WorldPoint, transform.rotation);
            if (spawned is PhantomAxe p)
                _companionPhantoms.Add(p);
            else
                break;
        }

        int totalPhantomScore = 0;
        for (int i = 0; i < _companionPhantoms.Count; i++)
        {
            PhantomAxe phantom = _companionPhantoms[i];
            if (phantom == null)
                continue;

            if (Managers.Game == null || Managers.Game.State == Define.GameState.Playing)
                totalPhantomScore += phantom.ExecuteSameZoneStrike(target, hitResult, i);
            else
                Managers.Object.DespawnAxe(phantom);
        }

        _companionPhantoms.Clear();
        return totalPhantomScore;
    }

    protected void DespawnUncommittedPhantoms()
    {
        if (_companionPhantoms.Count == 0)
            return;

        for (int i = 0; i < _companionPhantoms.Count; i++)
        {
            PhantomAxe phantom = _companionPhantoms[i];
            if (phantom == null)
                continue;

            if (Managers.Object != null)
                Managers.Object.DespawnAxe(phantom);
            else if (Application.isPlaying)
                Destroy(phantom.gameObject);
            else
                DestroyImmediate(phantom.gameObject);
        }

        _companionPhantoms.Clear();
    }

    void SpawnCompanionPhantomsIfNeeded(Vector3 linearVelocity, Vector3 angularVelocity)
    {
        DespawnUncommittedPhantoms();
        if (!ShouldTriggerPhantomRelic || Managers.Object == null)
            return;

        int count = Mathf.Max(1, Managers.Game.GetRelicCount(Define.BossRelicType.PhantomAxe));
        for (int i = 0; i < count; i++)
        {
            Vector3 spawnPos = transform.position + transform.right * (0.08f * (i + 1));
            AxeBase spawned = Managers.Object.SpawnAxe(Define.AxeType.Phantom, spawnPos, transform.rotation);
            if (spawned is PhantomAxe phantom)
            {
                phantom.LaunchAsCompanion(linearVelocity, angularVelocity);
                _companionPhantoms.Add(phantom);
            }
        }
    }

    void IgnoreTargetCollisionsForReflection()
    {
        if (_colliders == null)
            _colliders = GetComponentsInChildren<Collider>(true);
        if (_colliders == null)
            return;

        TargetBase[] targets = FindObjectsByType<TargetBase>();
        for (int t = 0; t < targets.Length; t++)
        {
            if (targets[t] == null)
                continue;

            Collider[] targetCols = targets[t].GetComponentsInChildren<Collider>(true);
            for (int c = 0; c < targetCols.Length; c++)
            {
                Collider targetCol = targetCols[c];
                if (targetCol == null || !targetCol.enabled)
                    continue;

                for (int i = 0; i < _colliders.Length; i++)
                {
                    Collider selfCol = _colliders[i];
                    if (selfCol != null && selfCol.enabled)
                        Physics.IgnoreCollision(selfCol, targetCol, true);
                }

                _ignoredTargetColliders.Add(targetCol);
            }
        }
    }

    void RestoreIgnoredTargetCollisions()
    {
        if (_ignoredTargetColliders.Count == 0 || _colliders == null)
        {
            _ignoredTargetColliders.Clear();
            return;
        }

        for (int c = 0; c < _ignoredTargetColliders.Count; c++)
        {
            Collider targetCol = _ignoredTargetColliders[c];
            if (targetCol == null)
                continue;

            for (int i = 0; i < _colliders.Length; i++)
            {
                Collider selfCol = _colliders[i];
                if (selfCol != null)
                    Physics.IgnoreCollision(selfCol, targetCol, false);
            }
        }

        _ignoredTargetColliders.Clear();
    }

    static float ShortestDistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq <= 0.000001f)
            return Vector3.Distance(p, a);

        float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / lenSq);
        return Vector3.Distance(p, a + ab * t);
    }

    protected void ApplyEmbeddedPose(
        Transform targetTransform,
        Vector3 worldHitPoint,
        bool forceBladeFirst = false,
        bool playWobble = true)
    {
        Vector3 intoBoard = targetTransform != null
            ? targetTransform.forward
            : (_lastFlightDir.sqrMagnitude > 0.0001f ? _lastFlightDir.normalized : Vector3.forward);
        Vector3 boardUp = targetTransform != null ? targetTransform.up : Vector3.up;
        Vector3 boardRight = targetTransform != null
            ? targetTransform.right
            : Vector3.Cross(boardUp, intoBoard).normalized;

        Vector3 surfacePoint = worldHitPoint;
        if (targetTransform != null)
        {
            Vector3 localHit = targetTransform.InverseTransformPoint(worldHitPoint);
            localHit.z = 0f;
            surfacePoint = targetTransform.TransformPoint(localHit);
        }

        Vector3 rightOnPlane = Vector3.ProjectOnPlane(transform.right, intoBoard);
        if (rightOnPlane.sqrMagnitude < 0.001f)
            rightOnPlane = boardRight;
        else
            rightOnPlane.Normalize();

        if (Vector3.Dot(rightOnPlane, boardRight) < 0f)
            rightOnPlane = -rightOnPlane;

        float rollDeg = Mathf.Clamp(
            Vector3.SignedAngle(boardRight, rightOnPlane, intoBoard),
            -MaxStuckRollDegrees,
            MaxStuckRollDegrees);
        Vector3 alignedRight = Quaternion.AngleAxis(rollDeg, intoBoard) * boardRight;
        Vector3 planeUp = Vector3.Cross(intoBoard, alignedRight).normalized;

        Vector3 bladeSenseDir = (transform.forward * 0.85f + transform.up * 0.52f).normalized;
        float headIntoDot = Vector3.Dot(bladeSenseDir, intoBoard);
        float buttIntoDot = Vector3.Dot(-transform.up, intoBoard);
        bool stickHandleFirst = !forceBladeFirst && CanStickHandleFirst && buttIntoDot > 0.58f && headIntoDot < -0.15f;

        float speedT = _hasDynamicImpactSpeed ? Mathf.InverseLerp(2.0f, 15.0f, _lastNormalImpactSpeed) : 0.5f;
        float effectiveDepth = _hasDynamicImpactSpeed ? _embedDepth * Mathf.Lerp(0.75f, 1.40f, speedT) : _embedDepth;

        Quaternion embeddedRot;
        Vector3 anchorLocal;
        if (!stickHandleFirst)
        {
            float incomingPitch = Mathf.Atan2(
                -Vector3.Dot(transform.forward, planeUp),
                Mathf.Max(0.1f, Vector3.Dot(transform.forward, intoBoard))) * Mathf.Rad2Deg;
            if (_hasDynamicImpactSpeed && _lastFlightDir.sqrMagnitude > 0.01f)
            {
                float flightPitch = Mathf.Atan2(
                    -Vector3.Dot(_lastFlightDir.normalized, planeUp),
                    Mathf.Max(0.1f, Vector3.Dot(_lastFlightDir.normalized, intoBoard))) * Mathf.Rad2Deg;
                incomingPitch = Mathf.Lerp(incomingPitch, flightPitch + 14f, 0.45f);
            }

            float bitePitchDeg = Mathf.Clamp(incomingPitch, 8f, 30f);
            embeddedRot = Quaternion.LookRotation(intoBoard, planeUp) * Quaternion.Euler(bitePitchDeg, 0f, 0f);
            anchorLocal = BladeEmbedLocalPoint;
        }
        else
        {
            embeddedRot = Quaternion.LookRotation(planeUp, -intoBoard) * Quaternion.Euler(-18f, 0f, 0f);
            anchorLocal = HandleEmbedLocalPoint;
        }

        Vector3 embeddedWorldPos = surfacePoint + intoBoard * effectiveDepth - (embeddedRot * anchorLocal);
        transform.SetPositionAndRotation(embeddedWorldPos, embeddedRot);

        if (targetTransform != null)
            transform.SetParent(targetTransform, true);

        _stuckBaseLocalPos = transform.localPosition;
        _stuckBaseLocalRot = transform.localRotation;
        _stuckPivotLocal = anchorLocal;
        _stickWobbleElapsed = 0f;
        _activeStickWobbleDegrees = _stickWobbleDegrees * Mathf.Lerp(0.65f, 1.35f, speedT) / Mathf.Sqrt(Mathf.Max(0.25f, PhysicalMass));
        _isStickWobbling = playWobble && Application.isPlaying && _stickWobbleDuration > 0.001f;
    }

    void ApplyRigidbodyProfile()
    {
        if (Rb == null)
            return;

        Rb.mass = Mathf.Max(0.1f, PhysicalMass);
        Rb.centerOfMass = CenterOfMassLocalOffset;
        Rb.maxAngularVelocity = 45f;
        Rb.linearDamping = 0.05f;
        Rb.angularDamping = 0.08f;
    }

    void UpdateStickWobble(float deltaTime)
    {
        _stickWobbleElapsed += deltaTime;
        float t = _stickWobbleElapsed;
        if (t >= _stickWobbleDuration)
        {
            _isStickWobbling = false;
            transform.localPosition = _stuckBaseLocalPos;
            transform.localRotation = _stuckBaseLocalRot;
            return;
        }

        float wobbleDeg = Mathf.Sin(t * 58f) * Mathf.Exp(-t * 26f) * _activeStickWobbleDegrees;
        Quaternion deltaRot = Quaternion.Euler(wobbleDeg, 0f, 0f);
        Quaternion wobbledRot = _stuckBaseLocalRot * deltaRot;
        Vector3 baseAnchorLocal = _stuckBaseLocalPos + (_stuckBaseLocalRot * _stuckPivotLocal);
        transform.localRotation = wobbledRot;
        transform.localPosition = baseAnchorLocal - (wobbledRot * _stuckPivotLocal);
    }

    void CompleteFailureResolution()
    {
        DespawnUncommittedPhantoms();
        StuckInfo = default;
        NotifyDualHandResetOnFailure();
        TryCompleteResolution(Define.AxeState.Resolved, false);
        Managers.Game?.NotifyThrownWeaponResolved(AxeType);
        DespawnSelf();
    }
}
