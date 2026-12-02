using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using CatCafe.Social;

public partial class UIManager : MonoBehaviour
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

                ShowFloatingText($"X2 THƯỞNG: +${doubleAmount:0.00}!", Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2f : Vector3.zero, Color.yellow);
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
                ShowFloatingText($"Đã nạp +${boostAmount:0} vào Hũ Hụi!", Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2f : Vector3.zero, Color.cyan);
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
                ShowFloatingText("Bữa Tiệc Mèo Hoàng Gia: Mèo no nê & Hạnh phúc 100%!", Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2f : Vector3.zero, Color.yellow);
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
            gemsText.text = $"{gems}";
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

}
