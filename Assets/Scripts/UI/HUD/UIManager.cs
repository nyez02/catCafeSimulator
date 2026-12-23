using CatCafe.Core;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using CatCafe.Social;

public partial class UIManager : MonoSingleton<UIManager>
{

    [Header("Top HUD - Currencies & Progress")]
    public TextMeshProUGUI moneyText;
    public TextMeshProUGUI gemsText;
    public TextMeshProUGUI levelText;
    public Image expFillImage;
    public TextMeshProUGUI branchNameText;
    public TextMeshProUGUI catCountText;
    public TextMeshProUGUI tableCountText;
    public TextMeshProUGUI onlineStatusPillText;
    public Button topOnlinePillButton;
    public Button topSettingsButton;

    [Header("Shift & Cơn Lốc Thực Khách HUD")]
    public TextMeshProUGUI shiftTimerText;
    public GameObject rushHourBanner;

    [Header("Lucky Piggy Bank (Hũ Tụ Bảo) HUD")]
    public TextMeshProUGUI huiBalanceText;
    public Image huiFillImage;
    public Button breakHuiButton;

    [Header("Cross-Platform & Mobile Controls")]
    public SafeAreaFitter safeAreaFitter;
    public VirtualJoystick virtualJoystick;
    public GameObject mobileActionButtonsGroup;

    [Header("Offline Earnings Popup (Thu Nhập Vắng Nhà)")]
    public GameObject offlineEarningsPanel;
    public TextMeshProUGUI offlineEarningsText;
    public TextMeshProUGUI offlineTimeText;
    private float cachedOfflineMoney = 0f;

    [Header("Tutorial Box (Cẩm Nang Nhập Môn)")]
    public GameObject tutorialBox;
    public TextMeshProUGUI tutorialInstructionText;

    [Header("Modals & Panels")]
    public GameObject shopPanel;
    public GameObject pausePanel;
    public GameObject shiftSummaryPanel;
    public CatAlbumUI catAlbumUI;
    public LeaderboardUI leaderboardUI;
    public DecorationShopUI decorationShopUI;
    public DailyQuestUI dailyQuestUI;
    public StaffShopUI staffShopUI;
    public SettingsUI settingsUI;
    public AchievementUI achievementUI;

    [Header("Shop References")]
    public TextMeshProUGUI unlockTablePriceText;

    [Header("Summary Popup References")]
    public TextMeshProUGUI summaryStarsText;
    public TextMeshProUGUI summaryRevenueText;
    public TextMeshProUGUI summaryGemsText;

    [Header("World Space Prefabs")]
    public GameObject floatingTextPrefab;

    private float lastMoneyValue = -1f;
    private int lastGemsValue = -1;
    private Coroutine rushHourPulseRoutine;
    private Coroutine huiFullPulseRoutine;
    private GameObject sprintButtonObj;
    private GameObject mobileQuickPetObj;
    private GameObject pcShortcutHintBar;
    private GameObject dailyRewardPanel;
    private TextMeshProUGUI dailyRewardSummaryText;
    private Button dailyRewardClaimBtn;

    // HUD Quest Tracker
    private GameObject questTrackerRoot;
    private TextMeshProUGUI questTrackerTitleText;
    private TextMeshProUGUI challengeTrackerText;
    private Image questTrackerFill;
    private Button questTrackerClaimBtn;
    private string trackedQuestId = "";

    private readonly Dictionary<string, GameObject> dockBadges = new Dictionary<string, GameObject>();
    private float hudBadgePollTimer = 0f;

    protected override void OnSingletonAwake()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (scene.name == GameConstants.Scenes.MainMenu) return;
        EnsureModernHUD();
        ConfigureMobileControls();
        if (MoneyManager.Instance != null) UpdateMoneyUI(MoneyManager.Instance.CurrentMoney);
        if (GameManager.Instance != null) UpdateGemsUI(GameManager.Instance.pawGems);
        if (CatManager.Instance != null) UpdateCatCountUI();
        if (TableManager.Instance != null) UpdateTableCountUI();
        if (LuckyPiggyBank.Instance != null) UpdateHuiUI(LuckyPiggyBank.Instance.currentBalance, LuckyPiggyBank.Instance.EffectiveMaxCapacity);
        if (LevelManager.Instance != null) UpdateLevelUI();
        if (UIThemeManager.Instance != null) ApplyUITheme(UIThemeManager.Instance.GetCurrentTheme());
        RefreshBranchTopHud();
        RefreshOnlineStatusPill();
        RefreshQuestTracker();
        RefreshActionBadges();
    }

    private void Start()
    {
        EnsureModernHUD();

        // 1. Lắng nghe Tiền & Kim Cương
        if (MoneyManager.Instance != null)
        {
            UpdateMoneyUI(MoneyManager.Instance.CurrentMoney);
            MoneyManager.Instance.OnMoneyChanged += UpdateMoneyUI;
        }

        if (GameManager.Instance != null)
        {
            UpdateGemsUI(GameManager.Instance.pawGems);
            GameManager.Instance.OnGemsChanged += UpdateGemsUI;
        }

        // 2. Lắng nghe Mèo & Bàn
        if (CatManager.Instance != null)
        {
            UpdateCatCountUI();
            CatManager.Instance.OnCatCountChanged += UpdateCatCountUI;
        }

        if (TableManager.Instance != null)
        {
            UpdateTableCountUI();
            TableManager.Instance.OnTableUpdated += UpdateTableCountUI;
        }

        // 3. Lắng nghe Hũ Hụi Mèo Tài Lộc
        if (LuckyPiggyBank.Instance != null)
        {
            UpdateHuiUI(LuckyPiggyBank.Instance.currentBalance, LuckyPiggyBank.Instance.EffectiveMaxCapacity);
            LuckyPiggyBank.Instance.OnHuiBalanceChanged += UpdateHuiUI;
        }

        // 4. Lắng nghe Ca làm việc
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.OnShiftTimeUpdated += UpdateShiftTimerUI;
            LevelManager.Instance.OnRushHourToggled += SetRushHourBanner;
            LevelManager.Instance.OnShiftCompleted += ShowShiftSummary;
            LevelManager.Instance.OnLevelChanged += HandleLevelChanged;
            UpdateLevelUI();
        }

        // 4b. Lắng nghe Theme UI
        if (UIThemeManager.Instance != null)
        {
            UIThemeManager.Instance.OnThemeChanged -= ApplyUITheme;
            UIThemeManager.Instance.OnThemeChanged += ApplyUITheme;
            ApplyUITheme(UIThemeManager.Instance.GetCurrentTheme());
        }

        // 4c. Lắng nghe trạng thái Online Co-op để cập nhật nút HUD trực tiếp
        if (CatCafe.Multiplayer.OnlineSessionManager.Instance != null)
        {
            CatCafe.Multiplayer.OnlineSessionManager.Instance.OnOnlineStateChanged -= RefreshOnlineStatusPill;
            CatCafe.Multiplayer.OnlineSessionManager.Instance.OnOnlineStateChanged += RefreshOnlineStatusPill;
        }
        if (CatCafe.Multiplayer.CafeNetworkState.Instance != null)
        {
            CatCafe.Multiplayer.CafeNetworkState.Instance.OnSharedStateUpdated -= RefreshOnlineStatusPill;
            CatCafe.Multiplayer.CafeNetworkState.Instance.OnSharedStateUpdated += RefreshOnlineStatusPill;
        }
        if (CatCafe.Branches.BranchProgressionManager.Instance != null)
        {
            CatCafe.Branches.BranchProgressionManager.Instance.OnBranchChanged -= HandleBranchChangedForHud;
            CatCafe.Branches.BranchProgressionManager.Instance.OnBranchChanged += HandleBranchChangedForHud;
            CatCafe.Branches.BranchProgressionManager.Instance.OnProgressUpdated -= RefreshActionBadges;
            CatCafe.Branches.BranchProgressionManager.Instance.OnProgressUpdated += RefreshActionBadges;
        }
        if (DailyQuestManager.Instance != null)
        {
            DailyQuestManager.Instance.OnQuestsUpdated -= HandleQuestsOrChallengesUpdated;
            DailyQuestManager.Instance.OnQuestsUpdated += HandleQuestsOrChallengesUpdated;
        }
        if (CatCafe.Branches.StageChallengeManager.Instance != null)
        {
            CatCafe.Branches.StageChallengeManager.Instance.OnChallengesUpdated -= HandleQuestsOrChallengesUpdated;
            CatCafe.Branches.StageChallengeManager.Instance.OnChallengesUpdated += HandleQuestsOrChallengesUpdated;
        }
        if (AchievementManager.Instance != null)
        {
            AchievementManager.Instance.OnAchievementsUpdated -= RefreshActionBadges;
            AchievementManager.Instance.OnAchievementsUpdated += RefreshActionBadges;
        }
        if (DailyRewardManager.Instance != null)
        {
            DailyRewardManager.Instance.OnDailyRewardUpdated -= RefreshActionBadges;
            DailyRewardManager.Instance.OnDailyRewardUpdated += RefreshActionBadges;
        }
        if (GiftManager.Instance != null)
        {
            GiftManager.Instance.OnMailboxUpdated -= RefreshActionBadges;
            GiftManager.Instance.OnMailboxUpdated += RefreshActionBadges;
        }

        RefreshBranchTopHud();
        RefreshOnlineStatusPill();
        RefreshQuestTracker();
        RefreshActionBadges();

        // 5. Lắng nghe Hướng dẫn tân thủ
        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.OnTutorialStepChanged += UpdateTutorialUI;
            TutorialManager.Instance.OnTutorialFinished += CloseTutorialUI;
            if (TutorialManager.Instance.isTutorialActive)
            {
                UpdateTutorialUI(TutorialManager.Instance.currentStep, TutorialManager.Instance.GetStepInstruction(TutorialManager.Instance.currentStep));
            }
        }

        // 6. Cấu hình giao diện di động
        ConfigureMobileControls();

        // Đóng các panel mặc định
        if (shopPanel != null) shopPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (shiftSummaryPanel != null) shiftSummaryPanel.SetActive(false);
        if (rushHourBanner != null) rushHourBanner.SetActive(false);
        if (offlineEarningsPanel != null) offlineEarningsPanel.SetActive(false);
    }

    private void ConfigureMobileControls()
    {
        bool isMobile = false;
        if (PlatformManager.Instance != null)
        {
            isMobile = PlatformManager.Instance.IsMobile;
        }
        else
        {
            isMobile = Application.isMobilePlatform;
        }

        if (virtualJoystick != null)
        {
            virtualJoystick.SetVisible(isMobile);
        }

        if (mobileActionButtonsGroup != null)
        {
            mobileActionButtonsGroup.SetActive(isMobile);
        }
        if (sprintButtonObj != null)
        {
            sprintButtonObj.SetActive(isMobile);
        }
        if (mobileQuickPetObj != null)
        {
            mobileQuickPetObj.SetActive(isMobile);
        }
        if (pcShortcutHintBar != null)
        {
            pcShortcutHintBar.SetActive(!isMobile);
        }

        if (safeAreaFitter != null)
        {
            safeAreaFitter.ApplySafeArea();
        }
    }

    private void Update()
    {
        hudBadgePollTimer += Time.unscaledDeltaTime;
        if (hudBadgePollTimer >= 0.75f)
        {
            hudBadgePollTimer = 0f;
            RefreshActionBadges();
            RefreshQuestTracker();
        }

        bool typing = EventSystem.current != null &&
                      EventSystem.current.currentSelectedGameObject != null &&
                      EventSystem.current.currentSelectedGameObject.GetComponent<TMP_InputField>() != null;
        if (typing || Keyboard.current == null) return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            OnServeCoffeeButtonClicked();
        }
        else if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            CatCafe.UI.SanctuaryHubUI.Toggle();
        }
        else if (Keyboard.current.mKey.wasPressedThisFrame)
        {
            CatCafe.UI.WorldMapUI.Toggle();
        }
        else if (Keyboard.current.gKey.wasPressedThisFrame)
        {
            OnOpenGachaClicked();
        }
        else if (Keyboard.current.jKey.wasPressedThisFrame)
        {
            OnToggleDailyQuestButtonClicked();
        }
        else if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            OnOpenFriendsButtonClicked();
        }
        else if (Keyboard.current.slashKey.wasPressedThisFrame && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed))
        {
            CatCafe.UI.PlayGuideOverlayUI.Show();
        }
        else if (Keyboard.current.pKey.wasPressedThisFrame)
        {
            OnPauseButtonClicked();
        }
        else if (Keyboard.current.uKey.wasPressedThisFrame)
        {
            OnOpenMenuUpgradeClicked();
        }
        else if (Keyboard.current.cKey.wasPressedThisFrame)
        {
            OnToggleCatAlbumButtonClicked();
        }
    }

    protected override void OnSingletonDestroy()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (MoneyManager.Instance != null) MoneyManager.Instance.OnMoneyChanged -= UpdateMoneyUI;
        if (GameManager.Instance != null) GameManager.Instance.OnGemsChanged -= UpdateGemsUI;
        if (CatManager.Instance != null) CatManager.Instance.OnCatCountChanged -= UpdateCatCountUI;
        if (TableManager.Instance != null) TableManager.Instance.OnTableUpdated -= UpdateTableCountUI;
        if (LuckyPiggyBank.Instance != null) LuckyPiggyBank.Instance.OnHuiBalanceChanged -= UpdateHuiUI;

        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.OnShiftTimeUpdated -= UpdateShiftTimerUI;
            LevelManager.Instance.OnRushHourToggled -= SetRushHourBanner;
            LevelManager.Instance.OnShiftCompleted -= ShowShiftSummary;
            LevelManager.Instance.OnLevelChanged -= HandleLevelChanged;
        }

        if (UIThemeManager.Instance != null)
        {
            UIThemeManager.Instance.OnThemeChanged -= ApplyUITheme;
        }

        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.OnTutorialStepChanged -= UpdateTutorialUI;
            TutorialManager.Instance.OnTutorialFinished -= CloseTutorialUI;
        }
        if (CatCafe.Branches.BranchProgressionManager.Instance != null)
        {
            CatCafe.Branches.BranchProgressionManager.Instance.OnBranchChanged -= HandleBranchChangedForHud;
            CatCafe.Branches.BranchProgressionManager.Instance.OnProgressUpdated -= RefreshActionBadges;
        }
        if (DailyQuestManager.Instance != null) DailyQuestManager.Instance.OnQuestsUpdated -= HandleQuestsOrChallengesUpdated;
        if (CatCafe.Branches.StageChallengeManager.Instance != null) CatCafe.Branches.StageChallengeManager.Instance.OnChallengesUpdated -= HandleQuestsOrChallengesUpdated;
        if (AchievementManager.Instance != null) AchievementManager.Instance.OnAchievementsUpdated -= RefreshActionBadges;
        if (DailyRewardManager.Instance != null) DailyRewardManager.Instance.OnDailyRewardUpdated -= RefreshActionBadges;
        if (GiftManager.Instance != null) GiftManager.Instance.OnMailboxUpdated -= RefreshActionBadges;
        if (CatCafe.Multiplayer.OnlineSessionManager.Instance != null)
            CatCafe.Multiplayer.OnlineSessionManager.Instance.OnOnlineStateChanged -= RefreshOnlineStatusPill;
        if (CatCafe.Multiplayer.CafeNetworkState.Instance != null)
            CatCafe.Multiplayer.CafeNetworkState.Instance.OnSharedStateUpdated -= RefreshOnlineStatusPill;
    }

}
