using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_GameHUD : UI_Scene
{
    const int AXE_ROWS_PER_PAGE = 6;

    enum Texts
    {
        StageText,
        TimerText,
        ScoreText,
        WarningText,
        HitFeedbackText,
        AxeCountText,
        AxeOrderHintText,
        AxeSlotsText,
        AxePageText,
        AxeRowText0,
        AxeRowText1,
        AxeRowText2,
        AxeRowText3,
        AxeRowText4,
        AxeRowText5,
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
        AxeRowMainBtn0,
        AxeRowMainBtn1,
        AxeRowMainBtn2,
        AxeRowMainBtn3,
        AxeRowMainBtn4,
        AxeRowMainBtn5,
        AxeRowUpBtn0,
        AxeRowUpBtn1,
        AxeRowUpBtn2,
        AxeRowUpBtn3,
        AxeRowUpBtn4,
        AxeRowUpBtn5,
        AxeRowDownBtn0,
        AxeRowDownBtn1,
        AxeRowDownBtn2,
        AxeRowDownBtn3,
        AxeRowDownBtn4,
        AxeRowDownBtn5,
        AxePagePrevBtn,
        AxePageNextBtn,
    }

    PlayZoneBounds _playZoneBounds;
    VRThrowController _throwController;
    Canvas[] _childCanvases;
    Camera _boundCamera;
    float _hitFeedbackTimer;
    float _orderHintTimer;
    string _orderHintOverride;
    int _axePage;
    bool _lastFrontLocked;
    bool _lastHoldingState;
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

        for (int row = 0; row < AXE_ROWS_PER_PAGE; row++)
        {
            int capturedRow = row;
            Button mainBtn = GetButton((int)Buttons.AxeRowMainBtn0 + row);
            if (mainBtn != null)
                mainBtn.onClick.AddListener(() => OnClickPromoteRow(capturedRow));

            Button upBtn = GetButton((int)Buttons.AxeRowUpBtn0 + row);
            if (upBtn != null)
                upBtn.onClick.AddListener(() => OnClickMoveRow(capturedRow, -1));

            Button downBtn = GetButton((int)Buttons.AxeRowDownBtn0 + row);
            if (downBtn != null)
                downBtn.onClick.AddListener(() => OnClickMoveRow(capturedRow, 1));
        }

        Button prevBtn = GetButton((int)Buttons.AxePagePrevBtn);
        if (prevBtn != null)
            prevBtn.onClick.AddListener(() => ChangeAxePage(-1));

        Button nextBtn = GetButton((int)Buttons.AxePageNextBtn);
        if (nextBtn != null)
            nextBtn.onClick.AddListener(() => ChangeAxePage(1));

        _childCanvases = GetComponentsInChildren<Canvas>(true);
        _playZoneBounds = Object.FindAnyObjectByType<PlayZoneBounds>();
        SubscribeEvents();
        EnsureCanvasCameras();
        RefreshAll();
        return true;
    }

    void OnDestroy()
    {
        UnsubscribeEvents();
    }

    void Update()
    {
        EnsureCanvasCameras();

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

        if (Managers.Game != null &&
            (Managers.Game.IsFrontQueuedAxeLocked != _lastFrontLocked ||
             Managers.Game.IsHoldingActiveWeapon != _lastHoldingState))
        {
            _lastFrontLocked = Managers.Game.IsFrontQueuedAxeLocked;
            _lastHoldingState = Managers.Game.IsHoldingActiveWeapon;
            RefreshAxeSlots();
        }

        if (_orderHintTimer > 0f)
        {
            _orderHintTimer -= Time.deltaTime;
            if (_orderHintTimer <= 0f)
            {
                _orderHintOverride = null;
                RefreshAxeOrderHintText();
            }
        }

        RefreshWarning();
        RefreshTimer();
    }

    public void BindPlayZone(PlayZoneBounds bounds)
    {
        _playZoneBounds = bounds;
    }

    void EnsureCanvasCameras()
    {
        if (_childCanvases == null || _childCanvases.Length == 0)
            _childCanvases = GetComponentsInChildren<Canvas>(true);

        Camera cam = null;
        if (Managers.Object != null && Managers.Object.PlayerRig != null && Managers.Object.PlayerRig.HeadTransform != null)
            cam = Managers.Object.PlayerRig.HeadTransform.GetComponent<Camera>();
        if (cam == null)
            cam = Camera.main;

        if (cam == null || cam == _boundCamera)
            return;

        _boundCamera = cam;
        for (int i = 0; i < _childCanvases.Length; i++)
        {
            if (_childCanvases[i] != null)
                _childCanvases[i].worldCamera = cam;
        }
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
        TargetBase.OnSpecialActionFeedback += HandleSpecialActionFeedback;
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
        TargetBase.OnSpecialActionFeedback -= HandleSpecialActionFeedback;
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
        _axePage = 0;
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
        if (Managers.Game != null && Managers.Game.IsInfiniteThrowWeapon(axeType))
        {
            ShowFeedbackMessage($"{GetWeaponDisplayName(axeType)} 7초 종료! 다음 도끼로 전환", new Color(0.55f, 0.92f, 1f), 1.8f);
            return;
        }

        ShowFeedbackMessage($"시간 초과! {GetWeaponDisplayName(axeType)} 소모", new Color(1f, 0.65f, 0.25f), 1.8f);
    }

    void HandleTargetHit(BladeHitResult hit, int earnedScore)
    {
        if (Managers.Game != null && Managers.Game.IsBlackoutActive)
            return;

        if (!hit.IsHit)
        {
            ShowFeedbackMessage("빗나감! 1초 후 다음 도끼", new Color(0.85f, 0.85f, 0.85f), 1.2f);
            return;
        }

        string stickerTag = hit.HasGoldenSticker ? " [+70 스티커]" : (hit.HasTrapSticker ? " [함정-70]" : string.Empty);
        Color color = hit.HasTrapSticker ? new Color(0.78f, 0.45f, 1f) : new Color(0.35f, 1f, 0.55f);
        ShowFeedbackMessage($"{(int)hit.Zone}구역 적중{stickerTag}! +{earnedScore}점", color, 1.8f);
    }

    void HandleSpecialActionFeedback(string message, Color color)
    {
        if (Managers.Game != null && Managers.Game.IsBlackoutActive)
            return;

        ShowFeedbackMessage(message, color, 2.0f);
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
            string twinTag = Managers.Game.IsTwinAxeDoubledStage ? " (도끼 x2)" : string.Empty;
            stageText.text = $"R{Managers.Game.CurrentRound} 보스 - {bossName}{twinTag}";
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
            bool waitFirstThrow = Managers.Game.IsInfiniteThrowWeapon(Managers.Game.CurrentWeaponType);
            timerText.text = waitFirstThrow
                ? $"첫 투척 시 시작 ({Managers.Game.RemainingTime:0.0}s)"
                : $"그랩 대기 ({Managers.Game.RemainingTime:0.0}s)";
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

        _lastFrontLocked = Managers.Game.IsFrontQueuedAxeLocked;
        _lastHoldingState = Managers.Game.IsHoldingActiveWeapon;

        TMP_Text countText = GetText((int)Texts.AxeCountText);
        if (countText != null)
        {
            string twinSuffix = Managers.Game.IsTwinAxeDoubledStage ? " (x2)" : string.Empty;
            countText.text = $"도끼 거치대: {Managers.Game.RemainingAxes} / {Managers.Game.StageMaxAxeCount}{twinSuffix}";
        }

        RefreshAxeOrderHintText();

        IReadOnlyList<Define.AxeType> queue = Managers.Game.StageAxeQueue;
        int totalPages = Mathf.Max(1, Mathf.CeilToInt(queue.Count / (float)AXE_ROWS_PER_PAGE));
        _axePage = Mathf.Clamp(_axePage, 0, totalPages - 1);

        bool showPaging = totalPages > 1;
        TMP_Text pageText = GetText((int)Texts.AxePageText);
        if (pageText != null)
        {
            pageText.gameObject.SetActive(showPaging);
            pageText.text = $"{_axePage + 1} / {totalPages}";
        }

        Button prevBtn = GetButton((int)Buttons.AxePagePrevBtn);
        if (prevBtn != null)
        {
            prevBtn.gameObject.SetActive(showPaging);
            prevBtn.interactable = _axePage > 0;
        }

        Button nextBtn = GetButton((int)Buttons.AxePageNextBtn);
        if (nextBtn != null)
        {
            nextBtn.gameObject.SetActive(showPaging);
            nextBtn.interactable = _axePage < totalPages - 1;
        }

        TMP_Text slotsText = GetText((int)Texts.AxeSlotsText);
        if (slotsText != null)
        {
            _sb.Clear();
            if (Managers.Game.IsUsingStorageWeapon)
                _sb.AppendLine($"▶ [보관함] {GetWeaponDisplayName(Managers.Game.CurrentWeaponType)}");
            if (queue.Count == 0)
                _sb.Append("남은 도끼 없음");

            slotsText.text = _sb.ToString();
            slotsText.gameObject.SetActive(queue.Count == 0 || Managers.Game.IsUsingStorageWeapon);
        }

        int startIndex = _axePage * AXE_ROWS_PER_PAGE;
        for (int row = 0; row < AXE_ROWS_PER_PAGE; row++)
        {
            int qIdx = startIndex + row;
            Button mainBtn = GetButton((int)Buttons.AxeRowMainBtn0 + row);
            Button upBtn = GetButton((int)Buttons.AxeRowUpBtn0 + row);
            Button downBtn = GetButton((int)Buttons.AxeRowDownBtn0 + row);
            TMP_Text rowTxt = GetText((int)Texts.AxeRowText0 + row);

            bool valid = qIdx < queue.Count;
            if (mainBtn != null) mainBtn.gameObject.SetActive(valid);
            if (upBtn != null)
            {
                upBtn.gameObject.SetActive(valid);
                upBtn.interactable = true;
            }
            if (downBtn != null)
            {
                downBtn.gameObject.SetActive(valid);
                downBtn.interactable = true;
            }

            if (!valid)
                continue;

            bool isCurrent = !Managers.Game.IsUsingStorageWeapon && qIdx == 0;
            bool isLockedSlot = qIdx < Managers.Game.MinReorderableQueueIndex;
            bool holdingCurrent = isCurrent && Managers.Game.IsHoldingActiveWeapon;

            if (rowTxt != null)
            {
                string prefix = isCurrent ? "▶ " : $"{qIdx + 1}. ";
                string statusTag = isLockedSlot && isCurrent
                    ? " [투척중]"
                    : (holdingCurrent ? " [손에 쥠]" : (isCurrent ? " [집기]" : string.Empty));
                rowTxt.text = $"{prefix}{FormatQueuedWeaponLabel(qIdx, queue[qIdx])}{statusTag}";
                rowTxt.color = isCurrent ? new Color(1f, 0.94f, 0.62f) : Color.white;
            }

            if (mainBtn != null)
            {
                Image bg = mainBtn.GetComponent<Image>();
                if (bg != null)
                {
                    bg.color = isCurrent
                        ? new Color(0.28f, 0.72f, 0.42f, 1f)
                        : Color.white;
                }
                mainBtn.interactable = isCurrent ? !holdingCurrent : Managers.Game.CanPromoteQueuedAxe(qIdx);
            }
        }
    }

    void RefreshAxeOrderHintText()
    {
        TMP_Text hintText = GetText((int)Texts.AxeOrderHintText);
        if (hintText == null || Managers.Game == null)
            return;

        if (!string.IsNullOrEmpty(_orderHintOverride))
        {
            hintText.text = _orderHintOverride;
            hintText.color = new Color(0.55f, 1f, 0.72f);
            return;
        }

        hintText.color = new Color(0.86f, 0.90f, 0.96f);
        hintText.text = Managers.Game.IsFrontQueuedAxeLocked
            ? "오리 인형 7초 투척 중 (대기 순서만 변경)"
            : "1번 클릭: 도끼 집기 · 대기 클릭/▲▼: 순서 변경";
    }

    void RefreshStorageButtons()
    {
        if (Managers.Game == null)
            return;

        bool hasBasic = Managers.Game.HasBasicAxe;
        for (int i = 0; i < Define.MAX_STORAGE_COUNT; i++)
        {
            Button btn = GetButton((int)Buttons.StorageBtn0 + i);
            TMP_Text txt = GetText((int)Texts.StorageText0 + i);

            bool hasWeapon = i < Managers.Game.StorageWeapons.Count;
            bool canApply = hasWeapon && Managers.Game.CanApplyStoredReplacementWeapon(i);

            if (btn != null)
            {
                btn.gameObject.SetActive(hasWeapon || i == 0);
                btn.interactable = canApply;
            }

            if (txt != null)
            {
                if (!hasWeapon)
                {
                    txt.text = "기본 도끼가 없을 때\n교체 무기가 여기에 보관됩니다";
                }
                else
                {
                    string weaponName = GetWeaponDisplayName(Managers.Game.StorageWeapons[i]);
                    txt.text = hasBasic
                        ? $"[{i + 1}] {weaponName}\n클릭: 기본 도끼와 교체"
                        : $"{weaponName}\n(기본 도끼 획득 시 교체 가능)";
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

        if (Managers.Game.TryApplyStoredReplacementWeapon(index))
            ShowFeedbackMessage("보관함 교체 무기를 도끼 슬롯에 장착했습니다!", new Color(0.45f, 0.92f, 1f), 1.6f);
    }

    void OnClickPromoteRow(int row)
    {
        if (Managers.Game == null)
            return;

        int qIdx = _axePage * AXE_ROWS_PER_PAGE + row;
        if (qIdx == 0 && !Managers.Game.IsUsingStorageWeapon)
        {
            if (_throwController == null)
                _throwController = Object.FindAnyObjectByType<VRThrowController>();
            _throwController?.SelectActiveWeaponFromRack(Define.HandSide.Right);
            return;
        }

        if (Managers.Game.MoveQueuedAxeToFront(qIdx) && Managers.Game.StageAxeQueue.Count > 0)
        {
            int destIdx = Managers.Game.MinReorderableQueueIndex;
            string name = FormatQueuedWeaponLabel(destIdx, Managers.Game.StageAxeQueue[destIdx]);
            _orderHintOverride = $"순서 변경 완료! → [{name}]";
            _orderHintTimer = 1.4f;
            RefreshAxeOrderHintText();
        }
    }

    void OnClickMoveRow(int row, int offset)
    {
        if (Managers.Game == null)
            return;

        int qIdx = _axePage * AXE_ROWS_PER_PAGE + row;
        if (Managers.Game.MoveQueuedAxeByOffset(qIdx, offset))
        {
            _orderHintOverride = "순서 변경 완료! (▲▼ 순환 적용)";
            _orderHintTimer = 1.3f;
            RefreshAxeOrderHintText();
        }
        else
        {
            _orderHintOverride = Managers.Game.IsFrontQueuedAxeLocked && qIdx == 0
                ? "투척 중인 오리 인형은 고정됩니다."
                : "순서를 변경할 다른 대기 도끼가 없습니다.";
            _orderHintTimer = 1.2f;
            RefreshAxeOrderHintText();
        }
    }

    void ChangeAxePage(int delta)
    {
        if (Managers.Game == null)
            return;

        int totalPages = Mathf.Max(1, Mathf.CeilToInt(Managers.Game.StageAxeQueue.Count / (float)AXE_ROWS_PER_PAGE));
        _axePage = Mathf.Clamp(_axePage + delta, 0, totalPages - 1);
        RefreshAxeSlots();
    }

    static string FormatQueuedWeaponLabel(int qIdx, Define.AxeType axeType)
    {
        string baseName = GetWeaponDisplayName(axeType);
        if (Managers.Game != null && Managers.Game.CountQueuedAxesOfType(axeType) > 1)
        {
            int serial = Managers.Game.GetQueuedAxeSerial(qIdx);
            return $"{baseName} #{serial}";
        }

        return baseName;
    }

    static string GetWeaponDisplayName(Define.AxeType axeType)
    {
        if (Managers.Data != null && Managers.Data.AxeDict.TryGetValue(axeType, out Data.AxeData data) && !string.IsNullOrEmpty(data.displayName))
            return data.displayName;

        return axeType.ToString();
    }
}
