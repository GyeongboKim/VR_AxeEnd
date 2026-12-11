using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Object = UnityEngine.Object;

public class GameScene : BaseScene
{
    #region Properties
    public static GameScenePhase Phase
    {
        get => _phase;
        set
        {
            if (_phase == value)
                return;
            _phase = value;

            GameScene current = Managers.Scene?.CurrentScene as GameScene;
            switch (_phase)
            {
                case GameScenePhase.World:
                    current?.OnGameWorldGenerate?.Invoke();
                    break;
                case GameScenePhase.Player:
                    current?.OnGamePlayerGenerate?.Invoke();
                    break;
                case GameScenePhase.Failed:
                    Processing = GameProcessing.Stopping;
                    current?.FailGame();
                    break;
            }
        }
    }

    public static GameProcessing Processing { get; set; } = GameProcessing.None;

    public static bool IsGameUpdating =>
        Processing == GameProcessing.Processing || Processing == GameProcessing.Testing;

    public static bool ShouldUpdateGameLoop =>
        !(Managers.Scene?.CurrentScene is GameScene) || IsGameUpdating;

    public UI_GameHUD UIHud { get; private set; }
    #endregion

    #region Fields
    static GameScenePhase _phase = GameScenePhase.None;

    [SerializeField] bool _autoStartRunOnLoad = true;
    [SerializeField] bool _isTestScene = false;
    [SerializeField] string _preloadLabel = Define.DEFAULT_PRELOAD_LABEL;
    [SerializeField] string _gameEnvironmentLabel = "GameScene";
    [SerializeField] StageController _stageController;

    public event Action OnGameWorldGenerate;
    public event Action OnGamePlayerGenerate;
    public event Action OnPreloadCompleted;

    readonly List<GameObject> _spawnedEnvObjects = new List<GameObject>();
    bool _subscribedGameEvents;
    #endregion

    protected override bool Init()
    {
        if (!base.Init())
            return false;

        SceneType = _isTestScene ? Define.Scene.Test : Define.Scene.Game;
        return true;
    }

    #region Scene Lifecycle
    public override async Awaitable EnterScene(CancellationToken token)
    {
        try
        {
            await StartGame(token);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameScene] 게임 준비 실패: {ex}");
            Processing = GameProcessing.Stopping;
        }
    }

    public override void ExitScene()
    {
        UnsubscribeGameEvents();
        Processing = GameProcessing.Stopping;
        _phase = GameScenePhase.None;

        Managers.Sound?.StopBgm();
        Managers.Game?.Clear();

        for (int i = 0; i < _spawnedEnvObjects.Count; i++)
        {
            if (_spawnedEnvObjects[i] != null)
                Object.Destroy(_spawnedEnvObjects[i]);
        }
        _spawnedEnvObjects.Clear();

        OnGameWorldGenerate = null;
        OnGamePlayerGenerate = null;
        OnPreloadCompleted = null;
    }
    #endregion

    #region Game Flow
    public async Awaitable StartGame(CancellationToken token)
    {
        Processing = GameProcessing.Stopping;
        _phase = GameScenePhase.None;

        // #1. Addressables PreLoad 보장 (에디터에서 GameScene 바로 Play 시에도 자동 로드)
        int loadedCount = await Managers.Resource.LoadAllAwaitable<Object>(_preloadLabel);
        if (loadedCount == 0)
            Debug.LogWarning($"[GameScene] Addressables label '{_preloadLabel}' returned 0 assets. Run 'Tools > AXEND > 1. Build All' in Unity Editor.");

        Managers.Data.Init();
        token.ThrowIfCancellationRequested();

        // #2. 맵/스테이지 환경 생성 단계
        Phase = GameScenePhase.World;
        List<GameObject> envPrefabs = await Managers.Resource.LoadAssetsByLabelAsync<GameObject>(_gameEnvironmentLabel, token);
        for (int i = 0; i < envPrefabs.Count; i++)
        {
            if (envPrefabs[i] != null)
                _spawnedEnvObjects.Add(Object.Instantiate(envPrefabs[i]));
        }

        if (_stageController == null)
            _stageController = StageController.Instance != null
                ? StageController.Instance
                : Object.FindAnyObjectByType<StageController>();

        // #3. 플레이어 및 HUD 초기화 단계
        Phase = GameScenePhase.Player;
        VRPlayerRig rig = Object.FindAnyObjectByType<VRPlayerRig>();
        if (rig != null)
            Managers.Object.RegisterPlayerRig(rig);

        UIHud = Object.FindAnyObjectByType<UI_GameHUD>();
        if (UIHud == null && Managers.Resource.Load<GameObject>("UI_GameHUD.prefab") != null)
            UIHud = Managers.UI.ShowSceneUI<UI_GameHUD>();

        PlayZoneBounds playZone = Object.FindAnyObjectByType<PlayZoneBounds>();
        if (UIHud != null && playZone != null)
            UIHud.BindPlayZone(playZone);

        // #4. 게임 진행 시작
        Phase = GameScenePhase.Ready;
        SubscribeGameEvents();
        OnPreloadCompleted?.Invoke();

        Processing = _isTestScene ? GameProcessing.Testing : GameProcessing.Processing;
        Phase = GameScenePhase.Playing;

        if (_autoStartRunOnLoad)
            Managers.Game.StartNewRun();
    }

    public void FailGame()
    {
        Processing = GameProcessing.Stopping;
    }

    void SubscribeGameEvents()
    {
        if (_subscribedGameEvents || Managers.Game == null)
            return;

        _subscribedGameEvents = true;
        Managers.Game.OnStageStarted += HandleStageStarted;
        Managers.Game.OnGameOver += HandleGameOver;
        Managers.Game.OnGameEnding += HandleGameEnding;
    }

    void UnsubscribeGameEvents()
    {
        if (!_subscribedGameEvents || Managers.Game == null)
            return;

        _subscribedGameEvents = false;
        Managers.Game.OnStageStarted -= HandleStageStarted;
        Managers.Game.OnGameOver -= HandleGameOver;
        Managers.Game.OnGameEnding -= HandleGameEnding;
    }

    void HandleStageStarted(int round, Define.StageType stageType, Define.BossType bossType)
    {
        Processing = _isTestScene ? GameProcessing.Testing : GameProcessing.Processing;
        Phase = GameScenePhase.Playing;
    }

    void HandleGameOver(string reason)
    {
        Phase = GameScenePhase.Failed;
    }

    void HandleGameEnding()
    {
        Processing = GameProcessing.Stopping;
        Phase = GameScenePhase.Ending;
    }
    #endregion
}

public enum GameScenePhase
{
    None = -1,
    World = 0,
    Player,
    Ready,
    Playing,
    Failed,
    Ending,
}

[Flags]
public enum GameProcessing
{
    None = 0,
    Processing = 1 << 0,
    Stopping = 1 << 1,
    Testing = 1 << 2,
}
