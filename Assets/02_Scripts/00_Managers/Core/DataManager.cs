using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

public interface ILoader<Key, Value>
{
    Dictionary<Key, Value> MakeDict();
}

public class DataManager : Singleton<DataManager>
{
    public Dictionary<int, Data.StageData> StageDict { get; private set; } = new Dictionary<int, Data.StageData>();
    public Dictionary<int, Data.TargetZoneConfigData> TargetZoneDict { get; private set; } = new Dictionary<int, Data.TargetZoneConfigData>();
    public Dictionary<Define.AxeType, Data.AxeData> AxeDict { get; private set; } = new Dictionary<Define.AxeType, Data.AxeData>();
    public Dictionary<int, Data.UpgradeCardData> UpgradeCardDict { get; private set; } = new Dictionary<int, Data.UpgradeCardData>();
    public Dictionary<Define.BossType, Data.BossData> BossDict { get; private set; } = new Dictionary<Define.BossType, Data.BossData>();

    public bool IsInitialized { get; private set; }

    public void Init(bool forceReload = false)
    {
        if (IsInitialized && !forceReload)
            return;

        StageDict = LoadOrDefault<Data.StageDataLoader, int, Data.StageData>(Define.DATA_STAGE_JSON, DataDefaults.CreateDefaultStages);
        TargetZoneDict = LoadOrDefault<Data.TargetZoneConfigDataLoader, int, Data.TargetZoneConfigData>(Define.DATA_TARGET_ZONE_JSON, DataDefaults.CreateDefaultTargetZones);
        AxeDict = LoadOrDefault<Data.AxeDataLoader, Define.AxeType, Data.AxeData>(Define.DATA_AXE_JSON, DataDefaults.CreateDefaultAxes);
        UpgradeCardDict = LoadOrDefault<Data.UpgradeCardDataLoader, int, Data.UpgradeCardData>(Define.DATA_UPGRADE_CARD_JSON, DataDefaults.CreateDefaultUpgradeCards);
        BossDict = LoadOrDefault<Data.BossDataLoader, Define.BossType, Data.BossData>(Define.DATA_BOSS_JSON, DataDefaults.CreateDefaultBosses);

        IsInitialized = true;
    }

    Dictionary<Key, Value> LoadOrDefault<Loader, Key, Value>(
        string key,
        Func<Dictionary<Key, Value>> fallbackFactory)
        where Loader : class, ILoader<Key, Value>
    {
        if (TryLoadJson<Loader, Key, Value>(key, out Dictionary<Key, Value> dict))
            return dict;

        return fallbackFactory != null ? fallbackFactory() : new Dictionary<Key, Value>();
    }

    bool TryLoadJson<Loader, Key, Value>(string key, out Dictionary<Key, Value> dict) where Loader : class, ILoader<Key, Value>
    {
        dict = null;

        TextAsset textAsset = Managers.Resource != null ? Managers.Resource.Load<TextAsset>(key) : null;
        if (textAsset == null)
        {
            Debug.LogWarning($"[DataManager] '{key}' not found in ResourceManager cache; falling back to built-in defaults.");
            return false;
        }

        try
        {
            Loader loader = JsonConvert.DeserializeObject<Loader>(textAsset.text);
            if (loader == null)
            {
                Debug.LogWarning($"[DataManager] Deserialized null for '{key}'; falling back to built-in defaults.");
                return false;
            }

            dict = loader.MakeDict();
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DataManager] Failed to parse '{key}': {ex.Message}");
            return false;
        }
    }
}
