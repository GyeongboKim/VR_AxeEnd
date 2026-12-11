using UnityEngine;

[BossTarget(Define.BossType.Crab)]
public class CrabBossTarget : TargetBase
{
    [SerializeField] float _defaultMoveSpeed = 2.5f;
    [SerializeField] float _defaultMoveRange = 2.0f;

    public float EffectiveMoveSpeed { get; private set; }
    public float MoveRange { get; private set; }

    Vector3 _anchorPosition;
    float _travelDistance;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        BossType = Define.BossType.Crab;

        Rigidbody rb = gameObject.GetOrAddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        return true;
    }

    public override void InitBossData(Data.BossData bossData, int round = 0)
    {
        base.InitBossData(bossData, round);
        if (bossData == null)
            return;

        if (bossData.moveSpeed > 0f)
            _defaultMoveSpeed = bossData.moveSpeed;
        if (bossData.moveRange > 0f)
            _defaultMoveRange = bossData.moveRange;

        int effectiveRound = round > 0 ? round : (Managers.Game != null ? Managers.Game.CurrentRound : 1);
        bool phase2 = GameManagerEx.IsPhase2Round(effectiveRound);
        float speedMul = phase2
            ? (bossData.phase2MoveSpeedMultiplier > 0f ? bossData.phase2MoveSpeedMultiplier : Define.CRAB_BOSS_PHASE2_SPEED_MULTIPLIER)
            : 1.0f;

        EffectiveMoveSpeed = _defaultMoveSpeed * speedMul;
        MoveRange = _defaultMoveRange;
    }

    public override void OnStageStart()
    {
        base.OnStageStart();

        float baseSpeed = _defaultMoveSpeed;
        float range = _defaultMoveRange;
        Data.BossData bossData = BossData;
        if (bossData == null && Managers.Data != null)
            Managers.Data.BossDict.TryGetValue(Define.BossType.Crab, out bossData);

        if (bossData != null)
        {
            if (bossData.moveSpeed > 0f)
                baseSpeed = bossData.moveSpeed;
            if (bossData.moveRange > 0f)
                range = bossData.moveRange;
        }

        int round = Managers.Game != null ? Managers.Game.CurrentRound : 1;
        float speedMul = Managers.Game != null
            ? Managers.Game.GetEffectiveCrabSpeedMultiplier(round)
            : (GameManagerEx.IsPhase2Round(round) ? Define.CRAB_BOSS_PHASE2_SPEED_MULTIPLIER : 1.0f);

        EffectiveMoveSpeed = baseSpeed * speedMul;
        MoveRange = range;
        _anchorPosition = transform.position;
        _travelDistance = 0f;
    }

    public override void PullCloserToward(Transform playerTransform, float pullRatio = Define.WIZARD_LEFT_HAND_PULL_RATIO)
    {
        if (playerTransform == null)
            return;

        float clampedRatio = Mathf.Clamp(pullRatio, 0f, 0.9f);
        Vector3 toPlayer = playerTransform.position - _anchorPosition;
        toPlayer.y = 0f;
        Vector3 delta = toPlayer * clampedRatio;

        _anchorPosition += delta;
        transform.position += delta;
    }

    public override void UpdateController()
    {
        if (Managers.Game != null && (Managers.Game.State != Define.GameState.Playing || Managers.Game.IsWeaponTimerPaused))
            return;

        StepMovement(Time.deltaTime);
    }

    public void StepMovement(float deltaTime)
    {
        if (deltaTime <= 0f || MoveRange <= 0.001f || EffectiveMoveSpeed <= 0f)
            return;

        _travelDistance += EffectiveMoveSpeed * deltaTime;
        float offset = Mathf.PingPong(_travelDistance + MoveRange, MoveRange * 2f) - MoveRange;
        transform.position = _anchorPosition + transform.right * offset;
    }
}
