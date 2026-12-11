using UnityEngine;

public class GooseObstacle : BaseController
{
    [SerializeField] float _patrolHalfWidth = 1.35f;
    [SerializeField] float _patrolSpeed = 1.8f;
    [SerializeField] float _bobAmplitude = 0.08f;

    public bool IsAlive { get; private set; } = true;
    public Vector3 CurrentMoveDirection { get; private set; } = Vector3.right;

    Vector3 _laneCenter;
    Quaternion _laneRotation = Quaternion.identity;
    float _phaseOffset;
    float _travelTime;
    Renderer[] _renderers;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        ObjectType = Define.GameObjectType.Goose;

        Rigidbody rb = gameObject.GetOrAddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        Collider col = GetComponentInChildren<Collider>(true);
        if (col != null)
            col.isTrigger = false;

        _renderers = GetComponentsInChildren<Renderer>(true);
        _laneCenter = transform.position;
        _laneRotation = transform.rotation;
        return true;
    }

    public void ConfigurePatrol(
        Vector3 laneCenter,
        Quaternion laneRotation,
        float halfWidth,
        float speed,
        float phaseOffset,
        float bobAmplitude = 0.08f)
    {
        _laneCenter = laneCenter;
        _laneRotation = laneRotation;
        _patrolHalfWidth = Mathf.Max(0.25f, halfWidth);
        _patrolSpeed = Mathf.Max(0.1f, speed);
        _phaseOffset = phaseOffset;
        _bobAmplitude = bobAmplitude;
        _travelTime = phaseOffset;
        IsAlive = true;

        UpdatePatrolTransform(0f);
    }

    public override void UpdateController()
    {
        if (!IsAlive)
            return;

        if (Managers.Game != null && (Managers.Game.State != Define.GameState.Playing || Managers.Game.IsWeaponTimerPaused))
            return;

        UpdatePatrolTransform(Time.deltaTime);
    }

    public void OnHitByAxe(AxeBase axe)
    {
        if (!IsAlive)
            return;

        IsAlive = false;
        TargetBase.RaiseSpecialActionFeedback("기러기에 막혔습니다! 도끼 소모", new Color(1f, 0.72f, 0.35f));
        axe?.OnHitGoose();
        gameObject.SetActive(false);
    }

    public void Respawn()
    {
        IsAlive = true;
        gameObject.SetActive(true);
        bool blackout = Managers.Game != null && Managers.Game.IsBlackoutActive;
        SetVisualsVisible(!blackout);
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

    void UpdatePatrolTransform(float deltaTime)
    {
        _travelTime += deltaTime * _patrolSpeed;

        float span = _patrolHalfWidth * 2f;
        float u = _travelTime + _patrolHalfWidth;
        float offsetX = Mathf.PingPong(u, span) - _patrolHalfWidth;
        float bobPhase = (Time.time + _phaseOffset) * 4.5f;
        float offsetY = Mathf.Sin(bobPhase) * _bobAmplitude;

        Vector3 rightAxis = _laneRotation * Vector3.right;
        transform.position = _laneCenter + rightAxis * offsetX + Vector3.up * offsetY;

        float cyclePos = span > 0.0001f ? Mathf.Repeat(u, span * 2f) : 0f;
        float horizSign = cyclePos < span ? 1f : -1f;
        float verticalSlope = Mathf.Cos(bobPhase) * _bobAmplitude * 1.6f;
        Vector3 moveDir = (rightAxis * horizSign + Vector3.up * verticalSlope).normalized;
        if (moveDir.sqrMagnitude > 0.0001f)
        {
            CurrentMoveDirection = moveDir;
            transform.rotation = Quaternion.LookRotation(moveDir, Vector3.up);
        }
    }
}
