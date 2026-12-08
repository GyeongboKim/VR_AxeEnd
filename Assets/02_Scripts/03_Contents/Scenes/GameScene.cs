using System;
using UnityEngine;
using Object = UnityEngine.Object;

public class GameScene : BaseScene
{
    [SerializeField] bool _autoStartRunOnLoad = true;
    [SerializeField] string _preloadLabel = Define.DEFAULT_PRELOAD_LABEL;

    public event Action OnPreloadCompleted;

    protected override bool Init()
    {
        if (!base.Init())
            return false;

        SceneType = Define.Scene.Game;
        return true;
    }

    void Start()
    {
        Managers.Resource.LoadAllAsync<Object>(_preloadLabel, (key, count, totalCount) =>
        {
            if (count >= totalCount)
                OnAssetsLoaded();
        });
    }

    void OnAssetsLoaded()
    {
        Managers.Data.Init();

        VRPlayerRig rig = Object.FindAnyObjectByType<VRPlayerRig>();
        if (rig != null)
            Managers.Object.RegisterPlayerRig(rig);

        OnPreloadCompleted?.Invoke();

        if (_autoStartRunOnLoad)
            Managers.Game.StartNewRun();
    }

    public override void Clear()
    {
        OnPreloadCompleted = null;
    }
}
