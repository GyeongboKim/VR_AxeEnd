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

    public bool IsPlayerInside { get; private set; } = true;
    public float OutsideElapsed { get; private set; }
    public bool IsGracePeriodActive => !IsPlayerInside && OutsideElapsed < _gracePeriod;

    public event Action OnExitedPlayZone;
    public event Action OnEnteredPlayZone;
    public event Action OnOutOfZonePenaltyApplied;

    float _nextPenaltyTime;

    void Awake()
    {
        if (_boundsCollider == null)
            _boundsCollider = GetComponent<Collider>();
    }

    void Update()
    {
        if (Managers.Game == null || Managers.Game.State != Define.GameState.Playing)
            return;

        Transform head = GetHeadTransform();
        if (head == null)
            return;

        bool insideNow = CheckInside(head.position);
        if (insideNow != IsPlayerInside)
        {
            IsPlayerInside = insideNow;

            if (!insideNow)
            {
                OutsideElapsed = 0f;
                _nextPenaltyTime = Mathf.Max(0f, _gracePeriod);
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
                OnOutOfZonePenaltyApplied?.Invoke();

                if (_applyAxePenaltyOnExit)
                    Managers.Game.ApplyOutOfZonePenalty();
            }
        }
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
