using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using Object = UnityEngine.Object;

public class ResourceManager : Singleton<ResourceManager>
{
    readonly Dictionary<string, Object> _resources = new Dictionary<string, Object>();
    readonly Dictionary<string, AsyncOperationHandle> _handles = new Dictionary<string, AsyncOperationHandle>();
    readonly Dictionary<string, List<Action<Object>>> _pendingCallbacks = new Dictionary<string, List<Action<Object>>>();

    public T Load<T>(string key) where T : Object
    {
        if (string.IsNullOrEmpty(key))
            return null;

        if (_resources.TryGetValue(key, out Object resource))
        {
            if (resource is T typed)
                return typed;

            if (typeof(T) == typeof(Sprite) && resource is Texture2D tex)
            {
                Sprite runtimeSprite = Sprite.Create(
                    tex,
                    new Rect(0f, 0f, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
                runtimeSprite.name = tex.name;
                _resources[key] = runtimeSprite;
                return runtimeSprite as T;
            }
        }

        return null;
    }

    public GameObject Instantiate(string key, Transform parent = null, bool pooling = false)
    {
        GameObject prefab = Load<GameObject>(key);
        if (prefab == null)
        {
            Debug.LogError($"[ResourceManager] Failed to load prefab from Addressables cache: {key}");
            return null;
        }

        if (Application.isPlaying && pooling && Managers.Pool != null)
            return Managers.Pool.Pop(prefab, parent);

        GameObject instance = Object.Instantiate(prefab, parent);
        instance.name = prefab.name;
        return instance;
    }

    public GameObject Instantiate(string key, Vector3 position, Quaternion rotation, Transform parent = null, bool pooling = false)
    {
        GameObject instance = Instantiate(key, parent, pooling);
        if (instance == null)
            return null;

        instance.transform.SetPositionAndRotation(position, rotation);
        return instance;
    }

    public void Destroy(GameObject go)
    {
        if (go == null)
            return;

        if (Application.isPlaying && Managers.Pool != null && Managers.Pool.Push(go))
            return;

        if (Application.isPlaying)
            Object.Destroy(go);
        else
            Object.DestroyImmediate(go);
    }

#if UNITY_EDITOR
    public void RegisterAssetForEditorTest(string key, Object asset)
    {
        if (!string.IsNullOrEmpty(key) && asset != null)
            _resources[key] = asset;
    }
#endif

    #region Addressables Async Load
    public void LoadAsync<T>(string key, Action<T> callback = null) where T : Object
    {
        if (string.IsNullOrEmpty(key))
        {
            callback?.Invoke(null);
            return;
        }

        if (_resources.ContainsKey(key))
        {
            callback?.Invoke(Load<T>(key));
            return;
        }

        if (_pendingCallbacks.TryGetValue(key, out List<Action<Object>> pending))
        {
            if (callback != null)
                pending.Add(obj => callback.Invoke(obj as T));
            return;
        }

        List<Action<Object>> callbacks = new List<Action<Object>>();
        if (callback != null)
            callbacks.Add(obj => callback.Invoke(obj as T));
        _pendingCallbacks[key] = callbacks;

        AsyncOperationHandle<T> asyncOperation = Addressables.LoadAssetAsync<T>(key);
        asyncOperation.Completed += op =>
        {
            _pendingCallbacks.TryGetValue(key, out List<Action<Object>> waitingCallbacks);
            _pendingCallbacks.Remove(key);

            if (op.Status == AsyncOperationStatus.Succeeded && op.Result != null)
            {
                _resources[key] = op.Result;
                _handles[key] = op;

                if (waitingCallbacks != null)
                {
                    for (int i = 0; i < waitingCallbacks.Count; i++)
                        waitingCallbacks[i]?.Invoke(op.Result);
                }
            }
            else
            {
                Debug.LogError($"[ResourceManager] Addressables LoadAsync failed for key: {key}");
                if (op.IsValid())
                    Addressables.Release(op);

                if (waitingCallbacks != null)
                {
                    for (int i = 0; i < waitingCallbacks.Count; i++)
                        waitingCallbacks[i]?.Invoke(null);
                }
            }
        };
    }

    public void LoadAllAsync<T>(string label, Action<string, int, int> callback) where T : Object
    {
        if (string.IsNullOrEmpty(label))
        {
            callback?.Invoke(string.Empty, 0, 0);
            return;
        }

        AsyncOperationHandle<IList<IResourceLocation>> locationHandle = Addressables.LoadResourceLocationsAsync(label, typeof(T));
        locationHandle.Completed += op =>
        {
            if (op.Status != AsyncOperationStatus.Succeeded || op.Result == null || op.Result.Count == 0)
            {
                if (op.IsValid())
                    Addressables.Release(op);

                callback?.Invoke(string.Empty, 0, 0);
                return;
            }

            List<string> uniqueKeys = new List<string>();
            HashSet<string> seenKeys = new HashSet<string>();

            for (int i = 0; i < op.Result.Count; i++)
            {
                string primaryKey = op.Result[i].PrimaryKey;
                if (!string.IsNullOrEmpty(primaryKey) && seenKeys.Add(primaryKey))
                    uniqueKeys.Add(primaryKey);
            }

            if (op.IsValid())
                Addressables.Release(op);

            int totalCount = uniqueKeys.Count;
            if (totalCount == 0)
            {
                callback?.Invoke(string.Empty, 0, 0);
                return;
            }

            int loadCount = 0;
            for (int i = 0; i < totalCount; i++)
            {
                string primaryKey = uniqueKeys[i];
                if (typeof(T) == typeof(Object) && primaryKey.EndsWith(".sprite", StringComparison.OrdinalIgnoreCase))
                {
                    LoadAsync<Sprite>(primaryKey, sprite =>
                    {
                        loadCount++;
                        callback?.Invoke(primaryKey, loadCount, totalCount);
                    });
                }
                else
                {
                    LoadAsync<T>(primaryKey, obj =>
                    {
                        loadCount++;
                        callback?.Invoke(primaryKey, loadCount, totalCount);
                    });
                }
            }
        };
    }

    public Awaitable<int> LoadAllAwaitable<T>(string label, Action<string, int, int> onProgress = null) where T : Object
    {
        AwaitableCompletionSource<int> tcs = new AwaitableCompletionSource<int>();
        LoadAllAsync<T>(label, (key, count, totalCount) =>
        {
            onProgress?.Invoke(key, count, totalCount);
            if (totalCount == 0 || count >= totalCount)
                tcs.TrySetResult(totalCount);
        });
        return tcs.Awaitable;
    }

    public async Awaitable<List<T>> LoadAssetsByLabelAsync<T>(string label, CancellationToken token = default) where T : Object
    {
        List<T> results = new List<T>();
        if (string.IsNullOrEmpty(label))
            return results;

        AsyncOperationHandle<IList<IResourceLocation>> locationHandle = Addressables.LoadResourceLocationsAsync(label, typeof(T));
        while (!locationHandle.IsDone)
        {
            token.ThrowIfCancellationRequested();
            await Awaitable.NextFrameAsync(token);
        }

        if (locationHandle.Status != AsyncOperationStatus.Succeeded || locationHandle.Result == null || locationHandle.Result.Count == 0)
        {
            if (locationHandle.IsValid())
                Addressables.Release(locationHandle);
            return results;
        }

        List<string> uniqueKeys = new List<string>();
        HashSet<string> seenKeys = new HashSet<string>();
        for (int i = 0; i < locationHandle.Result.Count; i++)
        {
            string primaryKey = locationHandle.Result[i].PrimaryKey;
            if (!string.IsNullOrEmpty(primaryKey) && seenKeys.Add(primaryKey))
                uniqueKeys.Add(primaryKey);
        }

        if (locationHandle.IsValid())
            Addressables.Release(locationHandle);

        for (int i = 0; i < uniqueKeys.Count; i++)
        {
            token.ThrowIfCancellationRequested();
            AwaitableCompletionSource<T> itemTcs = new AwaitableCompletionSource<T>();
            LoadAsync<T>(uniqueKeys[i], loaded => itemTcs.TrySetResult(loaded));
            T asset = await itemTcs.Awaitable;
            if (asset != null)
                results.Add(asset);
        }

        return results;
    }

    public void Release(string key)
    {
        if (string.IsNullOrEmpty(key))
            return;

        _resources.Remove(key);
        _pendingCallbacks.Remove(key);

        if (_handles.TryGetValue(key, out AsyncOperationHandle handle))
        {
            _handles.Remove(key);
            if (handle.IsValid())
                Addressables.Release(handle);
        }
    }

    public void Clear()
    {
        foreach (AsyncOperationHandle handle in _handles.Values)
        {
            if (handle.IsValid())
                Addressables.Release(handle);
        }

        _handles.Clear();
        _resources.Clear();
        _pendingCallbacks.Clear();
    }
    #endregion
}
