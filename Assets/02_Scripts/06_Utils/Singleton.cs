using UnityEngine;
using UnityEngine.SceneManagement;

public static class SingletonLifecycle
{
    public static bool IsApplicationQuitting { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlayModeStart()
    {
        IsApplicationQuitting = false;
    }
}

/// <summary>
/// 전역적으로 접근할 수 있는 일반 싱글톤 클래스
/// </summary>
public abstract class Singleton<T> where T : class, new()
{
    protected static T _instance;

    private static readonly object _lock = new object();

    public static T Instance
    {
        get
        {
            if (SingletonLifecycle.IsApplicationQuitting)
            {
                Debug.LogWarning($"[Singleton] '{typeof(T)}' 인스턴스가 애플리케이션 종료 시 이미 파괴되었습니다. null을 반환합니다.");
                return null;
            }

            lock (_lock)
            {
                return _instance ??= new T();
            }
        }
    }

    public static bool IsCreatedInstance() => _instance != null;
    public static void ResetInstance()
    {
        lock (_lock)
        {
            _instance = null;
        }
    }
    public static void OnApplicationQuit() => SingletonLifecycle.IsApplicationQuitting = true;
}

/// <summary>
/// 전역적으로 접근할 수 있는 MonoBehaviour 싱글톤 클래스
/// </summary>
public class SingletonWithMono<T> : MonoBehaviour where T : MonoBehaviour
{
    private static T _instance;
    private static readonly object _lock = new object();

    public static T Instance
    {
        get
        {
            if (SingletonLifecycle.IsApplicationQuitting)
                return null;

            lock (_lock)
            {
                if (_instance == null)
                {
                    _instance = FindInstanceInScene();

                    if (_instance == null)
                    {
                        GameObject singletonObject = new GameObject($"{typeof(T)} (Singleton)");
                        _instance = singletonObject.AddComponent<T>();
                    }

                    if (Application.isPlaying)
                        DontDestroyOnLoad(_instance.gameObject);
                }

                return _instance;
            }
        }
    }

    private static T FindInstanceInScene()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.IsValid() && activeScene.isLoaded)
        {
            foreach (GameObject rootObj in activeScene.GetRootGameObjects())
            {
                T instance = rootObj.GetComponentInChildren<T>(true);
                if (instance != null)
                    return instance;
            }
        }

        return Object.FindAnyObjectByType<T>();
    }

    protected virtual void Awake()
    {
        if (Application.isPlaying)
            SingletonLifecycle.IsApplicationQuitting = false;

        if (_instance == null)
        {
            _instance = this as T;
            if (Application.isPlaying)
                DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this)
        {
            if (Application.isPlaying)
                Destroy(gameObject);
            else
                DestroyImmediate(gameObject);
        }
    }

    protected virtual void OnApplicationQuit()
    {
        SingletonLifecycle.IsApplicationQuitting = true;
    }

    protected virtual void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    public static bool IsInited() => _instance != null;
    public static bool IsApplicationQuitting() => SingletonLifecycle.IsApplicationQuitting;
}

/// <summary>
/// 씬 내에서 유지되는 싱글톤 클래스입니다.
/// 씬이 전환되면 파괴되는 싱글톤임.
/// </summary>
public class SingletonWithScene<T> : MonoBehaviour where T : MonoBehaviour
{
    public static T Instance { get; private set; }

    protected virtual void Awake()
    {
        if (Instance != null && Instance != this)
        {
            if (Application.isPlaying)
                Destroy(gameObject);
            else
                DestroyImmediate(gameObject);
            return;
        }

        Instance = this as T;
    }

    protected virtual void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}

/// <summary>
/// 전역적으로 접근할 수 있는 ScriptableObject 싱글톤 클래스
/// </summary>
public class ScriptableObjectSingleton<T> : ScriptableObject where T : ScriptableObject
{
    private static T _instance;

    public static T Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = Resources.Load($"ConfigData/{typeof(T).Name}") as T;
                if (_instance == null)
                    _instance = CreateInstance<T>();
            }

            return _instance;
        }
    }
}
