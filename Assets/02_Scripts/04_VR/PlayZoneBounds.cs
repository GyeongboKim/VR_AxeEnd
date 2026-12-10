using System;
using UnityEngine;

public class PlayZoneBounds : MonoBehaviour
{
    [SerializeField] float _zoneRadius = 1.0f;
    [SerializeField] bool _useColliderBounds = false;
    [SerializeField] Collider _boundsCollider;
    [SerializeField] float _gracePeriod = Define.PLAY_ZONE_GRACE_TIME;
    [SerializeField] float _penaltyInterval = Define.PLAY_ZONE_PENALTY_INTERVAL;
    [SerializeField] bool _applyAxePenaltyOnExit = true;
    [SerializeField] Renderer _zoneVisualRenderer;
    [SerializeField] Color _insideColor = new Color(0.2f, 0.9f, 0.4f, 0.55f);
    [SerializeField] Color _outsideColor = new Color(1.0f, 0.2f, 0.2f, 0.75f);

    public bool IsPlayerInside { get; private set; } = true;
    public float OutsideElapsed { get; private set; }
    public bool IsGracePeriodActive => !IsPlayerInside && OutsideElapsed < _gracePeriod;
    public float SecondsUntilNextPenalty => IsPlayerInside ? 0f : Mathf.Max(0f, _nextPenaltyTime - OutsideElapsed);

    public event Action OnExitedPlayZone;
    public event Action OnEnteredPlayZone;
    public event Action OnOutOfZonePenaltyApplied;

    float _nextPenaltyTime;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    void Awake()
    {
        if (_boundsCollider == null)
            _boundsCollider = GetComponent<Collider>();
        if (_zoneVisualRenderer == null)
            _zoneVisualRenderer = GetComponentInChildren<Renderer>();

        ApplyVisualColor(true);
    }

    void Update()
    {
        if (Managers.Game == null || Managers.Game.State != Define.GameState.Playing)
        {
            if (!IsPlayerInside)
            {
                IsPlayerInside = true;
                OutsideElapsed = 0f;
                _nextPenaltyTime = 0f;
                ApplyVisualColor(true);
            }
            return;
        }

        Transform head = GetHeadTransform();
        if (head == null)
            return;

        bool insideNow = CheckInside(head.position);
        if (insideNow != IsPlayerInside)
        {
            IsPlayerInside = insideNow;
            ApplyVisualColor(insideNow);

            if (!insideNow)
            {
                OutsideElapsed = 0f;
                _nextPenaltyTime = Mathf.Max(0f, _gracePeriod);
                Managers.Object?.PlayerRig?.TriggerHaptic(Define.HandSide.Both, 0.4f, 0.35f, 0.12f);
                OnExitedPlayZone?.Invoke();
            }
            else
            {
                OutsideElapsed = 0f;
                _nextPenaltyTime = 0f;
                OnEnteredPlayZone?.Invoke();
            }

            return;
        }

        if (!IsPlayerInside)
        {
            OutsideElapsed += Time.deltaTime;

            // 2s grace on first exit, then 1 axe penalty every 3s while remaining outside.
            if (OutsideElapsed >= _nextPenaltyTime)
            {
                _nextPenaltyTime += Mathf.Max(0.1f, _penaltyInterval);
                Managers.Object?.PlayerRig?.TriggerHaptic(Define.HandSide.Both, 0.8f, 0.8f, 0.18f);
                OnOutOfZonePenaltyApplied?.Invoke();

                if (_applyAxePenaltyOnExit)
                    Managers.Game.ApplyOutOfZonePenalty();
            }
        }
    }

    void ApplyVisualColor(bool inside)
    {
        if (_zoneVisualRenderer == null)
            return;

        Material mat = _zoneVisualRenderer.material;
        if (mat == null)
            return;

        Color targetColor = inside ? _insideColor : _outsideColor;
        if (mat.HasProperty(BaseColorId))
            mat.SetColor(BaseColorId, targetColor);
        else
            mat.color = targetColor;
    }

    bool CheckInside(Vector3 worldPos)
    {
        if (_useColliderBounds && _boundsCollider != null)
        {
            Bounds bounds = _boundsCollider.bounds;
            return worldPos.x >= bounds.min.x && worldPos.x <= bounds.max.x &&
                   worldPos.z >= bounds.min.z && worldPos.z <= bounds.max.z;
        }

        Vector2 headXZ = new Vector2(worldPos.x, worldPos.z);
        Vector2 centerXZ = new Vector2(transform.position.x, transform.position.z);
        return Vector2.Distance(headXZ, centerXZ) <= _zoneRadius;
    }

    Transform GetHeadTransform()
    {
        if (Managers.Object != null && Managers.Object.PlayerRig != null && Managers.Object.PlayerRig.HeadTransform != null)
            return Managers.Object.PlayerRig.HeadTransform;

        Camera cam = Camera.main;
        return cam != null ? cam.transform : null;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = IsPlayerInside ? Color.green : Color.red;
        if (!_useColliderBounds)
            Gizmos.DrawWireSphere(transform.position, _zoneRadius);
        else if (_boundsCollider != null)
            Gizmos.DrawWireCube(_boundsCollider.bounds.center, _boundsCollider.bounds.size);
    }
}
