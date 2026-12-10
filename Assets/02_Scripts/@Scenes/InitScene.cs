using System.Threading;
using UnityEngine;
using Object = UnityEngine.Object;

public class InitScene : BaseScene
{
    [SerializeField] string _preloadLabel = Define.DEFAULT_PRELOAD_LABEL;
    [SerializeField] Define.Scene _nextScene = Define.Scene.Lobby;

    protected override bool Init()
    {
        if (!base.Init())
            return false;

        SceneType = Define.Scene.Init;
        return true;
    }

    public override async Awaitable EnterScene(CancellationToken token)
    {
        _ = Managers.Instance;

        int loadedCount = await Managers.Resource.LoadAllAwaitable<Object>(_preloadLabel);
        if (loadedCount == 0)
            Debug.LogWarning($"[InitScene] Addressables label '{_preloadLabel}' returned 0 assets. Run 'Tools > AXEND > 1. Build All' in Unity Editor.");

        Managers.Data.Init();
        token.ThrowIfCancellationRequested();

        Managers.Scene.LoadScene(_nextScene);
    }
}
