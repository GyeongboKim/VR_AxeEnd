using UnityEngine;

public class Managers : SingletonWithMono<Managers>
{
    public static bool IsQuitting => IsApplicationQuitting();

    #region Contents
    public static GameManagerEx Game
    {
        get
        {
            EnsureMonoDriver();
            return GameManagerEx.Instance;
        }
    }

    public static ObjectManager Object
    {
        get
        {
            EnsureMonoDriver();
            return ObjectManager.Instance;
        }
    }

    public static PoolManager Pool
    {
        get
        {
            EnsureMonoDriver();
            return PoolManager.Instance;
        }
    }
    #endregion

    #region Core
    public static DataManager Data
    {
        get
        {
            EnsureMonoDriver();
            return DataManager.Instance;
        }
    }

    public static ResourceManager Resource
    {
        get
        {
            EnsureMonoDriver();
            return ResourceManager.Instance;
        }
    }

    public static SceneManagerEx Scene
    {
        get
        {
            EnsureMonoDriver();
            return SceneManagerEx.Instance;
        }
    }

    public static SoundManager Sound
    {
        get
        {
            EnsureMonoDriver();
            return SoundManager.Instance;
        }
    }

    public static UIManager UI
    {
        get
        {
            EnsureMonoDriver();
            return UIManager.Instance;
        }
    }
    #endregion

    static void EnsureMonoDriver()
    {
        if (Application.isPlaying && !IsQuitting && !IsInited())
            _ = Instance;
    }

    protected override void Awake()
    {
        base.Awake();
        if (Instance == this)
        {
            gameObject.name = "@Managers";
            SoundManager.Instance?.Init();
            PoolManager.Instance?.Init();
        }
    }

    void Update()
    {
        if (GameScene.ShouldUpdateGameLoop)
            GameManagerEx.Instance?.OnUpdate(Time.deltaTime);
    }

    public static void Clear()
    {
        if (IsQuitting)
            return;

        SoundManager.Instance?.Clear();
        SceneManagerEx.Instance?.Clear();
        UIManager.Instance?.Clear();
        ObjectManager.Instance?.Clear();
        PoolManager.Instance?.Clear();
    }
}
