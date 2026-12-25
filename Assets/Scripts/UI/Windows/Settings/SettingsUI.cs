using CatCafe.Core;
using CatCafe.Localization;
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
public partial class SettingsUI : MonoSingleton<SettingsUI>
{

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

    protected override void OnSingletonAwake()
    {

        EnsureSettingsManager();
        BuildUIHierarchyIfNeeded();
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    private void OnEnable()
    {
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged(string _) => RefreshAllValues();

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
            LocalizationManager.Tr("settings.title", "THIẾT LẬP THIÊN CƠ"),
            new Vector2(820f, 610f),
            out _,
            withScrollContent: false);

        refs.titleText?.BindI18n("settings.title");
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

        string[] tabKeys = { "settings.tab.audio", "settings.tab.graphics", "settings.tab.controls", "settings.tab.account" };
        string[] tabNames = { "Âm Hưởng", "Họa Phẩm", "Thao Tác & Ngôn Ngữ", "Danh Tính & Bằng Hữu" };
        for (int i = 0; i < 4; i++)
        {
            int captured = i;
            tabButtons[i] = UIModalBuilder.CreateButton(tabBar.transform, "TabBtn_" + i, LocalizationManager.Tr(tabKeys[i], tabNames[i]), CatCafe.UI.UIDesignTokens.SurfaceCard, new Vector2(160f, 44f), 14f);
            tabButtons[i].GetComponentInChildren<TextMeshProUGUI>()?.BindI18n(tabKeys[i]);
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

        Button resetBtn = UIModalBuilder.CreateButton(footer.transform, "ResetDefaultBtn", LocalizationManager.Tr("settings.btn.reset_default", "Khôi Phục Mặc Định"), CatCafe.UI.UIDesignTokens.Primary, new Vector2(220f, 44f), 15f);
        resetBtn.GetComponentInChildren<TextMeshProUGUI>()?.BindI18n("settings.btn.reset_default");
        resetBtn.onClick.AddListener(OnResetDefaultsClicked);

        Button footerCloseBtn = UIModalBuilder.CreateButton(footer.transform, "FooterCloseBtn", LocalizationManager.Tr("settings.btn.close_apply", "Đóng & Áp Dụng"), CatCafe.UI.UIDesignTokens.Success, new Vector2(220f, 44f), 15f);
        footerCloseBtn.GetComponentInChildren<TextMeshProUGUI>()?.BindI18n("settings.btn.close_apply");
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

        masterSlider = CreateSliderWithMuteRow(tab.transform, LocalizationManager.Tr("settings.master_vol", "Tổng Âm Lượng"), out masterValueText, out masterMuteBtn, "settings.master_vol");
        masterSlider.onValueChanged.AddListener(val => { EnsureSettingsManager().SetMasterVolume(val); RefreshAllValues(); });
        masterMuteBtn.onClick.AddListener(() => { var m = EnsureSettingsManager(); m.SetMasterMuted(!m.MasterMuted); RefreshAllValues(); });

        bgmSlider = CreateSliderWithMuteRow(tab.transform, LocalizationManager.Tr("settings.bgm_vol", "Nhạc Nền Quán Trà"), out bgmValueText, out bgmMuteBtn, "settings.bgm_vol");
        bgmSlider.onValueChanged.AddListener(OnBGMChanged);
        bgmMuteBtn.onClick.AddListener(() => { var m = EnsureSettingsManager(); m.SetBgmMuted(!m.BgmMuted); RefreshAllValues(); });

        sfxSlider = CreateSliderWithMuteRow(tab.transform, LocalizationManager.Tr("settings.sfx_vol", "Tiếng Động Tương Tác"), out sfxValueText, out sfxMuteBtn, "settings.sfx_vol");
        sfxSlider.onValueChanged.AddListener(OnSFXChanged);
        sfxMuteBtn.onClick.AddListener(() => { var m = EnsureSettingsManager(); m.SetSfxMuted(!m.SfxMuted); RefreshAllValues(); });

        TextMeshProUGUI hint = UIModalBuilder.CreateTMPText(tab.transform, "AudioHint",
            LocalizationManager.Tr("settings.audio_hint", "Mẹo: Kéo thanh Hiệu Ứng Âm Thanh sẽ phát âm thanh mẫu ngay lập tức. Nhạc nền tự động đổi theo từng chi nhánh và chế độ Dạ Tiệc Tinh Tú!"),
            13f, CatCafe.UI.UIDesignTokens.TextSecondary, TextAlignmentOptions.MidlineLeft);
        hint.BindI18n("settings.audio_hint");
        hint.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 44f);
    }

    private void BuildGraphicsTab(Transform parent)
    {
        GameObject tab = CreateTabRoot(parent, 1, "Tab_Graphics");

        qualityToggleBtn = CreateOptionButtonRow(tab.transform, LocalizationManager.Tr("settings.graphics.quality", "Chất Lượng Đồ Họa (URP)"), LocalizationManager.Tr("settings.graphics.quality_med", "Trung Bình"), CatCafe.UI.UIDesignTokens.Secondary, "settings.graphics.quality");
        qualityBtnText = qualityToggleBtn.GetComponentInChildren<TextMeshProUGUI>();
        qualityToggleBtn.onClick.AddListener(OnToggleQuality);

        fpsToggleBtn = CreateOptionButtonRow(tab.transform, LocalizationManager.Tr("settings.graphics.fps", "Giới Hạn Khung Hình (FPS)"), "60 FPS", CatCafe.UI.UIDesignTokens.Secondary, "settings.graphics.fps");
        fpsBtnText = fpsToggleBtn.GetComponentInChildren<TextMeshProUGUI>();
        fpsToggleBtn.onClick.AddListener(OnToggleFPS);

        shadowsToggleBtn = CreateOptionButtonRow(tab.transform, LocalizationManager.Tr("settings.graphics.shadows", "Bóng Đổ Thực (URP Shadows)"), LocalizationManager.Tr("settings.state.on", "Đang BẬT"), CatCafe.UI.UIDesignTokens.Success, "settings.graphics.shadows");
        shadowsToggleBtn.onClick.AddListener(() =>
        {
            var sm = EnsureSettingsManager();
            sm.SetShadowsEnabled(!sm.ShadowsEnabled);
            RefreshAllValues();
        });

        postProcToggleBtn = CreateOptionButtonRow(tab.transform, LocalizationManager.Tr("settings.graphics.postproc", "Hậu Kỳ Bloom / Ánh Sáng URP"), LocalizationManager.Tr("settings.state.on", "Đang BẬT"), CatCafe.UI.UIDesignTokens.AccentPurple, "settings.graphics.postproc");
        postProcToggleBtn.onClick.AddListener(() =>
        {
            var sm = EnsureSettingsManager();
            sm.SetPostProcessingEnabled(!sm.PostProcessingEnabled);
            RefreshAllValues();
        });

        vfxToggleBtn = CreateOptionButtonRow(tab.transform, LocalizationManager.Tr("settings.graphics.vfx", "Hạt Hiệu Ứng Môi Trường & VFX"), LocalizationManager.Tr("settings.state.on", "Đang BẬT"), CatCafe.UI.UIDesignTokens.AccentPurple, "settings.graphics.vfx");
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

        camSensSlider = CreateSimpleSliderRow(tab.transform, LocalizationManager.Tr("settings.controls.cam_sens", "Độ Nhạy Xoay Camera"), 0.4f, 2.5f, out camSensValTxt, "settings.controls.cam_sens");
        camSensSlider.onValueChanged.AddListener(v => { EnsureSettingsManager().SetCameraSensitivity(v); RefreshAllValues(); });

        camZoomSlider = CreateSimpleSliderRow(tab.transform, LocalizationManager.Tr("settings.controls.cam_zoom", "Tốc Độ Zoom Camera"), 0.5f, 2.5f, out camZoomValTxt, "settings.controls.cam_zoom");
        camZoomSlider.onValueChanged.AddListener(v => { EnsureSettingsManager().SetCameraZoomSpeed(v); RefreshAllValues(); });

        moveSpeedSlider = CreateSimpleSliderRow(tab.transform, LocalizationManager.Tr("settings.controls.move_speed", "Tốc Độ Nhân Vật"), 4f, 10f, out moveSpeedValTxt, "settings.controls.move_speed");
        moveSpeedSlider.onValueChanged.AddListener(v => { EnsureSettingsManager().SetCharacterMoveSpeed(v); RefreshAllValues(); });

        shakeToggleBtn = CreateOptionButtonRow(tab.transform, LocalizationManager.Tr("settings.controls.shake", "Rung Màn Hình (Screen Shake)"), LocalizationManager.Tr("settings.state.on", "Đang BẬT"), CatCafe.UI.UIDesignTokens.Success, "settings.controls.shake");
        shakeToggleBtn.onClick.AddListener(() =>
        {
            var sm = EnsureSettingsManager();
            sm.SetScreenShakeEnabled(!sm.ScreenShakeEnabled);
            RefreshAllValues();
        });

        joystickPresetBtn = CreateOptionButtonRow(tab.transform, LocalizationManager.Tr("settings.controls.joystick", "Vị Trí Joystick (Mobile)"), LocalizationManager.Tr("settings.controls.joystick_left", "Mặc Định Trái"), CatCafe.UI.UIDesignTokens.Secondary, "settings.controls.joystick");
        joystickPresetBtn.onClick.AddListener(() =>
        {
            var sm = EnsureSettingsManager();
            sm.SetJoystickPreset((sm.JoystickPreset + 1) % 3);
            RefreshAllValues();
        });

        languageToggleBtn = CreateOptionButtonRow(tab.transform, LocalizationManager.Tr("settings.language", "Ngôn ngữ hiển thị"), "Tiếng Việt (VI)", CatCafe.UI.UIDesignTokens.Secondary, "settings.language");
        languageToggleBtn.onClick.AddListener(() =>
        {
            var sm = EnsureSettingsManager();
            string next = sm.LanguageCode == "vi"? "en": "vi";
            sm.SetLanguage(next);
            RefreshAllValues();
            ToastManager.Instance?.ShowToast(LocalizationManager.Tr("sys.lang_changed", next == "en" ? "Language switched to English!" : "Đã chuyển sang Tiếng Việt!"), "", CatCafe.UI.UIDesignTokens.Secondary);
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

        Button replayTutBtn = UIModalBuilder.CreateButton(quickToolsRow.transform, "ReplayTutorialBtn", LocalizationManager.Tr("settings.replay_tutorial", "Mở Lại Cẩm Nang Nhập Môn"), CatCafe.UI.UIDesignTokens.Secondary, new Vector2(220f, 42f), 14f);
        replayTutBtn.GetComponentInChildren<TextMeshProUGUI>()?.BindI18n("settings.replay_tutorial");
        replayTutBtn.onClick.AddListener(() =>
        {
            if (TutorialManager.Instance != null)
            {
                PlayerPrefs.SetInt(GameConstants.Prefs.TutorialCompleted, 0);
                PlayerPrefs.Save();
                TutorialManager.Instance.StartTutorial();
                CloseSettings();
                ToastManager.Instance?.ShowToast(TutorialManager.Instance.GetStepInstruction(TutorialManager.Instance.currentStep), "[HD]");
            }
        });

        Button themeBtn = UIModalBuilder.CreateButton(quickToolsRow.transform, "SwitchThemeBtn", LocalizationManager.Tr("settings.switch_theme", "Đổi Sắc Thái Quán"), CatCafe.UI.UIDesignTokens.AccentPurple, new Vector2(220f, 42f), 14f);
        themeBtn.GetComponentInChildren<TextMeshProUGUI>()?.BindI18n("settings.switch_theme");
        themeBtn.onClick.AddListener(() =>
        {
            UIThemeManager.Instance?.CycleNextTheme();
        });

        Button replayCutsceneBtn = UIModalBuilder.CreateButton(
            quickToolsRow.transform,
            "ReplayCutsceneBtn",
            LocalizationManager.Tr("settings.replay_cutscene", "Chiếu Lại Khúc Dạo Đầu"),
            CatCafe.UI.UIDesignTokens.Primary,
            new Vector2(220f, 42f),
            CatCafe.UI.UIDesignTokens.FontBody);
        replayCutsceneBtn.GetComponentInChildren<TextMeshProUGUI>()?.BindI18n("settings.replay_cutscene");
        replayCutsceneBtn.onClick.AddListener(() =>
        {
            if (CatCafe.Cinematics.CutsceneDirector.Instance != null)
            {
                CloseSettings();
                CatCafe.Cinematics.CutsceneDirector.Instance.PlayIntroReplay();
            }
        });

        // Nút mở lại Hướng Dẫn Nhập Môn 5 Bước
        Button replayGuideBtn = UIModalBuilder.CreateButton(
            quickToolsRow.transform,
            "ReplayGuideBtn",
            LocalizationManager.Tr("settings.controls.replay_guide", "Hướng Dẫn Nhập Môn"),
            CatCafe.UI.UIDesignTokens.Secondary,
            new Vector2(200f, 42f),
            CatCafe.UI.UIDesignTokens.FontBody);
        replayGuideBtn.GetComponentInChildren<TextMeshProUGUI>()?.BindI18n("settings.controls.replay_guide");
        replayGuideBtn.onClick.AddListener(() =>
        {
            CloseSettings();
            CatCafe.UI.PlayGuideOverlayUI.Show(0);
        });

        // Bảng xem nhanh phím tắt PC
        GameObject keyCard = new GameObject("KeybindCard");
        keyCard.transform.SetParent(tab.transform, false);
        keyCard.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 84f);
        Image keyBg = keyCard.AddComponent<Image>();
        keyBg.color = CatCafe.UI.UIDesignTokens.SurfaceElevated;
        CatCafe.UI.UIRoundedSpriteHelper.ApplyRounded(keyBg, 14);
        CatCafe.UI.UIDesignTokens.ApplyBorder(keyCard, CatCafe.UI.UIDesignTokens.Border, 1f);
        TextMeshProUGUI keyTxt = UIModalBuilder.CreateTMPText(keyCard.transform, "KeysTxt",
            LocalizationManager.Tr("settings.controls.keybinds",
                "<b>PHÍM TẮT PC / WEBGL:</b>  [WASD] Di chuyển  •  [E] Phụng Trà  •  [Tab] Đại Sảnh  •  [M] Bản Đồ\n" +
                "[G] Chiêu Triệu  •  [J] Nhiệm Vụ  •  [B] Biểu Cảm  •  [Q/E] Xoay Cam  •  [Esc] Đóng"),
            13f, CatCafe.UI.UIDesignTokens.TextPrimary, TextAlignmentOptions.Center);
        keyTxt.BindI18n("settings.controls.keybinds");
        RectTransform ktRt = keyTxt.GetComponent<RectTransform>();
        ktRt.anchorMin = Vector2.zero;
        ktRt.anchorMax = Vector2.one;
        ktRt.offsetMin = new Vector2(12f, 6f);
        ktRt.offsetMax = new Vector2(-12f, -6f);
    }

    }
