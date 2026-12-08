using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public class SceneManagerEx
{
    public BaseScene CurrentScene
    {
        get { return Object.FindAnyObjectByType<BaseScene>(); }
    }

    public void LoadScene(Define.Scene type)
    {
        Managers.Clear();
        SceneManager.LoadScene(GetSceneName(type));
    }

    public void LoadSceneAsync(Define.Scene type, Action<float> onProgress = null, Action onComplete = null)
    {
        if (Managers.Instance == null)
            return;

        Managers.Instance.StartCoroutine(CoLoadSceneAsync(type, onProgress, onComplete));
    }

    IEnumerator CoLoadSceneAsync(Define.Scene type, Action<float> onProgress, Action onComplete)
    {
        Managers.Clear();

        AsyncOperation asyncOp = SceneManager.LoadSceneAsync(GetSceneName(type));
        if (asyncOp == null)
        {
            onComplete?.Invoke();
            yield break;
        }

        while (!asyncOp.isDone)
        {
            onProgress?.Invoke(asyncOp.progress);
            yield return null;
        }

        onProgress?.Invoke(1.0f);
        onComplete?.Invoke();
    }

    public string GetSceneName(Define.Scene type)
    {
        return Enum.GetName(typeof(Define.Scene), type);
    }

    public void Clear()
    {
        CurrentScene?.Clear();
    }
}
