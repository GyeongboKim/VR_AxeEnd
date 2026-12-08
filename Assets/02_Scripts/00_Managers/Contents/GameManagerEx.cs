using System;
using System.Collections.Generic;
using UnityEngine;

public class GameManagerEx
{
    const string PREFS_BOSS_CLEAR_UNLOCK_COUNT = "AXEND_BossClearUnlockCount";

    public Define.GameState State { get; private set; } = Define.GameState.None;
    public int CurrentRound { get; private set; } = 1;
    public Define.StageType CurrentStageType { get; private set; } = Define.StageType.Normal;
    public Define.BossType CurrentBossType { get; private set; } = Define.BossType.None;
    public Define.BossCommonPattern CurrentCommonPattern { get; private set; } = Define.BossCommonPattern.None;

    public int CurrentScore { get; private set; }
    public int TargetScore { get; private set; }
    public float RemainingTime { get; private set; }
    public float MaxTime { get; private set; }

    public List<Define.AxeType> AxeSlots { get; } = new List<Define.AxeType>();
    public List<Define.AxeType> StorageWeapons { get; } = new List<Define.AxeType>();

    public Define.AxeType CurrentWeaponType { get; private set; } = Define.AxeType.Basic;
    public bool HasActiveWeapon { get; private set; }
    public bool IsUsingStorageWeapon { get; private set; }
    public int ActiveStorageIndex { get; private set; } = -1;

    public int MaxAxeCount => AxeSlots.Count;
    public int RemainingAxes => _stageAxeQueue.Count;
    public int GlassAxeCount => CountAxesOfType(AxeSlots, Define.AxeType.Glass);
    public int RemainingGlassAxes => CountAxesOfType(_stageAxeQueue, Define.AxeType.Glass);
    public bool CanAddAxeSlot => AxeSlots.Count < Define.MAX_AXE_COUNT;
    public bool CanAddStorageWeapon => AxeSlots.Count > 0 && StorageWeapons.Count < Define.MAX_STORAGE_COUNT;

    public int AllAxesBonusCardCount { get; private set; }
    public int AllAxesFlatBonus => AllAxesBonusCardCount * Define.ALL_AXES_BONUS_STEP;

    public TargetZoneRuntimeData[] ZoneSpecs { get; private set; } = new TargetZoneRuntimeData[Define.TARGET_ZONE_COUNT];
    public HashSet<Define.BossRelicType> ActiveRelics { get; } = new HashSet<Define.BossRelicType>();
    public Dictionary<Define.BossRelicType, int> RelicCounts { get; } = new Dictionary<Define.BossRelicType, int>();
    public HashSet<Define.BossRelicType> UnlockedBossRelics { get; } = new HashSet<Define.BossRelicType>();

    public bool MirrorShieldUsed { get; private set; }
    public int MirrorShieldCharges { get; private set; }
    public int RapidThrowComboCount { get; private set; }
    public bool IsBlackoutActive { get; private set; }
    public int TargetPullCountThisStage { get; private set; }
    public bool PendingCopierSelection { get; private set; }

    public event Action<Define.GameState> OnStateChanged;
    public event Action<int, int> OnScoreChanged;
    public event Action<float, float> OnTimeChanged;
    public event Action<int, int> OnAxeCountChanged;
    public event Action<Define.AxeType, bool> OnActiveWeaponChanged;
    public event Action<Define.AxeType> OnAxeTimedOut;
    public event Action<int, Define.StageType, Define.BossType> OnStageStarted;
    public event Action<Define.BossCommonPattern> OnBossPatternAssigned;
    public event Action<bool> OnBlackoutStateChanged;
    public event Action OnGooseRespawnRequested;
    public event Action<int, Define.StageType, Define.BossType> OnStageCleared;
    public event Action OnGameEnding;
    public event Action<string> OnGameOver;
    public event Action<Define.TargetZone, TargetZoneRuntimeData> OnZoneUpgraded;
    public event Action<Define.BossRelicType> OnRelicAdded;
    public event Action<Define.BossRelicType> OnBossRelicUnlocked;
    public event Action OnInventoryChanged;
    public event Action OnCopierSelectionRequired;

    readonly List<Define.AxeType> _stageAxeQueue = new List<Define.AxeType>();
    readonly HashSet<int> _usedStorageIndicesThisStage = new HashSet<int>();
    readonly Dictionary<Define.TargetZone, Queue<int>> _twinHitsLeft = new Dictionary<Define.TargetZone, Queue<int>>();
    readonly Dictionary<Define.TargetZone, Queue<int>> _twinHitsRight = new Dictionary<Define.TargetZone, Queue<int>>();

    float _lastThrowTime = float.NegativeInfinity;
    float _stageElapsedTime;
    float _blackoutDelay;
    int _inFlightWeaponCount;

    public void StartNewRun()
    {
        if (Managers.Data != null && !Managers.Data.IsInitialized)
            Managers.Data.Init();

        InitializeZoneSpecs();
        RefreshUnlockedBossRelics();

        ActiveRelics.Clear();
        RelicCounts.Clear();
        MirrorShieldUsed = false;
        MirrorShieldCharges = 0;
        RapidThrowComboCount = 0;
        AllAxesBonusCardCount = 0;
        PendingCopierSelection = false;
        _lastThrowTime = float.NegativeInfinity;

        AxeSlots.Clear();
        for (int i = 0; i < Define.DEFAULT_START_AXE_COUNT; i++)
            AxeSlots.Add(Define.AxeType.Basic);

        StorageWeapons.Clear();
        OnInventoryChanged?.Invoke();

        StartStage(1, Define.StageType.Normal, Define.BossType.None, keepCurrentScore: false);
    }

    public void StartStage(int round, Define.StageType stageType, Define.BossType bossType = Define.BossType.None, bool keepCurrentScore = false)
    {
        CurrentRound = Mathf.Clamp(round, 1, Define.TOTAL_ROUNDS);
        CurrentStageType = stageType;

        if (stageType == Define.StageType.Boss && bossType == Define.BossType.None)
            bossType = ChooseBossTypeForRound(CurrentRound);

        CurrentBossType = stageType == Define.StageType.Boss ? bossType : Define.BossType.None;

        Data.StageData stageData = FindStageData(CurrentRound, CurrentStageType, CurrentBossType);
        TargetScore = stageData != null
            ? stageData.targetScore
            : CalculateFallbackTargetScore(CurrentRound, CurrentStageType);

        if (CurrentStageType == Define.StageType.Boss)
        {
            CurrentCommonPattern = (stageData != null && stageData.commonPattern != Define.BossCommonPattern.None)
                ? stageData.commonPattern
                : ChooseRandomCommonPattern();
        }
        else
        {
            CurrentCommonPattern = Define.BossCommonPattern.None;
        }

        if (!keepCurrentScore)
            CurrentScore = 0;

        _stageAxeQueue.Clear();
        _stageAxeQueue.AddRange(AxeSlots);
        _usedStorageIndicesThisStage.Clear();
        ClearTwinHits();

        RapidThrowComboCount = 0;
        _lastThrowTime = float.NegativeInfinity;
        _stageElapsedTime = 0f;
        _inFlightWeaponCount = 0;
        TargetPullCountThisStage = 0;

        IsBlackoutActive = false;
        _blackoutDelay = GetBlackoutDelay(CurrentBossType);
        OnBlackoutStateChanged?.Invoke(false);

        IsUsingStorageWeapon = false;
        ActiveStorageIndex = -1;
        EquipNextQueuedAxe();

        SetState(Define.GameState.Playing);

        OnScoreChanged?.Invoke(CurrentScore, TargetScore);
        OnAxeCountChanged?.Invoke(RemainingAxes, MaxAxeCount);
        OnStageStarted?.Invoke(CurrentRound, CurrentStageType, CurrentBossType);
        OnBossPatternAssigned?.Invoke(CurrentCommonPattern);
    }

    public void OnUpdate(float deltaTime)
    {
        if (State != Define.GameState.Playing)
            return;

        _stageElapsedTime += deltaTime;

        if (CurrentBossType == Define.BossType.Blackout && !IsBlackoutActive && _stageElapsedTime >= _blackoutDelay)
        {
            IsBlackoutActive = true;
            OnBlackoutStateChanged?.Invoke(true);
        }

        if (!HasActiveWeapon)
            return;

        if (RemainingTime <= 0f)
            return;

        RemainingTime = Mathf.Max(0f, RemainingTime - deltaTime);
        OnTimeChanged?.Invoke(RemainingTime, MaxTime);

        if (RemainingTime <= 0f)
            HandleActiveWeaponTimeout();
    }

    public bool CanEquipStorageWeapon(int storageIndex)
    {
        if (State != Define.GameState.Playing)
            return false;

        if (storageIndex < 0 || storageIndex >= StorageWeapons.Count)
            return false;

        if (_usedStorageIndicesThisStage.Contains(storageIndex))
            return false;

        return true;
    }

    public bool EquipStorageWeapon(int storageIndex)
    {
        if (!CanEquipStorageWeapon(storageIndex))
            return false;

        _usedStorageIndicesThisStage.Add(storageIndex);
        IsUsingStorageWeapon = true;
        ActiveStorageIndex = storageIndex;
        CurrentWeaponType = StorageWeapons[storageIndex];
        HasActiveWeapon = true;

        MaxTime = GetWeaponTimeLimit(CurrentWeaponType);
        RemainingTime = MaxTime;

        OnTimeChanged?.Invoke(RemainingTime, MaxTime);
        OnActiveWeaponChanged?.Invoke(CurrentWeaponType, true);
        return true;
    }

    public int CalculateHitScore(
        Define.TargetZone zone,
        Define.AxeType axeType,
        bool hitGoldenSticker = false,
        bool hitTrapSticker = false,
        bool isDualSimultaneousHit = false)
    {
        if (zone == Define.TargetZone.Miss)
            return 0;

        if (IsNoScoreWeapon(axeType))
            return 0;

        TargetZoneRuntimeData zoneSpec = GetZoneSpec(zone);
        TargetZoneRuntimeData centerSpec = GetZoneSpec(Define.TargetZone.Zone1);
        int centerBase = centerSpec != null ? centerSpec.BaseScore : 50;

        float score = zoneSpec != null
            ? zoneSpec.GetEffectiveBaseScore(centerBase) * zoneSpec.ScoreMultiplier
            : 0f;

        if (zone == Define.TargetZone.Zone1 && ActiveRelics.Contains(Define.BossRelicType.PerfectReflector))
        {
            TargetZoneRuntimeData zone2Spec = GetZoneSpec(Define.TargetZone.Zone2);
            if (zone2Spec != null)
                score += zone2Spec.GetEffectiveBaseScore(centerBase) * zone2Spec.ScoreMultiplier;
        }

        if (AllAxesFlatBonus > 0)
            score += AllAxesFlatBonus;

        score *= GetAxeHitMultiplier(axeType);

        if (isDualSimultaneousHit && ActiveRelics.Contains(Define.BossRelicType.NotMyHands))
            score *= Define.DUAL_HIT_MULTIPLIER;

        if (ActiveRelics.Contains(Define.BossRelicType.CrabwalkAcceleration) && RapidThrowComboCount > 0)
        {
            float comboBonus = Mathf.Min(RapidThrowComboCount * Define.CRABWALK_COMBO_STEP, Define.CRABWALK_MAX_COMBO_BONUS);
            score *= (1.0f + comboBonus);
        }

        if (hitGoldenSticker)
            score += Define.GOLDEN_STICKER_SCORE;

        if (hitTrapSticker)
            score += Define.TRAP_STICKER_SCORE;

        return Mathf.RoundToInt(score);
    }

    public void AddScore(int delta)
    {
        if (State != Define.GameState.Playing && State != Define.GameState.StageClear)
            return;

        CurrentScore = Mathf.Max(0, CurrentScore + delta);
        OnScoreChanged?.Invoke(CurrentScore, TargetScore);
    }

    /// <summary>
    /// Twin Boss 1:1 matching settlement: scores only 1:1 matched pairs stuck in the same zone on both targets.
    /// </summary>
    public void RegisterTwinHit(int targetIndex, Define.TargetZone zone, int hitScore)
    {
        if (State != Define.GameState.Playing || zone == Define.TargetZone.Miss)
            return;

        Dictionary<Define.TargetZone, Queue<int>> ownMap = targetIndex == 0 ? _twinHitsLeft : _twinHitsRight;
        Dictionary<Define.TargetZone, Queue<int>> otherMap = targetIndex == 0 ? _twinHitsRight : _twinHitsLeft;

        if (otherMap.TryGetValue(zone, out Queue<int> otherQueue) && otherQueue.Count > 0)
        {
            int pairedScore = otherQueue.Dequeue();
            AddScore(hitScore + pairedScore);
            return;
        }

        if (!ownMap.TryGetValue(zone, out Queue<int> ownQueue))
        {
            ownQueue = new Queue<int>();
            ownMap[zone] = ownQueue;
        }

        ownQueue.Enqueue(hitScore);
    }

    public void RegisterTargetPullByWizardLeftHand()
    {
        TargetPullCountThisStage++;
    }

    public void RegisterThrow(Define.AxeType axeType)
    {
        if (State != Define.GameState.Playing)
            return;

        if (ActiveRelics.Contains(Define.BossRelicType.CrabwalkAcceleration))
        {
            if (Time.time - _lastThrowTime <= Define.CRABWALK_COMBO_WINDOW)
                RapidThrowComboCount++;
            else
                RapidThrowComboCount = 0;

            _lastThrowTime = Time.time;
        }

        _inFlightWeaponCount++;

        // DuckDoll allows infinite throws while its 7s fixed timer is active.
        if (IsUsingStorageWeapon && axeType == Define.AxeType.DuckDoll)
            return;

        if (IsUsingStorageWeapon)
        {
            FinishStorageWeaponAndAdvance();
            return;
        }

        ConsumeNextQueuedAxe(axeType);
        EquipNextQueuedAxe();
    }

    public void NotifyThrownWeaponResolved(Define.AxeType axeType)
    {
        if (axeType == Define.AxeType.Phantom)
            return;

        _inFlightWeaponCount = Mathf.Max(0, _inFlightWeaponCount - 1);

        if (State != Define.GameState.Playing)
            return;

        if (CurrentStageType == Define.StageType.Boss && CurrentCommonPattern == Define.BossCommonPattern.Goose)
            OnGooseRespawnRequested?.Invoke();

        if (!HasActiveWeapon && _inFlightWeaponCount == 0)
            EvaluateStageEnd();
    }

    public void ApplyOutOfZonePenalty()
    {
        if (State != Define.GameState.Playing)
            return;

        if (_stageAxeQueue.Count > 0)
        {
            _stageAxeQueue.RemoveAt(_stageAxeQueue.Count - 1);
            OnAxeCountChanged?.Invoke(RemainingAxes, MaxAxeCount);

            if (!IsUsingStorageWeapon && _stageAxeQueue.Count == 0)
            {
                HasActiveWeapon = false;
                RemainingTime = 0f;
                OnTimeChanged?.Invoke(0f, MaxTime);

                if (_inFlightWeaponCount == 0)
                    EvaluateStageEnd();
            }
        }
    }

    public void BreakGlassAxe()
    {
        int idx = AxeSlots.IndexOf(Define.AxeType.Glass);
        if (idx >= 0)
        {
            AxeSlots.RemoveAt(idx);
            OnInventoryChanged?.Invoke();
            OnAxeCountChanged?.Invoke(RemainingAxes, MaxAxeCount);
        }
    }

    public void CompleteStage()
    {
        if (State != Define.GameState.Playing)
            return;

        if (CurrentStageType == Define.StageType.Boss)
        {
            for (int i = 0; i < ZoneSpecs.Length; i++)
            {
                if (ZoneSpecs[i] != null)
                    ZoneSpecs[i].BaseScore += Define.BOSS_CLEAR_ALL_ZONE_BONUS;
            }

            UnlockNextBossRelic();

            if (CurrentRound >= Define.TOTAL_ROUNDS)
            {
                SetState(Define.GameState.Ending);
                OnStageCleared?.Invoke(CurrentRound, CurrentStageType, CurrentBossType);
                OnGameEnding?.Invoke();
                return;
            }
        }

        SetState(Define.GameState.RewardSelect);
        OnStageCleared?.Invoke(CurrentRound, CurrentStageType, CurrentBossType);
    }

    public void TriggerInstantGameOver(string reason)
    {
        if (State == Define.GameState.GameOver)
            return;

        // Instant death (e.g., Mirror Boss reflected headshot) bypasses Mirror Shield.
        TriggerGameOver(reason);
    }

    public void ApplyUpgradeCard(Data.UpgradeCardData card, Define.TargetZone targetZone = Define.TargetZone.Zone1)
    {
        if (card == null)
            return;

        switch (card.category)
        {
            case Define.UpgradeCategory.ZoneUpgrade:
                ApplyZoneUpgrade(card, targetZone);
                break;
            case Define.UpgradeCategory.AxeUpgrade:
                ApplyAxeUpgrade(card);
                break;
            case Define.UpgradeCategory.BossRelic:
                ApplyBossRelic(card.bossRelicType);
                break;
        }
    }

    public void AdvanceToNextStage()
    {
        if (State == Define.GameState.Ending)
            return;

        if (CurrentStageType == Define.StageType.Normal)
            StartStage(CurrentRound, Define.StageType.Boss, ChooseBossTypeForRound(CurrentRound), keepCurrentScore: false);
        else if (CurrentRound < Define.TOTAL_ROUNDS)
            StartStage(CurrentRound + 1, Define.StageType.Normal, Define.BossType.None, keepCurrentScore: false);
    }

    public List<Data.UpgradeCardData> GetAvailableNormalCards()
    {
        List<Data.UpgradeCardData> result = new List<Data.UpgradeCardData>();
        if (Managers.Data == null)
            return result;

        foreach (Data.UpgradeCardData card in Managers.Data.UpgradeCardDict.Values)
        {
            if (card.category == Define.UpgradeCategory.ZoneUpgrade)
            {
                result.Add(card);
            }
            else if (card.category == Define.UpgradeCategory.AxeUpgrade)
            {
                if (card.isReplacement && !CanAddStorageWeapon)
                    continue;

                if (!card.isReplacement &&
                    card.axeUpgradeType != Define.AxeUpgradeType.AllAxesBonusPlus10 &&
                    !CanAddAxeSlot)
                    continue;

                result.Add(card);
            }
        }

        return result;
    }

    public List<Data.UpgradeCardData> GetUnlockedBossRelicCards()
    {
        List<Data.UpgradeCardData> result = new List<Data.UpgradeCardData>();
        if (Managers.Data == null)
            return result;

        RefreshUnlockedBossRelics();

        foreach (Data.UpgradeCardData card in Managers.Data.UpgradeCardDict.Values)
        {
            if (card.category == Define.UpgradeCategory.BossRelic &&
                UnlockedBossRelics.Contains(card.bossRelicType))
            {
                result.Add(card);
            }
        }

        return result;
    }

    public List<Data.UpgradeCardData> GetBossRelicCards(Define.BossType bossType = Define.BossType.None)
    {
        return GetUnlockedBossRelicCards();
    }

    public List<Data.UpgradeCardData> GetRewardChoices(Define.StageType stageType, int count = Define.REWARD_CHOICE_COUNT)
    {
        List<Data.UpgradeCardData> pool = stageType == Define.StageType.Boss
            ? GetUnlockedBossRelicCards()
            : GetAvailableNormalCards();

        List<Data.UpgradeCardData> result = new List<Data.UpgradeCardData>();
        int pickCount = Mathf.Min(count, pool.Count);
        for (int i = 0; i < pickCount; i++)
        {
            int randIdx = UnityEngine.Random.Range(i, pool.Count);
            Data.UpgradeCardData temp = pool[i];
            pool[i] = pool[randIdx];
            pool[randIdx] = temp;
            result.Add(pool[i]);
        }

        return result;
    }

    public int GetRelicCount(Define.BossRelicType relicType)
    {
        return RelicCounts.TryGetValue(relicType, out int count) ? count : 0;
    }

    public bool TransformAxeToSiamese(int slotIndex = -1)
    {
        if (AxeSlots.Count == 0)
            return false;

        if (slotIndex < 0 || slotIndex >= AxeSlots.Count || AxeSlots[slotIndex] == Define.AxeType.Siamese)
        {
            slotIndex = AxeSlots.FindIndex(a => a == Define.AxeType.Basic);
            if (slotIndex < 0)
                slotIndex = AxeSlots.FindIndex(a => a != Define.AxeType.Siamese);
        }

        if (slotIndex < 0)
            return false;

        AxeSlots[slotIndex] = Define.AxeType.Siamese;
        OnInventoryChanged?.Invoke();
        return true;
    }

    public bool CopyAxeSlot(int slotIndex)
    {
        if (!CanAddAxeSlot || slotIndex < 0 || slotIndex >= AxeSlots.Count)
            return false;

        AxeSlots.Add(AxeSlots[slotIndex]);
        PendingCopierSelection = false;
        OnInventoryChanged?.Invoke();
        OnAxeCountChanged?.Invoke(RemainingAxes, MaxAxeCount);
        return true;
    }

    public bool CopyStorageWeapon(int storageIndex)
    {
        if (StorageWeapons.Count >= Define.MAX_STORAGE_COUNT || storageIndex < 0 || storageIndex >= StorageWeapons.Count)
            return false;

        StorageWeapons.Add(StorageWeapons[storageIndex]);
        PendingCopierSelection = false;
        OnInventoryChanged?.Invoke();
        return true;
    }

    public bool CopyBossRelic(Define.BossRelicType relicType)
    {
        if (relicType == Define.BossRelicType.None || relicType == Define.BossRelicType.Copier || !ActiveRelics.Contains(relicType))
            return false;

        PendingCopierSelection = false;
        ApplyBossRelic(relicType);
        return true;
    }

    public TargetZoneRuntimeData GetZoneSpec(Define.TargetZone zone)
    {
        int idx = (int)zone - 1;
        if (ZoneSpecs == null || idx < 0 || idx >= ZoneSpecs.Length)
            return null;

        return ZoneSpecs[idx];
    }

    public void ResetMetaUnlocks()
    {
        PlayerPrefs.DeleteKey(PREFS_BOSS_CLEAR_UNLOCK_COUNT);
        PlayerPrefs.Save();
        RefreshUnlockedBossRelics();
    }

    public void Clear()
    {
        SetState(Define.GameState.None);
        CurrentScore = 0;
        TargetScore = 0;
        RemainingTime = 0f;
        MaxTime = 0f;
        RapidThrowComboCount = 0;
        IsBlackoutActive = false;
        HasActiveWeapon = false;
        IsUsingStorageWeapon = false;
        ActiveStorageIndex = -1;
        _inFlightWeaponCount = 0;
        _stageAxeQueue.Clear();
        _usedStorageIndicesThisStage.Clear();
        ClearTwinHits();
    }

    void InitializeZoneSpecs()
    {
        if (ZoneSpecs == null || ZoneSpecs.Length != Define.TARGET_ZONE_COUNT)
            ZoneSpecs = new TargetZoneRuntimeData[Define.TARGET_ZONE_COUNT];

        for (int i = 0; i < Define.TARGET_ZONE_COUNT; i++)
        {
            int zoneIndex = i + 1;
            TargetZoneRuntimeData runtime = ZoneSpecs[i] ?? new TargetZoneRuntimeData();

            if (Managers.Data != null && Managers.Data.TargetZoneDict.TryGetValue(zoneIndex, out Data.TargetZoneConfigData cfg))
            {
                runtime.Reset(cfg);
            }
            else
            {
                runtime.Reset(new Data.TargetZoneConfigData
                {
                    zoneIndex = zoneIndex,
                    baseScore = (Define.TARGET_ZONE_COUNT + 1 - zoneIndex) * 10,
                    defaultRadius = 0.12f * zoneIndex,
                    defaultMultiplier = 1.0f
                });
            }

            ZoneSpecs[i] = runtime;
        }
    }

    void RefreshUnlockedBossRelics()
    {
        UnlockedBossRelics.Clear();
        int clearUnlockCount = PlayerPrefs.GetInt(PREFS_BOSS_CLEAR_UNLOCK_COUNT, 0);

        if (Managers.Data == null)
            return;

        foreach (Data.UpgradeCardData card in Managers.Data.UpgradeCardDict.Values)
        {
            if (card.category != Define.UpgradeCategory.BossRelic)
                continue;

            if (card.unlockedByDefault || card.unlockOrder <= clearUnlockCount)
                UnlockedBossRelics.Add(card.bossRelicType);
        }
    }

    void UnlockNextBossRelic()
    {
        int prevCount = PlayerPrefs.GetInt(PREFS_BOSS_CLEAR_UNLOCK_COUNT, 0);
        int nextCount = prevCount + 1;
        PlayerPrefs.SetInt(PREFS_BOSS_CLEAR_UNLOCK_COUNT, nextCount);
        PlayerPrefs.Save();

        if (Managers.Data == null)
            return;

        foreach (Data.UpgradeCardData card in Managers.Data.UpgradeCardDict.Values)
        {
            if (card.category != Define.UpgradeCategory.BossRelic)
                continue;

            if (!UnlockedBossRelics.Contains(card.bossRelicType) && card.unlockOrder <= nextCount)
            {
                UnlockedBossRelics.Add(card.bossRelicType);
                OnBossRelicUnlocked?.Invoke(card.bossRelicType);
            }
        }
    }

    void ApplyZoneUpgrade(Data.UpgradeCardData card, Define.TargetZone targetZone)
    {
        TargetZoneRuntimeData spec = GetZoneSpec(targetZone);
        if (spec == null)
            return;

        switch (card.zoneUpgradeType)
        {
            case Define.ZoneUpgradeType.BaseScorePlus30:
                spec.BaseScore += card.intValue > 0 ? card.intValue : Define.ZONE_UPGRADE_SCORE_BONUS;
                break;
            case Define.ZoneUpgradeType.MultiplierPlus05:
                spec.ScoreMultiplier += card.floatValue > 0f ? card.floatValue : Define.ZONE_UPGRADE_MULTIPLIER_BONUS;
                break;
            case Define.ZoneUpgradeType.RangeExpand:
                spec.RangeScale += card.floatValue > 0f ? card.floatValue : Define.ZONE_UPGRADE_RANGE_STEP;
                break;
            case Define.ZoneUpgradeType.GoldenStickerPlus70:
                spec.GoldenStickerCount += 1;
                break;
        }

        OnZoneUpgraded?.Invoke(targetZone, spec);
    }

    void ApplyAxeUpgrade(Data.UpgradeCardData card)
    {
        switch (card.axeUpgradeType)
        {
            case Define.AxeUpgradeType.AddBasicAxe:
                AddAxeToSlots(Define.AxeType.Basic, card.intValue > 0 ? card.intValue : 1);
                break;
            case Define.AxeUpgradeType.AddBigAxe:
                AddAxeToSlots(Define.AxeType.Big, card.intValue > 0 ? card.intValue : 1);
                break;
            case Define.AxeUpgradeType.AddGlassAxe:
                AddAxeToSlots(Define.AxeType.Glass, card.intValue > 0 ? card.intValue : 1);
                break;
            case Define.AxeUpgradeType.AddMagnetAxe:
                AddAxeToSlots(Define.AxeType.Magnet, card.intValue > 0 ? card.intValue : 1);
                break;
            case Define.AxeUpgradeType.AllAxesBonusPlus10:
                AllAxesBonusCardCount++;
                break;
            case Define.AxeUpgradeType.ReplaceDuckDoll:
                ReplaceAxeWithStorageWeapon(Define.AxeType.DuckDoll);
                break;
            case Define.AxeUpgradeType.ReplaceWizardRightHand:
                ReplaceAxeWithStorageWeapon(Define.AxeType.WizardRightHand);
                break;
            case Define.AxeUpgradeType.ReplaceWizardLeftHand:
                ReplaceAxeWithStorageWeapon(Define.AxeType.WizardLeftHand);
                break;
        }
    }

    void AddAxeToSlots(Define.AxeType axeType, int count)
    {
        int added = 0;
        for (int i = 0; i < count && AxeSlots.Count < Define.MAX_AXE_COUNT; i++)
        {
            AxeSlots.Add(axeType);
            added++;
        }

        if (added > 0)
        {
            OnInventoryChanged?.Invoke();
            OnAxeCountChanged?.Invoke(RemainingAxes, MaxAxeCount);
        }
    }

    bool ReplaceAxeWithStorageWeapon(Define.AxeType replacementWeapon)
    {
        if (!CanAddStorageWeapon)
            return false;

        int removeIndex = AxeSlots.IndexOf(Define.AxeType.Basic);
        if (removeIndex < 0)
            removeIndex = AxeSlots.Count - 1;

        AxeSlots.RemoveAt(removeIndex);
        StorageWeapons.Add(replacementWeapon);

        OnInventoryChanged?.Invoke();
        OnAxeCountChanged?.Invoke(RemainingAxes, MaxAxeCount);
        return true;
    }

    void ApplyBossRelic(Define.BossRelicType relicType)
    {
        if (relicType == Define.BossRelicType.None)
            return;

        ActiveRelics.Add(relicType);
        RelicCounts[relicType] = GetRelicCount(relicType) + 1;

        switch (relicType)
        {
            case Define.BossRelicType.MirrorShield:
                MirrorShieldCharges++;
                MirrorShieldUsed = false;
                break;

            case Define.BossRelicType.GoldenClaws:
                TargetZoneRuntimeData zone4 = GetZoneSpec(Define.TargetZone.Zone4);
                TargetZoneRuntimeData zone5 = GetZoneSpec(Define.TargetZone.Zone5);
                if (zone4 != null)
                    zone4.BaseScoreFixedToCenter = true;
                if (zone5 != null)
                    zone5.BaseScoreFixedToCenter = true;
                break;

            case Define.BossRelicType.SiameseAxe:
                TransformAxeToSiamese();
                break;

            case Define.BossRelicType.Copier:
                PendingCopierSelection = true;
                OnCopierSelectionRequired?.Invoke();
                break;
        }

        OnRelicAdded?.Invoke(relicType);
    }

    void HandleActiveWeaponTimeout()
    {
        Define.AxeType timedOutWeapon = CurrentWeaponType;
        OnAxeTimedOut?.Invoke(timedOutWeapon);

        if (IsUsingStorageWeapon)
        {
            FinishStorageWeaponAndAdvance();
            if (!HasActiveWeapon && _inFlightWeaponCount == 0)
                EvaluateStageEnd();
            return;
        }

        ConsumeNextQueuedAxe(timedOutWeapon);
        EquipNextQueuedAxe();

        if (!HasActiveWeapon && _inFlightWeaponCount == 0)
            EvaluateStageEnd();
    }

    void FinishStorageWeaponAndAdvance()
    {
        IsUsingStorageWeapon = false;
        ActiveStorageIndex = -1;
        EquipNextQueuedAxe();
    }

    void ConsumeNextQueuedAxe(Define.AxeType axeType)
    {
        if (_stageAxeQueue.Count == 0)
            return;

        int idx = _stageAxeQueue.IndexOf(axeType);
        if (idx < 0)
            idx = 0;

        _stageAxeQueue.RemoveAt(idx);
        OnAxeCountChanged?.Invoke(RemainingAxes, MaxAxeCount);
    }

    void EquipNextQueuedAxe()
    {
        if (_stageAxeQueue.Count > 0)
        {
            CurrentWeaponType = _stageAxeQueue[0];
            HasActiveWeapon = true;
            MaxTime = GetWeaponTimeLimit(CurrentWeaponType);
            RemainingTime = MaxTime;
            OnTimeChanged?.Invoke(RemainingTime, MaxTime);
            OnActiveWeaponChanged?.Invoke(CurrentWeaponType, false);
        }
        else
        {
            HasActiveWeapon = false;
            MaxTime = 0f;
            RemainingTime = 0f;
            OnTimeChanged?.Invoke(0f, 0f);
        }
    }

    public void EvaluateStageEnd()
    {
        if (State != Define.GameState.Playing)
            return;

        if (CurrentScore >= TargetScore)
        {
            CompleteStage();
            return;
        }

        // Mirror Shield defends against score-failure once on Normal OR Boss stage, preserving CurrentScore.
        if (ActiveRelics.Contains(Define.BossRelicType.MirrorShield) && MirrorShieldCharges > 0)
        {
            MirrorShieldCharges--;
            MirrorShieldUsed = MirrorShieldCharges <= 0;
            StartStage(CurrentRound, CurrentStageType, CurrentBossType, keepCurrentScore: true);
            return;
        }

        TriggerGameOver("TargetScoreNotMet");
    }

    void TriggerGameOver(string reason)
    {
        SetState(Define.GameState.GameOver);
        OnGameOver?.Invoke(reason);
    }

    void SetState(Define.GameState newState)
    {
        if (State == newState)
            return;

        State = newState;
        OnStateChanged?.Invoke(State);
    }

    float GetWeaponTimeLimit(Define.AxeType axeType)
    {
        if (Managers.Data != null && Managers.Data.AxeDict.TryGetValue(axeType, out Data.AxeData axeData) && axeData.fixedTimeLimit > 0f)
            return axeData.fixedTimeLimit;

        if (axeType == Define.AxeType.DuckDoll)
            return Define.DUCK_DOLL_FIXED_TIME;

        return Define.SECONDS_PER_AXE;
    }

    float GetAxeHitMultiplier(Define.AxeType axeType)
    {
        if (Managers.Data != null && Managers.Data.AxeDict.TryGetValue(axeType, out Data.AxeData axeData))
            return axeData.hitScoreMultiplier;

        if (axeType == Define.AxeType.Big)
            return Define.BIG_AXE_HIT_MULTIPLIER;
        if (axeType == Define.AxeType.Glass)
            return Define.GLASS_AXE_HIT_MULTIPLIER;
        if (axeType == Define.AxeType.DuckDoll)
            return Define.DUCK_DOLL_HIT_MULTIPLIER;
        if (axeType == Define.AxeType.WizardRightHand || axeType == Define.AxeType.WizardLeftHand)
            return 0f;

        return 1.0f;
    }

    bool IsNoScoreWeapon(Define.AxeType axeType)
    {
        if (Managers.Data != null && Managers.Data.AxeDict.TryGetValue(axeType, out Data.AxeData axeData))
            return axeData.dealsNoScore;

        return axeType == Define.AxeType.WizardRightHand || axeType == Define.AxeType.WizardLeftHand;
    }

    float GetBlackoutDelay(Define.BossType bossType)
    {
        if (bossType != Define.BossType.Blackout)
            return 0f;

        if (Managers.Data != null && Managers.Data.BossDict.TryGetValue(bossType, out Data.BossData bossData) && bossData.blackoutDelay > 0f)
            return bossData.blackoutDelay;

        return Define.BLACKOUT_BOSS_DELAY;
    }

    Data.StageData FindStageData(int round, Define.StageType stageType, Define.BossType bossType)
    {
        if (Managers.Data == null)
            return null;

        foreach (Data.StageData stage in Managers.Data.StageDict.Values)
        {
            if (stage.round == round && stage.stageType == stageType)
            {
                if (stageType == Define.StageType.Normal ||
                    bossType == Define.BossType.None ||
                    stage.bossType == Define.BossType.None ||
                    stage.bossType == bossType)
                    return stage;
            }
        }

        return null;
    }

    Define.BossType ChooseBossTypeForRound(int round)
    {
        Define.BossType[] cycle =
        {
            Define.BossType.Mirror,
            Define.BossType.Crab,
            Define.BossType.Tilted,
            Define.BossType.Blackout,
            Define.BossType.Twin
        };

        return cycle[(Mathf.Max(1, round) - 1) % cycle.Length];
    }

    Define.BossCommonPattern ChooseRandomCommonPattern()
    {
        return UnityEngine.Random.value < 0.5f
            ? Define.BossCommonPattern.TrapSticker
            : Define.BossCommonPattern.Goose;
    }

    int CalculateFallbackTargetScore(int round, Define.StageType stageType)
    {
        if (stageType == Define.StageType.Normal)
            return 100 + (round - 1) * 200;

        return 180 + (round - 1) * 260;
    }

    void ClearTwinHits()
    {
        _twinHitsLeft.Clear();
        _twinHitsRight.Clear();
    }

    static int CountAxesOfType(List<Define.AxeType> list, Define.AxeType target)
    {
        int count = 0;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == target)
                count++;
        }
        return count;
    }
}
