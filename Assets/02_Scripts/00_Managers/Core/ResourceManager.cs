using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using Object = UnityEngine.Object;

public class ResourceManager
{
    readonly Dictionary<string, Object> _resources = new Dictionary<string, Object>();
    readonly Dictionary<string, AsyncOperationHandle> _handles = new Dictionary<string, AsyncOperationHandle>();
    readonly Dictionary<string, List<Action<Object>>> _pendingCallbacks = new Dictionary<string, List<Action<Object>>>();

    public T Load<T>(string key) where T : Object
    {
        if (string.IsNullOrEmpty(key))
            return null;

        if (_resources.TryGetValue(key, out Object resource))
            return resource as T;

        return null;
    }

    public GameObject Instantiate(string key, Transform parent = null, bool pooling = false)
    {
        GameObject prefab = Load<GameObject>(key);
        if (prefab == null)
        {
            Debug.LogError($"[ResourceManager] Failed to load prefab: {key}");
            return null;
        }

        if (pooling && Managers.Pool != null)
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

        if (Managers.Pool != null && Managers.Pool.Push(go))
            return;

        Object.Destroy(go);
    }

    #region Addressables Async Load
    public void LoadAsync<T>(string key, Action<T> callback = null) where T : Object
    {
        if (string.IsNullOrEmpty(key))
        {
            callback?.Invoke(null);
            return;
        }

        if (_resources.TryGetValue(key, out Object cached))
        {
            callback?.Invoke(cached as T);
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

        string loadKey = key;
        if (key.Contains(".sprite"))
            loadKey = $"{key}[{key.Replace(".sprite", "")}]";

        AsyncOperationHandle<T> asyncOperation = Addressables.LoadAssetAsync<T>(loadKey);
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
                Debug.LogError($"[ResourceManager] Addressables LoadAsync failed for key: {key} ({loadKey})");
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
                LoadAsync<T>(primaryKey, obj =>
                {
                    loadCount++;
                    callback?.Invoke(primaryKey, loadCount, totalCount);
                });
            }
        };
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
