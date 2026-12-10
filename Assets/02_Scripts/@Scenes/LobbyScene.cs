using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Object = UnityEngine.Object;

public class LobbyScene : BaseScene
{
    #region Properties
    public UI_LobbyScene Hud { get; private set; }

    public static LobbyState CurrentLobbyState
    {
        get => _lobbyState;
        set
        {
            if (_lobbyState == value)
                return;
            _lobbyState = value;

            switch (_lobbyState)
            {
                case LobbyState.Ready:
                    (Managers.Scene?.CurrentScene as LobbyScene)?.OnLobbyReady?.Invoke();
                    break;
                case LobbyState.Start:
                    (Managers.Scene?.CurrentScene as LobbyScene)?.OnLobbyStart?.Invoke();
                    break;
            }
        }
    }
    #endregion

    #region Fields
    static LobbyState _lobbyState = LobbyState.None;

    [SerializeField] string _preloadLabel = Define.DEFAULT_PRELOAD_LABEL;
    [SerializeField] string _lobbyEnvironmentLabel = "LobbyScene";

    public event Action OnLobbyReady;
    public event Action OnLobbyStart;

    readonly List<GameObject> _spawnedObjects = new List<GameObject>();
    #endregion

    protected override bool Init()
    {
        if (!base.Init())
            return false;

        SceneType = Define.Scene.Lobby;
        return true;
    }

    #region Scene Lifecycle
    public override async Awaitable EnterScene(CancellationToken token)
    {
        _lobbyState = LobbyState.None;

        if (!Managers.Data.IsInitialized)
        {
            await Managers.Resource.LoadAllAwaitable<Object>(_preloadLabel);
            Managers.Data.Init();
        }

        token.ThrowIfCancellationRequested();

        VRPlayerRig rig = Object.FindAnyObjectByType<VRPlayerRig>();
        if (rig != null)
            Managers.Object.RegisterPlayerRig(rig);

        List<GameObject> envPrefabs = await Managers.Resource.LoadAssetsByLabelAsync<GameObject>(_lobbyEnvironmentLabel, token);
        for (int i = 0; i < envPrefabs.Count; i++)
        {
            if (envPrefabs[i] != null)
                _spawnedObjects.Add(Object.Instantiate(envPrefabs[i]));
        }

        if (Managers.Resource.Load<GameObject>("UI_LobbyScene.prefab") != null)
            Hud = Managers.UI.ShowSceneUI<UI_LobbyScene>();

        if (Managers.Resource.Load<AudioClip>("LobbyBGM") != null)
            Managers.Sound.Play("LobbyBGM", Define.Sound.Bgm);

        CurrentLobbyState = LobbyState.Ready;
    }

    public void StartGameFromLobby()
    {
        CurrentLobbyState = LobbyState.Start;
        Managers.Scene.LoadSceneWithLoading(Define.Scene.Game);
    }

    public override void ExitScene()
    {
        Managers.Sound?.StopBgm();

        for (int i = 0; i < _spawnedObjects.Count; i++)
        {
            if (_spawnedObjects[i] != null)
                Object.Destroy(_spawnedObjects[i]);
        }
        _spawnedObjects.Clear();

        OnLobbyReady = null;
        OnLobbyStart = null;
        _lobbyState = LobbyState.None;
    }
    #endregion

    #region Helpers
    public static Bounds CalculateBounds(List<GameObject> objects)
    {
        Bounds bounds = default;
        bool initialized = false;

        foreach (GameObject go in objects)
        {
            if (go == null)
                continue;

            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                if (!initialized)
                {
                    bounds = r.bounds;
                    initialized = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }
        }

        return bounds;
    }
    #endregion
}

public enum LobbyState
{
    None = -1,
    Ready,
    Start,
}
