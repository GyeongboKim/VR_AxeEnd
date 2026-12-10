using System;
using UnityEngine;

public class AxeBase : BaseController, IPoolable
{
    [SerializeField] Transform _siameseBladePointA;
    [SerializeField] Transform _siameseBladePointB;
    [SerializeField] float _embedDepth = 0.04f;
    [SerializeField] float _maxFlightSeconds = 3.5f;
    [SerializeField] float _fallOutY = -5.0f;
    [SerializeField] float _boundaryTouchPadding = 0.015f;

    public Define.AxeType AxeType { get; protected set; } = Define.AxeType.Basic;
    public Data.AxeData AxeData { get; protected set; }
    public Rigidbody Rb { get; protected set; }
    public Define.HandSide HeldHand { get; protected set; } = Define.HandSide.None;

    public bool IsGrabbed { get; protected set; }
    public bool IsThrown { get; protected set; }
    public bool IsStuck { get; protected set; }
    public bool IsReflected { get; protected set; }
    public bool IsMissPending { get; protected set; }
    public float ThrowTimestamp { get; protected set; }
    public float LastThrowSpeed { get; protected set; }
    public Define.TargetZone StuckZone { get; protected set; } = Define.TargetZone.Miss;
    public bool IsReplacementWeapon => AxeData != null && AxeData.isReplacementWeapon;
    public bool DealsNoScore => AxeData != null && AxeData.dealsNoScore;
    public bool IsSiamese => AxeType == Define.AxeType.Siamese || (AxeData != null && AxeData.bladeCount >= 2);
    public Transform SiameseBladePointA => _siameseBladePointA;
    public Transform SiameseBladePointB => _siameseBladePointB;

    public event Action<AxeBase, bool> OnResolved;

    Collider[] _colliders;
    Vector3 _initialScale = Vector3.one;
    Vector3 _lastFlightDir = Vector3.forward;
    float _missTimer;
    bool _resolvedInvoked;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        ObjectType = Define.GameObjectType.Axe;
        Rb = gameObject.GetOrAddComponent<Rigidbody>();
        _colliders = GetComponentsInChildren<Collider>(true);
        _initialScale = transform.localScale;
        return true;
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
        IsGrabbed = true;
        IsThrown = false;
        IsStuck = false;
        IsReflected = false;
        IsMissPending = false;
        _missTimer = 0f;
        _resolvedInvoked = false;
        StuckZone = Define.TargetZone.Miss;

        if (Rb != null)
        {
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
            Rb.isKinematic = true;
        }

        SetCollidersEnabled(true);
        SetCollidersTrigger(true);

        if (AxeType != Define.AxeType.Phantom)
            Managers.Game?.NotifyWeaponGrabbed(AxeType);
    }

    public virtual void OnReleaseThrow(Vector3 linearVelocity, Vector3 angularVelocity)
    {
        IsGrabbed = false;
        IsThrown = true;
        IsStuck = false;
        IsReflected = false;
        IsMissPending = false;
        _missTimer = 0f;
        _resolvedInvoked = false;
        ThrowTimestamp = Time.time;
        LastThrowSpeed = linearVelocity.magnitude;
        _lastFlightDir = linearVelocity.sqrMagnitude > 0.0001f ? linearVelocity.normalized : transform.forward;

        transform.SetParent(null, true);

        if (Rb != null)
        {
            Rb.isKinematic = false;
            Rb.useGravity = true;
            Rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Rb.linearVelocity = linearVelocity;
            Rb.angularVelocity = angularVelocity;
        }

        SetCollidersTrigger(false);
        SetCollidersEnabled(true);

        if (AxeType != Define.AxeType.Phantom)
            Managers.Game?.RegisterThrow(AxeType);
    }

    public override void UpdateController()
    {
        if (IsMissPending)
        {
            _missTimer -= Time.deltaTime;
            if (_missTimer <= 0f)
            {
                IsMissPending = false;
                OnMiss();
            }
            return;
        }

        if (IsThrown && !IsStuck && !IsReflected)
        {
            if (Time.time - ThrowTimestamp >= _maxFlightSeconds || transform.position.y < _fallOutY)
                BeginMissSequence(Define.MISS_NEXT_AXE_DELAY);
        }
    }

    public virtual void BeginMissSequence(float delay = Define.MISS_NEXT_AXE_DELAY)
    {
        if (IsMissPending || IsStuck || IsReflected)
            return;

        IsThrown = false;
        IsMissPending = true;
        _missTimer = Mathf.Max(0f, delay);

        if (_missTimer <= 0f)
        {
            IsMissPending = false;
            OnMiss();
        }
    }

    public virtual void OnStickToTarget(Transform targetTransform, Vector3 hitPoint, Define.TargetZone zone)
    {
        IsGrabbed = false;
        IsThrown = false;
        IsStuck = true;
        IsReflected = false;
        IsMissPending = false;
        StuckZone = zone;

        if (Rb != null)
        {
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
            Rb.isKinematic = true;
        }

        transform.position += _lastFlightDir * _embedDepth;

        // Trigger mode lets subsequent axes overlap at the same spot without bouncing off.
        SetCollidersTrigger(true);

        if (targetTransform != null)
            transform.SetParent(targetTransform, true);

        InvokeResolvedOnce(true);
    }

    public virtual void OnRelocatedOnTarget(Transform targetTransform, Vector3 newWorldPosition, Define.TargetZone newZone)
    {
        StuckZone = newZone;
        transform.position = newWorldPosition;

        if (targetTransform != null)
            transform.SetParent(targetTransform, true);
    }

    public virtual void OnReflectedTowardHead(Transform headTarget, float reflectSpeed = -1f)
    {
        IsGrabbed = false;
        IsThrown = true;
        IsStuck = false;
        IsReflected = true;
        IsMissPending = false;
        StuckZone = Define.TargetZone.Miss;

        transform.SetParent(null, true);
        SetCollidersTrigger(false);
        SetCollidersEnabled(true);

        float speed = reflectSpeed > 0f ? reflectSpeed : Mathf.Max(1f, LastThrowSpeed);
        Vector3 reflectDir = -transform.forward;
        if (headTarget != null)
        {
            Vector3 toHead = headTarget.position - transform.position;
            if (toHead.sqrMagnitude > 0.0001f)
                reflectDir = toHead.normalized;
        }

        if (Rb != null)
        {
            Rb.isKinematic = false;
            Rb.useGravity = false;
            Rb.linearVelocity = reflectDir * speed;
            Rb.angularVelocity = Vector3.zero;
        }
    }

    public virtual void OnMiss()
    {
        IsThrown = false;
        IsMissPending = false;
        StuckZone = Define.TargetZone.Miss;

        if (AxeData != null && AxeData.breaksOutsideInnerZones)
        {
            OnShatter();
            return;
        }

        InvokeResolvedOnce(false);
        Managers.Game?.NotifyThrownWeaponResolved(AxeType);
        DespawnSelf();
    }

    public virtual void OnHitGoose()
    {
        IsGrabbed = false;
        IsThrown = false;
        IsStuck = false;
        IsReflected = false;
        IsMissPending = false;

        InvokeResolvedOnce(false);
        Managers.Game?.NotifyThrownWeaponResolved(AxeType);
        DespawnSelf();
    }

    public virtual void OnShatter()
    {
        IsGrabbed = false;
        IsThrown = false;
        IsStuck = false;
        IsReflected = false;
        IsMissPending = false;

        InvokeResolvedOnce(false);
        Managers.Game?.BreakGlassAxe();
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

    protected virtual void OnCollisionEnter(Collision collision)
    {
        if (!IsThrown || IsStuck || IsReflected || IsMissPending || collision == null)
            return;

        if (collision.gameObject.GetComponentInParent<AxeBase>() != null ||
            collision.gameObject.GetComponentInParent<VRPlayerRig>() != null)
            return;

        TargetBase target = collision.gameObject.GetComponentInParent<TargetBase>();
        if (target != null)
        {
            Vector3 bestHitPoint = target.EvaluateBestHitPoint(collision, _boundaryTouchPadding);
            DetectStickersAtPoint(bestHitPoint, out bool hitGolden, out bool hitTrap);
            target.OnAxeHit(this, bestHitPoint, hitGolden, hitTrap, isDualSimultaneousHit: false);
            return;
        }

        BeginMissSequence(Define.MISS_NEXT_AXE_DELAY);
    }

    protected void DetectStickersAtPoint(Vector3 hitPoint, out bool hitGolden, out bool hitTrap)
    {
        hitGolden = false;
        hitTrap = false;

        Collider[] overlaps = Physics.OverlapSphere(hitPoint, 0.05f, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < overlaps.Length; i++)
        {
            if (overlaps[i] == null)
                continue;

            TargetSticker sticker = overlaps[i].GetComponentInParent<TargetSticker>();
            if (sticker == null)
                continue;

            if (sticker.StickerType == Define.StickerType.GoldenBonus)
                hitGolden = true;
            else if (sticker.StickerType == Define.StickerType.Trap)
                hitTrap = true;
        }
    }

    protected void InvokeResolvedOnce(bool hitTarget)
    {
        if (_resolvedInvoked)
            return;

        _resolvedInvoked = true;
        OnResolved?.Invoke(this, hitTarget);
    }

    protected void DespawnSelf()
    {
        if (Managers.Object != null)
            Managers.Object.DespawnAxe(this);
        else
            Destroy(gameObject);
    }

    protected virtual void ResetState()
    {
        HeldHand = Define.HandSide.None;
        IsGrabbed = false;
        IsThrown = false;
        IsStuck = false;
        IsReflected = false;
        IsMissPending = false;
        _missTimer = 0f;
        _resolvedInvoked = false;
        ThrowTimestamp = 0f;
        LastThrowSpeed = 0f;
        _lastFlightDir = Vector3.forward;
        StuckZone = Define.TargetZone.Miss;
        OnResolved = null;

        if (_initialScale != Vector3.zero)
            transform.localScale = _initialScale;

        if (Rb != null)
        {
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
}
