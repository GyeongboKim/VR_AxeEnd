using UnityEngine;

public class AxeBase : BaseController, IPoolable
{
    [SerializeField] Transform _siameseBladePointA;
    [SerializeField] Transform _siameseBladePointB;

    public Define.AxeType AxeType { get; protected set; } = Define.AxeType.Basic;
    public Data.AxeData AxeData { get; protected set; }
    public Rigidbody Rb { get; protected set; }
    public Define.HandSide HeldHand { get; protected set; } = Define.HandSide.None;

    public bool IsGrabbed { get; protected set; }
    public bool IsThrown { get; protected set; }
    public bool IsStuck { get; protected set; }
    public bool IsReflected { get; protected set; }
    public float ThrowTimestamp { get; protected set; }
    public float LastThrowSpeed { get; protected set; }
    public Define.TargetZone StuckZone { get; protected set; } = Define.TargetZone.Miss;
    public bool IsReplacementWeapon => AxeData != null && AxeData.isReplacementWeapon;
    public bool DealsNoScore => AxeData != null && AxeData.dealsNoScore;
    public bool IsSiamese => AxeType == Define.AxeType.Siamese || (AxeData != null && AxeData.bladeCount >= 2);
    public Transform SiameseBladePointA => _siameseBladePointA;
    public Transform SiameseBladePointB => _siameseBladePointB;

    Collider[] _colliders;
    Vector3 _initialScale = Vector3.one;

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

    public virtual void OnGrab(Define.HandSide hand)
    {
        HeldHand = hand;
        IsGrabbed = true;
        IsThrown = false;
        IsStuck = false;
        IsReflected = false;
        StuckZone = Define.TargetZone.Miss;

        if (Rb != null)
        {
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
            Rb.isKinematic = true;
        }
    }

    public virtual void OnReleaseThrow(Vector3 linearVelocity, Vector3 angularVelocity)
    {
        IsGrabbed = false;
        IsThrown = true;
        IsStuck = false;
        IsReflected = false;
        ThrowTimestamp = Time.time;
        LastThrowSpeed = linearVelocity.magnitude;

        transform.SetParent(null, true);

        if (Rb != null)
        {
            Rb.isKinematic = false;
            Rb.useGravity = true;
            Rb.linearVelocity = linearVelocity;
            Rb.angularVelocity = angularVelocity;
        }

        SetCollidersEnabled(true);

        if (AxeType != Define.AxeType.Phantom)
            Managers.Game?.RegisterThrow(AxeType);
    }

    public virtual void OnStickToTarget(Transform targetTransform, Vector3 hitPoint, Define.TargetZone zone)
    {
        IsGrabbed = false;
        IsThrown = false;
        IsStuck = true;
        IsReflected = false;
        StuckZone = zone;

        if (Rb != null)
        {
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
            Rb.isKinematic = true;
        }

        if (targetTransform != null)
            transform.SetParent(targetTransform, true);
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
        StuckZone = Define.TargetZone.Miss;

        transform.SetParent(null, true);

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
        StuckZone = Define.TargetZone.Miss;

        if (AxeData != null && AxeData.breaksOutsideInnerZones)
        {
            OnShatter();
            return;
        }

        Managers.Game?.NotifyThrownWeaponResolved(AxeType);
    }

    public virtual void OnHitGoose()
    {
        IsGrabbed = false;
        IsThrown = false;
        IsStuck = false;
        IsReflected = false;

        Managers.Game?.NotifyThrownWeaponResolved(AxeType);

        if (Managers.Object != null)
            Managers.Object.DespawnAxe(this);
        else
            Destroy(gameObject);
    }

    public virtual void OnShatter()
    {
        IsGrabbed = false;
        IsThrown = false;
        IsStuck = false;
        IsReflected = false;

        Managers.Game?.BreakGlassAxe();
        Managers.Game?.NotifyThrownWeaponResolved(AxeType);

        if (Managers.Object != null)
            Managers.Object.DespawnAxe(this);
        else
            Destroy(gameObject);
    }

    public virtual void OnPop()
    {
        ResetState();
    }

    public virtual void OnPush()
    {
        ResetState();
    }

    protected virtual void ResetState()
    {
        HeldHand = Define.HandSide.None;
        IsGrabbed = false;
        IsThrown = false;
        IsStuck = false;
        IsReflected = false;
        ThrowTimestamp = 0f;
        LastThrowSpeed = 0f;
        StuckZone = Define.TargetZone.Miss;

        if (_initialScale != Vector3.zero)
            transform.localScale = _initialScale;

        if (Rb != null)
        {
            Rb.isKinematic = false;
            Rb.useGravity = true;
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
        }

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
}
