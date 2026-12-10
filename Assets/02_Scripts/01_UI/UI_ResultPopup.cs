using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_ResultPopup : UI_Popup
{
    enum Texts
    {
        ResultTitleText,
        ResultDetailText,
        RestartBtnText,
        LobbyBtnText,
    }

    enum Buttons
    {
        RestartBtn,
        LobbyBtn,
    }

    string _overrideReason = string.Empty;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        BindText(typeof(Texts));
        BindButton(typeof(Buttons));

        Button restartBtn = GetButton((int)Buttons.RestartBtn);
        if (restartBtn != null)
            restartBtn.onClick.AddListener(OnClickRestart);

        Button lobbyBtn = GetButton((int)Buttons.LobbyBtn);
        if (lobbyBtn != null)
            lobbyBtn.onClick.AddListener(OnClickLobby);

        PlaceInFrontOfHead(2.0f, 0.05f);
        RefreshContent();
        return true;
    }

    public void SetReason(string reason)
    {
        _overrideReason = reason ?? string.Empty;
        RefreshContent();
    }

    public void PlaceInFrontOfHead(float distance = 2.0f, float heightOffset = 0.05f)
    {
        Transform head = GetHeadTransform();
        if (head == null)
            return;

        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.forward;

        forward.Normalize();
        transform.position = head.position + forward * distance + Vector3.up * heightOffset;
        transform.rotation = Quaternion.LookRotation(forward);
    }

    void RefreshContent()
    {
        if (Managers.Game == null)
            return;

        TMP_Text title = GetText((int)Texts.ResultTitleText);
        TMP_Text detail = GetText((int)Texts.ResultDetailText);

        bool isEnding = Managers.Game.State == Define.GameState.Ending;

        if (title != null)
            title.text = isEnding ? "축하합니다! 10라운드 클리어!" : "게임 오버";

        if (detail != null)
        {
            string stageName = Managers.Game.CurrentStageType == Define.StageType.Normal ? "일반" : "보스";
            string reasonLine = string.IsNullOrEmpty(_overrideReason) ? string.Empty : $"\n사유: {_overrideReason}";
            detail.text = $"도달 라운드: R{Managers.Game.CurrentRound} ({stageName})\n" +
                          $"점수: {Managers.Game.CurrentScore} / {Managers.Game.TargetScore}{reasonLine}";
        }

        TMP_Text btnText = GetText((int)Texts.RestartBtnText);
        if (btnText != null)
            btnText.text = "새 런 시작 (R)";

        TMP_Text lobbyBtnText = GetText((int)Texts.LobbyBtnText);
        if (lobbyBtnText != null)
            lobbyBtnText.text = "로비로 이동";
    }

    void OnClickRestart()
    {
        ClosePopupUI();
        Managers.Game?.StartNewRun();
    }

    void OnClickLobby()
    {
        ClosePopupUI();
        Managers.Scene?.LoadSceneWithLoading(Define.Scene.Lobby);
    }

    static Transform GetHeadTransform()
    {
        if (Managers.Object != null && Managers.Object.PlayerRig != null && Managers.Object.PlayerRig.HeadTransform != null)
            return Managers.Object.PlayerRig.HeadTransform;

        Camera cam = Camera.main;
        return cam != null ? cam.transform : null;
    }
}
