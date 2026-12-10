using System;
using System.Collections;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public class SceneManagerEx : Singleton<SceneManagerEx>
{
    BaseScene _currentScene;

    public BaseScene CurrentScene => _currentScene != null ? _currentScene : Object.FindAnyObjectByType<BaseScene>();
    public Define.Scene NextScene { get; private set; } = Define.Scene.Lobby;
    public bool IsTransitioning { get; private set; }

    public void RegisterCurrentScene(BaseScene scene)
    {
        if (scene != null)
            _currentScene = scene;
    }

    public void UnregisterCurrentScene(BaseScene scene)
    {
        if (_currentScene == scene)
            _currentScene = null;
    }

    public void LoadScene(Define.Scene type)
    {
        IsTransitioning = true;
        Managers.Clear();
        SceneManager.LoadScene(GetSceneName(type));
        IsTransitioning = false;
    }

    public void LoadSceneWithLoading(Define.Scene targetScene)
    {
        NextScene = targetScene;
        IsTransitioning = true;
        Managers.Clear();
        SceneManager.LoadScene(GetSceneName(Define.Scene.Loading));
        IsTransitioning = false;
    }

    public async Awaitable ChangeSceneAsync(Define.Scene targetScene, bool viaLoadingScene = true, CancellationToken token = default)
    {
        IsTransitioning = true;
        try
        {
            Managers.Clear();
            string sceneName;
            if (viaLoadingScene && targetScene != Define.Scene.Loading)
            {
                NextScene = targetScene;
                sceneName = GetSceneName(Define.Scene.Loading);
            }
            else
            {
                sceneName = GetSceneName(targetScene);
            }

            AsyncOperation asyncOp = SceneManager.LoadSceneAsync(sceneName);
            if (asyncOp != null)
                await Awaitable.FromAsyncOperation(asyncOp, token);
        }
        finally
        {
            IsTransitioning = false;
        }
    }

    public void LoadSceneAsync(Define.Scene type, Action<float> onProgress = null, Action onComplete = null)
    {
        if (Managers.Instance == null)
            return;

        Managers.Instance.StartCoroutine(CoLoadSceneAsync(type, onProgress, onComplete));
    }

    IEnumerator CoLoadSceneAsync(Define.Scene type, Action<float> onProgress, Action onComplete)
    {
        IsTransitioning = true;
        Managers.Clear();

        AsyncOperation asyncOp = SceneManager.LoadSceneAsync(GetSceneName(type));
        if (asyncOp == null)
        {
            IsTransitioning = false;
            onComplete?.Invoke();
            yield break;
        }

        while (!asyncOp.isDone)
        {
            onProgress?.Invoke(asyncOp.progress);
            yield return null;
        }

        IsTransitioning = false;
        onProgress?.Invoke(1.0f);
        onComplete?.Invoke();
    }

    public string GetSceneName(Define.Scene type)
    {
        switch (type)
        {
            case Define.Scene.Init:
                return "InitScene";
            case Define.Scene.Title:
            case Define.Scene.Lobby:
                return "LobbyScene";
            case Define.Scene.Loading:
                return "LoadingScene";
            case Define.Scene.Game:
                return "GameScene";
            case Define.Scene.Test:
                return "TestScene";
            default:
                return Enum.GetName(typeof(Define.Scene), type);
        }
    }

    public void Clear()
    {
        CurrentScene?.Clear();
    }
}
