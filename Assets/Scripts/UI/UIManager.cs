using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using CatCafe.Social;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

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

    [Header("Shift & Rush Hour HUD")]
    public TextMeshProUGUI shiftTimerText;
    public GameObject rushHourBanner;

    [Header("Lucky Piggy Bank (Hũ Hụi) HUD")]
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

    [Header("Tutorial Box (Hướng Dẫn Tân Thủ)")]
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

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (scene.name == "MainMenu") return;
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
            OnToggleShopButtonClicked();
        }
        else if (Keyboard.current.bKey.wasPressedThisFrame)
        {
            OnOpenBranchSelectClicked();
        }
        else if (Keyboard.current.jKey.wasPressedThisFrame)
        {
            OnToggleDailyQuestButtonClicked();
        }
    }

    private void OnDestroy()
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
    }

    // --- Offline Idle Earnings Popup ---

    public void ShowOfflineEarningsPopup(float earnedAmount, string timeElapsedStr)
    {
        cachedOfflineMoney = earnedAmount;

        if (offlineEarningsPanel != null)
        {
            UIAnimationHelper.ShowModal(this, offlineEarningsPanel);

            if (offlineEarningsText != null)
            {
                offlineEarningsText.text = $"+${earnedAmount:0.00}";
            }

            if (offlineTimeText != null)
            {
                offlineTimeText.text = $"Trong {timeElapsedStr} bạn vắng nhà, các bé mèo đã phục vụ khách chăm chỉ!";
            }
        }
    }

    public void OnClaimOfflineEarningsButtonClicked()
    {
        if (cachedOfflineMoney > 0)
        {
            if (MoneyManager.Instance != null)
            {
                MoneyManager.Instance.AddMoney(cachedOfflineMoney);
            }

            if (LuckyPiggyBank.Instance != null)
            {
                LuckyPiggyBank.Instance.AddTipToHui(cachedOfflineMoney * 0.15f);
            }

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayCoin();
            }

            Vector3 promptPos = Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2f : Vector3.zero;
            ShowFloatingText($"Đã nhận +${cachedOfflineMoney:0.00}!", promptPos, Color.green);
            cachedOfflineMoney = 0f;
        }

        if (offlineEarningsPanel != null)
        {
            UIAnimationHelper.HideModal(this, offlineEarningsPanel);
        }
    }

    /// <summary>
    /// Người chơi xem video quảng cáo nhận thưởng để X2 thu nhập vắng nhà
    /// </summary>
    public void OnClaimDoubleOfflineEarningsWithAdClicked()
    {
        if (cachedOfflineMoney <= 0)
        {
            if (offlineEarningsPanel != null) UIAnimationHelper.HideModal(this, offlineEarningsPanel);
            return;
        }

        if (AdsManager.Instance != null)
        {
            AdsManager.Instance.ShowRewardedVideo("x2_offline_earnings", () =>
            {
                float doubleAmount = cachedOfflineMoney * 2f;
                if (MoneyManager.Instance != null)
                {
                    MoneyManager.Instance.AddMoney(doubleAmount);
                }

                if (LuckyPiggyBank.Instance != null)
                {
                    LuckyPiggyBank.Instance.AddTipToHui(doubleAmount * 0.20f);
                }

                ShowFloatingText($"🎬 X2 THƯỞNG: +${doubleAmount:0.00}!", Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2f : Vector3.zero, Color.yellow);
                cachedOfflineMoney = 0f;

                if (offlineEarningsPanel != null)
                {
                    UIAnimationHelper.HideModal(this, offlineEarningsPanel);
                }
            });
        }
        else
        {
            // Dự phòng nếu AdsManager chưa gắn
            OnClaimOfflineEarningsButtonClicked();
        }
    }

    /// <summary>
    /// Xem quảng cáo để bơm thêm 50% tiền vào Hũ Hụi Mèo Tài Lộc
    /// </summary>
    public void OnWatchAdForHuiBoostClicked()
    {
        if (LuckyPiggyBank.Instance == null) return;

        if (AdsManager.Instance != null)
        {
            AdsManager.Instance.ShowRewardedVideo("hui_boost", () =>
            {
                float boostAmount = LuckyPiggyBank.Instance.maxCapacity * 0.5f;
                LuckyPiggyBank.Instance.AddTipToHui(boostAmount);
                ShowFloatingText($"🐷 Đã nạp +${boostAmount:0} vào Hũ Hụi!", Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2f : Vector3.zero, Color.cyan);
            });
        }
    }

    /// <summary>
    /// Xem quảng cáo để lập tức cho toàn bộ mèo ăn no 100% và vui vẻ 100%
    /// </summary>
    public void OnWatchAdForFreeCatFeastClicked()
    {
        if (CatManager.Instance == null) return;

        if (AdsManager.Instance != null)
        {
            AdsManager.Instance.ShowRewardedVideo("free_cat_feast", () =>
            {
                CatManager.Instance.FeedAllCats();
                foreach (var cat in CatManager.Instance.GetAllCats())
                {
                    if (cat != null)
                    {
                        cat.hunger = 100f;
                        cat.happiness = 100f;
                    }
                }
                ShowFloatingText("🐾 Bữa Tiệc Mèo Hoàng Gia: Mèo no nê & Hạnh phúc 100%!", Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2f : Vector3.zero, Color.yellow);
            });
        }
    }

    // --- Tutorial UI ---

    public void UpdateTutorialUI(TutorialStep step, string message)
    {
        if (tutorialBox != null)
        {
            bool shouldShow = step != TutorialStep.Completed && step != TutorialStep.NotStarted;
            if (shouldShow)
            {
                if (!tutorialBox.activeSelf)
                    UIAnimationHelper.ShowModal(this, tutorialBox, tutorialBox.transform, 0.2f, 0.9f);
                else
                    UIAnimationHelper.PunchScale(this, tutorialBox.transform, 1.04f, 0.18f, true);
            }
            else
            {
                UIAnimationHelper.HideModal(this, tutorialBox, tutorialBox.transform);
            }
        }

        if (tutorialInstructionText != null)
        {
            tutorialInstructionText.text = message;
        }
    }

    public void CloseTutorialUI()
    {
        if (tutorialBox != null)
        {
            UIAnimationHelper.HideModal(this, tutorialBox, tutorialBox.transform);
        }
    }

    // --- HUD Updaters ---

    public void UpdateMoneyUI(float currentMoney)
    {
        if (moneyText != null)
        {
            moneyText.text = $"${currentMoney:0.00}";
            if (lastMoneyValue >= 0f && currentMoney > lastMoneyValue + 0.01f)
            {
                Transform target = moneyText.transform.parent != null && moneyText.transform.parent.name == "MoneyPill"
                    ? moneyText.transform.parent
                    : moneyText.transform;
                UIAnimationHelper.PunchScale(this, target, 1.12f, 0.2f, true);
            }
            lastMoneyValue = currentMoney;
        }
    }

    public void UpdateGemsUI(int gems)
    {
        if (gemsText != null)
        {
            gemsText.text = $"🐾 {gems}";
            if (lastGemsValue >= 0 && gems > lastGemsValue)
            {
                Transform target = gemsText.transform.parent != null && gemsText.transform.parent.name == "GemsPill"
                    ? gemsText.transform.parent
                    : gemsText.transform;
                UIAnimationHelper.PunchScale(this, target, 1.14f, 0.22f, true);
            }
            lastGemsValue = gems;
        }
    }

    public void UpdateCatCountUI()
    {
        if (catCountText != null && CatManager.Instance != null)
        {
            catCountText.text = $"Mèo: {CatManager.Instance.GetCatCount()}";
        }
    }

    public void UpdateTableCountUI()
    {
        if (tableCountText != null && TableManager.Instance != null)
        {
            tableCountText.text = $"Bàn: {TableManager.Instance.GetUnlockedTableCount()}/{TableManager.Instance.GetTotalTableCount()}";
        }
    }

    public void UpdateLevelUI()
    {
        if (LevelManager.Instance == null) return;
        if (levelText != null)
        {
            levelText.text = $"⭐ Lv.{LevelManager.Instance.cafeLevel} ({LevelManager.Instance.currentExp}/{LevelManager.Instance.expToNextLevel})";
        }
        if (expFillImage != null && LevelManager.Instance.expToNextLevel > 0)
        {
            float ratio = Mathf.Clamp01((float)LevelManager.Instance.currentExp / LevelManager.Instance.expToNextLevel);
            expFillImage.fillAmount = ratio;
        }
    }

    public void UpdateHuiUI(float balance, float capacity)
    {
        if (huiBalanceText != null)
        {
            huiBalanceText.text = $"Hũ: ${balance:0}/${capacity:0}";
        }

        if (huiFillImage != null && capacity > 0)
        {
            UIAnimationHelper.TweenFill(this, huiFillImage, Mathf.Clamp01(balance / capacity), 0.28f);
        }

        bool isFull = capacity > 0 && balance >= capacity;
        if (isFull && breakHuiButton != null && huiFullPulseRoutine == null && gameObject.activeInHierarchy)
        {
            huiFullPulseRoutine = StartCoroutine(PulseTargetRoutine(breakHuiButton.transform, 1.06f, 3.5f, () =>
                LuckyPiggyBank.Instance != null && LuckyPiggyBank.Instance.IsFull()));
        }
    }

    public void UpdateShiftTimerUI(float current, float total)
    {
        if (shiftTimerText != null)
        {
            float remaining = Mathf.Max(0, total - current);
            int minutes = Mathf.FloorToInt(remaining / 60F);
            int seconds = Mathf.FloorToInt(remaining % 60F);
            shiftTimerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        }
    }

    public void SetRushHourBanner(bool active)
    {
        if (rushHourBanner == null) return;

        if (active)
        {
            UIAnimationHelper.ShowModal(this, rushHourBanner, rushHourBanner.transform, 0.22f, 0.85f);
            if (rushHourPulseRoutine != null) StopCoroutine(rushHourPulseRoutine);
            if (gameObject.activeInHierarchy)
            {
                rushHourPulseRoutine = StartCoroutine(PulseTargetRoutine(rushHourBanner.transform, 1.05f, 4f, () =>
                    rushHourBanner != null && rushHourBanner.activeSelf));
            }
        }
        else
        {
            if (rushHourPulseRoutine != null)
            {
                StopCoroutine(rushHourPulseRoutine);
                rushHourPulseRoutine = null;
            }
            UIAnimationHelper.HideModal(this, rushHourBanner, rushHourBanner.transform);
        }
    }

    private System.Collections.IEnumerator PulseTargetRoutine(Transform target, float maxScale, float speed, System.Func<bool> keepRunning)
    {
        if (target == null) yield break;
        Vector3 baseScale = target.localScale;
        if (baseScale.sqrMagnitude < 0.0001f) baseScale = Vector3.one;

        while (target != null && keepRunning != null && keepRunning())
        {
            float t = (Mathf.Sin(Time.unscaledTime * speed) + 1f) * 0.5f;
            target.localScale = Vector3.Lerp(baseScale, baseScale * maxScale, t);
            yield return null;
        }

        if (target != null) target.localScale = baseScale;
        if (target == rushHourBanner?.transform) rushHourPulseRoutine = null;
        if (target == breakHuiButton?.transform) huiFullPulseRoutine = null;
    }

    // --- Buttons & Interactivity ---

    public void OnBreakHuiButtonClicked()
    {
        if (LuckyPiggyBank.Instance != null)
        {
            LuckyPiggyBank.Instance.BreakHuiBank();
        }
    }

    public void OnServeCoffeeButtonClicked()
    {
        if (MoneyManager.Instance != null)
        {
            MoneyManager.Instance.AddMoney(15f);
            Vector3 promptPos = Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2.5f : Vector3.zero;
            ShowFloatingText("+$15 Coin! (+10 EXP)", promptPos, Color.green);
        }

        LevelManager.Instance?.AddExp(10);
        DailyQuestManager.Instance?.AddQuestProgress("quest_serve", 1);

        SoundManager.Instance?.PlayCoffeeMachine();
        SoundManager.Instance?.PlayCoin();

        if (AchievementManager.Instance != null)
        {
            AchievementManager.Instance.AddProgress("serve_10", 1);
            AchievementManager.Instance.AddProgress("serve_50", 1);
        }

        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.OnCoffeeBrewed();
            TutorialManager.Instance.OnCoffeeServed();
        }
    }

    public void OnMobileQuickPetButtonClicked()
    {
        if (CatManager.Instance != null)
        {
            var cats = CatManager.Instance.GetAllCats();
            if (cats.Count > 0)
            {
                CatAI nearestCat = cats[0];
                nearestCat.Pet();
                AchievementManager.Instance?.AddProgress("pet_10", 1);
                AchievementManager.Instance?.AddProgress("pet_50", 1);
            }
        }
    }

    public void OnFeedAllCatsButtonClicked()
    {
        if (CatManager.Instance != null)
        {
            CatManager.Instance.FeedAllCats();
            Vector3 promptPos = Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2.5f : Vector3.zero;
            ShowFloatingText("Đã cho tất cả mèo ăn! 🐟", promptPos, Color.cyan);
        }
    }

    public void OnToggleShopButtonClicked()
    {
        if (shopPanel == null)
        {
            EnsureModernHUD();
        }
        if (shopPanel != null)
        {
            bool isOpen = !shopPanel.activeSelf;
            if (isOpen)
            {
                UIAnimationHelper.ShowModal(this, shopPanel);
                UpdateShopPrices();
                if (TutorialManager.Instance != null)
                {
                    TutorialManager.Instance.OnShopOpened();
                }
            }
            else
            {
                UIAnimationHelper.HideModal(this, shopPanel);
            }
        }
    }

    public void OnToggleCatAlbumButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        if (catAlbumUI != null)
        {
            catAlbumUI.ToggleAlbum();
        }
        else if (CatAlbumUI.Instance != null)
        {
            CatAlbumUI.Instance.ToggleAlbum();
        }
    }

    public void OnOpenAchievementsButtonClicked()
    {
        SoundManager.Instance?.PlayClick();
        TutorialManager.Instance?.OnCoopOrQuestsOpened();
        CatCafe.UI.QuestHubUI.Show(2);
    }

    public void OnOpenLeaderboardButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        if (leaderboardUI != null)
        {
            leaderboardUI.OpenLeaderboard();
        }
        else if (LeaderboardUI.Instance != null)
        {
            LeaderboardUI.Instance.OpenLeaderboard();
        }
    }

    public void OnToggleDecorationShopButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        if (decorationShopUI != null)
        {
            decorationShopUI.OpenShop();
        }
        else if (DecorationShopUI.Instance != null)
        {
            DecorationShopUI.Instance.OpenShop();
        }
    }

    public void OnToggleDailyQuestButtonClicked()
    {
        SoundManager.Instance?.PlayClick();
        TutorialManager.Instance?.OnCoopOrQuestsOpened();
        CatCafe.UI.QuestHubUI.Show(0);
    }

    public void OnToggleThemeButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        if (UIThemeManager.Instance != null)
        {
            UIThemeManager.Instance.CycleNextTheme();
        }
    }

    public void OnPauseButtonClicked()
    {
        if (pausePanel != null)
        {
            UIAnimationHelper.ShowModal(this, pausePanel);
            GameManager.Instance?.PauseGame();
        }
    }

    public void OnResumeButtonClicked()
    {
        if (pausePanel != null)
        {
            UIAnimationHelper.HideModal(this, pausePanel);
            GameManager.Instance?.ResumeGame();
        }
    }

    public void OnToggleStaffShopButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        if (staffShopUI != null)
        {
            staffShopUI.OpenShop();
        }
        else if (StaffShopUI.Instance != null)
        {
            StaffShopUI.Instance.OpenShop();
        }
    }

    public void OnOpenSettingsButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        if (settingsUI != null)
        {
            settingsUI.OpenSettings();
        }
        else if (SettingsUI.Instance != null)
        {
            SettingsUI.Instance.OpenSettings();
        }
    }

    public void OnOpenFriendsButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        SocialUI.Show("friends");
    }

    public void OnOpenChatButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        SocialUI.Show("chat");
    }

    public void OnOpenMailboxButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        SocialUI.Show("mailbox");
    }

    public void OnOpenMapSelectionButtonClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        CatCafe.UI.BranchSelectUI.Show();
    }

    public void OnOpenBranchSelectClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        CatCafe.UI.BranchSelectUI.Show();
    }

    public void OnOpenOnlineCoopClicked()
    {
        SoundManager.Instance?.PlayClick();
        TutorialManager.Instance?.OnCoopOrQuestsOpened();
        CatCafe.UI.OnlineCoopUI.Show();
    }

    public void OnOpenDailyRewardClicked()
    {
        SoundManager.Instance?.PlayClick();
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (dailyRewardPanel == null && canvas != null) EnsureBuiltInPanels(canvas);
        if (dailyRewardPanel != null)
        {
            UIAnimationHelper.ShowModal(this, dailyRewardPanel);
            RefreshDailyRewardPanel();
        }
    }

    private void RefreshDailyRewardPanel()
    {
        if (DailyRewardManager.Instance == null) return;
        int day = (DailyRewardManager.Instance.currentStreak % 7) + 1;
        var reward = DailyRewardManager.Instance.GetRewardForDay(DailyRewardManager.Instance.currentStreak);
        if (dailyRewardSummaryText != null && reward != null)
        {
            dailyRewardSummaryText.text =
                $"<b>Chuỗi điểm danh: Ngày {day} / 7</b>\n\n" +
                $"Hôm nay: <color=#FFD54F>{reward.rewardName}</color>\n" +
                $"Thưởng: <color=#81C784>+${reward.rewardMoney:0}</color> & <color=#81D4FA>+{reward.rewardGems}🐾</color>";
        }
        if (dailyRewardClaimBtn != null)
        {
            dailyRewardClaimBtn.interactable = DailyRewardManager.Instance.CanClaimToday();
            var txt = dailyRewardClaimBtn.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null) txt.text = DailyRewardManager.Instance.CanClaimToday() ? "🎁 Nhận Quà Hôm Nay!" : "✔ Đã Nhận Hôm Nay";
        }
    }

    private void HandleBranchChangedForHud(CatCafe.Branches.BranchDefinition _)
    {
        RefreshBranchTopHud();
        RefreshActionBadges();
    }

    private void HandleQuestsOrChallengesUpdated()
    {
        RefreshQuestTracker();
        RefreshActionBadges();
    }

    public void RefreshBranchTopHud()
    {
        if (branchNameText == null || CatCafe.Branches.BranchProgressionManager.Instance == null) return;
        var br = CatCafe.Branches.BranchProgressionManager.Instance.GetCurrentBranch();
        if (br != null)
        {
            branchNameText.text = $"{br.badgeEmoji} CN {br.branchNumber}: {br.branchName.Replace($"Màn {br.branchNumber}: ", "")}";
        }
    }

    public void RefreshQuestTracker()
    {
        if (questTrackerTitleText == null || DailyQuestManager.Instance == null) return;
        DailyQuest top = DailyQuestManager.Instance.GetTopPriorityQuest();
        if (top != null)
        {
            trackedQuestId = top.id;
            questTrackerTitleText.text = $"📜 {top.title} ({top.currentCount}/{top.targetCount})";
            float ratio = top.targetCount > 0 ? Mathf.Clamp01((float)top.currentCount / top.targetCount) : 0f;
            if (questTrackerFill != null) questTrackerFill.fillAmount = ratio;
            if (questTrackerClaimBtn != null) questTrackerClaimBtn.gameObject.SetActive(top.IsCompleted && !top.isClaimed);
        }
        else
        {
            trackedQuestId = "";
            questTrackerTitleText.text = "📜 Đã hoàn thành hết NV hôm nay!";
            if (questTrackerFill != null) questTrackerFill.fillAmount = 1f;
            if (questTrackerClaimBtn != null) questTrackerClaimBtn.gameObject.SetActive(false);
        }

        if (challengeTrackerText != null && CatCafe.Branches.StageChallengeManager.Instance != null)
        {
            var scm = CatCafe.Branches.StageChallengeManager.Instance;
            var def = scm.GetChallenge(scm.activeBranchId, scm.activeStageIndex);
            if (def != null)
            {
                int stars = scm.GetStageStars(def.branchId, def.stageIndex);
                challengeTrackerText.text = $"⭐ {def.title} ({stars}/3★)";
            }
        }
    }

    public void RefreshActionBadges()
    {
        SetBadge("quest", DailyQuestManager.Instance != null && DailyQuestManager.Instance.HasUnclaimedRewards());
        SetBadge("ach", AchievementManager.Instance != null && AchievementManager.Instance.HasUnclaimedRewards());
        SetBadge("hui", LuckyPiggyBank.Instance != null && LuckyPiggyBank.Instance.IsFull());
        SetBadge("daily", DailyRewardManager.Instance != null && DailyRewardManager.Instance.CanClaimToday());

        bool hasChestOrUnlock = CatCafe.Branches.StageChallengeManager.Instance != null && CatCafe.Branches.StageChallengeManager.Instance.availableCatChests > 0;
        SetBadge("branch", hasChestOrUnlock);

        bool hasGift = GiftManager.Instance != null && GiftManager.Instance.inboxGifts != null && GiftManager.Instance.inboxGifts.Exists(g => g != null && !g.isClaimed);
        SetBadge("friends", hasGift);
    }

    private void SetBadge(string key, bool visible)
    {
        if (dockBadges.TryGetValue(key, out GameObject badge) && badge != null)
        {
            badge.SetActive(visible);
        }
    }

    public void RefreshOnlineStatusPill()
    {
        var osm = CatCafe.Multiplayer.OnlineSessionManager.Instance;
        bool active = osm != null && osm.IsOnlineActive;
        int count = CatCafe.Multiplayer.CafeNetworkState.Instance != null && CatCafe.Multiplayer.CafeNetworkState.Instance.IsSpawned
            ? CatCafe.Multiplayer.CafeNetworkState.Instance.ConnectedPlayerCount.Value
            : (active ? 1 : 0);

        if (onlineStatusPillText != null)
        {
            string code = (active && !string.IsNullOrEmpty(osm.currentJoinCode)) ? osm.currentJoinCode : "LAN";
            onlineStatusPillText.text = active ? $"🟢 Online ({count}/4) • {code}" : "🟡 Offline • Co-op";
        }
        if (topOnlinePillButton != null)
        {
            Image topPillImg = topOnlinePillButton.GetComponent<Image>();
            if (topPillImg != null) topPillImg.color = active ? new Color(0.14f, 0.62f, 0.40f, 0.94f) : new Color(0.32f, 0.38f, 0.50f, 0.94f);
        }

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;
        Transform leftBar = canvas.transform.Find("LeftBranchBar");
        if (leftBar == null) return;
        Transform btnTr = leftBar.Find("Btn_🌐 Chơi Online Co-op");
        if (btnTr == null) return;

        Image bg = btnTr.GetComponent<Image>();
        if (bg != null)
        {
            bg.color = active
                ? new Color(0.14f, 0.68f, 0.45f, 0.96f)
                : new Color(0.84f, 0.54f, 0.18f, 0.96f);
        }

        TextMeshProUGUI lbl = btnTr.GetComponentInChildren<TextMeshProUGUI>();
        if (lbl != null)
        {
            if (active)
            {
                string code = string.IsNullOrEmpty(osm.currentJoinCode) ? "LAN" : osm.currentJoinCode;
                lbl.text = $"🟢 ONLINE • {code} ({count}/4)";
            }
            else
            {
                lbl.text = "🟡 OFFLINE • Kết Nối Online";
            }
        }
    }

    public void OnOpenPlaygroundSpaClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        if (CatPlaygroundRoom.Instance != null)
        {
            CatPlaygroundRoom.Instance.OpenSpaUI();
        }
        else
        {
            GameObject go = new GameObject("CatPlaygroundRoom_Runtime");
            var room = go.AddComponent<CatPlaygroundRoom>();
            room.OpenSpaUI();
        }
    }

    public void OnOpenAdoptionEventClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        if (CatCafe.Branches.AdoptionEventManager.Instance != null)
        {
            CatCafe.Branches.AdoptionEventManager.Instance.ShowAdoptionPanel();
        }
    }

    public void OnBranchSpecialActionClicked()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();
        var bpm = CatCafe.Branches.BranchProgressionManager.Instance;
        if (bpm == null) return;

        var branch = bpm.GetCurrentBranch();
        if (branch == null) return;

        if (branch.hasCheckInCorner)
        {
            bpm.PerformCheckInPhoto();
        }
        else if (branch.hasHeatwaveMechanic)
        {
            if (DecorationManager.Instance != null && DecorationManager.Instance.HasCoolingDecoration())
            {
                ToastManager.Instance?.ShowToast("Quán Bãi Biển đang mát mẻ! Hệ thống làm mát hoạt động 100%.", "❄️", new Color(0.2f, 0.7f, 0.9f, 0.95f));
            }
            else
            {
                ToastManager.Instance?.ShowToast("Nắng nóng! Hãy mua Ô Che Nắng hoặc Quạt Phun Sương trong Shop Decor!", "☀️", new Color(0.95f, 0.5f, 0.2f, 0.95f));
                OnToggleDecorationShopButtonClicked();
            }
        }
        else if (branch.hasRoyalCriticVIP)
        {
            bpm.HasSatisfiedRareCatForCritic(out string msg);
            ToastManager.Instance?.ShowToast(msg, "👑");
        }
        else if (branch.hasNightGalaEvent)
        {
            var net = CatCafe.Multiplayer.CafeNetworkState.Instance;
            if (net != null && net.IsSpawned && !net.IsHost)
            {
                string actor = FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : "Đồng đội";
                net.RequestCoopTriggerNightGalaRpc(actor);
            }
            else if (bpm.CanTriggerManualNightGala())
            {
                bpm.StartNightGala(25f);
            }
            else
            {
                ToastManager.Instance?.ShowToast($"Tiệc Đêm Night Gala x3 đang diễn ra ({bpm.nightGalaRemainingSeconds:0}s)!", "🥂");
            }
        }
        else
        {
            CatCafe.UI.BranchSelectUI.Show();
        }
    }

    public void OnMainMenuButtonClicked()
    {
        Time.timeScale = 1f;
        SaveManager.Instance?.SaveGame();
        LoadingScreenUI.LoadScene("MainMenu");
    }

    // --- Shift Summary Popup ---

    public void ShowShiftSummary(int stars, float revenue)
    {
        if (shiftSummaryPanel != null)
        {
            UIAnimationHelper.ShowModal(this, shiftSummaryPanel);

            if (summaryStarsText != null)
            {
                string starsDisplay = "";
                for (int i = 0; i < stars; i++) starsDisplay += "⭐ ";
                if (stars == 0) starsDisplay = "Chưa đạt sao nào :(";
                summaryStarsText.text = starsDisplay;
            }

            if (summaryRevenueText != null)
            {
                summaryRevenueText.text = $"Doanh Thu Ca: ${revenue:0.00}";
            }

            if (summaryGemsText != null && LevelManager.Instance != null && LevelManager.Instance.currentLevel != null)
            {
                int gemsEarned = stars > 0 ? LevelManager.Instance.currentLevel.completionGems : 0;
                summaryGemsText.text = $"+{gemsEarned} 🐾 Kim Cương";
            }
        }
    }

    public void OnRestartShiftButtonClicked()
    {
        if (shiftSummaryPanel != null) UIAnimationHelper.HideModal(this, shiftSummaryPanel);
        if (LevelManager.Instance != null && LevelManager.Instance.currentLevel != null)
        {
            LevelManager.Instance.StartShift(LevelManager.Instance.currentLevel);
        }
    }

    // --- Shop Actions ---

    public void OnBuyTableButtonClicked()
    {
        if (ShopManager.Instance != null)
        {
            ShopManager.Instance.BuyTableUnlock();
            UpdateShopPrices();
            AchievementManager.Instance?.AddProgress("tables_4", 1);
        }
    }

    public void OnBuyCatButtonClicked()
    {
        if (ShopManager.Instance != null && CatManager.Instance != null && CatManager.Instance.availableBreeds.Count > 0)
        {
            CatData breed = CatManager.Instance.availableBreeds[0];
            ShopManager.Instance.BuyCat(breed);
        }
    }

    public void OnBuyPremiumFoodButtonClicked()
    {
        if (ShopManager.Instance != null)
        {
            ShopManager.Instance.BuyPremiumCatFood();
        }
    }

    private void UpdateShopPrices()
    {
        if (unlockTablePriceText != null && ShopManager.Instance != null)
        {
            unlockTablePriceText.text = $"Mở Bàn Mới (${ShopManager.Instance.tableUnlockCost})";
        }
    }

    private void HandleLevelChanged(int newLevel)
    {
        UpdateLevelUI();
        if (levelText != null)
        {
            Transform target = levelText.transform.parent != null && levelText.transform.parent.name == "LevelPill"
                ? levelText.transform.parent
                : levelText.transform;
            UIAnimationHelper.PunchScale(this, target, 1.18f, 0.25f, true);
        }
    }

    private void ApplyUITheme(UIThemePalette theme)
    {
        if (theme == null) return;
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        Transform topHud = canvas.transform.Find("TopHUD_Bar");
        if (topHud != null)
        {
            var topImg = topHud.GetComponent<UnityEngine.UI.Image>();
            if (topImg != null)
            {
                Color c = theme.panelBackgroundColor;
                c.a = 0.88f;
                topImg.color = c;
            }
        }

        Transform huiWidget = canvas.transform.Find("PiggyBank_Widget");
        if (huiWidget != null)
        {
            var huiImg = huiWidget.GetComponent<UnityEngine.UI.Image>();
            if (huiImg != null)
            {
                Color c = theme.panelBackgroundColor;
                c.a = 0.90f;
                huiImg.color = c;
            }
            if (huiBalanceText != null) huiBalanceText.color = theme.textBodyColor;
            Transform huiTitle = huiWidget.Find("HuiTitle");
            if (huiTitle != null)
            {
                var titleTmp = huiTitle.GetComponent<TextMeshProUGUI>();
                if (titleTmp != null) titleTmp.color = theme.textHeaderColor;
            }
        }

        if (breakHuiButton != null)
        {
            var btnImg = breakHuiButton.GetComponent<UnityEngine.UI.Image>();
            if (btnImg != null) btnImg.color = theme.primaryAccentColor;
        }
    }

    public void ShowFloatingTextAtCamera(string message, Color color, float distance = 2.5f)
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            ShowFloatingText(message, cam.transform.position + cam.transform.forward * distance, color);
        }
        else
        {
            ToastManager.Instance?.ShowToast(message, "🐾");
        }
    }

    public void ShowFloatingText(string message, Vector3 worldPosition, Color color)
    {
        if (ObjectPoolManager.Instance != null)
        {
            ObjectPoolManager.Instance.GetFloatingText(message, worldPosition, color);
            return;
        }

        GameObject textObj;
        if (floatingTextPrefab != null)
        {
            textObj = Instantiate(floatingTextPrefab, worldPosition, Quaternion.identity);
        }
        else
        {
            textObj = new GameObject("FloatingTextInstance");
            textObj.transform.position = worldPosition;
        }

        FloatingText ft = textObj.GetComponent<FloatingText>();
        if (ft == null)
        {
            ft = textObj.AddComponent<FloatingText>();
        }

        ft.Setup(message, color);
    }

    /// <summary>
    /// Tự động kiểm tra và khởi tạo toàn bộ HUD hiện đại (Glassmorphism Top Bar, Right Action Bar, Bottom Widget) nếu thiếu
    /// </summary>
    public void EnsureModernHUD()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        // 1. Chuẩn hóa CanvasScaler theo chuẩn 1920x1080 Responsive
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // 2. Thu gọn và làm đẹp nút "Phục vụ Cafe"
        Transform serveBtnTrans = canvas.transform.Find("Phục vụ Cafe");
        if (serveBtnTrans != null)
        {
            RectTransform rt = serveBtnTrans.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 35f);
                rt.sizeDelta = new Vector2(260f, 68f);
            }
            Image btnImg = serveBtnTrans.GetComponent<Image>();
            if (btnImg != null)
            {
                btnImg.color = new Color(0.98f, 0.42f, 0.54f, 1f); // Hồng đào tươi sáng
            }
            TextMeshProUGUI btnTxt = serveBtnTrans.GetComponentInChildren<TextMeshProUGUI>();
            if (btnTxt != null)
            {
                btnTxt.text = "☕ Phục Vụ Cafe";
                btnTxt.fontSize = 26;
                btnTxt.fontStyle = FontStyles.Bold;
                btnTxt.color = Color.white;
            }
            Button btn = serveBtnTrans.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveListener(OnServeCoffeeButtonClicked);
                btn.onClick.AddListener(OnServeCoffeeButtonClicked);
                if (btn.GetComponent<UIButtonMotion>() == null) btn.gameObject.AddComponent<UIButtonMotion>();
            }
        }

        // Nút Chạy Nước Rút (Sprint Button) + Vuốt Mèo nhanh cho Mobile / Touch
        Transform existingSprintBtn = canvas.transform.Find("Sprint_Button");
        if (existingSprintBtn == null)
        {
            GameObject sprintObj = new GameObject("Sprint_Button");
            sprintObj.transform.SetParent(canvas.transform, false);

            RectTransform srt = sprintObj.AddComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.5f, 0f);
            srt.anchorMax = new Vector2(0.5f, 0f);
            srt.pivot = new Vector2(0.5f, 0f);
            srt.anchoredPosition = new Vector2(195f, 35f);
            srt.sizeDelta = new Vector2(115f, 70f);

            UnityEngine.UI.Image simg = sprintObj.AddComponent<UnityEngine.UI.Image>();
            simg.color = new Color(0.95f, 0.55f, 0.2f, 0.95f);
            sprintObj.AddComponent<SprintButton>();

            GameObject stxtObj = new GameObject("Text");
            stxtObj.transform.SetParent(sprintObj.transform, false);
            RectTransform stxtRt = stxtObj.AddComponent<RectTransform>();
            stxtRt.anchorMin = Vector2.zero;
            stxtRt.anchorMax = Vector2.one;
            stxtRt.sizeDelta = Vector2.zero;

            TextMeshProUGUI stxt = stxtObj.AddComponent<TextMeshProUGUI>();
            stxt.text = "⚡ Chạy";
            stxt.fontSize = 22;
            stxt.fontStyle = FontStyles.Bold;
            stxt.color = Color.white;
            stxt.alignment = TextAlignmentOptions.Center;
            stxt.raycastTarget = false;

            sprintButtonObj = sprintObj;
        }
        else
        {
            sprintButtonObj = existingSprintBtn.gameObject;
        }

        Transform existingQuickPet = canvas.transform.Find("MobileQuickPet_Button");
        if (existingQuickPet == null)
        {
            Button qPetBtn = UIModalBuilder.CreateButton(canvas.transform, "MobileQuickPet_Button", "🐾 Vuốt Mèo", new Color(0.92f, 0.44f, 0.68f, 0.95f), new Vector2(145f, 70f), 19f);
            RectTransform qRt = qPetBtn.GetComponent<RectTransform>();
            qRt.anchorMin = new Vector2(0.5f, 0f);
            qRt.anchorMax = new Vector2(0.5f, 0f);
            qRt.pivot = new Vector2(0.5f, 0f);
            qRt.anchoredPosition = new Vector2(-215f, 35f);
            qPetBtn.onClick.AddListener(OnMobileQuickPetButtonClicked);
            mobileQuickPetObj = qPetBtn.gameObject;
        }
        else
        {
            mobileQuickPetObj = existingQuickPet.gameObject;
        }

        // Gợi ý phím tắt PC / WebGL (ẩn trên Mobile)
        Transform existingPcHint = canvas.transform.Find("PC_ShortcutHintBar");
        if (existingPcHint == null)
        {
            GameObject hintObj = new GameObject("PC_ShortcutHintBar");
            hintObj.transform.SetParent(canvas.transform, false);
            RectTransform hRt = hintObj.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.5f, 0f);
            hRt.anchorMax = new Vector2(0.5f, 0f);
            hRt.pivot = new Vector2(0.5f, 0f);
            hRt.anchoredPosition = new Vector2(0f, 6f);
            hRt.sizeDelta = new Vector2(760f, 26f);
            Image hBg = hintObj.AddComponent<Image>();
            hBg.color = new Color(0.08f, 0.10f, 0.16f, 0.72f);
            hBg.raycastTarget = false;
            TextMeshProUGUI hTxt = UIModalBuilder.CreateTMPText(hintObj.transform, "HintTxt",
                "⌨️ [E] Pha Cafe  •  [Tab] Cửa Hàng  •  [B] Chi Nhánh  •  [J] Nhiệm Vụ  •  [Q/E hoặc Chuột Phải] Xoay Cam  •  [Esc] Đóng",
                12f, new Color(0.84f, 0.90f, 0.98f), TextAlignmentOptions.Center);
            RectTransform htRt = hTxt.GetComponent<RectTransform>();
            htRt.anchorMin = Vector2.zero; htRt.anchorMax = Vector2.one; htRt.sizeDelta = Vector2.zero;
            pcShortcutHintBar = hintObj;
        }
        else
        {
            pcShortcutHintBar = existingPcHint.gameObject;
        }

        // 3. Xây dựng Top HUD Glassmorphism gọn gàng (Tiền, Gems, Cấp+EXP, Chi nhánh, Bàn/Mèo, Timer, Pill Online, Cài đặt)
        Transform existingTopHUD = canvas.transform.Find("TopHUD_Bar");
        if (existingTopHUD == null)
        {
            GameObject topHUDObj = new GameObject("TopHUD_Bar");
            topHUDObj.transform.SetParent(canvas.transform, false);

            RectTransform topRt = topHUDObj.AddComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0.015f, 1f);
            topRt.anchorMax = new Vector2(0.985f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.anchoredPosition = new Vector2(0f, -12f);
            topRt.sizeDelta = new Vector2(0f, 64f);

            Image topBg = topHUDObj.AddComponent<Image>();
            topBg.color = new Color(0.09f, 0.11f, 0.16f, 0.88f);

            HorizontalLayoutGroup hlg = topHUDObj.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 7, 7);
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            if (moneyText == null)
            {
                Transform oldMoney = canvas.transform.Find("MoneyText");
                if (oldMoney != null)
                {
                    moneyText = oldMoney.GetComponent<TextMeshProUGUI>();
                    oldMoney.SetParent(topHUDObj.transform, false);
                }
            }
            if (moneyText == null) moneyText = CreateHUDPill(topHUDObj.transform, "MoneyPill", "💰 $0.00", new Color(0.98f, 0.82f, 0.30f));
            else { moneyText.transform.SetParent(topHUDObj.transform, false); StyleExistingTMP(moneyText, "💰 $0.00", new Color(0.98f, 0.82f, 0.30f)); }

            if (gemsText == null) gemsText = CreateHUDPill(topHUDObj.transform, "GemsPill", "🐾 20", new Color(0.45f, 0.82f, 1f));
            if (levelText == null) levelText = CreateLevelExpPill(topHUDObj.transform, out expFillImage);
            if (branchNameText == null) branchNameText = CreateHUDPill(topHUDObj.transform, "BranchPill", "☕ CN 1: Đầu Ngõ", new Color(1f, 0.88f, 0.65f));
            if (catCountText == null) catCountText = CreateHUDPill(topHUDObj.transform, "CatsPill", "🐱 0", new Color(0.95f, 0.56f, 0.88f));
            if (tableCountText == null) tableCountText = CreateHUDPill(topHUDObj.transform, "TablesPill", "🪑 0/4", new Color(0.56f, 0.90f, 0.56f));
            if (shiftTimerText == null) shiftTimerText = CreateHUDPill(topHUDObj.transform, "TimerPill", "⏰ 00:00", new Color(1f, 0.48f, 0.48f));

            // Pill trạng thái Online (Click mở bảng Co-op)
            topOnlinePillButton = UIModalBuilder.CreateButton(topHUDObj.transform, "TopOnlineStatusPill", "🟡 Offline • Co-op", new Color(0.32f, 0.38f, 0.50f, 0.94f), new Vector2(185f, 44f), 14f);
            onlineStatusPillText = topOnlinePillButton.GetComponentInChildren<TextMeshProUGUI>();
            topOnlinePillButton.onClick.AddListener(OnOpenOnlineCoopClicked);

            // Nút Cài Đặt góc trên phải Top Bar
            topSettingsButton = UIModalBuilder.CreateButton(topHUDObj.transform, "Btn_SettingsTop", "⚙️ Cài Đặt", new Color(0.30f, 0.42f, 0.58f, 0.95f), new Vector2(118f, 44f), 14f);
            topSettingsButton.onClick.AddListener(OnOpenSettingsButtonClicked);
        }
        else
        {
            if (moneyText == null) moneyText = existingTopHUD.Find("MoneyPill/Text")?.GetComponent<TextMeshProUGUI>() ?? existingTopHUD.Find("MoneyText")?.GetComponent<TextMeshProUGUI>();
            if (gemsText == null) gemsText = existingTopHUD.Find("GemsPill/Text")?.GetComponent<TextMeshProUGUI>();
            if (levelText == null) levelText = existingTopHUD.Find("LevelPill/Text")?.GetComponent<TextMeshProUGUI>();
            if (expFillImage == null) expFillImage = existingTopHUD.Find("LevelPill/ExpBarBg/ExpFill")?.GetComponent<Image>();
            if (branchNameText == null) branchNameText = existingTopHUD.Find("BranchPill/Text")?.GetComponent<TextMeshProUGUI>();
            if (catCountText == null) catCountText = existingTopHUD.Find("CatsPill/Text")?.GetComponent<TextMeshProUGUI>();
            if (tableCountText == null) tableCountText = existingTopHUD.Find("TablesPill/Text")?.GetComponent<TextMeshProUGUI>();
            if (shiftTimerText == null) shiftTimerText = existingTopHUD.Find("TimerPill/Text")?.GetComponent<TextMeshProUGUI>();
            if (topOnlinePillButton == null)
            {
                topOnlinePillButton = existingTopHUD.Find("TopOnlineStatusPill")?.GetComponent<Button>();
                if (topOnlinePillButton != null)
                {
                    onlineStatusPillText = topOnlinePillButton.GetComponentInChildren<TextMeshProUGUI>();
                    topOnlinePillButton.onClick.RemoveListener(OnOpenOnlineCoopClicked);
                    topOnlinePillButton.onClick.AddListener(OnOpenOnlineCoopClicked);
                }
            }
            if (topSettingsButton == null)
            {
                topSettingsButton = existingTopHUD.Find("Btn_SettingsTop")?.GetComponent<Button>();
                if (topSettingsButton != null)
                {
                    topSettingsButton.onClick.RemoveListener(OnOpenSettingsButtonClicked);
                    topSettingsButton.onClick.AddListener(OnOpenSettingsButtonClicked);
                }
            }
        }

        // 3b. Action Dock (Góc dưới phải - các tính năng cốt lõi kèm Red Dot Badge!)
        Transform existingDock = canvas.transform.Find("Bottom_ActionDock");
        if (existingDock == null)
        {
            GameObject dockObj = new GameObject("Bottom_ActionDock");
            dockObj.transform.SetParent(canvas.transform, false);
            RectTransform dRt = dockObj.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(1f, 0f);
            dRt.anchorMax = new Vector2(1f, 0f);
            dRt.pivot = new Vector2(1f, 0f);
            dRt.anchoredPosition = new Vector2(-18f, 32f);
            dRt.sizeDelta = new Vector2(540f, 118f);

            Image dBg = dockObj.AddComponent<Image>();
            dBg.color = new Color(0.09f, 0.12f, 0.18f, 0.86f);

            GridLayoutGroup grid = dockObj.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(8, 8, 8, 8);
            grid.spacing = new Vector2(6f, 6f);
            grid.cellSize = new Vector2(126f, 48f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            existingDock = dockObj.transform;
        }
        EnsureDockIconButton(existingDock, "shop", "🛒 Shop", OnToggleShopButtonClicked, new Color(0.92f, 0.48f, 0.24f), false);
        EnsureDockIconButton(existingDock, "spa", "🐱 Mèo & Spa", OnOpenPlaygroundSpaClicked, new Color(0.22f, 0.70f, 0.78f), false);
        EnsureDockIconButton(existingDock, "branch", "🏢 Chi Nhánh", OnOpenBranchSelectClicked, new Color(0.24f, 0.56f, 0.88f), true);
        EnsureDockIconButton(existingDock, "quest", "📜 Nhiệm Vụ", OnToggleDailyQuestButtonClicked, new Color(0.22f, 0.62f, 0.90f), true);
        EnsureDockIconButton(existingDock, "ach", "🏅 Thành Tựu", OnOpenAchievementsButtonClicked, new Color(0.90f, 0.66f, 0.18f), true);
        EnsureDockIconButton(existingDock, "hui", "🐷 Hũ Hụi", OnBreakHuiButtonClicked, new Color(0.88f, 0.36f, 0.36f), true);
        EnsureDockIconButton(existingDock, "daily", "🎁 Điểm Danh", OnOpenDailyRewardClicked, new Color(0.86f, 0.42f, 0.68f), true);
        EnsureDockIconButton(existingDock, "friends", "👥 Quà & Bạn", OnOpenFriendsButtonClicked, new Color(0.26f, 0.72f, 0.52f), true);

        // 4. Right Secondary Action Bar (gọn nhẹ bên phải giữa màn hình)
        Transform existingRightMenu = canvas.transform.Find("RightActionBar");
        if (existingRightMenu == null)
        {
            GameObject rightMenuObj = new GameObject("RightActionBar");
            rightMenuObj.transform.SetParent(canvas.transform, false);

            RectTransform rmRt = rightMenuObj.AddComponent<RectTransform>();
            rmRt.anchorMin = new Vector2(1f, 0.58f);
            rmRt.anchorMax = new Vector2(1f, 0.58f);
            rmRt.pivot = new Vector2(1f, 0.5f);
            rmRt.anchoredPosition = new Vector2(-18f, 0f);
            rmRt.sizeDelta = new Vector2(170f, 340f);

            VerticalLayoutGroup vlg = rightMenuObj.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(5, 5, 5, 5);
            vlg.spacing = 5f;
            vlg.childAlignment = TextAnchor.MiddleRight;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            existingRightMenu = rightMenuObj.transform;
        }

        EnsureActionBarButton(existingRightMenu, "🐱 Album Mèo", OnToggleCatAlbumButtonClicked, new Color(0.92f, 0.45f, 0.68f, 0.95f));
        EnsureActionBarButton(existingRightMenu, "🛋️ Decor Shop", OnToggleDecorationShopButtonClicked, new Color(0.68f, 0.40f, 0.85f, 0.95f));
        EnsureActionBarButton(existingRightMenu, "👔 Nhân Viên", OnToggleStaffShopButtonClicked, new Color(0.28f, 0.72f, 0.48f, 0.95f));
        EnsureActionBarButton(existingRightMenu, "💬 Trò Chuyện", OnOpenChatButtonClicked, new Color(0.20f, 0.80f, 0.64f, 0.95f));
        EnsureActionBarButton(existingRightMenu, "📫 Hòm Thư", OnOpenMailboxButtonClicked, new Color(0.92f, 0.44f, 0.34f, 0.95f));
        EnsureActionBarButton(existingRightMenu, "🏆 BXH Quán", OnOpenLeaderboardButtonClicked, new Color(0.92f, 0.62f, 0.16f, 0.95f));
        EnsureActionBarButton(existingRightMenu, "🎨 Giao Diện", OnToggleThemeButtonClicked, new Color(0.86f, 0.42f, 0.62f, 0.95f));
        EnsureActionBarButton(existingRightMenu, "⏸️ Tạm Dừng", OnPauseButtonClicked, new Color(0.82f, 0.28f, 0.28f, 0.95f));

        // 4a. Thanh nút Chế Độ & Chi Nhánh bên trái (dưới TopHUD)
        Transform existingLeftBar = canvas.transform.Find("LeftBranchBar");
        if (existingLeftBar == null)
        {
            GameObject leftBarObj = new GameObject("LeftBranchBar");
            leftBarObj.transform.SetParent(canvas.transform, false);

            RectTransform lbRt = leftBarObj.AddComponent<RectTransform>();
            lbRt.anchorMin = new Vector2(0f, 1f);
            lbRt.anchorMax = new Vector2(0f, 1f);
            lbRt.pivot = new Vector2(0f, 1f);
            lbRt.anchoredPosition = new Vector2(20f, -86f);
            lbRt.sizeDelta = new Vector2(215f, 200f);

            VerticalLayoutGroup lvlg = leftBarObj.AddComponent<VerticalLayoutGroup>();
            lvlg.padding = new RectOffset(4, 4, 4, 4);
            lvlg.spacing = 5f;
            lvlg.childAlignment = TextAnchor.UpperLeft;
            lvlg.childControlWidth = true;
            lvlg.childControlHeight = true;
            lvlg.childForceExpandWidth = true;
            lvlg.childForceExpandHeight = false;
            existingLeftBar = leftBarObj.transform;
        }

        EnsureActionBarButton(existingLeftBar, "🌐 Chơi Online Co-op", OnOpenOnlineCoopClicked, new Color(0.18f, 0.68f, 0.78f, 0.96f));
        EnsureActionBarButton(existingLeftBar, "🏢 5 Chi Nhánh & 25 Màn", OnOpenBranchSelectClicked, new Color(0.22f, 0.58f, 0.88f, 0.95f));
        EnsureActionBarButton(existingLeftBar, "🏡 Hội Nhận Nuôi", OnOpenAdoptionEventClicked, new Color(0.28f, 0.74f, 0.52f, 0.95f));
        EnsureActionBarButton(existingLeftBar, "✨ Kỹ Năng Chi Nhánh", OnBranchSpecialActionClicked, new Color(0.85f, 0.45f, 0.72f, 0.95f));

        // 4a-2. HUD Quest Tracker thu gọn bên trái (dưới LeftBranchBar)
        Transform existingTracker = canvas.transform.Find("HUD_QuestTracker");
        if (existingTracker == null)
        {
            GameObject trk = new GameObject("HUD_QuestTracker");
            trk.transform.SetParent(canvas.transform, false);
            RectTransform tRt = trk.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(0f, 1f);
            tRt.pivot = new Vector2(0f, 1f);
            tRt.anchoredPosition = new Vector2(20f, -296f);
            tRt.sizeDelta = new Vector2(250f, 96f);
            trk.AddComponent<Image>().color = new Color(0.10f, 0.13f, 0.20f, 0.86f);

            questTrackerTitleText = UIModalBuilder.CreateTMPText(trk.transform, "QuestTitle", "📜 Đang tải nhiệm vụ...", 13f, Color.white, TextAlignmentOptions.TopLeft);
            RectTransform qtRt = questTrackerTitleText.GetComponent<RectTransform>();
            qtRt.anchorMin = new Vector2(0f, 0.56f); qtRt.anchorMax = new Vector2(1f, 0.96f);
            qtRt.offsetMin = new Vector2(10f, 0f); qtRt.offsetMax = new Vector2(-10f, -4f);

            GameObject barBg = new GameObject("MiniTrack");
            barBg.transform.SetParent(trk.transform, false);
            RectTransform bRt = barBg.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.04f, 0.40f); bRt.anchorMax = new Vector2(0.96f, 0.50f);
            bRt.sizeDelta = Vector2.zero;
            barBg.AddComponent<Image>().color = new Color(0.22f, 0.25f, 0.34f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(barBg.transform, false);
            RectTransform flRt = fillObj.AddComponent<RectTransform>();
            flRt.anchorMin = Vector2.zero; flRt.anchorMax = Vector2.one; flRt.sizeDelta = Vector2.zero;
            questTrackerFill = fillObj.AddComponent<Image>();
            questTrackerFill.color = new Color(0.28f, 0.86f, 0.48f);
            questTrackerFill.type = Image.Type.Filled;
            questTrackerFill.fillMethod = Image.FillMethod.Horizontal;

            challengeTrackerText = UIModalBuilder.CreateTMPText(trk.transform, "ChallengeTxt", "⭐ Thử thách 1", 12f, new Color(1f, 0.86f, 0.45f), TextAlignmentOptions.MidlineLeft);
            RectTransform chRt = challengeTrackerText.GetComponent<RectTransform>();
            chRt.anchorMin = new Vector2(0f, 0.04f); chRt.anchorMax = new Vector2(0.62f, 0.36f);
            chRt.offsetMin = new Vector2(10f, 0f); chRt.offsetMax = Vector2.zero;

            questTrackerClaimBtn = UIModalBuilder.CreateButton(trk.transform, "InlineClaimBtn", "Nhận!", new Color(0.22f, 0.74f, 0.42f), new Vector2(78f, 26f), 12f);
            RectTransform qcRt = questTrackerClaimBtn.GetComponent<RectTransform>();
            qcRt.anchorMin = new Vector2(1f, 0.06f); qcRt.anchorMax = new Vector2(1f, 0.36f);
            qcRt.pivot = new Vector2(1f, 0.5f); qcRt.anchoredPosition = new Vector2(-8f, 0f);
            questTrackerClaimBtn.onClick.AddListener(() =>
            {
                if (!string.IsNullOrEmpty(trackedQuestId))
                {
                    DailyQuestManager.Instance?.ClaimQuestReward(trackedQuestId);
                    RefreshQuestTracker();
                    RefreshActionBadges();
                }
            });
            questTrackerClaimBtn.gameObject.SetActive(false);
            questTrackerRoot = trk;
        }

        // 4b. Tự khởi tạo các Popup/Banner cốt lõi nếu chưa gán trong Inspector
        if (Application.isPlaying)
        {
            EnsureBuiltInPanels(canvas);
        }

        // 5. Xây dựng Virtual Joystick cảm ứng cho Mobile/Touch
        if (FindFirstObjectByType<VirtualJoystick>() == null)
        {
            GameObject joyObj = new GameObject("Virtual_Joystick");
            joyObj.transform.SetParent(canvas.transform, false);

            RectTransform joyRt = joyObj.AddComponent<RectTransform>();
            joyRt.anchorMin = new Vector2(0f, 0f);
            joyRt.anchorMax = new Vector2(0f, 0f);
            joyRt.pivot = new Vector2(0.5f, 0.5f);
            joyRt.anchoredPosition = new Vector2(130f, 210f);
            joyRt.sizeDelta = new Vector2(130f, 130f);

            Image joyBg = joyObj.AddComponent<Image>();
            joyBg.color = new Color(0.12f, 0.15f, 0.24f, 0.55f);

            GameObject handleObj = new GameObject("Handle");
            handleObj.transform.SetParent(joyObj.transform, false);
            RectTransform hRt = handleObj.AddComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(60f, 60f);
            Image hImg = handleObj.AddComponent<Image>();
            hImg.color = new Color(0.98f, 0.85f, 0.4f, 0.85f);

            virtualJoystick = joyObj.AddComponent<VirtualJoystick>();
        }

        // 5. Xây dựng Widget Hũ Hụi Mèo Tài Lộc (Góc dưới bên trái)
        Transform existingHui = canvas.transform.Find("PiggyBank_Widget");
        if (existingHui == null)
        {
            GameObject huiObj = new GameObject("PiggyBank_Widget");
            huiObj.transform.SetParent(canvas.transform, false);

            RectTransform huiRt = huiObj.AddComponent<RectTransform>();
            huiRt.anchorMin = new Vector2(0f, 0f);
            huiRt.anchorMax = new Vector2(0f, 0f);
            huiRt.pivot = new Vector2(0f, 0f);
            huiRt.anchoredPosition = new Vector2(25f, 25f);
            huiRt.sizeDelta = new Vector2(230f, 95f);

            Image huiBg = huiObj.AddComponent<Image>();
            huiBg.color = new Color(0.12f, 0.14f, 0.18f, 0.88f);

            VerticalLayoutGroup vlg = huiObj.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 8, 8);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            // Tiêu đề hũ
            GameObject titleObj = new GameObject("HuiTitle");
            titleObj.transform.SetParent(huiObj.transform, false);
            TextMeshProUGUI titleTxt = titleObj.AddComponent<TextMeshProUGUI>();
            titleTxt.text = "🏺 Hũ Hụi Mèo Tài Lộc";
            titleTxt.fontSize = 15;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.color = new Color(1f, 0.85f, 0.4f);
            titleTxt.alignment = TextAlignmentOptions.Center;

            // Số dư hũ
            GameObject balObj = new GameObject("HuiBalance");
            balObj.transform.SetParent(huiObj.transform, false);
            huiBalanceText = balObj.AddComponent<TextMeshProUGUI>();
            huiBalanceText.text = "$0.00 / $150.00";
            huiBalanceText.fontSize = 14;
            huiBalanceText.color = Color.white;
            huiBalanceText.alignment = TextAlignmentOptions.Center;

            // Nút đập hũ
            GameObject breakBtnObj = new GameObject("BreakHuiButton");
            breakBtnObj.transform.SetParent(huiObj.transform, false);
            RectTransform breakRt = breakBtnObj.AddComponent<RectTransform>();
            breakRt.sizeDelta = new Vector2(0f, 30f);
            Image breakImg = breakBtnObj.AddComponent<Image>();
            breakImg.color = new Color(0.92f, 0.35f, 0.25f, 0.95f);
            breakHuiButton = breakBtnObj.AddComponent<Button>();
            breakHuiButton.onClick.AddListener(OnBreakHuiButtonClicked);
            breakBtnObj.AddComponent<UIButtonMotion>();

            GameObject breakTxtObj = new GameObject("Text");
            breakTxtObj.transform.SetParent(breakBtnObj.transform, false);
            TextMeshProUGUI breakTxt = breakTxtObj.AddComponent<TextMeshProUGUI>();
            breakTxt.text = "💥 ĐẬP HŨ NHẬN THƯỞNG";
            breakTxt.fontSize = 13;
            breakTxt.fontStyle = FontStyles.Bold;
            breakTxt.color = Color.white;
            breakTxt.alignment = TextAlignmentOptions.Center;
            RectTransform btRt = breakTxtObj.GetComponent<RectTransform>();
            btRt.anchorMin = Vector2.zero;
            btRt.anchorMax = Vector2.one;
            btRt.sizeDelta = Vector2.zero;
        }
        else
        {
            if (huiBalanceText == null)
            {
                Transform balT = existingHui.Find("HuiBalance");
                if (balT != null) huiBalanceText = balT.GetComponent<TextMeshProUGUI>();
            }
            Transform breakT = existingHui.Find("BreakHuiButton");
            if (breakT != null)
            {
                breakHuiButton = breakT.GetComponent<Button>();
                if (breakHuiButton != null)
                {
                    breakHuiButton.onClick.RemoveListener(OnBreakHuiButtonClicked);
                    breakHuiButton.onClick.AddListener(OnBreakHuiButtonClicked);
                    if (breakHuiButton.GetComponent<UIButtonMotion>() == null)
                        breakHuiButton.gameObject.AddComponent<UIButtonMotion>();
                }
            }
        }
    }

    private void EnsureActionBarButton(Transform parent, string title, UnityEngine.Events.UnityAction action, Color btnColor)
    {
        if (parent == null) return;
        Transform existing = parent.Find("Btn_" + title);
        if (existing == null)
        {
            CreateActionButton(parent, title, action, btnColor);
            return;
        }

        Button btn = existing.GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.RemoveListener(action);
            btn.onClick.AddListener(action);
            if (btn.GetComponent<UIButtonMotion>() == null) btn.gameObject.AddComponent<UIButtonMotion>();
        }
    }

    private TextMeshProUGUI CreateHUDPill(Transform parent, string name, string defaultText, Color textColor)
    {
        GameObject pill = new GameObject(name);
        pill.transform.SetParent(parent, false);

        RectTransform rt = pill.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(165f, 46f);

        Image bg = pill.AddComponent<Image>();
        bg.color = new Color(0.18f, 0.22f, 0.28f, 0.85f);

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(pill.transform, false);
        RectTransform trt = textObj.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.sizeDelta = Vector2.zero;

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = defaultText;
        tmp.fontSize = 18;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        return tmp;
    }

    private void StyleExistingTMP(TextMeshProUGUI tmp, string defaultText, Color textColor)
    {
        if (tmp == null) return;
        tmp.fontSize = 18;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        RectTransform rt = tmp.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.sizeDelta = new Vector2(165f, 46f);
        }
    }

    private void CreateActionButton(Transform parent, string title, UnityEngine.Events.UnityAction action, Color btnColor)
    {
        GameObject btnObj = new GameObject("Btn_" + title);
        btnObj.transform.SetParent(parent, false);

        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(165f, 38f);

        Image img = btnObj.AddComponent<Image>();
        img.color = btnColor;

        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(action);
        btnObj.AddComponent<UIButtonMotion>();

        GameObject textObj = new GameObject("Label");
        textObj.transform.SetParent(btnObj.transform, false);
        RectTransform trt = textObj.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.sizeDelta = Vector2.zero;

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = title;
        tmp.fontSize = 14;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
    }

    private TextMeshProUGUI CreateLevelExpPill(Transform parent, out Image expFill)
    {
        GameObject pill = new GameObject("LevelPill");
        pill.transform.SetParent(parent, false);
        pill.AddComponent<RectTransform>().sizeDelta = new Vector2(168f, 46f);
        pill.AddComponent<Image>().color = new Color(0.18f, 0.22f, 0.28f, 0.85f);

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(pill.transform, false);
        RectTransform trt = textObj.AddComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 0.25f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.sizeDelta = Vector2.zero;

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = "⭐ Lv.1 (0/100)";
        tmp.fontSize = 14;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = new Color(1f, 0.75f, 0.38f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        GameObject expBg = new GameObject("ExpBarBg");
        expBg.transform.SetParent(pill.transform, false);
        RectTransform ebRt = expBg.AddComponent<RectTransform>();
        ebRt.anchorMin = new Vector2(0.08f, 0.10f);
        ebRt.anchorMax = new Vector2(0.92f, 0.24f);
        ebRt.sizeDelta = Vector2.zero;
        Image bgImg = expBg.AddComponent<Image>();
        bgImg.color = new Color(0.10f, 0.12f, 0.18f, 0.9f);
        bgImg.raycastTarget = false;

        GameObject fillObj = new GameObject("ExpFill");
        fillObj.transform.SetParent(expBg.transform, false);
        RectTransform fRt = fillObj.AddComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.sizeDelta = Vector2.zero;
        expFill = fillObj.AddComponent<Image>();
        expFill.color = new Color(0.32f, 0.88f, 0.56f);
        expFill.type = Image.Type.Filled;
        expFill.fillMethod = Image.FillMethod.Horizontal;
        expFill.fillAmount = 0f;
        expFill.raycastTarget = false;
        return tmp;
    }

    private void EnsureDockIconButton(Transform parent, string badgeKey, string title, UnityEngine.Events.UnityAction action, Color btnColor, bool withBadge)
    {
        if (parent == null) return;
        Transform existing = parent.Find("DockBtn_" + badgeKey);
        GameObject btnObj;
        if (existing == null)
        {
            btnObj = new GameObject("DockBtn_" + badgeKey);
            btnObj.transform.SetParent(parent, false);
            btnObj.AddComponent<RectTransform>().sizeDelta = new Vector2(126f, 48f);
            btnObj.AddComponent<Image>().color = btnColor;
            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(action);
            btnObj.AddComponent<UIButtonMotion>();

            TextMeshProUGUI tmp = UIModalBuilder.CreateTMPText(btnObj.transform, "Label", title, 14f, Color.white, TextAlignmentOptions.Center);
            tmp.fontStyle = FontStyles.Bold;
            RectTransform tRt = tmp.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero; tRt.anchorMax = Vector2.one; tRt.sizeDelta = Vector2.zero;

            if (withBadge)
            {
                GameObject badgeObj = new GameObject("BadgeDot");
                badgeObj.transform.SetParent(btnObj.transform, false);
                RectTransform bRt = badgeObj.AddComponent<RectTransform>();
                bRt.anchorMin = new Vector2(1f, 1f);
                bRt.anchorMax = new Vector2(1f, 1f);
                bRt.pivot = new Vector2(1f, 1f);
                bRt.anchoredPosition = new Vector2(4f, 4f);
                bRt.sizeDelta = new Vector2(20f, 20f);
                Image bImg = badgeObj.AddComponent<Image>();
                bImg.color = new Color(0.95f, 0.22f, 0.22f, 1f);
                bImg.raycastTarget = false;

                TextMeshProUGUI bTxt = UIModalBuilder.CreateTMPText(badgeObj.transform, "Bang", "!", 13f, Color.white, TextAlignmentOptions.Center);
                bTxt.fontStyle = FontStyles.Bold;
                RectTransform btRt = bTxt.GetComponent<RectTransform>();
                btRt.anchorMin = Vector2.zero; btRt.anchorMax = Vector2.one; btRt.sizeDelta = Vector2.zero;
                badgeObj.SetActive(false);
                dockBadges[badgeKey] = badgeObj;
            }
        }
        else
        {
            btnObj = existing.gameObject;
            Button btn = btnObj.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveListener(action);
                btn.onClick.AddListener(action);
            }
            if (withBadge)
            {
                Transform b = btnObj.transform.Find("BadgeDot");
                if (b != null) dockBadges[badgeKey] = b.gameObject;
            }
        }
    }

    private void EnsureBuiltInPanels(Canvas canvas)
    {
        if (canvas == null) return;

        // A. Shop Panel (Mở bàn, Mua mèo, Thức ăn cao cấp)
        if (shopPanel == null)
        {
            Transform existing = canvas.transform.Find("Shop_WindowRoot");
            if (existing != null)
            {
                shopPanel = existing.gameObject;
            }
            else
            {
                var refs = UIModalBuilder.CreateScrollModal(canvas.transform, "Shop_WindowRoot", "🛒 CỬA HÀNG QUÁN MÈO", new Vector2(660f, 520f), out _);
                shopPanel = refs.root;
                refs.closeButton.onClick.AddListener(OnToggleShopButtonClicked);

                // Nút mở bàn
                UnityEngine.UI.Button tableBtn = UIModalBuilder.CreateButton(refs.content, "BuyTableBtn", "🪑 Mở Bàn Mới ($100)", new Color(0.26f, 0.64f, 0.42f), new Vector2(580f, 54f), 17f);
                unlockTablePriceText = tableBtn.GetComponentInChildren<TextMeshProUGUI>();
                tableBtn.onClick.AddListener(OnBuyTableButtonClicked);

                // Nút mua thức ăn hoàng gia
                UnityEngine.UI.Button foodBtn = UIModalBuilder.CreateButton(refs.content, "BuyFoodBtn", "🐟 Bữa Tiệc Thức Ăn Mèo ($30)", new Color(0.24f, 0.56f, 0.86f), new Vector2(580f, 54f), 17f);
                foodBtn.onClick.AddListener(OnBuyPremiumFoodButtonClicked);

                // Danh sách giống mèo
                if (CatManager.Instance != null && CatManager.Instance.availableBreeds != null && CatManager.Instance.availableBreeds.Count > 0)
                {
                    foreach (CatData breed in CatManager.Instance.availableBreeds)
                    {
                        if (breed == null) continue;
                        CatData captured = breed;
                        UnityEngine.UI.Button catBtn = UIModalBuilder.CreateButton(
                            refs.content,
                            $"BuyCat_{breed.catName}",
                            $"🐱 Nhận Nuôi {breed.catName} (${breed.purchaseCost})",
                            new Color(0.92f, 0.46f, 0.58f),
                            new Vector2(580f, 54f),
                            17f);
                        catBtn.onClick.AddListener(() => ShopManager.Instance?.BuyCat(captured));
                    }
                }
                else
                {
                    UnityEngine.UI.Button catBtn = UIModalBuilder.CreateButton(refs.content, "BuyDefaultCatBtn", "🐱 Nhận Nuôi Mèo Mới", new Color(0.92f, 0.46f, 0.58f), new Vector2(580f, 54f), 17f);
                    catBtn.onClick.AddListener(OnBuyCatButtonClicked);
                }

                shopPanel.SetActive(false);
            }
        }

        // B. Pause Panel
        if (pausePanel == null)
        {
            Transform existing = canvas.transform.Find("Pause_WindowRoot");
            if (existing != null)
            {
                pausePanel = existing.gameObject;
            }
            else
            {
                var refs = UIModalBuilder.CreateScrollModal(canvas.transform, "Pause_WindowRoot", "⏸️ TẠM DỪNG", new Vector2(460f, 340f), out _, withScrollContent: false);
                pausePanel = refs.root;
                refs.closeButton.onClick.AddListener(OnResumeButtonClicked);

                GameObject col = new GameObject("Buttons");
                col.transform.SetParent(refs.dialog.transform, false);
                RectTransform cRt = col.AddComponent<RectTransform>();
                cRt.anchorMin = Vector2.zero;
                cRt.anchorMax = Vector2.one;
                cRt.offsetMin = new Vector2(40f, 28f);
                cRt.offsetMax = new Vector2(-40f, -78f);
                VerticalLayoutGroup vlg = col.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 14f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = false;

                UIModalBuilder.CreateButton(col.transform, "ResumeBtn", "▶️ Tiếp Tục Chơi", new Color(0.24f, 0.72f, 0.42f), new Vector2(0f, 54f), 18f)
                    .onClick.AddListener(OnResumeButtonClicked);
                UIModalBuilder.CreateButton(col.transform, "SettingsBtn", "⚙️ Cài Đặt", new Color(0.32f, 0.54f, 0.82f), new Vector2(0f, 54f), 18f)
                    .onClick.AddListener(OnOpenSettingsButtonClicked);
                UIModalBuilder.CreateButton(col.transform, "MenuBtn", "🏠 Về Menu Chính", new Color(0.82f, 0.34f, 0.34f), new Vector2(0f, 54f), 18f)
                    .onClick.AddListener(OnMainMenuButtonClicked);

                pausePanel.SetActive(false);
            }
        }

        // C. Shift Summary Panel
        if (shiftSummaryPanel == null)
        {
            Transform existing = canvas.transform.Find("ShiftSummary_WindowRoot");
            if (existing != null)
            {
                shiftSummaryPanel = existing.gameObject;
            }
            else
            {
                var refs = UIModalBuilder.CreateScrollModal(canvas.transform, "ShiftSummary_WindowRoot", "☕ TỔNG KẾT CA LÀM VIỆC", new Vector2(520f, 390f), out _, withScrollContent: false);
                shiftSummaryPanel = refs.root;
                refs.closeButton.onClick.AddListener(OnRestartShiftButtonClicked);

                GameObject col = new GameObject("SummaryBody");
                col.transform.SetParent(refs.dialog.transform, false);
                RectTransform cRt = col.AddComponent<RectTransform>();
                cRt.anchorMin = Vector2.zero;
                cRt.anchorMax = Vector2.one;
                cRt.offsetMin = new Vector2(36f, 24f);
                cRt.offsetMax = new Vector2(-36f, -76f);
                VerticalLayoutGroup vlg = col.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 12f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = false;

                summaryStarsText = UIModalBuilder.CreateTMPText(col.transform, "Stars", "⭐⭐⭐", 28f, new Color(1f, 0.85f, 0.25f), TextAlignmentOptions.Center);
                summaryStarsText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 44f);
                summaryRevenueText = UIModalBuilder.CreateTMPText(col.transform, "Revenue", "Doanh Thu Ca: $0.00", 20f, Color.white, TextAlignmentOptions.Center);
                summaryRevenueText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 36f);
                summaryGemsText = UIModalBuilder.CreateTMPText(col.transform, "Gems", "+10 🐾 Kim Cương", 18f, new Color(0.45f, 0.85f, 1f), TextAlignmentOptions.Center);
                summaryGemsText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 34f);

                UIModalBuilder.CreateButton(col.transform, "RestartBtn", "🔄 Bắt Đầu Ca Mới", new Color(0.24f, 0.72f, 0.42f), new Vector2(0f, 52f), 17f)
                    .onClick.AddListener(OnRestartShiftButtonClicked);
                UIModalBuilder.CreateButton(col.transform, "HomeBtn", "🏠 Về Menu Chính", new Color(0.40f, 0.48f, 0.62f), new Vector2(0f, 48f), 16f)
                    .onClick.AddListener(OnMainMenuButtonClicked);

                shiftSummaryPanel.SetActive(false);
            }
        }

        // D. Offline Earnings Panel
        if (offlineEarningsPanel == null)
        {
            Transform existing = canvas.transform.Find("OfflineEarnings_WindowRoot");
            if (existing != null)
            {
                offlineEarningsPanel = existing.gameObject;
            }
            else
            {
                var refs = UIModalBuilder.CreateScrollModal(canvas.transform, "OfflineEarnings_WindowRoot", "🌙 THU NHẬP KHI VẮNG NHÀ", new Vector2(520f, 360f), out _, withScrollContent: false);
                offlineEarningsPanel = refs.root;
                refs.closeButton.onClick.AddListener(OnClaimOfflineEarningsButtonClicked);

                GameObject col = new GameObject("OfflineBody");
                col.transform.SetParent(refs.dialog.transform, false);
                RectTransform cRt = col.AddComponent<RectTransform>();
                cRt.anchorMin = Vector2.zero;
                cRt.anchorMax = Vector2.one;
                cRt.offsetMin = new Vector2(36f, 24f);
                cRt.offsetMax = new Vector2(-36f, -76f);
                VerticalLayoutGroup vlg = col.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 12f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = false;

                offlineTimeText = UIModalBuilder.CreateTMPText(col.transform, "TimeTxt", "Trong thời gian bạn vắng nhà, các bé mèo đã phục vụ khách chăm chỉ!", 16f, new Color(0.88f, 0.90f, 0.95f), TextAlignmentOptions.Center);
                offlineTimeText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 48f);
                offlineEarningsText = UIModalBuilder.CreateTMPText(col.transform, "MoneyTxt", "+$0.00", 30f, new Color(0.45f, 0.95f, 0.55f), TextAlignmentOptions.Center);
                offlineEarningsText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 46f);

                UIModalBuilder.CreateButton(col.transform, "ClaimBtn", "💰 Nhận Thưởng", new Color(0.24f, 0.72f, 0.42f), new Vector2(0f, 50f), 17f)
                    .onClick.AddListener(OnClaimOfflineEarningsButtonClicked);
                UIModalBuilder.CreateButton(col.transform, "ClaimX2Btn", "🎬 Xem QC Nhận X2!", new Color(0.95f, 0.58f, 0.20f), new Vector2(0f, 48f), 16f)
                    .onClick.AddListener(OnClaimDoubleOfflineEarningsWithAdClicked);

                offlineEarningsPanel.SetActive(false);
            }
        }

        // E. Tutorial Box (5-step + nút Bỏ Qua) & Rush Hour Banner (top-center dưới TopHUD_Bar)
        if (tutorialBox == null)
        {
            Transform existing = canvas.transform.Find("TutorialBanner");
            if (existing != null)
            {
                tutorialBox = existing.gameObject;
            }
            else
            {
                GameObject tutObj = new GameObject("TutorialBanner");
                tutObj.transform.SetParent(canvas.transform, false);
                RectTransform rt = tutObj.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -86f);
                rt.sizeDelta = new Vector2(760f, 52f);

                UnityEngine.UI.Image bg = tutObj.AddComponent<UnityEngine.UI.Image>();
                bg.color = new Color(0.14f, 0.24f, 0.36f, 0.94f);

                tutorialInstructionText = UIModalBuilder.CreateTMPText(tutObj.transform, "Text", "", 15f, new Color(1f, 0.92f, 0.6f), TextAlignmentOptions.MidlineLeft);
                RectTransform trt = tutorialInstructionText.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = new Vector2(0.82f, 1f);
                trt.offsetMin = new Vector2(16f, 4f);
                trt.offsetMax = new Vector2(-8f, -4f);

                Button skipBtn = UIModalBuilder.CreateButton(tutObj.transform, "SkipTutorialBtn", "⏭ Bỏ Qua", new Color(0.68f, 0.30f, 0.32f), new Vector2(118f, 36f), 13f);
                RectTransform sbRt = skipBtn.GetComponent<RectTransform>();
                sbRt.anchorMin = new Vector2(1f, 0.5f);
                sbRt.anchorMax = new Vector2(1f, 0.5f);
                sbRt.pivot = new Vector2(1f, 0.5f);
                sbRt.anchoredPosition = new Vector2(-10f, 0f);
                skipBtn.onClick.AddListener(() => TutorialManager.Instance?.SkipTutorial());

                tutorialBox = tutObj;
                tutorialBox.SetActive(false);
            }
        }

        // F. Daily Reward Panel (trong CafeScene Action Dock)
        if (dailyRewardPanel == null)
        {
            Transform existing = canvas.transform.Find("DailyReward_WindowRoot");
            if (existing != null)
            {
                dailyRewardPanel = existing.gameObject;
            }
            else
            {
                var refs = UIModalBuilder.CreateScrollModal(canvas.transform, "DailyReward_WindowRoot", "🎁 ĐIỂM DANH NHẬN QUÀ HÀNG NGÀY", new Vector2(520f, 340f), out _, withScrollContent: false);
                dailyRewardPanel = refs.root;
                refs.closeButton.onClick.AddListener(() => UIAnimationHelper.HideModal(this, dailyRewardPanel));

                GameObject col = new GameObject("DailyBody");
                col.transform.SetParent(refs.dialog.transform, false);
                RectTransform cRt = col.AddComponent<RectTransform>();
                cRt.anchorMin = Vector2.zero; cRt.anchorMax = Vector2.one;
                cRt.offsetMin = new Vector2(36f, 24f); cRt.offsetMax = new Vector2(-36f, -76f);
                VerticalLayoutGroup vlg = col.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 14f; vlg.childControlWidth = true; vlg.childControlHeight = false;

                dailyRewardSummaryText = UIModalBuilder.CreateTMPText(col.transform, "SummaryTxt", "Chuỗi điểm danh: Ngày 1/7", 17f, Color.white, TextAlignmentOptions.Center);
                dailyRewardSummaryText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 110f);

                dailyRewardClaimBtn = UIModalBuilder.CreateButton(col.transform, "ClaimDailyBtn", "🎁 Nhận Quà Hôm Nay!", new Color(0.24f, 0.72f, 0.42f), new Vector2(0f, 52f), 17f);
                dailyRewardClaimBtn.onClick.AddListener(() =>
                {
                    DailyRewardManager.Instance?.ClaimDailyReward();
                    RefreshDailyRewardPanel();
                    RefreshActionBadges();
                });

                dailyRewardPanel.SetActive(false);
            }
        }

        if (rushHourBanner == null)
        {
            Transform existing = canvas.transform.Find("RushHourBanner");
            if (existing != null)
            {
                rushHourBanner = existing.gameObject;
            }
            else
            {
                GameObject rushObj = new GameObject("RushHourBanner");
                rushObj.transform.SetParent(canvas.transform, false);
                RectTransform rt = rushObj.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -148f);
                rt.sizeDelta = new Vector2(440f, 44f);

                UnityEngine.UI.Image bg = rushObj.AddComponent<UnityEngine.UI.Image>();
                bg.color = new Color(0.86f, 0.24f, 0.24f, 0.92f);
                bg.raycastTarget = false;

                TextMeshProUGUI rushTxt = UIModalBuilder.CreateTMPText(rushObj.transform, "Text", "🔥 GIỜ CAO ĐIỂM! KHÁCH ĐANG TỚI ĐÔNG!", 17f, Color.white, TextAlignmentOptions.Center);
                rushTxt.fontStyle = FontStyles.Bold;
                RectTransform trt = rushTxt.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.sizeDelta = Vector2.zero;

                rushHourBanner = rushObj;
                rushHourBanner.SetActive(false);
            }
        }
    }
}
