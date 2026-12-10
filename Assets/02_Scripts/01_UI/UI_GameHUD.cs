using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_GameHUD : UI_Scene
{
    enum Texts
    {
        StageText,
        TimerText,
        ScoreText,
        WarningText,
        HitFeedbackText,
        AxeCountText,
        AxeSlotsText,
        StorageText0,
        StorageText1,
        StorageText2,
    }

    enum Images
    {
        ScoreFillImage,
    }

    enum Buttons
    {
        StorageBtn0,
        StorageBtn1,
        StorageBtn2,
    }

    PlayZoneBounds _playZoneBounds;
    float _hitFeedbackTimer;
    readonly StringBuilder _sb = new StringBuilder();

    public override bool Init()
    {
        if (!base.Init())
            return false;

        BindText(typeof(Texts));
        BindImage(typeof(Images));
        BindButton(typeof(Buttons));

        for (int i = 0; i < Define.MAX_STORAGE_COUNT; i++)
        {
            int idx = i;
            Button btn = GetButton((int)Buttons.StorageBtn0 + i);
            if (btn != null)
                btn.onClick.AddListener(() => OnClickStorageSlot(idx));
        }

        _playZoneBounds = Object.FindAnyObjectByType<PlayZoneBounds>();
        SubscribeEvents();
        RefreshAll();
        return true;
    }

    void OnDestroy()
    {
        UnsubscribeEvents();
    }

    void Update()
    {
        if (_hitFeedbackTimer > 0f)
        {
            _hitFeedbackTimer -= Time.deltaTime;
            if (_hitFeedbackTimer <= 0f)
            {
                TMP_Text fb = GetText((int)Texts.HitFeedbackText);
                if (fb != null)
                    fb.text = string.Empty;
            }
        }

        RefreshWarning();
        RefreshTimer();
    }

    public void BindPlayZone(PlayZoneBounds bounds)
    {
        _playZoneBounds = bounds;
    }

    void SubscribeEvents()
    {
        if (Managers.Game != null)
        {
            Managers.Game.OnStageStarted += HandleStageStarted;
            Managers.Game.OnScoreChanged += HandleScoreChanged;
            Managers.Game.OnTimeChanged += HandleTimeChanged;
            Managers.Game.OnAxeCountChanged += HandleAxeCountChanged;
            Managers.Game.OnActiveWeaponChanged += HandleActiveWeaponChanged;
            Managers.Game.OnInventoryChanged += HandleInventoryChanged;
            Managers.Game.OnBlackoutStateChanged += HandleBlackoutChanged;
            Managers.Game.OnPenaltyAxeConsumed += HandlePenaltyAxeConsumed;
            Managers.Game.OnAxeTimedOut += HandleAxeTimedOut;
        }

        TargetBase.OnAnyTargetHit += HandleTargetHit;
    }

    void UnsubscribeEvents()
    {
        if (Managers.Game != null)
        {
            Managers.Game.OnStageStarted -= HandleStageStarted;
            Managers.Game.OnScoreChanged -= HandleScoreChanged;
            Managers.Game.OnTimeChanged -= HandleTimeChanged;
            Managers.Game.OnAxeCountChanged -= HandleAxeCountChanged;
            Managers.Game.OnActiveWeaponChanged -= HandleActiveWeaponChanged;
            Managers.Game.OnInventoryChanged -= HandleInventoryChanged;
            Managers.Game.OnBlackoutStateChanged -= HandleBlackoutChanged;
            Managers.Game.OnPenaltyAxeConsumed -= HandlePenaltyAxeConsumed;
            Managers.Game.OnAxeTimedOut -= HandleAxeTimedOut;
        }

        TargetBase.OnAnyTargetHit -= HandleTargetHit;
    }

    public void RefreshAll()
    {
        if (Managers.Game == null)
            return;

        RefreshStageHeader();
        RefreshScore(Managers.Game.CurrentScore, Managers.Game.TargetScore);
        RefreshTimer();
        RefreshAxeSlots();
        RefreshStorageButtons();
        RefreshWarning();
    }

    void HandleStageStarted(int round, Define.StageType stageType, Define.BossType bossType)
    {
        ShowFeedbackMessage(string.Empty, Color.white, 0f);
        RefreshAll();
    }

    void HandleScoreChanged(int currentScore, int targetScore)
    {
        RefreshScore(currentScore, targetScore);
    }

    void HandleTimeChanged(float remaining, float maxTime)
    {
        RefreshTimer();
    }

    void HandleAxeCountChanged(int remaining, int maxCount)
    {
        RefreshAxeSlots();
    }

    void HandleActiveWeaponChanged(Define.AxeType weaponType, bool isStorage)
    {
        RefreshAxeSlots();
        RefreshStorageButtons();
        RefreshTimer();
    }

    void HandleInventoryChanged()
    {
        RefreshAxeSlots();
        RefreshStorageButtons();
    }

    void HandleBlackoutChanged(bool isBlackout)
    {
        RefreshScore(Managers.Game.CurrentScore, Managers.Game.TargetScore);
    }

    void HandlePenaltyAxeConsumed(Define.AxeType axeType, bool brokeGlass)
    {
        string msg = brokeGlass
            ? "발판 이탈! 유리 도끼 영구 파괴!"
            : $"발판 이탈 페널티! {GetWeaponDisplayName(axeType)} 1개 소모";
        ShowFeedbackMessage(msg, new Color(1f, 0.35f, 0.35f), 2.2f);
        RefreshAxeSlots();
        RefreshStorageButtons();
    }

    void HandleAxeTimedOut(Define.AxeType axeType)
    {
        ShowFeedbackMessage($"시간 초과! {GetWeaponDisplayName(axeType)} 소모", new Color(1f, 0.65f, 0.25f), 1.8f);
    }

    void HandleTargetHit(Define.TargetZone zone, int earnedScore, bool hitGolden, bool hitTrap)
    {
        if (Managers.Game != null && Managers.Game.IsBlackoutActive)
            return;

        if (zone == Define.TargetZone.Miss)
        {
            ShowFeedbackMessage("빗나감! 1초 후 다음 도끼", new Color(0.85f, 0.85f, 0.85f), 1.2f);
            return;
        }

        string stickerTag = hitGolden ? " [황금+70]" : (hitTrap ? " [함정-70]" : string.Empty);
        Color color = hitTrap ? new Color(1f, 0.4f, 0.4f) : new Color(0.35f, 1f, 0.55f);
        ShowFeedbackMessage($"{(int)zone}구역 적중{stickerTag}! +{earnedScore}점", color, 1.8f);
    }

    void ShowFeedbackMessage(string message, Color color, float duration)
    {
        TMP_Text fb = GetText((int)Texts.HitFeedbackText);
        if (fb == null)
            return;

        fb.text = message;
        fb.color = color;
        _hitFeedbackTimer = duration;
    }

    void RefreshStageHeader()
    {
        TMP_Text stageText = GetText((int)Texts.StageText);
        if (stageText == null || Managers.Game == null)
            return;

        if (Managers.Game.CurrentStageType == Define.StageType.Normal)
        {
            stageText.text = $"R{Managers.Game.CurrentRound} 일반 스테이지";
        }
        else
        {
            string bossName = Managers.Data != null &&
                              Managers.Data.BossDict.TryGetValue(Managers.Game.CurrentBossType, out Data.BossData bd)
                ? bd.displayName
                : Managers.Game.CurrentBossType.ToString();
            stageText.text = $"R{Managers.Game.CurrentRound} 보스 - {bossName}";
        }
    }

    void RefreshScore(int currentScore, int targetScore)
    {
        TMP_Text scoreText = GetText((int)Texts.ScoreText);
        Image fill = GetImage((int)Images.ScoreFillImage);

        if (Managers.Game != null && Managers.Game.IsBlackoutActive)
        {
            if (scoreText != null)
                scoreText.text = "점수: ??? / ??? (암전)";
            if (fill != null)
                fill.fillAmount = 0f;
            return;
        }

        if (scoreText != null)
            scoreText.text = $"점수: {currentScore} / {targetScore}";

        if (fill != null)
            fill.fillAmount = targetScore > 0 ? Mathf.Clamp01((float)currentScore / targetScore) : 0f;
    }

    void RefreshTimer()
    {
        TMP_Text timerText = GetText((int)Texts.TimerText);
        if (timerText == null || Managers.Game == null)
            return;

        if (!Managers.Game.HasActiveWeapon)
        {
            timerText.text = "대기 중";
            timerText.color = Color.white;
            return;
        }

        if (!Managers.Game.IsWeaponTimerRunning)
        {
            timerText.text = $"그랩 대기 ({Managers.Game.RemainingTime:0.0}s)";
            timerText.color = new Color(0.85f, 0.95f, 1f);
            return;
        }

        timerText.text = $"남은 시간: {Managers.Game.RemainingTime:0.0}s";
        timerText.color = Managers.Game.RemainingTime <= 5f
            ? new Color(1f, 0.35f, 0.35f)
            : Color.white;
    }

    void RefreshAxeSlots()
    {
        if (Managers.Game == null)
            return;

        TMP_Text countText = GetText((int)Texts.AxeCountText);
        if (countText != null)
            countText.text = $"도끼: {Managers.Game.RemainingAxes} / {Managers.Game.MaxAxeCount}";

        TMP_Text slotsText = GetText((int)Texts.AxeSlotsText);
        if (slotsText == null)
            return;

        _sb.Clear();
        if (Managers.Game.IsUsingStorageWeapon)
            _sb.AppendLine($"▶ [보관함] {GetWeaponDisplayName(Managers.Game.CurrentWeaponType)}");

        IReadOnlyList<Define.AxeType> queue = Managers.Game.StageAxeQueue;
        for (int i = 0; i < queue.Count; i++)
        {
            bool isCurrent = !Managers.Game.IsUsingStorageWeapon && i == 0;
            _sb.Append(isCurrent ? "▶ " : "• ");
            _sb.Append(GetWeaponDisplayName(queue[i]));
            if (i < queue.Count - 1)
                _sb.AppendLine();
        }

        if (queue.Count == 0 && !Managers.Game.IsUsingStorageWeapon)
            _sb.Append("남은 도끼 없음");

        slotsText.text = _sb.ToString();
    }

    void RefreshStorageButtons()
    {
        if (Managers.Game == null)
            return;

        for (int i = 0; i < Define.MAX_STORAGE_COUNT; i++)
        {
            Button btn = GetButton((int)Buttons.StorageBtn0 + i);
            TMP_Text txt = GetText((int)Texts.StorageText0 + i);

            bool hasWeapon = i < Managers.Game.StorageWeapons.Count;
            bool canEquip = hasWeapon && Managers.Game.CanEquipStorageWeapon(i);

            if (btn != null)
                btn.interactable = canEquip;

            if (txt != null)
            {
                if (!hasWeapon)
                {
                    txt.text = $"보관함 {i + 1}\n(비어있음)";
                }
                else
                {
                    string weaponName = GetWeaponDisplayName(Managers.Game.StorageWeapons[i]);
                    bool used = Managers.Game.IsStorageWeaponUsedThisStage(i);
                    txt.text = used ? $"{weaponName}\n(사용됨)" : $"[{i + 1}] {weaponName}";
                }
            }
        }
    }

    void RefreshWarning()
    {
        TMP_Text warningText = GetText((int)Texts.WarningText);
        if (warningText == null)
            return;

        if (_playZoneBounds == null)
            _playZoneBounds = Object.FindAnyObjectByType<PlayZoneBounds>();

        if (_playZoneBounds != null && !_playZoneBounds.IsPlayerInside)
        {
            warningText.text = $"발판 이탈 경고! {_playZoneBounds.SecondsUntilNextPenalty:0.0}s 후 도끼 소모";
            warningText.color = new Color(1f, 0.25f, 0.25f);
        }
        else
        {
            warningText.text = string.Empty;
        }
    }

    void OnClickStorageSlot(int index)
    {
        if (Managers.Game == null)
            return;

        Managers.Game.EquipStorageWeapon(index);
    }

    static string GetWeaponDisplayName(Define.AxeType axeType)
    {
        if (Managers.Data != null && Managers.Data.AxeDict.TryGetValue(axeType, out Data.AxeData data) && !string.IsNullOrEmpty(data.displayName))
            return data.displayName;

        return axeType.ToString();
    }
}
