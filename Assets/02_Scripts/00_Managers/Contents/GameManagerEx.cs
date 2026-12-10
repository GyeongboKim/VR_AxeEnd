using System;
using System.Collections.Generic;
using UnityEngine;

public class GameManagerEx : Singleton<GameManagerEx>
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
    public bool IsWeaponTimerRunning { get; private set; }
    public bool IsWeaponTimerPaused { get; private set; }
    public bool IsHoldingActiveWeapon { get; private set; }
    public bool IsUsingStorageWeapon { get; private set; }
    public int ActiveStorageIndex { get; private set; } = -1;

    public bool IsBossPhase2 => IsPhase2Round(CurrentRound);
    public int CurrentTwinTargetCount => GetEffectiveTwinTargetCount(CurrentRound);

    public int MaxAxeCount => AxeSlots.Count;
    public int RemainingAxes => _stageAxeQueue.Count;
    public int GlassAxeCount => CountAxesOfType(AxeSlots, Define.AxeType.Glass);
    public int RemainingGlassAxes => CountAxesOfType(_stageAxeQueue, Define.AxeType.Glass);
    public bool HasBasicAxe => AxeSlots.Contains(Define.AxeType.Basic);
    public bool CanAddAxeSlot => AxeSlots.Count < Define.MAX_AXE_COUNT;
    public bool CanAddStorageWeapon => HasBasicAxe && StorageWeapons.Count < Define.MAX_STORAGE_COUNT;
    public IReadOnlyList<Define.AxeType> StageAxeQueue => _stageAxeQueue;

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
    public event Action<Define.AxeType, bool> OnPenaltyAxeConsumed;

    readonly List<Define.AxeType> _stageAxeQueue = new List<Define.AxeType>();
    readonly HashSet<int> _usedStorageIndicesThisStage = new HashSet<int>();
    readonly List<Dictionary<Define.TargetZone, Queue<int>>> _twinHitsPerTarget = new List<Dictionary<Define.TargetZone, Queue<int>>>();
    readonly List<Define.BossType> _bossCycleOrder = new List<Define.BossType>();

    public struct RewardChoiceEntry
    {
        public Data.UpgradeCardData Card;
        public Define.TargetZone TargetZone;

        public string DisplayTitle
        {
            get
            {
                if (Card == null)
                    return string.Empty;

                return Card.category == Define.UpgradeCategory.ZoneUpgrade && TargetZone != Define.TargetZone.Miss
                    ? Card.title.Replace("N구역", $"{(int)TargetZone}구역")
                    : Card.title;
            }
        }
    }

    public static bool IsPhase2Round(int round) => round > 5;

    public bool IsStorageWeaponUsedThisStage(int index) => _usedStorageIndicesThisStage.Contains(index);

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
        BuildBossCycleOrder();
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
        ResetTwinHits(GetEffectiveTwinTargetCount(CurrentRound));

        RapidThrowComboCount = 0;
        _lastThrowTime = float.NegativeInfinity;
        _stageElapsedTime = 0f;
        _inFlightWeaponCount = 0;
        TargetPullCountThisStage = 0;

        IsBlackoutActive = false;
        _blackoutDelay = GetEffectiveBlackoutDelay(CurrentBossType, CurrentRound);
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

        if (!HasActiveWeapon || !IsWeaponTimerRunning || IsWeaponTimerPaused)
            return;

        if (RemainingTime <= 0f)
            return;

        RemainingTime = Mathf.Max(0f, RemainingTime - deltaTime);
        OnTimeChanged?.Invoke(RemainingTime, MaxTime);

        if (RemainingTime <= 0f)
            HandleActiveWeaponTimeout();
    }

    public void NotifyWeaponGrabbed(Define.AxeType axeType)
    {
        if (State != Define.GameState.Playing || !HasActiveWeapon)
            return;

        IsHoldingActiveWeapon = true;
        IsWeaponTimerRunning = true;
    }

    public void NotifyWeaponDroppedWithoutThrow()
    {
        IsHoldingActiveWeapon = false;
    }

    public void SetWeaponTimerPaused(bool paused)
    {
        IsWeaponTimerPaused = paused;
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
        IsWeaponTimerRunning = false;
        IsHoldingActiveWeapon = false;
        IsWeaponTimerPaused = false;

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

        int baseWithStickers = zoneSpec != null ? zoneSpec.GetEffectiveBaseScore(centerBase) : 0;
        if (hitGoldenSticker)
            baseWithStickers += Define.GOLDEN_STICKER_SCORE;
        if (hitTrapSticker)
            baseWithStickers += Define.TRAP_STICKER_SCORE;

        float score = baseWithStickers * (zoneSpec != null ? zoneSpec.ScoreMultiplier : 1.0f);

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

        return Mathf.RoundToInt(score);
    }

    public void AddScore(int delta)
    {
        if (State != Define.GameState.Playing && State != Define.GameState.StageClear)
            return;

        CurrentScore = Mathf.Max(0, CurrentScore + delta);
        OnScoreChanged?.Invoke(CurrentScore, TargetScore);

        if (State == Define.GameState.Playing && TargetScore > 0 && CurrentScore >= TargetScore)
            CompleteStage();
    }

    /// <summary>
    /// Twin Boss matching settlement: Phase 1 (2 targets, 1:1) and Phase 2 (3 targets, 1:1:1).
    /// </summary>
    public void RegisterTwinHit(int targetIndex, Define.TargetZone zone, int hitScore)
    {
        if (State != Define.GameState.Playing || zone == Define.TargetZone.Miss)
            return;

        if (_twinHitsPerTarget.Count == 0)
            ResetTwinHits(GetEffectiveTwinTargetCount(CurrentRound));

        if (targetIndex < 0 || targetIndex >= _twinHitsPerTarget.Count)
            return;

        Dictionary<Define.TargetZone, Queue<int>> targetMap = _twinHitsPerTarget[targetIndex];
        if (!targetMap.TryGetValue(zone, out Queue<int> ownQueue))
        {
            ownQueue = new Queue<int>();
            targetMap[zone] = ownQueue;
        }

        ownQueue.Enqueue(hitScore);

        for (int i = 0; i < _twinHitsPerTarget.Count; i++)
        {
            if (!_twinHitsPerTarget[i].TryGetValue(zone, out Queue<int> q) || q.Count == 0)
                return;
        }

        int totalMatchedScore = 0;
        for (int i = 0; i < _twinHitsPerTarget.Count; i++)
            totalMatchedScore += _twinHitsPerTarget[i][zone].Dequeue();

        AddScore(totalMatchedScore);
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
        {
            IsHoldingActiveWeapon = false;
            IsWeaponTimerRunning = true;
            return;
        }

        IsWeaponTimerRunning = false;
        IsHoldingActiveWeapon = false;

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

        if (IsUsingStorageWeapon && HasActiveWeapon)
        {
            Define.AxeType penalized = CurrentWeaponType;
            IsWeaponTimerRunning = false;
            IsHoldingActiveWeapon = false;
            IsWeaponTimerPaused = false;
            FinishStorageWeaponAndAdvance();
            OnPenaltyAxeConsumed?.Invoke(penalized, false);

            if (!HasActiveWeapon && _inFlightWeaponCount == 0)
                EvaluateStageEnd();
            return;
        }

        if (_stageAxeQueue.Count > 0)
        {
            Define.AxeType penalized = _stageAxeQueue[0];
            _stageAxeQueue.RemoveAt(0);

            bool brokeGlass = false;
            if (penalized == Define.AxeType.Glass)
            {
                BreakGlassAxe();
                brokeGlass = true;
            }

            OnAxeCountChanged?.Invoke(RemainingAxes, MaxAxeCount);
            EquipNextQueuedAxe();
            OnPenaltyAxeConsumed?.Invoke(penalized, brokeGlass);

            if (!HasActiveWeapon && _inFlightWeaponCount == 0)
                EvaluateStageEnd();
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

        IsWeaponTimerRunning = false;
        IsHoldingActiveWeapon = false;
        IsWeaponTimerPaused = false;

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

    public List<RewardChoiceEntry> GetRewardChoiceEntries(Define.StageType stageType, int count = Define.REWARD_CHOICE_COUNT)
    {
        List<Data.UpgradeCardData> selected = GetRewardChoices(stageType, count);
        List<RewardChoiceEntry> entries = new List<RewardChoiceEntry>(selected.Count);

        for (int i = 0; i < selected.Count; i++)
        {
            Data.UpgradeCardData card = selected[i];
            Define.TargetZone targetZone = card != null && card.category == Define.UpgradeCategory.ZoneUpgrade
                ? (Define.TargetZone)UnityEngine.Random.Range(1, Define.TARGET_ZONE_COUNT + 1)
                : Define.TargetZone.Miss;

            entries.Add(new RewardChoiceEntry
            {
                Card = card,
                TargetZone = targetZone
            });
        }

        return entries;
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

    public void EnsureMetaUnlocksLoaded()
    {
        if (Managers.Data != null && !Managers.Data.IsInitialized)
            Managers.Data.Init();

        RefreshUnlockedBossRelics();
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
        IsWeaponTimerRunning = false;
        IsWeaponTimerPaused = false;
        IsHoldingActiveWeapon = false;
        IsUsingStorageWeapon = false;
        ActiveStorageIndex = -1;
        _inFlightWeaponCount = 0;
        _stageAxeQueue.Clear();
        _usedStorageIndicesThisStage.Clear();
        _bossCycleOrder.Clear();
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
            return false;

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
        IsWeaponTimerRunning = false;
        IsHoldingActiveWeapon = false;
        IsWeaponTimerPaused = false;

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
        IsWeaponTimerRunning = false;
        IsHoldingActiveWeapon = false;
        IsWeaponTimerPaused = false;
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

    public float GetEffectiveBlackoutDelay(Define.BossType bossType, int round)
    {
        if (bossType != Define.BossType.Blackout)
            return 0f;

        bool phase2 = IsPhase2Round(round);
        if (Managers.Data != null && Managers.Data.BossDict.TryGetValue(bossType, out Data.BossData bossData))
        {
            float val = phase2 ? bossData.phase2BlackoutDelay : bossData.blackoutDelay;
            if (val > 0f)
                return val;
        }

        return phase2 ? Define.BLACKOUT_BOSS_PHASE2_DELAY : Define.BLACKOUT_BOSS_DELAY;
    }

    public int GetEffectiveTwinTargetCount(int round)
    {
        bool phase2 = IsPhase2Round(round);
        if (Managers.Data != null && Managers.Data.BossDict.TryGetValue(Define.BossType.Twin, out Data.BossData bossData))
        {
            int count = phase2 ? bossData.phase2TargetCount : bossData.targetCount;
            if (count >= 2)
                return count;
        }

        return phase2 ? Define.TWIN_BOSS_PHASE2_TARGET_COUNT : 2;
    }

    public void GetEffectiveMirrorCycle(int round, out float interval, out float telegraph)
    {
        bool phase2 = IsPhase2Round(round);
        if (Managers.Data != null && Managers.Data.BossDict.TryGetValue(Define.BossType.Mirror, out Data.BossData bossData))
        {
            float rawInterval = phase2 ? bossData.phase2GimmickInterval : bossData.gimmickInterval;
            float rawTelegraph = phase2 ? bossData.phase2TelegraphDuration : bossData.telegraphDuration;
            if (rawInterval > 0f)
            {
                interval = rawInterval;
                telegraph = Mathf.Max(0f, rawTelegraph);
                return;
            }
        }

        interval = phase2 ? Define.MIRROR_BOSS_PHASE2_CYCLE_INTERVAL : Define.MIRROR_BOSS_CYCLE_INTERVAL;
        telegraph = phase2 ? Define.MIRROR_BOSS_PHASE2_TELEGRAPH_TIME : Define.MIRROR_BOSS_TELEGRAPH_TIME;
    }

    public float GetEffectiveCrabSpeedMultiplier(int round)
    {
        bool phase2 = IsPhase2Round(round);
        if (phase2 && Managers.Data != null && Managers.Data.BossDict.TryGetValue(Define.BossType.Crab, out Data.BossData bossData))
        {
            if (bossData.phase2MoveSpeedMultiplier > 0f)
                return bossData.phase2MoveSpeedMultiplier;
        }

        return phase2 ? Define.CRAB_BOSS_PHASE2_SPEED_MULTIPLIER : 1.0f;
    }

    public float GetEffectiveTiltAngle(int round)
    {
        bool phase2 = IsPhase2Round(round);
        if (Managers.Data != null && Managers.Data.BossDict.TryGetValue(Define.BossType.Tilted, out Data.BossData bossData))
        {
            float angle = phase2 ? bossData.phase2TiltAngle : bossData.tiltAngle;
            if (angle > 0f)
                return angle;
        }

        return phase2 ? Define.TILTED_BOSS_PHASE2_ANGLE : Define.TILTED_BOSS_ANGLE;
    }

    float GetBlackoutDelay(Define.BossType bossType)
    {
        return GetEffectiveBlackoutDelay(bossType, CurrentRound);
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

    void BuildBossCycleOrder()
    {
        _bossCycleOrder.Clear();

        Define.BossType[] pool =
        {
            Define.BossType.Mirror,
            Define.BossType.Crab,
            Define.BossType.Tilted,
            Define.BossType.Blackout,
            Define.BossType.Twin
        };

        int blocks = Mathf.CeilToInt(Define.TOTAL_ROUNDS / (float)pool.Length);
        for (int b = 0; b < blocks; b++)
        {
            List<Define.BossType> bag = new List<Define.BossType>(pool);
            for (int i = bag.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                Define.BossType temp = bag[i];
                bag[i] = bag[j];
                bag[j] = temp;
            }
            _bossCycleOrder.AddRange(bag);
        }
    }

    Define.BossType ChooseBossTypeForRound(int round)
    {
        if (_bossCycleOrder.Count < Define.TOTAL_ROUNDS)
            BuildBossCycleOrder();

        int index = Mathf.Clamp(round - 1, 0, _bossCycleOrder.Count - 1);
        return _bossCycleOrder[index];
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

    void ResetTwinHits(int targetCount)
    {
        _twinHitsPerTarget.Clear();
        int count = Mathf.Max(2, targetCount);
        for (int i = 0; i < count; i++)
            _twinHitsPerTarget.Add(new Dictionary<Define.TargetZone, Queue<int>>());
    }

    void ClearTwinHits()
    {
        for (int i = 0; i < _twinHitsPerTarget.Count; i++)
            _twinHitsPerTarget[i].Clear();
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
