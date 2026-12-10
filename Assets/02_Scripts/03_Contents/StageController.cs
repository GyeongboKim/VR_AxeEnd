using UnityEngine;

public class StageController : SingletonWithScene<StageController>
{
    [SerializeField] Transform _targetSpawnPoint;
    [SerializeField] PlayZoneBounds _playZoneBounds;
    [SerializeField] VRThrowController _throwController;

    string _lastGameOverReason = string.Empty;

    protected override void Awake()
    {
        base.Awake();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
    }

    void OnEnable()
    {
        if (Managers.Game != null)
        {
            Managers.Game.OnStageStarted += HandleStageStarted;
            Managers.Game.OnStateChanged += HandleStateChanged;
            Managers.Game.OnZoneUpgraded += HandleZoneUpgraded;
            Managers.Game.OnGameOver += HandleGameOver;
        }
    }

    void OnDisable()
    {
        if (Managers.Game != null)
        {
            Managers.Game.OnStageStarted -= HandleStageStarted;
            Managers.Game.OnStateChanged -= HandleStateChanged;
            Managers.Game.OnZoneUpgraded -= HandleZoneUpgraded;
            Managers.Game.OnGameOver -= HandleGameOver;
        }
    }

    public void Configure(Transform targetSpawnPoint, PlayZoneBounds playZoneBounds, VRThrowController throwController)
    {
        _targetSpawnPoint = targetSpawnPoint;
        _playZoneBounds = playZoneBounds;
        _throwController = throwController;
    }

    void HandleStageStarted(int round, Define.StageType stageType, Define.BossType bossType)
    {
        _lastGameOverReason = string.Empty;
        Managers.UI?.CloseAllPopupUI();
        Managers.Object?.ClearAxes();

        SpawnStageTarget(stageType, bossType);
        _throwController?.OnStageStarted();
    }

    void SpawnStageTarget(Define.StageType stageType, Define.BossType bossType)
    {
        if (Managers.Object == null)
            return;

        Vector3 spawnPos = _targetSpawnPoint != null ? _targetSpawnPoint.position : new Vector3(0f, 1.5f, 4.0f);
        Quaternion spawnRot = _targetSpawnPoint != null ? _targetSpawnPoint.rotation : Quaternion.identity;

        string prefabKey = "Target_Normal.prefab";
        if (stageType == Define.StageType.Boss &&
            Managers.Data != null &&
            Managers.Data.BossDict.TryGetValue(bossType, out Data.BossData bossData) &&
            !string.IsNullOrEmpty(bossData.prefabKey) &&
            Managers.Resource.Load<GameObject>(bossData.prefabKey) != null)
        {
            prefabKey = bossData.prefabKey;
        }

        Managers.Object.SpawnTarget<TargetBase>(prefabKey, spawnPos, spawnRot);
    }

    void HandleZoneUpgraded(Define.TargetZone zone, TargetZoneRuntimeData spec)
    {
        if (Managers.Object != null && Managers.Object.CurrentTarget != null && Managers.Game != null)
            Managers.Object.CurrentTarget.ApplyZoneSpecs(Managers.Game.ZoneSpecs);
    }

    void HandleGameOver(string reason)
    {
        _lastGameOverReason = reason;
    }

    void HandleStateChanged(Define.GameState newState)
    {
        if (Managers.UI == null)
            return;

        if (newState == Define.GameState.RewardSelect)
        {
            Managers.UI.CloseAllPopupUI();
            UI_RewardPopup popup = Managers.UI.ShowPopupUI<UI_RewardPopup>();
            popup?.PlaceInFrontOfHead(2.1f, 0.05f);
        }
        else if (newState == Define.GameState.GameOver || newState == Define.GameState.Ending)
        {
            Managers.UI.CloseAllPopupUI();
            UI_ResultPopup result = Managers.UI.ShowPopupUI<UI_ResultPopup>();
            if (result != null)
            {
                result.PlaceInFrontOfHead(2.0f, 0.05f);
                if (newState == Define.GameState.GameOver)
                    result.SetReason(_lastGameOverReason);
            }
        }
    }
}
