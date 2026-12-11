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
    public int StageInitialAxeCount { get; private set; }
    public int StageMaxAxeCount => StageInitialAxeCount > 0 ? StageInitialAxeCount : MaxAxeCount;
    public bool IsTwinAxeDoubledStage => CurrentStageType == Define.StageType.Boss && CurrentBossType == Define.BossType.Twin;
    public bool HasStartedInfiniteThrowWindow { get; private set; }
    public bool IsFrontQueuedAxeLocked => HasActiveWeapon && IsInfiniteThrowWeapon(CurrentWeaponType) && HasStartedInfiniteThrowWindow;
    public int MinReorderableQueueIndex => IsFrontQueuedAxeLocked ? 1 : 0;
    public int RemainingAxes => _stageAxeQueue.Count;
    public int GlassAxeCount => CountAxesOfType(AxeSlots, Define.AxeType.Glass);
    public int RemainingGlassAxes => CountAxesOfType(_stageAxeQueue, Define.AxeType.Glass);
    public bool HasBasicAxe => AxeSlots.Contains(Define.AxeType.Basic);
    public bool CanAddAxeSlot => AxeSlots.Count < Define.MAX_AXE_COUNT;
    public bool CanStoreReplacementWeapon => StorageWeapons.Count < Define.MAX_STORAGE_COUNT;
    public bool CanAcquireReplacementWeapon => HasBasicAxe || CanStoreReplacementWeapon;
    public bool CanAddStorageWeapon => CanStoreReplacementWeapon;
    public IReadOnlyList<Define.AxeType> StageAxeQueue => _stageAxeQueue;
    public int PendingRewardPickCount => _pendingRewardPoolQueue.Count;
    public int CurrentBossBonusNormalTotal { get; private set; }
    public int CurrentBossBonusNormalPicked { get; private set; }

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
    readonly List<int> _stageQueueSlotIndices = new List<int>();
    readonly List<int> _axeSlotSerials = new List<int>();
    readonly List<int> _stageQueueSerials = new List<int>();
    readonly HashSet<int> _usedStorageIndicesThisStage = new HashSet<int>();
    readonly List<Dictionary<Define.TargetZone, Queue<int>>> _twinHitsPerTarget = new List<Dictionary<Define.TargetZone, Queue<int>>>();
    readonly List<Define.BossType> _bossCycleOrder = new List<Define.BossType>();
    readonly Queue<Define.StageType> _pendingRewardPoolQueue = new Queue<Define.StageType>();
    int _nextAxeSerial = 1;

    public IReadOnlyList<int> StageQueueSerials => _stageQueueSerials;

    public struct RewardChoiceEntry
    {
        public Data.UpgradeCardData Card;
        public Define.TargetZone TargetZone;
        public int RoundContext;

        public string DisplayTitle
        {
            get
            {
                if (Card == null)
                    return string.Empty;

                if (Card.category == Define.UpgradeCategory.ZoneUpgrade &&
                    Card.zoneUpgradeType == Define.ZoneUpgradeType.AllZonesScorePerRound)
                {
                    int r = Mathf.Max(1, RoundContext);
                    int bonus = (Card.intValue > 0 ? Card.intValue : Define.ALL_ZONES_ROUND_SCORE_STEP) * r;
                    return $"모든 구역 기본 점수 +{bonus}";
                }

                return Card.category == Define.UpgradeCategory.ZoneUpgrade && TargetZone != Define.TargetZone.Miss
                    ? Card.title.Replace("N구역", $"{(int)TargetZone}구역")
                    : Card.title;
            }
        }

        public string DisplayDescription
        {
            get
            {
                if (Card == null)
                    return string.Empty;

                if (Card.category == Define.UpgradeCategory.ZoneUpgrade &&
                    Card.zoneUpgradeType == Define.ZoneUpgradeType.AllZonesScorePerRound)
                {
                    int r = Mathf.Max(1, RoundContext);
                    int bonus = (Card.intValue > 0 ? Card.intValue : Define.ALL_ZONES_ROUND_SCORE_STEP) * r;
                    return $"모든 구역(1~5구역)의 기본 점수가 +{bonus}점(10×{r}라운드) 영구 상승합니다.";
                }

                if (Card.category == Define.UpgradeCategory.ZoneUpgrade && TargetZone != Define.TargetZone.Miss)
                {
                    string zoneLabel = $"{(int)TargetZone}구역";
                    string desc = Card.description
                        .Replace("지정된 구역(1~5구역 중 하나)", zoneLabel)
                        .Replace("지정된 구역", zoneLabel)
                        .Replace("N구역", zoneLabel);
                    return desc;
                }

                if (Card.isReplacement && Managers.Game != null && !Managers.Game.HasBasicAxe)
                    return $"{Card.description}\n<color=#88D8FF>(현재 기본 도끼 없음 → 보관함에 보관)</color>";

                return Card.description;
            }
        }
    }

    public static bool IsPhase2Round(int round) => round > 5;

    public bool IsStorageWeaponUsedThisStage(int index) => _usedStorageIndicesThisStage.Contains(index);

    public bool IsDualWieldEnabled => ActiveRelics.Contains(Define.BossRelicType.NotMyHands);

    struct PendingDualHandHit
    {
        public bool HasValue;
        public Define.HandSide Hand;
        public int TargetKey;
        public Define.TargetZone Zone;
        public int EarnedScore;
    }

    float _lastThrowTime = float.NegativeInfinity;
    float _stageElapsedTime;
    float _blackoutDelay;
    int _inFlightWeaponCount;
    PendingDualHandHit _pendingDualHandHit;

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
        _axeSlotSerials.Clear();
        _nextAxeSerial = 1;
        for (int i = 0; i < Define.DEFAULT_START_AXE_COUNT; i++)
        {
            AxeSlots.Add(Define.AxeType.Basic);
            _axeSlotSerials.Add(_nextAxeSerial++);
        }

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

        _pendingRewardPoolQueue.Clear();
        CurrentBossBonusNormalTotal = 0;
        CurrentBossBonusNormalPicked = 0;
        EnsureAxeSlotSerialsAligned();
        _stageAxeQueue.Clear();
        _stageQueueSlotIndices.Clear();
        _stageQueueSerials.Clear();
        bool duplicateForTwin = CurrentStageType == Define.StageType.Boss && CurrentBossType == Define.BossType.Twin;
        for (int i = 0; i < AxeSlots.Count; i++)
        {
            _stageAxeQueue.Add(AxeSlots[i]);
            _stageQueueSlotIndices.Add(i);
            _stageQueueSerials.Add(_axeSlotSerials[i]);
            if (duplicateForTwin)
            {
                _stageAxeQueue.Add(AxeSlots[i]);
                _stageQueueSlotIndices.Add(-1);
                _stageQueueSerials.Add(_axeSlotSerials[i] + 100);
            }
        }
        StageInitialAxeCount = _stageAxeQueue.Count;
        _usedStorageIndicesThisStage.Clear();
        ResetTwinHits(GetEffectiveTwinTargetCount(CurrentRound));

        RapidThrowComboCount = 0;
        _lastThrowTime = float.NegativeInfinity;
        _stageElapsedTime = 0f;
        _inFlightWeaponCount = 0;
        TargetPullCountThisStage = 0;
        _pendingDualHandHit = default;

        IsBlackoutActive = false;
        _blackoutDelay = GetEffectiveBlackoutDelay(CurrentBossType, CurrentRound);
        OnBlackoutStateChanged?.Invoke(false);

        IsUsingStorageWeapon = false;
        ActiveStorageIndex = -1;
        HasStartedInfiniteThrowWindow = false;
        EquipNextQueuedAxe();

        SetState(Define.GameState.Playing);

        OnScoreChanged?.Invoke(CurrentScore, TargetScore);
        OnAxeCountChanged?.Invoke(RemainingAxes, StageMaxAxeCount);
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

    public bool IsInfiniteThrowWeapon(Define.AxeType axeType)
    {
        if (Managers.Data != null && Managers.Data.AxeDict.TryGetValue(axeType, out Data.AxeData axeData))
            return axeData.isInfiniteThrows;

        return axeType == Define.AxeType.DuckDoll;
    }

    public void NotifyWeaponGrabbed(Define.AxeType axeType)
    {
        if (State != Define.GameState.Playing || !HasActiveWeapon)
            return;

        IsHoldingActiveWeapon = true;
        if (IsInfiniteThrowWeapon(CurrentWeaponType))
        {
            if (HasStartedInfiniteThrowWindow)
                IsWeaponTimerRunning = true;
        }
        else
        {
            IsWeaponTimerRunning = true;
        }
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
        return CanApplyStoredReplacementWeapon(storageIndex);
    }

    public bool EquipStorageWeapon(int storageIndex)
    {
        return TryApplyStoredReplacementWeapon(storageIndex);
    }

    public bool CanApplyStoredReplacementWeapon(int storageIndex)
    {
        return State == Define.GameState.Playing &&
               HasBasicAxe &&
               storageIndex >= 0 &&
               storageIndex < StorageWeapons.Count;
    }

    public bool TryApplyStoredReplacementWeapon(int storageIndex)
    {
        if (!CanApplyStoredReplacementWeapon(storageIndex))
            return false;

        EnsureAxeSlotSerialsAligned();

        Define.AxeType replacement = StorageWeapons[storageIndex];
        bool appliedInQueue = false;
        bool touchedFront = false;

        int minIdx = MinReorderableQueueIndex;
        for (int i = minIdx; i < _stageAxeQueue.Count; i++)
        {
            if (_stageAxeQueue[i] != Define.AxeType.Basic || i >= _stageQueueSlotIndices.Count)
                continue;

            int slotIdx = _stageQueueSlotIndices[i];
            if (slotIdx < 0 || slotIdx >= AxeSlots.Count || AxeSlots[slotIdx] != Define.AxeType.Basic)
                continue;

            AxeSlots[slotIdx] = replacement;
            _stageAxeQueue[i] = replacement;
            appliedInQueue = true;
            if (i == 0)
                touchedFront = true;

            if (IsTwinAxeDoubledStage)
            {
                for (int j = minIdx; j < _stageAxeQueue.Count; j++)
                {
                    if (_stageQueueSlotIndices[j] == -1 && _stageAxeQueue[j] == Define.AxeType.Basic)
                    {
                        _stageAxeQueue[j] = replacement;
                        break;
                    }
                }
            }
            break;
        }

        if (!appliedInQueue)
        {
            int fallbackSlot = AxeSlots.IndexOf(Define.AxeType.Basic);
            if (fallbackSlot < 0)
                return false;

            AxeSlots[fallbackSlot] = replacement;
        }

        StorageWeapons.RemoveAt(storageIndex);

        if (touchedFront)
            SyncActiveWeaponAfterQueueReorder(true);

        OnInventoryChanged?.Invoke();
        OnAxeCountChanged?.Invoke(RemainingAxes, StageMaxAxeCount);
        return true;
    }

    public bool IsReplacementWeaponType(Define.AxeType axeType)
    {
        if (Managers.Data != null && Managers.Data.AxeDict.TryGetValue(axeType, out Data.AxeData axeData))
            return axeData.isReplacementWeapon;

        return axeType == Define.AxeType.DuckDoll ||
               axeType == Define.AxeType.WizardRightHand ||
               axeType == Define.AxeType.WizardLeftHand ||
               axeType == Define.AxeType.Lightning;
    }

    public static string GetCardSubCategoryLabel(Data.UpgradeCardData card)
    {
        if (card == null)
            return string.Empty;

        switch (card.category)
        {
            case Define.UpgradeCategory.ZoneUpgrade:
                return "과녁 구역 강화";
            case Define.UpgradeCategory.BossRelic:
                return "보스 유물";
            case Define.UpgradeCategory.AxeUpgrade:
                if (card.isReplacement)
                    return "교체 무기";
                if (card.axeUpgradeType == Define.AxeUpgradeType.AllAxesBonusPlus10)
                    return "도끼 강화";
                return "도끼 획득";
            default:
                return card.category.ToString();
        }
    }

    public static int GetBossBonusNormalRewardCount(int round)
    {
        return 1 + Mathf.Max(1, round) / 2;
    }

    public Define.StageType PeekPendingRewardPoolType()
    {
        return _pendingRewardPoolQueue.Count > 0
            ? _pendingRewardPoolQueue.Peek()
            : CurrentStageType;
    }

    public bool ConsumePendingRewardPick()
    {
        if (_pendingRewardPoolQueue.Count == 0)
            return false;

        Define.StageType picked = _pendingRewardPoolQueue.Dequeue();
        if (CurrentStageType == Define.StageType.Boss && picked == Define.StageType.Normal)
            CurrentBossBonusNormalPicked++;

        return _pendingRewardPoolQueue.Count > 0;
    }

    public int CalculateHitScore(
        BladeHitResult bladeHit,
        Define.AxeType axeType,
        bool isDualSimultaneousHit = false)
    {
        return CalculateHitScore(
            bladeHit.Zone,
            axeType,
            bladeHit.HasGoldenSticker,
            bladeHit.HasTrapSticker,
            isDualSimultaneousHit);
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

        int baseWithStickers = zoneSpec != null ? zoneSpec.GetEffectiveBaseScore(centerBase, invertUpgradeBonus: hitTrapSticker) : 0;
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

        if (delta > 0 &&
            State == Define.GameState.Playing &&
            CurrentStageType == Define.StageType.Boss &&
            CurrentCommonPattern == Define.BossCommonPattern.Goose)
        {
            OnGooseRespawnRequested?.Invoke();
        }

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

    public void RelocateUnmatchedTwinHit(
        int oldTargetIndex,
        Define.TargetZone oldZone,
        int newTargetIndex,
        Define.TargetZone newZone,
        int newHitScore)
    {
        if (State != Define.GameState.Playing)
            return;

        if (oldTargetIndex >= 0 &&
            oldTargetIndex < _twinHitsPerTarget.Count &&
            oldZone != Define.TargetZone.Miss &&
            _twinHitsPerTarget[oldTargetIndex].TryGetValue(oldZone, out Queue<int> oldQueue) &&
            oldQueue.Count > 0)
        {
            oldQueue.Dequeue();
        }

        RegisterTwinHit(newTargetIndex, newZone, newHitScore);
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

        // DuckDoll allows infinite throws while its 7s fixed timer counts down after the first throw.
        if (HasActiveWeapon && CurrentWeaponType == axeType && IsInfiniteThrowWeapon(axeType))
        {
            if (!HasStartedInfiniteThrowWindow)
            {
                HasStartedInfiniteThrowWindow = true;
                MaxTime = GetWeaponTimeLimit(CurrentWeaponType);
                RemainingTime = MaxTime;
                OnTimeChanged?.Invoke(RemainingTime, MaxTime);
            }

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
            if (_stageQueueSlotIndices.Count > 0)
                _stageQueueSlotIndices.RemoveAt(0);
            if (_stageQueueSerials.Count > 0)
                _stageQueueSerials.RemoveAt(0);

            bool brokeGlass = false;
            if (penalized == Define.AxeType.Glass)
            {
                BreakGlassAxe();
                brokeGlass = true;
            }

            OnAxeCountChanged?.Invoke(RemainingAxes, StageMaxAxeCount);
            EquipNextQueuedAxe();
            OnPenaltyAxeConsumed?.Invoke(penalized, brokeGlass);

            if (!HasActiveWeapon && _inFlightWeaponCount == 0)
                EvaluateStageEnd();
        }
    }

    public void BreakGlassAxe()
    {
        EnsureAxeSlotSerialsAligned();
        int idx = AxeSlots.IndexOf(Define.AxeType.Glass);
        if (idx >= 0)
        {
            AxeSlots.RemoveAt(idx);
            if (idx < _axeSlotSerials.Count)
                _axeSlotSerials.RemoveAt(idx);
            for (int i = 0; i < _stageQueueSlotIndices.Count; i++)
            {
                if (_stageQueueSlotIndices[i] == idx)
                    _stageQueueSlotIndices[i] = -1;
                else if (_stageQueueSlotIndices[i] > idx)
                    _stageQueueSlotIndices[i]--;
            }

            OnInventoryChanged?.Invoke();
            OnAxeCountChanged?.Invoke(RemainingAxes, StageMaxAxeCount);
        }
    }

    public int GetQueuedAxeSerial(int queueIndex)
    {
        if (queueIndex >= 0 && queueIndex < _stageQueueSerials.Count)
            return _stageQueueSerials[queueIndex];

        return queueIndex + 1;
    }

    public int CountQueuedAxesOfType(Define.AxeType type) => CountAxesOfType(_stageAxeQueue, type);

    public bool CanMoveQueuedAxe(int queueIndex, int offset)
    {
        int minIdx = MinReorderableQueueIndex;
        int movableCount = _stageAxeQueue.Count - minIdx;
        return State == Define.GameState.Playing &&
               (offset == -1 || offset == 1) &&
               movableCount >= 2 &&
               queueIndex >= minIdx &&
               queueIndex < _stageAxeQueue.Count;
    }

    public bool CanPromoteQueuedAxe(int queueIndex)
    {
        int minIdx = MinReorderableQueueIndex;
        return State == Define.GameState.Playing &&
               queueIndex > minIdx &&
               queueIndex < _stageAxeQueue.Count;
    }

    public bool MoveQueuedAxeByOffset(int queueIndex, int offset)
    {
        if (!CanMoveQueuedAxe(queueIndex, offset))
            return false;

        int minIdx = MinReorderableQueueIndex;
        int lastIdx = _stageAxeQueue.Count - 1;
        bool touchedFront;

        if (offset == -1 && queueIndex == minIdx)
        {
            for (int i = minIdx; i < lastIdx; i++)
                SwapAdjacentQueuedAxes(i, i + 1);
            touchedFront = (minIdx == 0);
        }
        else if (offset == 1 && queueIndex == lastIdx)
        {
            for (int i = lastIdx; i > minIdx; i--)
                SwapAdjacentQueuedAxes(i, i - 1);
            touchedFront = (minIdx == 0);
        }
        else
        {
            int targetIndex = queueIndex + offset;
            SwapAdjacentQueuedAxes(queueIndex, targetIndex);
            touchedFront = (queueIndex == 0 || targetIndex == 0);
        }

        SyncActiveWeaponAfterQueueReorder(touchedFront);
        OnInventoryChanged?.Invoke();
        OnAxeCountChanged?.Invoke(RemainingAxes, StageMaxAxeCount);
        return true;
    }

    public bool MoveQueuedAxeToFront(int queueIndex)
    {
        if (!CanPromoteQueuedAxe(queueIndex))
            return false;

        int dest = MinReorderableQueueIndex;
        bool touchedFront = dest == 0;
        for (int i = queueIndex; i > dest; i--)
            SwapAdjacentQueuedAxes(i, i - 1);

        SyncActiveWeaponAfterQueueReorder(touchedFront);
        OnInventoryChanged?.Invoke();
        OnAxeCountChanged?.Invoke(RemainingAxes, StageMaxAxeCount);
        return true;
    }

    void SwapAdjacentQueuedAxes(int indexA, int indexB)
    {
        Define.AxeType tempAxe = _stageAxeQueue[indexA];
        _stageAxeQueue[indexA] = _stageAxeQueue[indexB];
        _stageAxeQueue[indexB] = tempAxe;

        if (indexA < _stageQueueSerials.Count && indexB < _stageQueueSerials.Count)
        {
            int tempSerial = _stageQueueSerials[indexA];
            _stageQueueSerials[indexA] = _stageQueueSerials[indexB];
            _stageQueueSerials[indexB] = tempSerial;
        }

        if (indexA >= _stageQueueSlotIndices.Count || indexB >= _stageQueueSlotIndices.Count)
            return;

        EnsureAxeSlotSerialsAligned();
        int slotA = _stageQueueSlotIndices[indexA];
        int slotB = _stageQueueSlotIndices[indexB];
        if (slotA >= 0 && slotA < AxeSlots.Count &&
            slotB >= 0 && slotB < AxeSlots.Count &&
            slotA != slotB)
        {
            Define.AxeType tempSlot = AxeSlots[slotA];
            AxeSlots[slotA] = AxeSlots[slotB];
            AxeSlots[slotB] = tempSlot;

            int tempSlotSerial = _axeSlotSerials[slotA];
            _axeSlotSerials[slotA] = _axeSlotSerials[slotB];
            _axeSlotSerials[slotB] = tempSlotSerial;
        }
        else
        {
            _stageQueueSlotIndices[indexA] = slotB;
            _stageQueueSlotIndices[indexB] = slotA;
        }
    }

    void SyncActiveWeaponAfterQueueReorder(bool touchedFront)
    {
        if (!touchedFront || IsUsingStorageWeapon || _stageAxeQueue.Count == 0 || IsFrontQueuedAxeLocked)
            return;

        Define.AxeType nextType = _stageAxeQueue[0];
        bool preserveRunningTimer = IsWeaponTimerRunning && !IsInfiniteThrowWeapon(nextType);
        float prevRemaining = RemainingTime;

        CurrentWeaponType = nextType;
        HasActiveWeapon = true;
        IsHoldingActiveWeapon = false;
        HasStartedInfiniteThrowWindow = false;
        MaxTime = GetWeaponTimeLimit(CurrentWeaponType);
        RemainingTime = preserveRunningTimer ? Mathf.Clamp(prevRemaining, 0.5f, MaxTime) : MaxTime;
        if (!preserveRunningTimer)
            IsWeaponTimerRunning = false;

        OnTimeChanged?.Invoke(RemainingTime, MaxTime);
        OnActiveWeaponChanged?.Invoke(CurrentWeaponType, true);
    }

    public void CompleteStage()
    {
        if (State != Define.GameState.Playing)
            return;

        IsWeaponTimerRunning = false;
        IsHoldingActiveWeapon = false;
        IsWeaponTimerPaused = false;

        _pendingRewardPoolQueue.Clear();
        CurrentBossBonusNormalTotal = 0;
        CurrentBossBonusNormalPicked = 0;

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

            _pendingRewardPoolQueue.Enqueue(Define.StageType.Boss);
            int bonusNormalCount = GetBossBonusNormalRewardCount(CurrentRound);
            CurrentBossBonusNormalTotal = bonusNormalCount;
            for (int i = 0; i < bonusNormalCount; i++)
                _pendingRewardPoolQueue.Enqueue(Define.StageType.Normal);
        }
        else
        {
            _pendingRewardPoolQueue.Enqueue(Define.StageType.Normal);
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
                if (card.isReplacement && !CanAcquireReplacementWeapon)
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
            Define.TargetZone targetZone = Define.TargetZone.Miss;
            if (card != null && card.category == Define.UpgradeCategory.ZoneUpgrade &&
                card.zoneUpgradeType != Define.ZoneUpgradeType.AllZonesScorePerRound)
            {
                targetZone = (Define.TargetZone)UnityEngine.Random.Range(1, Define.TARGET_ZONE_COUNT + 1);
            }

            entries.Add(new RewardChoiceEntry
            {
                Card = card,
                TargetZone = targetZone,
                RoundContext = CurrentRound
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

        EnsureAxeSlotSerialsAligned();

        if (slotIndex < 0 || slotIndex >= AxeSlots.Count || AxeSlots[slotIndex] == Define.AxeType.Siamese)
        {
            slotIndex = AxeSlots.FindIndex(a => a == Define.AxeType.Basic);
            if (slotIndex < 0)
                slotIndex = AxeSlots.FindIndex(a => a != Define.AxeType.Siamese && !IsReplacementWeaponType(a));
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

        EnsureAxeSlotSerialsAligned();
        AxeSlots.Add(AxeSlots[slotIndex]);
        _axeSlotSerials.Add(_nextAxeSerial++);
        PendingCopierSelection = false;
        OnInventoryChanged?.Invoke();
        OnAxeCountChanged?.Invoke(RemainingAxes, StageMaxAxeCount);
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
        HasStartedInfiniteThrowWindow = false;
        StageInitialAxeCount = 0;
        _inFlightWeaponCount = 0;
        _pendingDualHandHit = default;
        _stageAxeQueue.Clear();
        _stageQueueSlotIndices.Clear();
        _stageQueueSerials.Clear();
        _usedStorageIndicesThisStage.Clear();
        _bossCycleOrder.Clear();
        _pendingRewardPoolQueue.Clear();
        CurrentBossBonusNormalTotal = 0;
        CurrentBossBonusNormalPicked = 0;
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
        if (card.zoneUpgradeType == Define.ZoneUpgradeType.AllZonesScorePerRound)
        {
            int step = card.intValue > 0 ? card.intValue : Define.ALL_ZONES_ROUND_SCORE_STEP;
            int delta = step * Mathf.Max(1, CurrentRound);
            for (int i = 0; i < ZoneSpecs.Length; i++)
            {
                TargetZoneRuntimeData zSpec = ZoneSpecs[i];
                if (zSpec == null)
                    continue;

                zSpec.BaseScore += delta;
                OnZoneUpgraded?.Invoke((Define.TargetZone)(i + 1), zSpec);
            }
            return;
        }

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
                AcquireOrStoreReplacementWeapon(Define.AxeType.DuckDoll);
                break;
            case Define.AxeUpgradeType.ReplaceWizardRightHand:
                AcquireOrStoreReplacementWeapon(Define.AxeType.WizardRightHand);
                break;
            case Define.AxeUpgradeType.ReplaceWizardLeftHand:
                AcquireOrStoreReplacementWeapon(Define.AxeType.WizardLeftHand);
                break;
            case Define.AxeUpgradeType.ReplaceLightning:
                AcquireOrStoreReplacementWeapon(Define.AxeType.Lightning);
                break;
        }
    }

    void AddAxeToSlots(Define.AxeType axeType, int count)
    {
        EnsureAxeSlotSerialsAligned();
        int added = 0;
        for (int i = 0; i < count && AxeSlots.Count < Define.MAX_AXE_COUNT; i++)
        {
            AxeSlots.Add(axeType);
            _axeSlotSerials.Add(_nextAxeSerial++);
            added++;
        }

        if (added > 0)
        {
            OnInventoryChanged?.Invoke();
            OnAxeCountChanged?.Invoke(RemainingAxes, StageMaxAxeCount);
        }
    }

    void EnsureAxeSlotSerialsAligned()
    {
        while (_axeSlotSerials.Count > AxeSlots.Count)
            _axeSlotSerials.RemoveAt(_axeSlotSerials.Count - 1);
        while (_axeSlotSerials.Count < AxeSlots.Count)
            _axeSlotSerials.Add(_nextAxeSerial++);
    }

    bool AcquireOrStoreReplacementWeapon(Define.AxeType replacementWeapon)
    {
        EnsureAxeSlotSerialsAligned();
        if (HasBasicAxe)
        {
            int replaceIdx = AxeSlots.IndexOf(Define.AxeType.Basic);
            if (replaceIdx >= 0)
            {
                AxeSlots[replaceIdx] = replacementWeapon;
                OnInventoryChanged?.Invoke();
                OnAxeCountChanged?.Invoke(RemainingAxes, StageMaxAxeCount);
                return true;
            }
        }

        if (!CanStoreReplacementWeapon)
            return false;

        StorageWeapons.Add(replacementWeapon);
        OnInventoryChanged?.Invoke();
        OnAxeCountChanged?.Invoke(RemainingAxes, StageMaxAxeCount);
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
        HasStartedInfiniteThrowWindow = false;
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
        if (idx < _stageQueueSlotIndices.Count)
            _stageQueueSlotIndices.RemoveAt(idx);
        if (idx < _stageQueueSerials.Count)
            _stageQueueSerials.RemoveAt(idx);
        OnAxeCountChanged?.Invoke(RemainingAxes, StageMaxAxeCount);
    }

    void EquipNextQueuedAxe()
    {
        IsWeaponTimerRunning = false;
        IsHoldingActiveWeapon = false;
        IsWeaponTimerPaused = false;
        HasStartedInfiniteThrowWindow = false;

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
        if (axeType == Define.AxeType.WizardRightHand ||
            axeType == Define.AxeType.WizardLeftHand ||
            axeType == Define.AxeType.Lightning)
            return 0f;

        return 1.0f;
    }

    bool IsNoScoreWeapon(Define.AxeType axeType)
    {
        if (Managers.Data != null && Managers.Data.AxeDict.TryGetValue(axeType, out Data.AxeData axeData))
            return axeData.dealsNoScore;

        return axeType == Define.AxeType.WizardRightHand ||
               axeType == Define.AxeType.WizardLeftHand ||
               axeType == Define.AxeType.Lightning;
    }

    public bool WeaponRequiresTwoHands(Define.AxeType axeType)
    {
        if (Managers.Data != null && Managers.Data.AxeDict.TryGetValue(axeType, out Data.AxeData axeData))
            return axeData.requiresTwoHands;

        return axeType == Define.AxeType.Big;
    }

    public bool TryPeekWeaponForHandSlot(int alreadyHeldCount, out Define.AxeType weaponType)
    {
        weaponType = Define.AxeType.Basic;
        if (State != Define.GameState.Playing || !HasActiveWeapon)
            return false;

        if (alreadyHeldCount <= 0)
        {
            weaponType = CurrentWeaponType;
            return true;
        }

        if (!IsDualWieldEnabled)
            return false;

        if (IsUsingStorageWeapon)
        {
            if (IsInfiniteThrowWeapon(CurrentWeaponType))
            {
                weaponType = CurrentWeaponType;
                return true;
            }
            return false;
        }

        if (IsInfiniteThrowWeapon(CurrentWeaponType))
        {
            weaponType = CurrentWeaponType;
            return true;
        }

        if (_stageAxeQueue.Count <= alreadyHeldCount)
            return false;

        Define.AxeType candidate = _stageAxeQueue[alreadyHeldCount];
        if (WeaponRequiresTwoHands(candidate) || WeaponRequiresTwoHands(_stageAxeQueue[0]))
            return false;

        weaponType = candidate;
        return true;
    }

    public int EvaluateDualHandSameZoneBonus(Define.HandSide thrownHand, int targetKey, Define.TargetZone zone, int earnedScore)
    {
        if (!IsDualWieldEnabled || (thrownHand != Define.HandSide.Left && thrownHand != Define.HandSide.Right))
        {
            _pendingDualHandHit = default;
            return 0;
        }

        if (zone == Define.TargetZone.Miss || earnedScore <= 0)
        {
            if (_pendingDualHandHit.HasValue && _pendingDualHandHit.Hand != thrownHand)
                _pendingDualHandHit = default;
            return 0;
        }

        if (_pendingDualHandHit.HasValue && _pendingDualHandHit.Hand != thrownHand)
        {
            bool matched = _pendingDualHandHit.TargetKey == targetKey && _pendingDualHandHit.Zone == zone;
            int prevScore = _pendingDualHandHit.EarnedScore;
            _pendingDualHandHit = default;

            if (matched)
                return Mathf.RoundToInt((prevScore + earnedScore) * (Define.DUAL_HIT_MULTIPLIER - 1f));

            return 0;
        }

        _pendingDualHandHit = new PendingDualHandHit
        {
            HasValue = true,
            Hand = thrownHand,
            TargetKey = targetKey,
            Zone = zone,
            EarnedScore = earnedScore
        };
        return 0;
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
