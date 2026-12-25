using CatCafe.Localization;
using CatCafe.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using CatCafe.UI;
using CatCafe.Multiplayer;

public partial class SettingsUI
{
    private void BuildAccountTab(Transform parent)
    {
        GameObject tab = CreateTabRoot(parent, 3, "Tab_Account");

        // Tên hiển thị
        GameObject nameRow = new GameObject("NameRow");
        nameRow.transform.SetParent(tab.transform, false);
        nameRow.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 52f);
        HorizontalLayoutGroup nhlg = nameRow.AddComponent<HorizontalLayoutGroup>();
        nhlg.spacing = 10f;
        nhlg.childControlWidth = false;
        nhlg.childControlHeight = true;
        nhlg.childAlignment = TextAnchor.MiddleLeft;

        TextMeshProUGUI nLbl = UIModalBuilder.CreateTMPText(nameRow.transform, "Lbl", LocalizationManager.Tr("settings.account.owner_name", "Tên Chủ Quán:"), 15f, Color.white, TextAlignmentOptions.MidlineLeft);
        nLbl.BindI18n("settings.account.owner_name");
        nLbl.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 44f);

        displayNameInput = CreateInputField(nameRow.transform, "NameInput", LocalizationManager.Tr("settings.account.name_placeholder", "Nhập tên hiển thị..."), new Vector2(340f, 42f), "settings.account.name_placeholder");
        Button saveNameBtn = UIModalBuilder.CreateButton(nameRow.transform, "SaveNameBtn", LocalizationManager.Tr("settings.account.save_name", "Lưu Tên"), CatCafe.UI.UIDesignTokens.Success, new Vector2(150f, 42f), 14f);
        saveNameBtn.GetComponentInChildren<TextMeshProUGUI>()?.BindI18n("settings.account.save_name");
        saveNameBtn.onClick.AddListener(() =>
        {
            if (displayNameInput != null)
            {
                EnsureSettingsManager().SetPlayerDisplayName(displayNameInput.text);
                ToastManager.Instance?.ShowToast(LocalizationManager.Tr("settings_name_updated", "Đã cập nhật danh xưng Bằng Hữu & Bảng Vàng!"), "", CatCafe.UI.UIDesignTokens.Success);
            }
        });

        // Friend Code Row
        friendCodeValueText = CreateCopyCodeRow(tab.transform, LocalizationManager.Tr("settings_friend_code", "Tín Hiệu Bằng Hữu:"), "CAT-8888", () =>
        {
            string fc = EnsureSettingsManager().GetFriendCode();
            GUIUtility.systemCopyBuffer = fc;
            ToastManager.Instance?.ShowToast($"Đã sao chép Tín Hiệu Bằng Hữu: {fc}", "", CatCafe.UI.UIDesignTokens.Secondary);
        }, "settings_friend_code");

        // Room Code Row
        roomCodeValueText = CreateCopyCodeRow(tab.transform, LocalizationManager.Tr("settings_room_code", "Mật Lệnh Quán Hiện Tại:"), LocalizationManager.Tr("status_private", "Đang Riêng Tư"), () =>
        {
            string rc = EnsureSettingsManager().GetRoomCode();
            if (string.IsNullOrEmpty(rc))
            {
                ToastManager.Instance?.ShowToast("Bạn chưa tham gia phòng Bằng Hữu Từ Xa.", "", CatCafe.UI.UIDesignTokens.Warning);
            }
            else
            {
                GUIUtility.systemCopyBuffer = rc;
                ToastManager.Instance?.ShowToast($"Đã sao chép Mật Lệnh Quán: {rc}", "", CatCafe.UI.UIDesignTokens.Secondary);
            }
        }, "settings_room_code");

        allowInvitesBtn = CreateOptionButtonRow(tab.transform, LocalizationManager.Tr("settings.account.allow_invites", "Lời Mời Thăm Quán & Quà Tặng"), LocalizationManager.Tr("settings.state.on", "Đang BẬT"), CatCafe.UI.UIDesignTokens.Secondary, "settings.account.allow_invites");
        allowInvitesBtn.onClick.AddListener(() =>
        {
            var sm = EnsureSettingsManager();
            sm.SetAllowRoomInvites(!sm.AllowRoomInvites);
            RefreshAllValues();
        });

        // Cloud & Leave Row
        GameObject actionsRow = new GameObject("AccountActions");
        actionsRow.transform.SetParent(tab.transform, false);
        actionsRow.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 52f);
        HorizontalLayoutGroup ahlg = actionsRow.AddComponent<HorizontalLayoutGroup>();
        ahlg.spacing = 12f;
        ahlg.childControlWidth = true;
        ahlg.childControlHeight = true;
        ahlg.childForceExpandWidth = true;

        syncCloudBtn = UIModalBuilder.CreateButton(actionsRow.transform, "SyncCloudNowBtn", LocalizationManager.Tr("settings_sync_cloud", "Lưu Đám Mây Ngay"), CatCafe.UI.UIDesignTokens.Success, new Vector2(220f, 48f), 15f);
        syncCloudBtn.GetComponentInChildren<TextMeshProUGUI>()?.BindI18n("settings_sync_cloud");
        syncCloudBtn.onClick.AddListener(OnSyncCloudClicked);

        leaveToMenuBtn = UIModalBuilder.CreateButton(actionsRow.transform, "LeaveToMenuBtn", LocalizationManager.Tr("settings_leave_menu", "Rời Quán / Về Sảnh Chính"), CatCafe.UI.UIDesignTokens.Danger, new Vector2(240f, 48f), 15f);
        leaveToMenuBtn.GetComponentInChildren<TextMeshProUGUI>()?.BindI18n("settings_leave_menu");
        leaveToMenuBtn.onClick.AddListener(OnLeaveRoomAndReturnMenuClicked);
    }

    private void SelectTab(int idx)
    {
        activeTabIndex = Mathf.Clamp(idx, 0, 3);
        for (int i = 0; i < 4; i++)
        {
            if (tabContainers[i] != null) tabContainers[i].SetActive(i == activeTabIndex);
            if (tabButtons[i] != null)
            {
                Image img = tabButtons[i].GetComponent<Image>();
                if (img != null)
                {
                    img.color = (i == activeTabIndex) ? CatCafe.UI.UIDesignTokens.Primary : CatCafe.UI.UIDesignTokens.SurfaceCard;
                }
            }
        }
    }

    public void RefreshAllValues()
    {
        var sm = EnsureSettingsManager();
        var s = sm.Current;

        if (masterSlider != null) masterSlider.SetValueWithoutNotify(s.masterVolume);
        if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(s.bgmVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(s.sfxVolume);

        if (masterValueText != null) masterValueText.text = $"{Mathf.RoundToInt(s.masterVolume * 100)}%";
        if (bgmValueText != null) bgmValueText.text = $"{Mathf.RoundToInt(s.bgmVolume * 100)}%";
        if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(s.sfxVolume * 100)}%";

        UpdateMuteBtnStyle(masterMuteBtn, s.masterMuted);
        UpdateMuteBtnStyle(bgmMuteBtn, s.bgmMuted);
        UpdateMuteBtnStyle(sfxMuteBtn, s.sfxMuted);

        if (qualityBtnText != null)
        {
            string[] qNames = {
                LocalizationManager.Tr("settings.graphics.quality_low", "Thấp (WebGL/Mobile)"),
                LocalizationManager.Tr("settings.graphics.quality_med", "Trung Bình"),
                LocalizationManager.Tr("settings.graphics.quality_high", "Cao (PC)")
            };
            qualityBtnText.text = qNames[Mathf.Clamp(s.qualityTier, 0, 2)];
        }

        if (fpsBtnText != null)
        {
            fpsBtnText.text = s.targetFPS <= 0
                ? LocalizationManager.Tr("settings.graphics.fps_unlimited", "Không Giới Hạn")
                : string.Format(LocalizationManager.Tr("settings.graphics.fps_fmt", "{0} Khung Hình"), s.targetFPS);
        }

        string onTxt = LocalizationManager.Tr("settings.state.on", "Đang BẬT");
        string offTxt = LocalizationManager.Tr("settings.state.off", "Đang TẮT");
        UpdateToggleBtnVisual(shadowsToggleBtn, s.shadowsEnabled, onTxt, offTxt);
        UpdateToggleBtnVisual(postProcToggleBtn, s.postProcessingEnabled, onTxt, offTxt);
        UpdateToggleBtnVisual(vfxToggleBtn, s.vfxParticlesEnabled, onTxt, offTxt);
        UpdateToggleBtnVisual(shakeToggleBtn, s.screenShakeEnabled, onTxt, offTxt);
        UpdateToggleBtnVisual(allowInvitesBtn, s.allowRoomInvites, onTxt, offTxt);

        if (joystickPresetBtn != null)
        {
            string[] presets = {
                LocalizationManager.Tr("settings.controls.joystick_left", "Mặc Định Trái"),
                LocalizationManager.Tr("settings.controls.joystick_compact", "Thấp Gọn"),
                LocalizationManager.Tr("settings.controls.joystick_center", "Gần Giữa Trái")
            };
            var txt = joystickPresetBtn.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null) txt.text = presets[Mathf.Clamp(s.joystickPreset, 0, 2)];
        }

        if (languageToggleBtn != null)
        {
            var txt = languageToggleBtn.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null) txt.text = sm.LanguageCode == "en"? "English (EN)": "Tiếng Việt (VI)";
        }

        if (camSensSlider != null) camSensSlider.SetValueWithoutNotify(s.cameraSensitivity);
        if (camZoomSlider != null) camZoomSlider.SetValueWithoutNotify(s.cameraZoomSpeed);
        if (moveSpeedSlider != null) moveSpeedSlider.SetValueWithoutNotify(s.characterMoveSpeed);

        if (camSensValTxt != null) camSensValTxt.text = $"{s.cameraSensitivity:0.0}x";
        if (camZoomValTxt != null) camZoomValTxt.text = $"{s.cameraZoomSpeed:0.0}x";
        if (moveSpeedValTxt != null) moveSpeedValTxt.text = $"{s.characterMoveSpeed:0.0}";

        if (displayNameInput != null) displayNameInput.text = sm.GetPlayerDisplayName();
        if (friendCodeValueText != null) friendCodeValueText.text = sm.GetFriendCode();
        if (roomCodeValueText != null)
        {
            string rc = sm.GetRoomCode();
            roomCodeValueText.text = string.IsNullOrEmpty(rc)
                ? LocalizationManager.Tr("settings.account.solo_offline", "Khi Vắng Mặt (Solo)")
                : string.Format(LocalizationManager.Tr("settings.account.room_fmt", "Phòng #{0}"), rc);
        }

        if (leaveToMenuBtn != null)
        {
            bool inMenu = SceneManager.GetActiveScene().name == GameConstants.Scenes.MainMenu;
            leaveToMenuBtn.interactable = !inMenu || (OnlineSessionManager.Instance != null && OnlineSessionManager.Instance.IsOnlineActive);
        }
    }

    // --- Event Handlers (Compat with old signatures too) ---

    public void OnBGMChanged(float val)
    {
        EnsureSettingsManager().SetBgmVolume(val);
        RefreshAllValues();
    }

    public void OnSFXChanged(float val)
    {
        EnsureSettingsManager().SetSfxVolume(val, true);
        RefreshAllValues();
    }

    public void OnToggleFPS()
    {
        var sm = EnsureSettingsManager();
        int next = sm.TargetFPS == 30 ? 60 : (sm.TargetFPS == 60 ? -1 : 30);
        sm.SetTargetFPS(next);
        RefreshAllValues();
        string lbl = next <= 0 ? "Không giới hạn": $"{next} Khung Hình";
        ToastManager.Instance?.ShowToast($"Giới hạn khung hình: {lbl}", "");
    }

    public void OnToggleQuality()
    {
        var sm = EnsureSettingsManager();
        sm.SetQualityTier((sm.QualityTier + 1) % 3);
        RefreshAllValues();
        ToastManager.Instance?.ShowToast("Đã cập nhật chất lượng đồ họa Họa Phẩm!", "");
    }

    public void OnSyncCloudClicked()
    {
        SaveManager.Instance?.SaveGame();
        if (FirebaseManager.Instance != null && FirebaseManager.Instance.isInitialized)
        {
            SaveManager.Instance?.SyncWithCloud();
            ToastManager.Instance?.ShowToast("Đã lưu & đồng bộ đám mây Firebase thành công!", "", CatCafe.UI.UIDesignTokens.Secondary);
        }
        else
        {
            ToastManager.Instance?.ShowToast("Đã lưu cục bộ (Chưa cấu hình Vân Khố REST URL)!", "");
        }
    }

    private async void OnLeaveRoomAndReturnMenuClicked()
    {
        SaveManager.Instance?.SaveGame();
        if (OnlineSessionManager.Instance != null && OnlineSessionManager.Instance.IsOnlineActive)
        {
            await OnlineSessionManager.Instance.LeaveSessionAsync();
        }
        CloseSettings();
        if (SceneManager.GetActiveScene().name != GameConstants.Scenes.MainMenu)
        {
            Time.timeScale = 1f;
            LoadingScreenController.LoadScene(GameConstants.Scenes.MainMenu);
        }
        else
        {
            RefreshAllValues();
        }
    }

    private void OnResetDefaultsClicked()
    {
        EnsureSettingsManager().ResetToDefaults();
        RefreshAllValues();
        SoundManager.Instance?.PlayClick();
        ToastManager.Instance?.ShowToast("Đã khôi phục toàn bộ cài đặt về mặc định!", "", CatCafe.UI.UIDesignTokens.Success);
    }

    // --- UI Row Builders ---

    private Slider CreateSliderWithMuteRow(Transform parent, string label, out TextMeshProUGUI valueTmp, out Button muteBtn, string labelKey = null)
    {
        GameObject row = new GameObject("AudioRow_" + label);
        row.transform.SetParent(parent, false);
        row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 54f);
        Image rowBg = row.AddComponent<Image>();
        rowBg.color = CatCafe.UI.UIDesignTokens.SurfaceElevated;
        CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(rowBg, 12);

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(14, 14, 6, 6);
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;

        TextMeshProUGUI lbl = UIModalBuilder.CreateTMPText(row.transform, "Label", label, 15f, CatCafe.UI.UIDesignTokens.TextPrimary, TextAlignmentOptions.MidlineLeft);
        if (!string.IsNullOrEmpty(labelKey)) lbl.BindI18n(labelKey);
        lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 40f);

        Slider slider = BuildSliderObject(row.transform, 270f, 0f, 1f);

        valueTmp = UIModalBuilder.CreateTMPText(row.transform, "Value", "100%", 14f, CatCafe.UI.UIDesignTokens.TextGold, TextAlignmentOptions.MidlineRight);
        valueTmp.GetComponent<RectTransform>().sizeDelta = new Vector2(54f, 40f);

        muteBtn = UIModalBuilder.CreateButton(row.transform, "MuteBtn", LocalizationManager.Tr("settings.mute.unmuted", "Bật"), CatCafe.UI.UIDesignTokens.Success, new Vector2(76f, 36f), 14f);
        return slider;
    }

    private Slider CreateSimpleSliderRow(Transform parent, string label, float min, float max, out TextMeshProUGUI valueTmp, string labelKey = null)
    {
        GameObject row = new GameObject("CtrlRow_" + label);
        row.transform.SetParent(parent, false);
        row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 50f);
        Image rowBg = row.AddComponent<Image>();
        rowBg.color = CatCafe.UI.UIDesignTokens.SurfaceElevated;
        CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(rowBg, 12);

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(14, 14, 6, 6);
        hlg.spacing = 12f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;

        TextMeshProUGUI lbl = UIModalBuilder.CreateTMPText(row.transform, "Label", label, 15f, Color.white, TextAlignmentOptions.MidlineLeft);
        if (!string.IsNullOrEmpty(labelKey)) lbl.BindI18n(labelKey);
        lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(240f, 38f);

        Slider slider = BuildSliderObject(row.transform, 330f, min, max);

        valueTmp = UIModalBuilder.CreateTMPText(row.transform, "Value", "1.0x", 14f, CatCafe.UI.UIDesignTokens.TextSecondary, TextAlignmentOptions.MidlineRight);
        valueTmp.GetComponent<RectTransform>().sizeDelta = new Vector2(68f, 38f);
        return slider;
    }

    private static Slider BuildSliderObject(Transform parent, float width, float min, float max)
    {
        GameObject sliderObj = new GameObject("Slider");
        sliderObj.transform.SetParent(parent, false);
        sliderObj.AddComponent<RectTransform>().sizeDelta = new Vector2(width, 28f);

        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(sliderObj.transform, false);
        RectTransform bgRt = bgObj.AddComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.28f);
        bgRt.anchorMax = new Vector2(1f, 0.72f);
        bgRt.sizeDelta = Vector2.zero;
        bgObj.AddComponent<Image>().color = CatCafe.UI.UIDesignTokens.SurfaceCard;

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform faRt = fillArea.AddComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.28f);
        faRt.anchorMax = new Vector2(1f, 0.72f);
        faRt.sizeDelta = Vector2.zero;

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform fRt = fill.AddComponent<RectTransform>();
        fRt.sizeDelta = Vector2.zero;
        fill.AddComponent<Image>().color = CatCafe.UI.UIDesignTokens.Primary;

        GameObject handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(sliderObj.transform, false);
        RectTransform haRt = handleArea.AddComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.sizeDelta = Vector2.zero;

        GameObject handle = new GameObject("Handle");
        handle.transform.SetParent(handleArea.transform, false);
        handle.AddComponent<RectTransform>().sizeDelta = new Vector2(22f, 22f);
        handle.AddComponent<Image>().color = Color.white;

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.fillRect = fRt;
        slider.handleRect = handle.GetComponent<RectTransform>();
        slider.minValue = min;
        slider.maxValue = max;
        return slider;
    }

    private static Button CreateOptionButtonRow(Transform parent, string label, string btnLabel, Color btnColor, string labelKey = null)
    {
        GameObject row = new GameObject("OptionRow_" + label);
        row.transform.SetParent(parent, false);
        row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 52f);
        Image rowBg = row.AddComponent<Image>();
        rowBg.color = CatCafe.UI.UIDesignTokens.SurfaceElevated;
        CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(rowBg, 12);

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(14, 14, 6, 6);
        hlg.spacing = 12f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;

        TextMeshProUGUI lbl = UIModalBuilder.CreateTMPText(row.transform, "Label", label, 15f, CatCafe.UI.UIDesignTokens.TextPrimary, TextAlignmentOptions.MidlineLeft);
        if (!string.IsNullOrEmpty(labelKey)) lbl.BindI18n(labelKey);
        lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(430f, 40f);

        return UIModalBuilder.CreateButton(row.transform, "ActionBtn", btnLabel, btnColor, new Vector2(240f, 38f), 14f);
    }

    private static TextMeshProUGUI CreateCopyCodeRow(Transform parent, string label, string defaultVal, System.Action onCopy, string labelKey = null)
    {
        GameObject row = new GameObject("CodeRow_" + label);
        row.transform.SetParent(parent, false);
        row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 50f);
        Image rowBg = row.AddComponent<Image>();
        rowBg.color = CatCafe.UI.UIDesignTokens.SurfaceElevated;
        CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(rowBg, 12);

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(14, 14, 6, 6);
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;

        TextMeshProUGUI lbl = UIModalBuilder.CreateTMPText(row.transform, "Label", label, 15f, CatCafe.UI.UIDesignTokens.TextPrimary, TextAlignmentOptions.MidlineLeft);
        if (!string.IsNullOrEmpty(labelKey)) lbl.BindI18n(labelKey);
        lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(250f, 38f);

        TextMeshProUGUI valTmp = UIModalBuilder.CreateTMPText(row.transform, "CodeValue", defaultVal, 15f, CatCafe.UI.UIDesignTokens.TextGold, TextAlignmentOptions.MidlineLeft);
        valTmp.fontStyle = FontStyles.Bold;
        valTmp.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 38f);

        Button copyBtn = UIModalBuilder.CreateButton(row.transform, "CopyBtn", LocalizationManager.Tr("settings.account.copy", "Sao Chép"), CatCafe.UI.UIDesignTokens.Secondary, new Vector2(150f, 36f), 14f);
        copyBtn.GetComponentInChildren<TextMeshProUGUI>()?.BindI18n("settings.account.copy");
        copyBtn.onClick.AddListener(() => onCopy?.Invoke());
        return valTmp;
    }

    private static TMP_InputField CreateInputField(Transform parent, string name, string placeholderText, Vector2 size, string placeholderKey = null)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>().sizeDelta = size;
        Image inBg = go.AddComponent<Image>();
        inBg.color = CatCafe.UI.UIDesignTokens.SurfaceInput;
        CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(inBg, 12);
        CatCafe.UI.UIDesignTokens.ApplyBorder(go, CatCafe.UI.UIDesignTokens.Border, 1.2f);

        GameObject textArea = new GameObject("TextArea");
        textArea.transform.SetParent(go.transform, false);
        RectTransform taRt = textArea.AddComponent<RectTransform>();
        taRt.anchorMin = Vector2.zero;
        taRt.anchorMax = Vector2.one;
        taRt.offsetMin = new Vector2(10f, 4f);
        taRt.offsetMax = new Vector2(-10f, -4f);

        TextMeshProUGUI ph = UIModalBuilder.CreateTMPText(textArea.transform, "Placeholder", placeholderText, 14f, CatCafe.UI.UIDesignTokens.TextSecondary, TextAlignmentOptions.MidlineLeft);
        if (!string.IsNullOrEmpty(placeholderKey)) ph.BindI18n(placeholderKey);
        RectTransform phRt = ph.GetComponent<RectTransform>();
        phRt.anchorMin = Vector2.zero; phRt.anchorMax = Vector2.one; phRt.sizeDelta = Vector2.zero;

        TextMeshProUGUI txt = UIModalBuilder.CreateTMPText(textArea.transform, "Text", "", 15f, Color.white, TextAlignmentOptions.MidlineLeft);
        RectTransform tRt = txt.GetComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero; tRt.anchorMax = Vector2.one; tRt.sizeDelta = Vector2.zero;

        TMP_InputField input = go.AddComponent<TMP_InputField>();
        input.textViewport = taRt;
        input.textComponent = txt;
        input.placeholder = ph;
        return input;
    }

    private static void UpdateMuteBtnStyle(Button btn, bool muted)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        TextMeshProUGUI txt = btn.GetComponentInChildren<TextMeshProUGUI>();
        if (img != null) img.color = muted ? CatCafe.UI.UIDesignTokens.Danger : CatCafe.UI.UIDesignTokens.Success;
        if (txt != null) txt.text = muted
            ? LocalizationManager.Tr("settings.mute.muted", "Tắt")
            : LocalizationManager.Tr("settings.mute.unmuted", "Bật");
    }

    private static void UpdateToggleBtnVisual(Button btn, bool state, string onLabel, string offLabel)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        TextMeshProUGUI txt = btn.GetComponentInChildren<TextMeshProUGUI>();
        if (img != null) img.color = state ? CatCafe.UI.UIDesignTokens.Success : CatCafe.UI.UIDesignTokens.Neutral;
        if (txt != null) txt.text = state ? onLabel : offLabel;
    }
}
