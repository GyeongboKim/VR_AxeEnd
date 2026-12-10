using System;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public class LoadingScene : BaseScene
{
    [SerializeField] string _preloadLabel = Define.DEFAULT_PRELOAD_LABEL;
    [SerializeField] float _minimumDisplaySeconds = 0.15f;

    public float Progress { get; private set; }
    public string StatusText { get; private set; } = string.Empty;
    public UI_LoadingScene Hud { get; private set; }

    public event Action<float, string> OnProgressUpdated;

    protected override bool Init()
    {
        if (!base.Init())
            return false;

        SceneType = Define.Scene.Loading;
        return true;
    }

    public override async Awaitable EnterScene(CancellationToken token)
    {
        Define.Scene targetScene = Managers.Scene != null &&
                                   Managers.Scene.NextScene != Define.Scene.Unknown &&
                                   Managers.Scene.NextScene != Define.Scene.Loading
            ? Managers.Scene.NextScene
            : Define.Scene.Game;

        VRPlayerRig rig = Object.FindAnyObjectByType<VRPlayerRig>();
        if (rig != null)
            Managers.Object.RegisterPlayerRig(rig);

        EnsureLoadingHud();
        ReportProgress(0.05f, "리소스 불러오는 중...");

        await Managers.Resource.LoadAllAwaitable<Object>(_preloadLabel, (key, count, total) =>
        {
            float ratio = total > 0 ? (float)count / total : 1f;
            ReportProgress(0.05f + ratio * 0.45f, $"에셋 로딩 중 ({count}/{total})...");
        });

        Managers.Data.Init();
        EnsureLoadingHud();
        token.ThrowIfCancellationRequested();

        string targetSceneName = Managers.Scene.GetSceneName(targetScene);
        ReportProgress(0.5f, $"{targetSceneName} 준비 중...");

        AsyncOperation op = SceneManager.LoadSceneAsync(targetSceneName);
        if (op == null)
        {
            Debug.LogError($"[LoadingScene] Failed to start async load for scene: {targetSceneName}");
            return;
        }

        op.allowSceneActivation = false;

        while (op.progress < 0.9f)
        {
            token.ThrowIfCancellationRequested();
            float sceneProgress = Mathf.Clamp01(op.progress / 0.9f);
            ReportProgress(0.5f + sceneProgress * 0.48f, "스테이지 입장 중...");
            await Awaitable.NextFrameAsync(token);
        }

        ReportProgress(1.0f, "준비 완료!");
        if (_minimumDisplaySeconds > 0f)
            await Awaitable.WaitForSecondsAsync(_minimumDisplaySeconds, token);

        op.allowSceneActivation = true;
    }

    public override void ExitScene()
    {
        OnProgressUpdated = null;
        Hud = null;
        Progress = 0f;
        StatusText = string.Empty;
    }

    void EnsureLoadingHud()
    {
        if (Hud != null)
            return;

        Hud = Object.FindAnyObjectByType<UI_LoadingScene>();
        if (Hud == null && Managers.Resource != null && Managers.Resource.Load<GameObject>("UI_LoadingScene.prefab") != null)
            Hud = Managers.UI.ShowSceneUI<UI_LoadingScene>();
    }

    void ReportProgress(float progress, string status)
    {
        Progress = Mathf.Clamp01(progress);
        StatusText = status ?? string.Empty;
        OnProgressUpdated?.Invoke(Progress, StatusText);
    }
}
