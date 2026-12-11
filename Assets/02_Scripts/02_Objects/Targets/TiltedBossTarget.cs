using UnityEngine;

[BossTarget(Define.BossType.Tilted)]
public class TiltedBossTarget : TargetBase
{
    [SerializeField] Transform _tiltPivot;

    public float CurrentGroundTiltAngle { get; private set; } = Define.TILTED_BOSS_ANGLE;
    public float CurrentBackReclineDegrees => 90f - CurrentGroundTiltAngle;

    float _baseMeshTiltDegrees;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        BossType = Define.BossType.Tilted;
        EnsureTiltPivot();
        return true;
    }

    public override void InitBossData(Data.BossData bossData, int round = 0)
    {
        base.InitBossData(bossData, round);
        if (bossData == null)
            return;

        int effectiveRound = round > 0 ? round : (Managers.Game != null ? Managers.Game.CurrentRound : 1);
        bool phase2 = GameManagerEx.IsPhase2Round(effectiveRound);
        float groundAngle = phase2
            ? (bossData.phase2TiltAngle > 0f ? bossData.phase2TiltAngle : Define.TILTED_BOSS_PHASE2_ANGLE)
            : (bossData.tiltAngle > 0f ? bossData.tiltAngle : Define.TILTED_BOSS_ANGLE);

        ApplyTiltAngle(groundAngle);
    }

    public override void OnStageStart()
    {
        base.OnStageStart();

        int round = Managers.Game != null ? Managers.Game.CurrentRound : 1;
        ApplyTiltForRound(round);
    }

    public void ApplyTiltForRound(int round)
    {
        float groundAngle;
        if (Managers.Game != null)
        {
            groundAngle = Managers.Game.GetEffectiveTiltAngle(round);
        }
        else if (BossData != null)
        {
            bool phase2 = GameManagerEx.IsPhase2Round(round);
            groundAngle = phase2
                ? (BossData.phase2TiltAngle > 0f ? BossData.phase2TiltAngle : Define.TILTED_BOSS_PHASE2_ANGLE)
                : (BossData.tiltAngle > 0f ? BossData.tiltAngle : Define.TILTED_BOSS_ANGLE);
        }
        else
        {
            groundAngle = GameManagerEx.IsPhase2Round(round) ? Define.TILTED_BOSS_PHASE2_ANGLE : Define.TILTED_BOSS_ANGLE;
        }

        ApplyTiltAngle(groundAngle);
    }

    void ApplyTiltAngle(float groundAngle)
    {
        EnsureTiltPivot();
        CurrentGroundTiltAngle = Mathf.Clamp(groundAngle, 5f, 85f);
        float targetRecline = 90f - CurrentGroundTiltAngle;

        if (_tiltPivot != null)
            _tiltPivot.localRotation = Quaternion.Euler(targetRecline - _baseMeshTiltDegrees, 0f, 0f);
    }

    void EnsureTiltPivot()
    {
        bool hasArcheryModel = transform.Find("ArcheryTargetModel") != null ||
                               (_tiltPivot != null && _tiltPivot.Find("ArcheryTargetModel") != null);
        _baseMeshTiltDegrees = hasArcheryModel ? 20f : 0f;

        if (_tiltPivot == null)
        {
            Transform existing = transform.Find("TiltPivot");
            if (existing != null)
            {
                _tiltPivot = existing;
                return;
            }

            if (_targetCenter == null)
                _targetCenter = transform.Find("TargetCenter") ?? transform.Find("TiltPivot/TargetCenter");

            GameObject pivotGo = new GameObject("TiltPivot");
            pivotGo.transform.SetParent(transform, false);
            pivotGo.transform.localPosition = _targetCenter != null && _targetCenter != transform
                ? _targetCenter.localPosition
                : new Vector3(0f, 1.15f, 0f);
            pivotGo.transform.localRotation = Quaternion.identity;

            if (_targetCenter != null && _targetCenter != transform)
                _targetCenter.SetParent(pivotGo.transform, true);

            Transform archeryModel = transform.Find("ArcheryTargetModel");
            if (archeryModel != null)
                archeryModel.SetParent(pivotGo.transform, true);

            _tiltPivot = pivotGo.transform;
        }
    }
}
