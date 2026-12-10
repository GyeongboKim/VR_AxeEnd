using System;
using System.Threading;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using Object = UnityEngine.Object;

public abstract class BaseScene : MonoBehaviour
{
    public Define.Scene SceneType { get; protected set; } = Define.Scene.Unknown;

    bool _init = false;
    bool _exited = false;

    protected virtual void Awake()
    {
        Init();
    }

    protected virtual bool Init()
    {
        if (_init)
            return false;

        _init = true;
        _exited = false;

        Managers.Scene?.RegisterCurrentScene(this);

        EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject go = new GameObject { name = "@EventSystem" };
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        return true;
    }

    async void Start()
    {
        try
        {
            await EnterScene(destroyCancellationToken);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            Debug.LogError($"[{GetType().Name}] EnterScene failed: {ex}");
        }
    }

    public virtual async Awaitable EnterScene(CancellationToken token)
    {
        await Awaitable.NextFrameAsync(token);
    }

    public virtual void ExitScene()
    {
    }

    public virtual void Clear()
    {
        if (_exited)
            return;

        _exited = true;
        ExitScene();
    }

    protected virtual void OnDestroy()
    {
        Clear();
        Managers.Scene?.UnregisterCurrentScene(this);
    }
}
