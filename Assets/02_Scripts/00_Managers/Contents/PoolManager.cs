using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

class Pool
{
    readonly GameObject _prefab;
    readonly IObjectPool<GameObject> _pool;
    readonly HashSet<GameObject> _pooledObjects = new HashSet<GameObject>();
    readonly Transform _managerRoot;

    Transform _root;
    public Transform Root
    {
        get
        {
            if (_root == null)
            {
                GameObject go = new GameObject { name = $"{_prefab.name}_Root" };
                if (_managerRoot != null)
                    go.transform.SetParent(_managerRoot);
                _root = go.transform;
            }
            return _root;
        }
    }

    public Pool(GameObject prefab, Transform managerRoot)
    {
        _prefab = prefab;
        _managerRoot = managerRoot;
        _pool = new ObjectPool<GameObject>(OnCreate, OnGet, OnRelease, OnDestroy, collectionCheck: false);
    }

    public GameObject Pop(Transform parent = null)
    {
        GameObject go = _pool.Get();
        if (go == null)
            return null;

        _pooledObjects.Remove(go);
        go.transform.SetParent(parent != null ? parent : Root, false);

        IPoolable[] poolables = go.GetComponentsInChildren<IPoolable>(true);
        for (int i = 0; i < poolables.Length; i++)
            poolables[i].OnPop();

        return go;
    }

    public bool Push(GameObject go)
    {
        if (go == null)
            return false;

        if (_pooledObjects.Contains(go))
            return true;

        IPoolable[] poolables = go.GetComponentsInChildren<IPoolable>(true);
        for (int i = 0; i < poolables.Length; i++)
            poolables[i].OnPush();

        _pooledObjects.Add(go);
        go.transform.SetParent(Root, false);
        _pool.Release(go);
        return true;
    }

    public void Clear()
    {
        _pool.Clear();
        _pooledObjects.Clear();

        if (_root != null)
        {
            Object.Destroy(_root.gameObject);
            _root = null;
        }
    }

    GameObject OnCreate()
    {
        GameObject go = Object.Instantiate(_prefab, Root);
        go.name = _prefab.name;
        return go;
    }

    void OnGet(GameObject go)
    {
        go.SetActive(true);
    }

    void OnRelease(GameObject go)
    {
        go.SetActive(false);
    }

    void OnDestroy(GameObject go)
    {
        if (go != null)
            Object.Destroy(go);
    }
}

public class PoolManager : Singleton<PoolManager>
{
    readonly Dictionary<string, Pool> _pools = new Dictionary<string, Pool>();
    readonly Dictionary<GameObject, string> _instanceToPoolKey = new Dictionary<GameObject, string>();

    Transform _poolRoot;
    public Transform PoolRoot
    {
        get
        {
            if (_poolRoot == null)
            {
                GameObject go = GameObject.Find("@Pool_Root");
                if (go == null)
                    go = new GameObject { name = "@Pool_Root" };

                if (Application.isPlaying)
                    Object.DontDestroyOnLoad(go);

                _poolRoot = go.transform;
            }
            return _poolRoot;
        }
    }

    public void Init()
    {
        _ = PoolRoot;
    }

    public GameObject Pop(GameObject prefab, Transform parent = null)
    {
        if (prefab == null)
            return null;

        if (!_pools.TryGetValue(prefab.name, out Pool pool))
            pool = CreatePool(prefab);

        GameObject go = pool.Pop(parent);
        if (go != null)
            _instanceToPoolKey[go] = prefab.name;

        return go;
    }

    public bool Push(GameObject go)
    {
        if (go == null)
            return false;

        string key;
        if (!_instanceToPoolKey.TryGetValue(go, out key))
            key = go.name;

        if (!_pools.TryGetValue(key, out Pool pool))
            return false;

        return pool.Push(go);
    }

    public void Clear()
    {
        foreach (Pool pool in _pools.Values)
            pool.Clear();

        _pools.Clear();
        _instanceToPoolKey.Clear();
    }

    Pool CreatePool(GameObject prefab)
    {
        Pool pool = new Pool(prefab, PoolRoot);
        _pools[prefab.name] = pool;
        return pool;
    }
}
