using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class StageController : SingletonWithScene<StageController>
{
    [SerializeField] Transform _targetSpawnPoint;
    [SerializeField] PlayZoneBounds _playZoneBounds;
    [SerializeField] VRThrowController _throwController;

    string _lastGameOverReason = string.Empty;

    struct CachedLightState
    {
        public Light LightComp;
        public float Intensity;
        public bool Enabled;
    }

    struct CachedCameraState
    {
        public Camera CameraComp;
        public CameraClearFlags ClearFlags;
        public Color BackgroundColor;
    }

    readonly List<CachedLightState> _cachedLights = new List<CachedLightState>();
    readonly List<CachedCameraState> _cachedCameras = new List<CachedCameraState>();
    AmbientMode _cachedAmbientMode;
    Color _cachedAmbientLight;
    float _cachedAmbientIntensity;
    float _cachedReflectionIntensity;
    bool _hasCachedLighting;
    bool _isBlackoutEnvApplied;
    Light _playerBlackoutLight;
    AxeRackInteractable _axeRack;

    protected override void Awake()
    {
        base.Awake();
    }

    protected override void OnDestroy()
    {
        ApplyBlackoutEnvironment(false);
        base.OnDestroy();
    }

    bool _eventsBound;

    void OnEnable()
    {
        BindEvents();
    }

    void OnDisable()
    {
        ApplyBlackoutEnvironment(false);
        UnbindEvents();
    }

    public void BindEvents()
    {
        if (_eventsBound || Managers.Game == null)
            return;

        _eventsBound = true;
        Managers.Game.OnStageStarted += HandleStageStarted;
        Managers.Game.OnStateChanged += HandleStateChanged;
        Managers.Game.OnZoneUpgraded += HandleZoneUpgraded;
        Managers.Game.OnGameOver += HandleGameOver;
        Managers.Game.OnBlackoutStateChanged += HandleBlackoutStateChanged;
        Managers.Game.OnGooseRespawnRequested += HandleGooseRespawnRequested;
    }

    public void UnbindEvents()
    {
        if (!_eventsBound || Managers.Game == null)
            return;

        _eventsBound = false;
        Managers.Game.OnStageStarted -= HandleStageStarted;
        Managers.Game.OnStateChanged -= HandleStateChanged;
        Managers.Game.OnZoneUpgraded -= HandleZoneUpgraded;
        Managers.Game.OnGameOver -= HandleGameOver;
        Managers.Game.OnBlackoutStateChanged -= HandleBlackoutStateChanged;
        Managers.Game.OnGooseRespawnRequested -= HandleGooseRespawnRequested;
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
        if (WizardRightHandWeapon.ActiveSelector != null)
            WizardRightHandWeapon.ActiveSelector.CancelSelectionAndResolve();

        ApplyBlackoutEnvironment(false);
        Managers.UI?.CloseAllPopupUI();
        Managers.Object?.ClearAxes();
        Managers.Object?.ClearGeese();

        SpawnStageTargets(round, stageType, bossType);
        SpawnGoosePatternIfNeeded(stageType, bossType);
        EnsureAxeRack();
        _throwController?.OnStageStarted();
    }

    AxeRackInteractable EnsureAxeRack()
    {
        if (_axeRack == null)
            _axeRack = FindAnyObjectByType<AxeRackInteractable>();

        if (_axeRack == null)
        {
            GameObject rackGo = new GameObject("AxeRackInteractable");
            rackGo.layer = 5;
            rackGo.transform.position = AxeRackInteractable.DefaultFencePosition;
            rackGo.transform.rotation = Quaternion.Euler(AxeRackInteractable.DefaultFenceEuler);
            rackGo.transform.localScale = Vector3.one * AxeRackInteractable.DefaultFenceScale;
            _axeRack = rackGo.AddComponent<AxeRackInteractable>();
        }

        _axeRack.EnsureSetup();
        _axeRack.RefreshRackVisual();
        return _axeRack;
    }

    void SpawnStageTargets(int round, Define.StageType stageType, Define.BossType bossType)
    {
        if (Managers.Object == null)
            return;

        Vector3 spawnPos = _targetSpawnPoint != null ? _targetSpawnPoint.position : new Vector3(0f, 0f, 4.0f);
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

        if (stageType == Define.StageType.Boss && bossType == Define.BossType.Twin)
        {
            int count = Managers.Game != null ? Managers.Game.GetEffectiveTwinTargetCount(round) : 2;
            float spacing = count >= 3 ? 1.55f : 1.65f;
            Vector3 right = spawnRot * Vector3.right;

            for (int i = 0; i < count; i++)
            {
                float offset = (i - (count - 1) * 0.5f) * spacing;
                Managers.Object.SpawnTargetForStage(
                    prefabKey,
                    spawnPos + right * offset,
                    spawnRot,
                    stageType,
                    bossType,
                    twinIndex: i,
                    clearExisting: i == 0);
            }
            return;
        }

        Managers.Object.SpawnTargetForStage(
            prefabKey,
            spawnPos,
            spawnRot,
            stageType,
            bossType,
            twinIndex: -1,
            clearExisting: true);
    }

    void SpawnGoosePatternIfNeeded(Define.StageType stageType, Define.BossType bossType)
    {
        if (Managers.Object == null || Managers.Game == null)
            return;

        if (stageType != Define.StageType.Boss || Managers.Game.CurrentCommonPattern != Define.BossCommonPattern.Goose)
            return;

        int gooseCount = Define.GOOSE_PATTERN_COUNT;
        if (Managers.Data != null &&
            Managers.Data.BossDict.TryGetValue(bossType, out Data.BossData bossData) &&
            bossData.gooseCount > 0)
        {
            gooseCount = bossData.gooseCount;
        }

        Vector3 spawnPos = _targetSpawnPoint != null ? _targetSpawnPoint.position : new Vector3(0f, 0f, 4.0f);
        Quaternion spawnRot = _targetSpawnPoint != null ? _targetSpawnPoint.rotation : Quaternion.identity;
        Vector3 forward = spawnRot * Vector3.forward;

        float halfWidth = bossType == Define.BossType.Twin ? 2.1f : 1.35f;
        float[] heights = { 1.00f, 1.28f, 1.52f };
        float[] speeds = { 1.7f, 2.1f, 1.9f };
        float[] phases = { 0.0f, 1.1f, 2.3f };

        for (int i = 0; i < gooseCount; i++)
        {
            float y = heights[i % heights.Length];
            Vector3 laneCenter = spawnPos - forward * 1.15f + Vector3.up * y;
            GooseObstacle goose = Managers.Object.SpawnGoose(laneCenter, spawnRot);
            goose?.ConfigurePatrol(
                laneCenter,
                spawnRot,
                halfWidth,
                speeds[i % speeds.Length],
                phases[i % phases.Length]);
        }
    }

    void HandleGooseRespawnRequested()
    {
        Managers.Object?.RespawnDefeatedGeese();
    }

    void HandleBlackoutStateChanged(bool isBlackout)
    {
        ApplyBlackoutEnvironment(isBlackout);
    }

    void ApplyBlackoutEnvironment(bool active)
    {
        if (active)
        {
            if (!_hasCachedLighting)
                CacheSceneLighting();

            for (int i = 0; i < _cachedLights.Count; i++)
            {
                Light l = _cachedLights[i].LightComp;
                if (l == null || l == _playerBlackoutLight)
                    continue;
                l.intensity = 0f;
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.ambientIntensity = 0f;
            RenderSettings.reflectionIntensity = 0f;

            for (int i = 0; i < _cachedCameras.Count; i++)
            {
                Camera cam = _cachedCameras[i].CameraComp;
                if (cam == null)
                    continue;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.01f, 0.01f, 0.02f, 1f);
            }

            EnsurePlayerBlackoutLight();
            if (_playerBlackoutLight != null)
            {
                Transform head = TargetBase.GetPlayerHeadOrCameraTransform();
                Vector3 basePos = head != null ? head.position : Vector3.up * 1.6f;
                _playerBlackoutLight.transform.position = new Vector3(basePos.x, basePos.y + 0.4f, basePos.z);
                _playerBlackoutLight.enabled = true;
            }

            SetWorldObjectsVisibilityForBlackout(false);
            _isBlackoutEnvApplied = true;
        }
        else if (_isBlackoutEnvApplied || _hasCachedLighting)
        {
            for (int i = 0; i < _cachedLights.Count; i++)
            {
                CachedLightState state = _cachedLights[i];
                if (state.LightComp != null && state.LightComp != _playerBlackoutLight)
                {
                    state.LightComp.intensity = state.Intensity;
                    state.LightComp.enabled = state.Enabled;
                }
            }

            if (_hasCachedLighting)
            {
                RenderSettings.ambientMode = _cachedAmbientMode;
                RenderSettings.ambientLight = _cachedAmbientLight;
                RenderSettings.ambientIntensity = _cachedAmbientIntensity;
                RenderSettings.reflectionIntensity = _cachedReflectionIntensity;
            }

            for (int i = 0; i < _cachedCameras.Count; i++)
            {
                CachedCameraState state = _cachedCameras[i];
                if (state.CameraComp != null)
                {
                    state.CameraComp.clearFlags = state.ClearFlags;
                    state.CameraComp.backgroundColor = state.BackgroundColor;
                }
            }

            if (_playerBlackoutLight != null)
                _playerBlackoutLight.enabled = false;

            SetWorldObjectsVisibilityForBlackout(true);
            _isBlackoutEnvApplied = false;
            _hasCachedLighting = false;
        }
    }

    void CacheSceneLighting()
    {
        _cachedLights.Clear();
        Light[] lights = FindObjectsByType<Light>();
        for (int i = 0; i < lights.Length; i++)
        {
            Light l = lights[i];
            if (l == null || l == _playerBlackoutLight)
                continue;

            _cachedLights.Add(new CachedLightState
            {
                LightComp = l,
                Intensity = l.intensity,
                Enabled = l.enabled
            });
        }

        _cachedCameras.Clear();
        Camera[] cameras = FindObjectsByType<Camera>();
        for (int i = 0; i < cameras.Length; i++)
        {
            Camera cam = cameras[i];
            if (cam == null)
                continue;

            _cachedCameras.Add(new CachedCameraState
            {
                CameraComp = cam,
                ClearFlags = cam.clearFlags,
                BackgroundColor = cam.backgroundColor
            });
        }

        _cachedAmbientMode = RenderSettings.ambientMode;
        _cachedAmbientLight = RenderSettings.ambientLight;
        _cachedAmbientIntensity = RenderSettings.ambientIntensity;
        _cachedReflectionIntensity = RenderSettings.reflectionIntensity;
        _hasCachedLighting = true;
    }

    void EnsurePlayerBlackoutLight()
    {
        if (_playerBlackoutLight != null)
            return;

        GameObject lightGo = new GameObject("PlayerBlackoutLight");
        lightGo.transform.SetParent(transform, false);
        _playerBlackoutLight = lightGo.AddComponent<Light>();
        _playerBlackoutLight.type = LightType.Point;
        _playerBlackoutLight.range = 2.4f;
        _playerBlackoutLight.intensity = 2.2f;
        _playerBlackoutLight.color = new Color(1f, 0.92f, 0.78f, 1f);
        _playerBlackoutLight.enabled = false;
    }

    void SetWorldObjectsVisibilityForBlackout(bool visible)
    {
        if (Managers.Object == null)
            return;

        for (int i = 0; i < Managers.Object.ActiveTargets.Count; i++)
        {
            TargetBase t = Managers.Object.ActiveTargets[i];
            if (t != null)
                t.SetTargetVisualsVisible(visible);
        }

        foreach (AxeBase axe in Managers.Object.ActiveAxes)
        {
            if (axe != null && axe.State == Define.AxeState.Stuck)
                axe.SetVisualsVisible(visible);
        }

        foreach (MagneticFieldZone field in Managers.Object.ActiveMagneticFields)
        {
            if (field != null)
                field.SetVisualsVisible(visible);
        }

        for (int i = 0; i < Managers.Object.ActiveGeese.Count; i++)
        {
            GooseObstacle goose = Managers.Object.ActiveGeese[i];
            if (goose != null)
                goose.SetVisualsVisible(visible);
        }

        if (_axeRack != null)
            _axeRack.SetBlackoutVisibility(visible);
    }

    void HandleZoneUpgraded(Define.TargetZone zone, TargetZoneRuntimeData spec)
    {
        if (Managers.Object == null || Managers.Game == null)
            return;

        for (int i = 0; i < Managers.Object.ActiveTargets.Count; i++)
        {
            TargetBase target = Managers.Object.ActiveTargets[i];
            if (target != null)
                target.ApplyZoneSpecs(Managers.Game.ZoneSpecs);
        }
    }

    void HandleGameOver(string reason)
    {
        _lastGameOverReason = reason;
    }

    void HandleStateChanged(Define.GameState newState)
    {
        if (newState != Define.GameState.Playing)
            ApplyBlackoutEnvironment(false);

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
