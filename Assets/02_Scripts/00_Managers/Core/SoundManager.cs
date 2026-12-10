using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

public class SoundManager : Singleton<SoundManager>
{
    const int SPATIAL_POOL_SIZE = 8;
    const string PREFS_BGM_VOLUME = "AXEND_BgmVolume";
    const string PREFS_SFX_VOLUME = "AXEND_EffectVolume";

    readonly AudioSource[] _audioSources = new AudioSource[(int)Define.Sound.MaxCount];
    readonly List<AudioSource> _spatialSources = new List<AudioSource>();
    readonly Dictionary<string, AudioClip> _audioClips = new Dictionary<string, AudioClip>();

    GameObject _soundRoot;
    int _spatialCursor = 0;

    public float BgmVolume { get; private set; } = 1.0f;
    public float EffectVolume { get; private set; } = 1.0f;

    public void Init()
    {
        if (_soundRoot != null)
            return;

        BgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PREFS_BGM_VOLUME, 0.8f));
        EffectVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PREFS_SFX_VOLUME, 0.8f));

        _soundRoot = GameObject.Find("@Sound");
        if (_soundRoot == null)
            _soundRoot = new GameObject { name = "@Sound" };

        if (Application.isPlaying)
            Object.DontDestroyOnLoad(_soundRoot);

        string[] soundNames = System.Enum.GetNames(typeof(Define.Sound));
        for (int i = 0; i < soundNames.Length - 1; i++)
        {
            if (i == (int)Define.Sound.SpatialEffect)
                continue;

            GameObject go = new GameObject { name = soundNames[i] };
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            go.transform.SetParent(_soundRoot.transform);
            _audioSources[i] = source;
        }

        if (_audioSources[(int)Define.Sound.Bgm] != null)
        {
            _audioSources[(int)Define.Sound.Bgm].loop = true;
            _audioSources[(int)Define.Sound.Bgm].volume = BgmVolume;
        }

        _spatialSources.Clear();
        for (int i = 0; i < SPATIAL_POOL_SIZE; i++)
        {
            GameObject spatialGo = new GameObject { name = $"SpatialEffect_{i}" };
            spatialGo.transform.SetParent(_soundRoot.transform);

            AudioSource spatialSource = spatialGo.AddComponent<AudioSource>();
            spatialSource.playOnAwake = false;
            spatialSource.spatialBlend = 1.0f;
            spatialSource.rolloffMode = AudioRolloffMode.Logarithmic;
            spatialSource.minDistance = 1.0f;
            spatialSource.maxDistance = 20.0f;

            _spatialSources.Add(spatialSource);
        }
    }

    public void Play(string key, Define.Sound type = Define.Sound.Effect, float pitch = 1.0f, float volume = 1.0f)
    {
        AudioClip clip = GetOrLoadAudioClip(key);
        if (clip != null)
            Play(clip, type, pitch, volume);
    }

    public void Play(AudioClip clip, Define.Sound type = Define.Sound.Effect, float pitch = 1.0f, float volume = 1.0f)
    {
        if (clip == null)
            return;

        if (_soundRoot == null)
            Init();

        if (type == Define.Sound.Bgm)
        {
            AudioSource bgmSource = _audioSources[(int)Define.Sound.Bgm];
            if (bgmSource == null)
                return;

            if (bgmSource.isPlaying)
                bgmSource.Stop();

            bgmSource.clip = clip;
            bgmSource.pitch = pitch;
            bgmSource.volume = Mathf.Clamp01(volume * BgmVolume);
            bgmSource.Play();
        }
        else if (type == Define.Sound.Effect)
        {
            AudioSource effectSource = _audioSources[(int)Define.Sound.Effect];
            if (effectSource == null)
                return;

            effectSource.pitch = pitch;
            effectSource.PlayOneShot(clip, Mathf.Clamp01(volume * EffectVolume));
        }
        else if (type == Define.Sound.SpatialEffect)
        {
            Vector3 listenerPos = Vector3.zero;
            if (Managers.Object != null && Managers.Object.PlayerRig != null && Managers.Object.PlayerRig.HeadTransform != null)
                listenerPos = Managers.Object.PlayerRig.HeadTransform.position;
            else if (Camera.main != null)
                listenerPos = Camera.main.transform.position;

            Play3D(clip, listenerPos, pitch, volume);
        }
    }

    public void Play3D(string key, Vector3 position, float pitch = 1.0f, float volume = 1.0f, float minDistance = 1.0f, float maxDistance = 20.0f)
    {
        AudioClip clip = GetOrLoadAudioClip(key);
        if (clip != null)
            Play3D(clip, position, pitch, volume, minDistance, maxDistance);
    }

    public void Play3D(AudioClip clip, Vector3 position, float pitch = 1.0f, float volume = 1.0f, float minDistance = 1.0f, float maxDistance = 20.0f)
    {
        if (clip == null)
            return;

        if (_soundRoot == null)
            Init();

        AudioSource source = GetAvailableSpatialSource();
        if (source == null)
            return;

        source.transform.position = position;
        source.pitch = pitch;
        source.minDistance = minDistance;
        source.maxDistance = maxDistance;
        source.PlayOneShot(clip, Mathf.Clamp01(volume * EffectVolume));
    }

    public void StopBgm()
    {
        AudioSource bgmSource = _audioSources[(int)Define.Sound.Bgm];
        if (bgmSource != null && bgmSource.isPlaying)
            bgmSource.Stop();
    }

    public void SetVolume(Define.Sound type, float volume)
    {
        float clamped = Mathf.Clamp01(volume);

        if (type == Define.Sound.Bgm)
        {
            BgmVolume = clamped;
            PlayerPrefs.SetFloat(PREFS_BGM_VOLUME, clamped);
            PlayerPrefs.Save();
            if (_audioSources[(int)Define.Sound.Bgm] != null)
                _audioSources[(int)Define.Sound.Bgm].volume = clamped;
        }
        else
        {
            EffectVolume = clamped;
            PlayerPrefs.SetFloat(PREFS_SFX_VOLUME, clamped);
            PlayerPrefs.Save();
            if (_audioSources[(int)Define.Sound.Effect] != null)
                _audioSources[(int)Define.Sound.Effect].volume = clamped;
        }
    }

    public void Clear()
    {
        for (int i = 0; i < _audioSources.Length; i++)
        {
            if (_audioSources[i] == null)
                continue;

            _audioSources[i].clip = null;
            _audioSources[i].Stop();
        }

        for (int i = 0; i < _spatialSources.Count; i++)
        {
            if (_spatialSources[i] == null)
                continue;

            _spatialSources[i].clip = null;
            _spatialSources[i].Stop();
        }

        _audioClips.Clear();
    }

    AudioClip GetOrLoadAudioClip(string key)
    {
        if (string.IsNullOrEmpty(key))
            return null;

        if (_audioClips.TryGetValue(key, out AudioClip cached) && cached != null)
            return cached;

        AudioClip clip = Managers.Resource != null ? Managers.Resource.Load<AudioClip>(key) : null;
        if (clip == null)
        {
            Debug.LogWarning($"[SoundManager] AudioClip not found in ResourceManager cache: {key}");
            return null;
        }

        _audioClips[key] = clip;
        return clip;
    }

    AudioSource GetAvailableSpatialSource()
    {
        if (_spatialSources.Count == 0)
            return null;

        for (int i = 0; i < _spatialSources.Count; i++)
        {
            AudioSource candidate = _spatialSources[i];
            if (candidate != null && !candidate.isPlaying)
                return candidate;
        }

        AudioSource fallback = _spatialSources[_spatialCursor % _spatialSources.Count];
        _spatialCursor = (_spatialCursor + 1) % _spatialSources.Count;
        return fallback;
    }
}
