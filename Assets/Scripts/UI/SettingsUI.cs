using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using CatCafe.UI;
using CatCafe.Multiplayer;

/// <summary>
/// Giao diện Cài Đặt 4 Tab đồng bộ giữa MainMenu & CafeScene:
/// 1. Âm thanh (Master / BGM / SFX + Mute từng kênh + Phát mẫu SFX khi kéo)
/// 2. Đồ họa URP 17.6 (Chất lượng Thấp/Trung bình/Cao, Bóng đổ, Post-Processing, VFX, FPS 30/60/Không giới hạn)
/// 3. Điều khiển & Camera Cinemachine 6.6 (Độ nhạy xoay, Zoom, Tốc độ di chuyển, Rung màn hình, Phím tắt PC / Joystick Mobile)
/// 4. Tài khoản & Online (Đổi tên hiển thị, Copy Mã Kết Bạn & Mã Phòng, Bật/tắt lời mời, Lưu Cloud Ngay, Về Menu Chính)
/// </summary>
public class SettingsUI : MonoBehaviour
{
    public static SettingsUI Instance { get; private set; }

    [Header("UI Panels")]
    public GameObject settingsPanel;

    [Header("Legacy Inspector Fields (Preserved Compatibility)")]
    public Slider bgmSlider;
    public Slider sfxSlider;
    public TextMeshProUGUI bgmValueText;
    public TextMeshProUGUI sfxValueText;
    public UnityEngine.UI.Button fpsToggleBtn;
    public TextMeshProUGUI fpsBtnText;
    public UnityEngine.UI.Button qualityToggleBtn;
    public TextMeshProUGUI qualityBtnText;
    public UnityEngine.UI.Button syncCloudBtn;
    public UnityEngine.UI.Button closeBtn;

    private int activeTabIndex = 0;
    private readonly GameObject[] tabContainers = new GameObject[4];
    private readonly Button[] tabButtons = new Button[4];

    // Tab 1: Audio controls
    private Slider masterSlider;
    private TextMeshProUGUI masterValueText;
    private Button masterMuteBtn, bgmMuteBtn, sfxMuteBtn;

    // Tab 2: Graphics controls
    private Button shadowsToggleBtn, postProcToggleBtn, vfxToggleBtn;

    // Tab 3: Controls & Camera
    private Slider camSensSlider, camZoomSlider, moveSpeedSlider;
    private TextMeshProUGUI camSensValTxt, camZoomValTxt, moveSpeedValTxt;
    private Button shakeToggleBtn, joystickPresetBtn, languageToggleBtn;

    // Tab 4: Account & Online
    private TMP_InputField displayNameInput;
    private TextMeshProUGUI friendCodeValueText, roomCodeValueText;
    private Button allowInvitesBtn, leaveToMenuBtn;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        EnsureSettingsManager();
        BuildUIHierarchyIfNeeded();
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    private void Start()
    {
        EnsureSettingsManager()?.ApplyAllSettings();
        RefreshAllValues();
    }

    private static SettingsManager EnsureSettingsManager()
    {
        if (SettingsManager.Instance != null) return SettingsManager.Instance;
        GameObject mgrObj = GameObject.Find("MANAGERS") ?? new GameObject("SettingsManager_Runtime");
        SettingsManager existing = mgrObj.GetComponent<SettingsManager>();
        return existing != null ? existing : mgrObj.AddComponent<SettingsManager>();
    }

    public static void Show()
    {
        if (Instance == null)
        {
            Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
            GameObject obj = new GameObject("Settings_UI_System");
            obj.transform.SetParent(canvas.transform, false);
            Instance = obj.AddComponent<SettingsUI>();
        }
        Instance.OpenSettings();
    }

    public void OpenSettings()
    {
        EnsureSettingsManager();
        BuildUIHierarchyIfNeeded();
        if (settingsPanel != null)
        {
            UIWindowAnimator.AttachTo(settingsPanel, CloseSettings, true);
            UIAnimationHelper.ShowModal(this, settingsPanel, null, 0.22f, 0.90f);
            UIAnimationHelper.AttachButtonMotion(settingsPanel);
            SelectTab(activeTabIndex);
            RefreshAllValues();
        }
    }

    public void CloseSettings()
    {
        if (settingsPanel != null)
        {
            UIAnimationHelper.HideModal(this, settingsPanel, null, 0.16f, 0.92f);
        }
    }

    private void BuildUIHierarchyIfNeeded()
    {
        if (settingsPanel != null && tabContainers[0] != null) return;

        Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
        var refs = UIModalBuilder.CreateScrollModal(
            canvas.transform,
            "Settings_WindowRoot",
            "CÀI ĐẶT HỆ THỐNG TOÀN DIỆN",
            new Vector2(820f, 610f),
            out _,
            withScrollContent: false);

        settingsPanel = refs.root;
        closeBtn = refs.closeButton;
        closeBtn.onClick.RemoveAllListeners();
        closeBtn.onClick.AddListener(CloseSettings);

        Transform dialog = refs.dialog.transform;

        // Tab Strip
        GameObject tabBar = new GameObject("SettingsTabBar");
        tabBar.transform.SetParent(dialog, false);
        RectTransform tbRt = tabBar.AddComponent<RectTransform>();
        tbRt.anchorMin = new Vector2(0f, 1f);
        tbRt.anchorMax = new Vector2(1f, 1f);
        tbRt.pivot = new Vector2(0.5f, 1f);
        tbRt.anchoredPosition = new Vector2(0f, -62f);
        tbRt.sizeDelta = new Vector2(-44f, 46f);

        HorizontalLayoutGroup hlg = tabBar.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        string[] tabNames = { "Âm Thanh", "Đồ Họa URP", "Điều Khiển", "Tài Khoản"};
        for (int i = 0; i < 4; i++)
        {
            int captured = i;
            tabButtons[i] = UIModalBuilder.CreateButton(tabBar.transform, "TabBtn_"+ i, tabNames[i], new Color(0.20f, 0.25f, 0.36f), new Vector2(160f, 44f), 14f);
            tabButtons[i].onClick.AddListener(() => SelectTab(captured));
        }

        // Tab Body Viewport
        GameObject bodyHost = new GameObject("SettingsTabBody");
        bodyHost.transform.SetParent(dialog, false);
        RectTransform bhRt = bodyHost.AddComponent<RectTransform>();
        bhRt.anchorMin = Vector2.zero;
        bhRt.anchorMax = Vector2.one;
        bhRt.offsetMin = new Vector2(26f, 74f);
        bhRt.offsetMax = new Vector2(-26f, -116f);

        BuildAudioTab(bodyHost.transform);
        BuildGraphicsTab(bodyHost.transform);
        BuildControlsTab(bodyHost.transform);
        BuildAccountTab(bodyHost.transform);

        // Footer Bar (Reset to Default + Đóng)
        GameObject footer = new GameObject("SettingsFooter");
        footer.transform.SetParent(dialog, false);
        RectTransform fRt = footer.AddComponent<RectTransform>();
        fRt.anchorMin = new Vector2(0f, 0f);
        fRt.anchorMax = new Vector2(1f, 0f);
        fRt.pivot = new Vector2(0.5f, 0f);
        fRt.anchoredPosition = new Vector2(0f, 14f);
        fRt.sizeDelta = new Vector2(-52f, 48f);

        HorizontalLayoutGroup fhlg = footer.AddComponent<HorizontalLayoutGroup>();
        fhlg.spacing = 14f;
        fhlg.childControlWidth = true;
        fhlg.childControlHeight = true;
        fhlg.childForceExpandWidth = true;

        Button resetBtn = UIModalBuilder.CreateButton(footer.transform, "ResetDefaultBtn", "↺ Khôi Phục Mặc Định", new Color(0.62f, 0.42f, 0.22f), new Vector2(220f, 44f), 15f);
        resetBtn.onClick.AddListener(OnResetDefaultsClicked);

        Button footerCloseBtn = UIModalBuilder.CreateButton(footer.transform, "FooterCloseBtn", "Đóng & Áp Dụng", new Color(0.22f, 0.66f, 0.42f), new Vector2(220f, 44f), 15f);
        footerCloseBtn.onClick.AddListener(CloseSettings);

        SelectTab(0);
    }

    private GameObject CreateTabRoot(Transform parent, int idx, string name)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        RectTransform rt = root.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;

        VerticalLayoutGroup vlg = root.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(8, 8, 8, 8);
        vlg.spacing = 12f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        tabContainers[idx] = root;
        return root;
    }

    private void BuildAudioTab(Transform parent)
    {
        GameObject tab = CreateTabRoot(parent, 0, "Tab_Audio");
        var sm = EnsureSettingsManager();

        masterSlider = CreateSliderWithMuteRow(tab.transform, "Âm Lượng Tổng (Master)", out masterValueText, out masterMuteBtn);
        masterSlider.onValueChanged.AddListener(val => { EnsureSettingsManager().SetMasterVolume(val); RefreshAllValues(); });
        masterMuteBtn.onClick.AddListener(() => { var m = EnsureSettingsManager(); m.SetMasterMuted(!m.MasterMuted); RefreshAllValues(); });

        bgmSlider = CreateSliderWithMuteRow(tab.transform, "Nhạc Nền (BGM)", out bgmValueText, out bgmMuteBtn);
        bgmSlider.onValueChanged.AddListener(OnBGMChanged);
        bgmMuteBtn.onClick.AddListener(() => { var m = EnsureSettingsManager(); m.SetBgmMuted(!m.BgmMuted); RefreshAllValues(); });

        sfxSlider = CreateSliderWithMuteRow(tab.transform, "Hiệu Ứng (SFX)", out sfxValueText, out sfxMuteBtn);
        sfxSlider.onValueChanged.AddListener(OnSFXChanged);
        sfxMuteBtn.onClick.AddListener(() => { var m = EnsureSettingsManager(); m.SetSfxMuted(!m.SfxMuted); RefreshAllValues(); });

        TextMeshProUGUI hint = UIModalBuilder.CreateTMPText(tab.transform, "AudioHint",
            "Mẹo: Kéo thanh Hiệu Ứng (SFX) sẽ phát âm thanh mẫu ngay lập tức. Nhạc nền tự động đổi theo từng chi nhánh và chế độ Night Gala!",
            13f, new Color(0.75f, 0.85f, 0.96f), TextAlignmentOptions.MidlineLeft);
        hint.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 44f);
    }

    private void BuildGraphicsTab(Transform parent)
    {
        GameObject tab = CreateTabRoot(parent, 1, "Tab_Graphics");

        qualityToggleBtn = CreateOptionButtonRow(tab.transform, "Chất Lượng Đồ Họa (URP)", "Trung Bình", new Color(0.32f, 0.50f, 0.80f));
        qualityBtnText = qualityToggleBtn.GetComponentInChildren<TextMeshProUGUI>();
        qualityToggleBtn.onClick.AddListener(OnToggleQuality);

        fpsToggleBtn = CreateOptionButtonRow(tab.transform, "Giới Hạn Khung Hình (FPS)", "60 FPS", new Color(0.24f, 0.58f, 0.78f));
        fpsBtnText = fpsToggleBtn.GetComponentInChildren<TextMeshProUGUI>();
        fpsToggleBtn.onClick.AddListener(OnToggleFPS);

        shadowsToggleBtn = CreateOptionButtonRow(tab.transform, "Bóng Đổ Thực (URP Shadows)", "Đang BẬT", new Color(0.25f, 0.65f, 0.45f));
        shadowsToggleBtn.onClick.AddListener(() =>
        {
            var sm = EnsureSettingsManager();
            sm.SetShadowsEnabled(!sm.ShadowsEnabled);
            RefreshAllValues();
        });

        postProcToggleBtn = CreateOptionButtonRow(tab.transform, "Hậu Kỳ Bloom / Ánh Sáng URP", "Đang BẬT", new Color(0.58f, 0.40f, 0.85f));
        postProcToggleBtn.onClick.AddListener(() =>
        {
            var sm = EnsureSettingsManager();
            sm.SetPostProcessingEnabled(!sm.PostProcessingEnabled);
            RefreshAllValues();
        });

        vfxToggleBtn = CreateOptionButtonRow(tab.transform, "Hạt Hiệu Ứng Môi Trường & VFX", "Đang BẬT", new Color(0.85f, 0.45f, 0.65f));
        vfxToggleBtn.onClick.AddListener(() =>
        {
            var sm = EnsureSettingsManager();
            sm.SetVfxParticlesEnabled(!sm.VfxParticlesEnabled);
            RefreshAllValues();
        });
    }

    private void BuildControlsTab(Transform parent)
    {
        GameObject tab = CreateTabRoot(parent, 2, "Tab_Controls");

        camSensSlider = CreateSimpleSliderRow(tab.transform, "Độ Nhạy Xoay Camera", 0.4f, 2.5f, out camSensValTxt);
        camSensSlider.onValueChanged.AddListener(v => { EnsureSettingsManager().SetCameraSensitivity(v); RefreshAllValues(); });

        camZoomSlider = CreateSimpleSliderRow(tab.transform, "Tốc Độ Zoom Camera", 0.5f, 2.5f, out camZoomValTxt);
        camZoomSlider.onValueChanged.AddListener(v => { EnsureSettingsManager().SetCameraZoomSpeed(v); RefreshAllValues(); });

        moveSpeedSlider = CreateSimpleSliderRow(tab.transform, "Tốc Độ Nhân Vật", 4f, 10f, out moveSpeedValTxt);
        moveSpeedSlider.onValueChanged.AddListener(v => { EnsureSettingsManager().SetCharacterMoveSpeed(v); RefreshAllValues(); });

        shakeToggleBtn = CreateOptionButtonRow(tab.transform, "Rung Màn Hình (Screen Shake)", "Đang BẬT", new Color(0.28f, 0.62f, 0.52f));
        shakeToggleBtn.onClick.AddListener(() =>
        {
            var sm = EnsureSettingsManager();
            sm.SetScreenShakeEnabled(!sm.ScreenShakeEnabled);
            RefreshAllValues();
        });

        joystickPresetBtn = CreateOptionButtonRow(tab.transform, "Vị Trí Joystick (Mobile)", "Mặc Định Trái", new Color(0.42f, 0.52f, 0.72f));
        joystickPresetBtn.onClick.AddListener(() =>
        {
            var sm = EnsureSettingsManager();
            sm.SetJoystickPreset((sm.JoystickPreset + 1) % 3);
            RefreshAllValues();
        });

        languageToggleBtn = CreateOptionButtonRow(tab.transform, "Ngôn Ngữ / Language", "Tiếng Việt (VI)", new Color(0.22f, 0.58f, 0.85f));
        languageToggleBtn.onClick.AddListener(() =>
        {
            var sm = EnsureSettingsManager();
            string next = sm.LanguageCode == "vi"? "en": "vi";
            sm.SetLanguage(next);
            RefreshAllValues();
            ToastManager.Instance?.ShowToast(CatCafe.Localization.LocalizationManager.Tr("sys.lang_changed", next == "en"? "Language switched to English!": "Đã chuyển sang Tiếng Việt!"), "", Color.cyan);
        });

        // Hàng nút nhanh: Hướng dẫn tân thủ & Đổi Theme UI
        GameObject quickToolsRow = new GameObject("QuickToolsRow");
        quickToolsRow.transform.SetParent(tab.transform, false);
        quickToolsRow.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 44f);
        HorizontalLayoutGroup qhlg = quickToolsRow.AddComponent<HorizontalLayoutGroup>();
        qhlg.spacing = 10f;
        qhlg.childControlWidth = true;
        qhlg.childControlHeight = true;
        qhlg.childForceExpandWidth = true;

        Button replayTutBtn = UIModalBuilder.CreateButton(quickToolsRow.transform, "ReplayTutorialBtn", "Mở lại Hướng Dẫn Tân Thủ", new Color(0.32f, 0.56f, 0.78f), new Vector2(220f, 42f), 14f);
        replayTutBtn.onClick.AddListener(() =>
        {
            if (TutorialManager.Instance != null)
            {
                TutorialManager.Instance.isTutorialActive = true;
                TutorialManager.Instance.currentStep = 0;
                PlayerPrefs.SetInt("Tutorial_Completed", 0);
                PlayerPrefs.Save();
                CloseSettings();
                ToastManager.Instance?.ShowToast(CatCafe.Localization.LocalizationManager.Tr("tutorial.step1", "Đã mở lại Hướng dẫn tân thủ!"), "");
            }
        });

        Button themeBtn = UIModalBuilder.CreateButton(quickToolsRow.transform, "SwitchThemeBtn", "Đổi Giao Diện (Theme)", new Color(0.76f, 0.42f, 0.68f), new Vector2(220f, 42f), 14f);
        themeBtn.onClick.AddListener(() =>
        {
            UIThemeManager.Instance?.CycleNextTheme();
        });

        // Bảng xem nhanh phím tắt PC
        GameObject keyCard = new GameObject("KeybindCard");
        keyCard.transform.SetParent(tab.transform, false);
        keyCard.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 84f);
        keyCard.AddComponent<Image>().color = new Color(0.14f, 0.18f, 0.28f, 0.94f);
        TextMeshProUGUI keyTxt = UIModalBuilder.CreateTMPText(keyCard.transform, "KeysTxt",
            "⌨ <b>PHÍM TẮT PC / WEBGL:</b>  [WASD] Di chuyển  •  [Shift] Chạy nhanh  •  [E] Pha/Phục vụ Cafe\n"+
            "[Tab] Mở Cửa hàng  •  [B] Bản đồ 5 Chi nhánh  •  [J] Trung tâm Nhiệm vụ  •  [Chuột phải / Q-E] Xoay & [Cuộn] Zoom Camera  •  [Esc] Đóng/Tạm dừng",
            13f, new Color(0.88f, 0.94f, 1f), TextAlignmentOptions.Center);
        RectTransform ktRt = keyTxt.GetComponent<RectTransform>();
        ktRt.anchorMin = Vector2.zero;
        ktRt.anchorMax = Vector2.one;
        ktRt.offsetMin = new Vector2(12f, 6f);
        ktRt.offsetMax = new Vector2(-12f, -6f);
    }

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

        TextMeshProUGUI nLbl = UIModalBuilder.CreateTMPText(nameRow.transform, "Lbl", "Tên Chủ Quán:", 15f, Color.white, TextAlignmentOptions.MidlineLeft);
        nLbl.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 44f);

        displayNameInput = CreateInputField(nameRow.transform, "NameInput", "Nhập tên hiển thị...", new Vector2(340f, 42f));
        Button saveNameBtn = UIModalBuilder.CreateButton(nameRow.transform, "SaveNameBtn", "Lưu Tên", new Color(0.24f, 0.65f, 0.45f), new Vector2(150f, 42f), 14f);
        saveNameBtn.onClick.AddListener(() =>
        {
            if (displayNameInput != null)
            {
                EnsureSettingsManager().SetPlayerDisplayName(displayNameInput.text);
                ToastManager.Instance?.ShowToast("Đã cập nhật tên hiển thị Co-op & BXH!", "", new Color(0.22f, 0.68f, 0.45f));
            }
        });

        // Friend Code Row
        friendCodeValueText = CreateCopyCodeRow(tab.transform, "Mã Kết Bạn (Friend Code):", "CAT-8888", () =>
        {
            string fc = EnsureSettingsManager().GetFriendCode();
            GUIUtility.systemCopyBuffer = fc;
            ToastManager.Instance?.ShowToast($"Đã sao chép Mã Kết Bạn: {fc}", "", Color.cyan);
        });

        // Room Code Row
        roomCodeValueText = CreateCopyCodeRow(tab.transform, "Mã Phòng Co-op Hiện Tại:", "Đang Offline", () =>
        {
            string rc = EnsureSettingsManager().GetRoomCode();
            if (string.IsNullOrEmpty(rc))
            {
                ToastManager.Instance?.ShowToast("Bạn chưa tham gia phòng Co-op Online.", "ℹ");
            }
            else
            {
                GUIUtility.systemCopyBuffer = rc;
                ToastManager.Instance?.ShowToast($"Đã sao chép Mã Phòng: {rc}", "", Color.cyan);
            }
        });

        allowInvitesBtn = CreateOptionButtonRow(tab.transform, "Lời Mời Thăm Quán & Quà Tặng", "Đang BẬT", new Color(0.25f, 0.62f, 0.85f));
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

        syncCloudBtn = UIModalBuilder.CreateButton(actionsRow.transform, "SyncCloudNowBtn", "Lưu Cloud Ngay", new Color(0.22f, 0.68f, 0.42f), new Vector2(220f, 48f), 15f);
        syncCloudBtn.onClick.AddListener(OnSyncCloudClicked);

        leaveToMenuBtn = UIModalBuilder.CreateButton(actionsRow.transform, "LeaveToMenuBtn", "Rời Phòng / Về Menu Chính", new Color(0.78f, 0.30f, 0.32f), new Vector2(240f, 48f), 15f);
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
                    img.color = (i == activeTabIndex) ? new Color(0.95f, 0.54f, 0.24f) : new Color(0.20f, 0.25f, 0.36f);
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
            string[] qNames = { "Thấp (WebGL/Mobile)", "Trung Bình", "Cao (PC)"};
            qualityBtnText.text = qNames[Mathf.Clamp(s.qualityTier, 0, 2)];
        }

        if (fpsBtnText != null)
        {
            fpsBtnText.text = s.targetFPS <= 0 ? "Không Giới Hạn": $"{s.targetFPS} FPS";
        }

        UpdateToggleBtnVisual(shadowsToggleBtn, s.shadowsEnabled, "Đang BẬT", "Đang TẮT");
        UpdateToggleBtnVisual(postProcToggleBtn, s.postProcessingEnabled, "Đang BẬT", "Đang TẮT");
        UpdateToggleBtnVisual(vfxToggleBtn, s.vfxParticlesEnabled, "Đang BẬT", "Đang TẮT");
        UpdateToggleBtnVisual(shakeToggleBtn, s.screenShakeEnabled, "Đang BẬT", "Đang TẮT");
        UpdateToggleBtnVisual(allowInvitesBtn, s.allowRoomInvites, "Đang BẬT", "Đã TẮT");

        if (joystickPresetBtn != null)
        {
            string[] presets = { "Mặc Định Trái", "Thấp Gọn", "Gần Giữa Trái"};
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
            roomCodeValueText.text = string.IsNullOrEmpty(rc) ? "Offline (Solo)": $"Phòng #{rc}";
        }

        if (leaveToMenuBtn != null)
        {
            bool inMenu = SceneManager.GetActiveScene().name == "MainMenu";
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
        string lbl = next <= 0 ? "Không giới hạn": $"{next} FPS";
        ToastManager.Instance?.ShowToast($"Giới hạn khung hình: {lbl}", "");
    }

    public void OnToggleQuality()
    {
        var sm = EnsureSettingsManager();
        sm.SetQualityTier((sm.QualityTier + 1) % 3);
        RefreshAllValues();
        ToastManager.Instance?.ShowToast("Đã cập nhật chất lượng đồ họa URP!", "");
    }

    public void OnSyncCloudClicked()
    {
        SaveManager.Instance?.SaveGame();
        if (FirebaseManager.Instance != null && FirebaseManager.Instance.isInitialized)
        {
            SaveManager.Instance?.SyncWithCloud();
            ToastManager.Instance?.ShowToast("Đã lưu & đồng bộ đám mây Firebase thành công!", "", new Color(0.18f, 0.55f, 0.85f, 0.96f));
        }
        else
        {
            ToastManager.Instance?.ShowToast("Đã lưu cục bộ (Chưa cấu hình Cloud REST URL)!", "");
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
        if (SceneManager.GetActiveScene().name != "MainMenu")
        {
            Time.timeScale = 1f;
            LoadingScreenUI.LoadScene("MainMenu");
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
        ToastManager.Instance?.ShowToast("Đã khôi phục toàn bộ cài đặt về mặc định!", "↺");
    }

    // --- UI Row Builders ---

    private Slider CreateSliderWithMuteRow(Transform parent, string label, out TextMeshProUGUI valueTmp, out Button muteBtn)
    {
        GameObject row = new GameObject("AudioRow_"+ label);
        row.transform.SetParent(parent, false);
        row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 54f);
        row.AddComponent<Image>().color = new Color(0.14f, 0.17f, 0.25f, 0.90f);

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(14, 14, 6, 6);
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;

        TextMeshProUGUI lbl = UIModalBuilder.CreateTMPText(row.transform, "Label", label, 15f, Color.white, TextAlignmentOptions.MidlineLeft);
        lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 40f);

        Slider slider = BuildSliderObject(row.transform, 270f, 0f, 1f);

        valueTmp = UIModalBuilder.CreateTMPText(row.transform, "Value", "100%", 14f, new Color(1f, 0.85f, 0.42f), TextAlignmentOptions.MidlineRight);
        valueTmp.GetComponent<RectTransform>().sizeDelta = new Vector2(54f, 40f);

        muteBtn = UIModalBuilder.CreateButton(row.transform, "MuteBtn", "", new Color(0.25f, 0.56f, 0.42f), new Vector2(76f, 36f), 14f);
        return slider;
    }

    private Slider CreateSimpleSliderRow(Transform parent, string label, float min, float max, out TextMeshProUGUI valueTmp)
    {
        GameObject row = new GameObject("CtrlRow_"+ label);
        row.transform.SetParent(parent, false);
        row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 50f);
        row.AddComponent<Image>().color = new Color(0.14f, 0.17f, 0.25f, 0.90f);

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(14, 14, 6, 6);
        hlg.spacing = 12f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;

        TextMeshProUGUI lbl = UIModalBuilder.CreateTMPText(row.transform, "Label", label, 15f, Color.white, TextAlignmentOptions.MidlineLeft);
        lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(240f, 38f);

        Slider slider = BuildSliderObject(row.transform, 330f, min, max);

        valueTmp = UIModalBuilder.CreateTMPText(row.transform, "Value", "1.0x", 14f, new Color(0.55f, 0.90f, 1f), TextAlignmentOptions.MidlineRight);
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
        bgObj.AddComponent<Image>().color = new Color(0.22f, 0.26f, 0.36f);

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
        fill.AddComponent<Image>().color = new Color(0.95f, 0.56f, 0.28f);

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

    private static Button CreateOptionButtonRow(Transform parent, string label, string btnLabel, Color btnColor)
    {
        GameObject row = new GameObject("OptionRow_"+ label);
        row.transform.SetParent(parent, false);
        row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 52f);
        row.AddComponent<Image>().color = new Color(0.14f, 0.17f, 0.25f, 0.90f);

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(14, 14, 6, 6);
        hlg.spacing = 12f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;

        TextMeshProUGUI lbl = UIModalBuilder.CreateTMPText(row.transform, "Label", label, 15f, Color.white, TextAlignmentOptions.MidlineLeft);
        lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(430f, 40f);

        return UIModalBuilder.CreateButton(row.transform, "ActionBtn", btnLabel, btnColor, new Vector2(240f, 38f), 14f);
    }

    private static TextMeshProUGUI CreateCopyCodeRow(Transform parent, string label, string defaultVal, System.Action onCopy)
    {
        GameObject row = new GameObject("CodeRow_"+ label);
        row.transform.SetParent(parent, false);
        row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 50f);
        row.AddComponent<Image>().color = new Color(0.14f, 0.17f, 0.25f, 0.90f);

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(14, 14, 6, 6);
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;

        TextMeshProUGUI lbl = UIModalBuilder.CreateTMPText(row.transform, "Label", label, 15f, Color.white, TextAlignmentOptions.MidlineLeft);
        lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(250f, 38f);

        TextMeshProUGUI valTmp = UIModalBuilder.CreateTMPText(row.transform, "CodeValue", defaultVal, 15f, new Color(1f, 0.86f, 0.42f), TextAlignmentOptions.MidlineLeft);
        valTmp.fontStyle = FontStyles.Bold;
        valTmp.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 38f);

        Button copyBtn = UIModalBuilder.CreateButton(row.transform, "CopyBtn", "Sao Chép", new Color(0.28f, 0.56f, 0.86f), new Vector2(150f, 36f), 14f);
        copyBtn.onClick.AddListener(() => onCopy?.Invoke());
        return valTmp;
    }

    private static TMP_InputField CreateInputField(Transform parent, string name, string placeholderText, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>().sizeDelta = size;
        go.AddComponent<Image>().color = new Color(0.10f, 0.12f, 0.18f, 1f);

        GameObject textArea = new GameObject("TextArea");
        textArea.transform.SetParent(go.transform, false);
        RectTransform taRt = textArea.AddComponent<RectTransform>();
        taRt.anchorMin = Vector2.zero;
        taRt.anchorMax = Vector2.one;
        taRt.offsetMin = new Vector2(10f, 4f);
        taRt.offsetMax = new Vector2(-10f, -4f);

        TextMeshProUGUI ph = UIModalBuilder.CreateTMPText(textArea.transform, "Placeholder", placeholderText, 14f, new Color(0.6f, 0.65f, 0.75f), TextAlignmentOptions.MidlineLeft);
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
        if (img != null) img.color = muted ? new Color(0.76f, 0.25f, 0.25f) : new Color(0.24f, 0.64f, 0.42f);
        if (txt != null) txt.text = muted ? "Tắt": "Bật";
    }

    private static void UpdateToggleBtnVisual(Button btn, bool state, string onLabel, string offLabel)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        TextMeshProUGUI txt = btn.GetComponentInChildren<TextMeshProUGUI>();
        if (img != null) img.color = state ? new Color(0.22f, 0.66f, 0.42f) : new Color(0.42f, 0.45f, 0.54f);
        if (txt != null) txt.text = state ? onLabel : offLabel;
    }
}
