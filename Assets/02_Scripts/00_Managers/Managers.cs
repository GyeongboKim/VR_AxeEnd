using UnityEngine;

public class Managers : MonoBehaviour
{
    static Managers s_instance;
    static bool s_init = false;
    static bool s_isQuitting = false;

    public static bool IsQuitting { get { return s_isQuitting; } }

    #region Contents
    readonly GameManagerEx _game = new GameManagerEx();
    readonly ObjectManager _object = new ObjectManager();
    readonly PoolManager _pool = new PoolManager();

    public static GameManagerEx Game { get { return Instance?._game; } }
    public static ObjectManager Object { get { return Instance?._object; } }
    public static PoolManager Pool { get { return Instance?._pool; } }
    #endregion

    #region Core
    readonly DataManager _data = new DataManager();
    readonly ResourceManager _resource = new ResourceManager();
    readonly SceneManagerEx _scene = new SceneManagerEx();
    readonly SoundManager _sound = new SoundManager();
    readonly UIManager _ui = new UIManager();

    public static DataManager Data { get { return Instance?._data; } }
    public static ResourceManager Resource { get { return Instance?._resource; } }
    public static SceneManagerEx Scene { get { return Instance?._scene; } }
    public static SoundManager Sound { get { return Instance?._sound; } }
    public static UIManager UI { get { return Instance?._ui; } }
    #endregion

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        s_instance = null;
        s_init = false;
        s_isQuitting = false;
    }

    public static Managers Instance
    {
        get
        {
            if (s_isQuitting)
                return null;

            Init();
            return s_instance;
        }
    }

    static void Init()
    {
        if (s_init || s_isQuitting)
            return;

        s_init = true;

        GameObject go = GameObject.Find("@Managers");
        if (go == null)
        {
            go = new GameObject { name = "@Managers" };
            go.AddComponent<Managers>();
        }

        if (Application.isPlaying)
            DontDestroyOnLoad(go);

        s_instance = go.GetComponent<Managers>();
        s_instance._sound.Init();
        s_instance._pool.Init();
    }

    void Awake()
    {
        if (s_instance == null && !s_isQuitting)
        {
            Init();
        }
        else if (s_instance != null && s_instance != this)
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        _game.OnUpdate(Time.deltaTime);
    }

    void OnApplicationQuit()
    {
        s_isQuitting = true;
    }

    public static void Clear()
    {
        if (s_instance == null)
            return;

        s_instance._sound.Clear();
        s_instance._scene.Clear();
        s_instance._ui.Clear();
        s_instance._object.Clear();
        s_instance._pool.Clear();
    }
}
