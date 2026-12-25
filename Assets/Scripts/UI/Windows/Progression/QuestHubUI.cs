using CatCafe.Core;
using CatCafe.Localization;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CatCafe.Branches;

namespace CatCafe.UI
{
    /// <summary>
    /// Trung tâm Nhiệm Vụ & Tiến Trình Hợp Nhất 3 Tab (QuestHubUI):
    /// - Tab 0: Nhiệm vụ Ngày (DailyQuestManager + Đồng hồ reset ngày + Thanh mốc thưởng 25/50/75/100 + Nhận Tất Cả)
    /// - Tab 1: Thử thách 25 Mốc 3 Sao (StageChallengeManager + Rương Mèo)
    /// - Tab 2: Thành Tựu phân loại danh mục (Kinh doanh, Mèo cưng, Co-op Online)
    /// </summary>
    public class QuestHubUI : MonoSingleton<QuestHubUI>
    {

        private GameObject windowRoot;
        private int activeTab = 0;
        private readonly Button[] tabButtons = new Button[3];
        private Transform listContainer;
        private TextMeshProUGUI subHeaderText;
        private TextMeshProUGUI countdownText;
        private Button headerActionBtn;
        private TextMeshProUGUI headerActionBtnText;
        private GameObject milestoneBarRoot;
        private Image activityFillImage;
        private readonly Button[] milestoneButtons = new Button[4];
        private string selectedChallengeBranchId = "branch_1_vintage";
        private AchievementCategory? filterCategory = null;

        protected override void OnSingletonAwake()
        {
        }

        private void OnEnable()
        {
            if (DailyQuestManager.Instance != null) DailyQuestManager.Instance.OnQuestsUpdated += RefreshIfOpen;
            if (StageChallengeManager.Instance != null) StageChallengeManager.Instance.OnChallengesUpdated += RefreshIfOpen;
            if (AchievementManager.Instance != null) AchievementManager.Instance.OnAchievementsUpdated += RefreshIfOpen;
            if (LocalizationManager.Instance != null) LocalizationManager.Instance.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            if (DailyQuestManager.Instance != null) DailyQuestManager.Instance.OnQuestsUpdated -= RefreshIfOpen;
            if (StageChallengeManager.Instance != null) StageChallengeManager.Instance.OnChallengesUpdated -= RefreshIfOpen;
            if (AchievementManager.Instance != null) AchievementManager.Instance.OnAchievementsUpdated -= RefreshIfOpen;
            if (LocalizationManager.Instance != null) LocalizationManager.Instance.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void HandleLanguageChanged(string _) => RefreshIfOpen();

        public static void Show(int initialTab = 0)
        {
            if (Instance == null)
            {
                Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
                GameObject obj = new GameObject("QuestHub_UI_System");
                obj.transform.SetParent(canvas.transform, false);
                Instance = obj.AddComponent<QuestHubUI>();
            }
            Instance.OpenWindow(initialTab);
        }

        public void OpenWindow(int tabIndex = 0)
        {
            BuildUIHierarchyIfNeeded();
            if (windowRoot != null)
            {
                activeTab = Mathf.Clamp(tabIndex, 0, 2);
                UIWindowAnimator.AttachTo(windowRoot, CloseWindow, true);
                UIAnimationHelper.ShowModal(this, windowRoot, null, 0.22f, 0.90f);
                SelectTab(activeTab);
            }
        }

        public void CloseWindow()
        {
            if (windowRoot != null)
            {
                UIAnimationHelper.HideModal(this, windowRoot, null, 0.16f, 0.92f);
            }
        }

        private void RefreshIfOpen()
        {
            if (windowRoot != null && windowRoot.activeSelf)
            {
                RefreshCurrentTab();
            }
        }

        private void Update()
        {
            if (windowRoot != null && windowRoot.activeSelf && activeTab == 0 && countdownText != null)
            {
                countdownText.text = string.Format(
                    LocalizationManager.Tr("quest_hub.reset_in_fmt", "Reset sau: {0}"),
                    DailyQuestManager.GetTimeUntilResetFormatted());
            }
        }

        private void BuildUIHierarchyIfNeeded()
        {
            if (windowRoot != null) return;

            Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
            var refs = UIModalBuilder.CreateScrollModal(
                canvas.transform,
                "QuestHub_WindowRoot",
                LocalizationManager.Tr("quest_hub.title", "TRUNG TÂM NHIỆM VỤ & TIẾN TRÌNH"),
                new Vector2(920f, 640f),
                out ScrollRect sr,
                withScrollContent: true);

            refs.titleText?.BindI18n("quest_hub.title");
            windowRoot = refs.root;
            listContainer = refs.content;
            refs.closeButton.onClick.RemoveAllListeners();
            refs.closeButton.onClick.AddListener(CloseWindow);

            Transform dialog = refs.dialog.transform;

            // Tabs
            GameObject tabsRow = new GameObject("QuestHubTabs");
            tabsRow.transform.SetParent(dialog, false);
            RectTransform tRt = tabsRow.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -62f);
            tRt.sizeDelta = new Vector2(-44f, 44f);
            HorizontalLayoutGroup thlg = tabsRow.AddComponent<HorizontalLayoutGroup>();
            thlg.spacing = 8f;
            thlg.childControlWidth = true;
            thlg.childControlHeight = true;
            thlg.childForceExpandWidth = true;

            string[] tabKeys = { "quest_hub.tab.daily", "quest_hub.tab.challenges", "quest_hub.tab.achievements" };
            string[] names = { "Ủy Thác Nhật Thường", "25 Thử Thách 3 Sao", "Chiến Tích Vinh Quang Quán" };
            for (int i = 0; i < 3; i++)
            {
                int captured = i;
                tabButtons[i] = UIModalBuilder.CreateButton(tabsRow.transform, "Tab_" + i, LocalizationManager.Tr(tabKeys[i], names[i]), CatCafe.UI.UIDesignTokens.SurfaceCard, new Vector2(200f, 42f), 14f);
                tabButtons[i].GetComponentInChildren<TextMeshProUGUI>()?.BindI18n(tabKeys[i]);
                tabButtons[i].onClick.AddListener(() => SelectTab(captured));
            }

            // Summary / Action Header Bar
            GameObject sumBar = new GameObject("QuestSummaryBar");
            sumBar.transform.SetParent(dialog, false);
            RectTransform sRt = sumBar.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 1f);
            sRt.anchorMax = new Vector2(1f, 1f);
            sRt.pivot = new Vector2(0.5f, 1f);
            sRt.anchoredPosition = new Vector2(0f, -112f);
            sRt.sizeDelta = new Vector2(-44f, 46f);
            Image sumBg = sumBar.AddComponent<Image>();
            sumBg.color = UIDesignTokens.SurfaceElevated;
            UIRoundedSpriteHelper.ApplyRounded(sumBg, 14);
            UIDesignTokens.ApplyBorder(sumBar, UIDesignTokens.Border, 1.2f);

            subHeaderText = UIModalBuilder.CreateTMPText(sumBar.transform, "SubHeaderTxt", "", 14f, UIDesignTokens.TextPrimary, TextAlignmentOptions.MidlineLeft);
            RectTransform shRt = subHeaderText.GetComponent<RectTransform>();
            shRt.anchorMin = new Vector2(0f, 0f);
            shRt.anchorMax = new Vector2(0.52f, 1f);
            shRt.offsetMin = new Vector2(14f, 2f);
            shRt.offsetMax = new Vector2(-6f, -2f);

            countdownText = UIModalBuilder.CreateTMPText(sumBar.transform, "CountdownTxt", "", 13.5f, UIDesignTokens.TextSecondary, TextAlignmentOptions.Center);
            RectTransform cRt = countdownText.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.50f, 0f);
            cRt.anchorMax = new Vector2(0.76f, 1f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            headerActionBtn = UIModalBuilder.CreateButton(sumBar.transform, "HeaderActionBtn", LocalizationManager.Tr("quest_hub.claim_all", "Nhận Tất Cả"), UIDesignTokens.Success, new Vector2(185f, 36f), 14f);
            RectTransform haRt = headerActionBtn.GetComponent<RectTransform>();
            haRt.anchorMin = new Vector2(1f, 0.5f);
            haRt.anchorMax = new Vector2(1f, 0.5f);
            haRt.pivot = new Vector2(1f, 0.5f);
            haRt.anchoredPosition = new Vector2(-8f, 0f);
            headerActionBtnText = headerActionBtn.GetComponentInChildren<TextMeshProUGUI>();
            headerActionBtn.onClick.AddListener(OnHeaderActionClicked);

            // Daily Activity Milestone Bar (only shown on Tab 0)
            milestoneBarRoot = new GameObject("ActivityMilestoneBar");
            milestoneBarRoot.transform.SetParent(dialog, false);
            RectTransform mRt = milestoneBarRoot.AddComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0f, 1f);
            mRt.anchorMax = new Vector2(1f, 1f);
            mRt.pivot = new Vector2(0.5f, 1f);
            mRt.anchoredPosition = new Vector2(0f, -164f);
            mRt.sizeDelta = new Vector2(-44f, 58f);
            Image milestoneBg = milestoneBarRoot.AddComponent<Image>();
            milestoneBg.color = UIDesignTokens.SurfaceElevated;
            UIRoundedSpriteHelper.ApplyRounded(milestoneBg, 14);
            UIDesignTokens.ApplyBorder(milestoneBarRoot, UIDesignTokens.Border, 1.2f);

            GameObject barBg = new GameObject("FillTrack");
            barBg.transform.SetParent(milestoneBarRoot.transform, false);
            RectTransform trRt = barBg.AddComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0.02f, 0.22f);
            trRt.anchorMax = new Vector2(0.45f, 0.78f);
            trRt.sizeDelta = Vector2.zero;
            Image trackImg = barBg.AddComponent<Image>();
            trackImg.color = UIDesignTokens.SurfaceInput;
            UIRoundedSpriteHelper.ApplyPill(trackImg);
            UIDesignTokens.ApplyBorder(barBg, UIDesignTokens.Border, 1f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(barBg.transform, false);
            RectTransform flRt = fillObj.AddComponent<RectTransform>();
            flRt.anchorMin = Vector2.zero;
            flRt.anchorMax = Vector2.one;
            flRt.offsetMin = new Vector2(2f, 2f);
            flRt.offsetMax = new Vector2(-2f, -2f);
            activityFillImage = fillObj.AddComponent<Image>();
            activityFillImage.color = UIDesignTokens.Primary;
            UIRoundedSpriteHelper.ApplyPill(activityFillImage);
            activityFillImage.type = Image.Type.Filled;
            activityFillImage.fillMethod = Image.FillMethod.Horizontal;

            GameObject chestBtns = new GameObject("MilestoneButtons");
            chestBtns.transform.SetParent(milestoneBarRoot.transform, false);
            RectTransform cbRt = chestBtns.AddComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(0.47f, 0.1f);
            cbRt.anchorMax = new Vector2(0.99f, 0.9f);
            cbRt.sizeDelta = Vector2.zero;
            HorizontalLayoutGroup mhlg = chestBtns.AddComponent<HorizontalLayoutGroup>();
            mhlg.spacing = 6f;
            mhlg.childControlWidth = true;
            mhlg.childControlHeight = true;
            mhlg.childForceExpandWidth = true;

            for (int i = 0; i < 4; i++)
            {
                int threshold = DailyQuestManager.MilestoneThresholds[i];
                milestoneButtons[i] = UIModalBuilder.CreateButton(chestBtns.transform, $"Milestone_{threshold}", $"{threshold}", CatCafe.UI.UIDesignTokens.SurfaceCard, new Vector2(96f, 40f), 13f);
                milestoneButtons[i].onClick.AddListener(() =>
                {
                    DailyQuestManager.Instance?.ClaimActivityMilestone(threshold);
                    RefreshCurrentTab();
                });
            }

            if (sr != null)
            {
                RectTransform srRt = sr.GetComponent<RectTransform>();
                srRt.offsetMin = new Vector2(22f, 20f);
                srRt.offsetMax = new Vector2(-22f, -230f);
            }

            windowRoot.SetActive(false);
        }

        private void SelectTab(int tabIdx)
        {
            activeTab = Mathf.Clamp(tabIdx, 0, 2);
            for (int i = 0; i < 3; i++)
            {
                if (tabButtons[i] != null)
                {
                    Image img = tabButtons[i].GetComponent<Image>();
                    if (img != null) img.color = (i == activeTab) ? CatCafe.UI.UIDesignTokens.Primary : CatCafe.UI.UIDesignTokens.SurfaceCard;
                }
            }
            if (milestoneBarRoot != null) milestoneBarRoot.SetActive(activeTab == 0);
            RefreshCurrentTab();
        }

        private void OnHeaderActionClicked()
        {
            if (activeTab == 0)
            {
                int claimed = DailyQuestManager.Instance != null ? DailyQuestManager.Instance.ClaimAllCompletedQuests() : 0;
                if (claimed == 0) ToastManager.Instance?.ShowToast(LocalizationManager.Tr("quest_hub.no_completed_toast", "Chưa có nhiệm vụ hoàn thành để nhận!"), "", UIDesignTokens.Warning);
            }
            else if (activeTab == 1)
            {
                StageChallengeManager.Instance?.OpenCatChest();
            }
            else if (activeTab == 2)
            {
                if (!filterCategory.HasValue) filterCategory = AchievementCategory.Business;
                else if (filterCategory.Value == AchievementCategory.Business) filterCategory = AchievementCategory.Cats;
                else if (filterCategory.Value == AchievementCategory.Cats) filterCategory = AchievementCategory.CoopOnline;
                else filterCategory = null;
            }
            RefreshCurrentTab();
        }

        public void RefreshCurrentTab()
        {
            if (listContainer == null) return;
            foreach (Transform child in listContainer) Destroy(child.gameObject);

            if (activeTab == 0) RenderDailyQuestsTab();
            else if (activeTab == 1) RenderStageChallengesTab();
            else RenderAchievementsTab();
        }

        private void RenderDailyQuestsTab()
        {
            var dqm = DailyQuestManager.Instance;
            if (dqm == null) return;

            if (subHeaderText != null) subHeaderText.text = string.Format(LocalizationManager.Tr("quest_hub.daily_points_fmt", "Điểm Năng Động Hôm Nay: <b>{0} / 100</b>"), dqm.activityPoints);
            if (countdownText != null) countdownText.text = string.Format(LocalizationManager.Tr("quest_hub.reset_in_fmt", "Reset sau: {0}"), DailyQuestManager.GetTimeUntilResetFormatted());
            if (headerActionBtnText != null) headerActionBtnText.text = LocalizationManager.Tr("quest_hub.claim_all", "Nhận Tất Cả");
            if (activityFillImage != null) activityFillImage.fillAmount = Mathf.Clamp01(dqm.activityPoints / 100f);

            string doneFmt = LocalizationManager.Tr("quest_hub.milestone_done", "{0} (Xong)");
            for (int i = 0; i < 4; i++)
            {
                int th = DailyQuestManager.MilestoneThresholds[i];
                bool claimed = dqm.IsMilestoneClaimed(th);
                bool canClaim = dqm.CanClaimMilestone(th);
                Button b = milestoneButtons[i];
                if (b == null) continue;
                b.interactable = canClaim;
                b.GetComponent<Image>().color = claimed ? UIDesignTokens.Neutral : (canClaim ? UIDesignTokens.Success : UIDesignTokens.SurfaceCard);
                b.GetComponentInChildren<TextMeshProUGUI>().text = claimed ? string.Format(doneFmt, th) : $"{th}";
            }

            string claimedTxt = LocalizationManager.Tr("quest_hub.claimed", "Đã Nhận");
            string claimTxt = LocalizationManager.Tr("quest_hub.claim", "Nhận Thưởng");
            foreach (var q in dqm.quests)
            {
                if (q == null) continue;
                CreateRowCard(
                    listContainer,
                    $"{q.title}",
                    $"Tiến độ: {q.currentCount}/{q.targetCount}  •  +${q.rewardMoney:0}  •  +{q.rewardGems} Ngọc Trảo  •  +{q.activityPointsReward} Năng động",
                    q.isClaimed ? claimedTxt : (q.IsCompleted ? claimTxt : $"{q.currentCount}/{q.targetCount}"),
                    q.IsCompleted && !q.isClaimed,
                    q.isClaimed ? UIDesignTokens.Neutral : (q.IsCompleted ? UIDesignTokens.Success : UIDesignTokens.SurfaceCard),
                    () => { dqm.ClaimQuestReward(q.id); RefreshCurrentTab(); });
            }
        }

        private void RenderStageChallengesTab()
        {
            var scm = StageChallengeManager.Instance;
            var bpm = BranchProgressionManager.Instance;
            if (scm == null || bpm == null) return;

            if (!bpm.IsBranchUnlocked(selectedChallengeBranchId)) selectedChallengeBranchId = bpm.currentBranchId;
            if (subHeaderText != null) subHeaderText.text = string.Format(LocalizationManager.Tr("quest_hub.total_stars_fmt", "Tổng Sao: <b>{0} / 75</b>  •  Lộ Trình 25 Mốc"), bpm.GetTotalStarsEarned());
            if (countdownText != null) countdownText.text = string.Format(LocalizationManager.Tr("quest_hub.chests_fmt", "Rương: {0}"), scm.availableCatChests);
            if (headerActionBtnText != null) headerActionBtnText.text = string.Format(LocalizationManager.Tr("quest_hub.open_chest_fmt", "Mở Rương ({0})"), scm.availableCatChests);

            // Branch filter selector strip inside list top
            GameObject strip = new GameObject("BranchFilterStrip");
            strip.transform.SetParent(listContainer, false);
            strip.AddComponent<RectTransform>().sizeDelta = new Vector2(820f, 44f);
            HorizontalLayoutGroup hlg = strip.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;

            foreach (var br in bpm.branches)
            {
                bool sel = br.branchId == selectedChallengeBranchId;
                string capturedId = br.branchId;
                Button b = UIModalBuilder.CreateButton(strip.transform, "F_" + br.branchId, $"{br.badgeEmoji} CN {br.branchNumber}", sel ? CatCafe.UI.UIDesignTokens.Primary : CatCafe.UI.UIDesignTokens.SurfaceCard, new Vector2(140f, 40f), 13f);
                b.onClick.AddListener(() => { selectedChallengeBranchId = capturedId; RefreshCurrentTab(); });
            }

            string playingTxt = LocalizationManager.Tr("quest_hub.playing", "Đang Chơi");
            string challengeTxt = LocalizationManager.Tr("quest_hub.challenge", "Thử Thách");
            var list = scm.GetChallengesForBranch(selectedChallengeBranchId);
            foreach (var def in list)
            {
                int stars = scm.GetStageStars(def.branchId, def.stageIndex);
                string starStr = $"[{stars}/3 Sao]";
                bool isActive = scm.activeBranchId == def.branchId && scm.activeStageIndex == def.stageIndex;
                string chestTag = def.grantsCatChest ? " + Rương Mèo" : "";
                CreateRowCard(
                    listContainer,
                    $"{starStr}  {def.title}",
                    $"{def.description}  <color=#FFD966>(+{def.rewardPawGems} Ngọc Trảo{chestTag})</color>",
                    isActive ? playingTxt : challengeTxt,
                    bpm.IsBranchUnlocked(def.branchId),
                    isActive ? UIDesignTokens.Primary : UIDesignTokens.Secondary,
                    () => { scm.StartChallenge(def.branchId, def.stageIndex); RefreshCurrentTab(); });
            }
        }

        private void RenderAchievementsTab()
        {
            var am = AchievementManager.Instance;
            if (am == null) return;

            string catLabel = !filterCategory.HasValue ? LocalizationManager.Tr("quest_hub.cat_all", "Tất Cả") : filterCategory.Value switch
            {
                AchievementCategory.Business => LocalizationManager.Tr("quest_hub.cat_business", "Kinh Doanh"),
                AchievementCategory.Cats => LocalizationManager.Tr("quest_hub.cat_cats", "Mèo Cưng"),
                AchievementCategory.CoopOnline => LocalizationManager.Tr("quest_hub.cat_coop", "Bằng Hữu Từ Xa"),
                _ => LocalizationManager.Tr("quest_hub.cat_all", "Tất Cả")
            };

            if (subHeaderText != null) subHeaderText.text = string.Format(LocalizationManager.Tr("quest_hub.ach_header_fmt", "Danh Mục Chiến Tích Vinh Quang: <b>{0}</b>"), catLabel);
            if (countdownText != null) countdownText.text = string.Format(LocalizationManager.Tr("quest_hub.badges_fmt", "{0} Huy Hiệu"), am.achievements.Count);
            if (headerActionBtnText != null) headerActionBtnText.text = string.Format(LocalizationManager.Tr("quest_hub.filter_fmt", "Lọc: {0}"), catLabel);

            string claimedTxt = LocalizationManager.Tr("quest_hub.claimed", "Đã Nhận");
            string claimShortTxt = LocalizationManager.Tr("quest_hub.claim_short", "Nhận");
            string inProgressTxt = LocalizationManager.Tr("quest_hub.in_progress", "Đang làm");
            foreach (var ach in am.achievements)
            {
                if (ach == null) continue;
                if (filterCategory.HasValue && ach.category != filterCategory.Value) continue;

                int cur = Mathf.Min(ach.currentProgress, ach.targetProgress);
                CreateRowCard(
                    listContainer,
                    $"{ach.title} ({cur}/{ach.targetProgress})",
                    $"{ach.description}  •  Danh hiệu: <i>{ach.titleRewardBadge}</i>  •  +{ach.rewardGems} Ngọc Trảo",
                    ach.isClaimed ? claimedTxt : (ach.IsCompleted ? claimShortTxt : inProgressTxt),
                    ach.IsCompleted && !ach.isClaimed,
                    ach.isClaimed ? UIDesignTokens.Neutral : (ach.IsCompleted ? UIDesignTokens.Success : UIDesignTokens.SurfaceCard),
                    () => { am.ClaimReward(ach.id); RefreshCurrentTab(); });
            }
        }

        private static void CreateRowCard(Transform parent, string title, string subtitle, string btnText, bool interactable, Color btnColor, System.Action onClick)
        {
            GameObject card = new GameObject("HubRow");
            card.transform.SetParent(parent, false);
            card.AddComponent<RectTransform>().sizeDelta = new Vector2(820f, 74f);
            card.AddComponent<LayoutElement>().preferredHeight = 74f;
            Image cardBg = card.AddComponent<Image>();
            cardBg.color = UIDesignTokens.SurfaceElevated;
            UIRoundedSpriteHelper.ApplyRounded(cardBg, 14);
            UIDesignTokens.ApplyBorder(card, UIDesignTokens.Border, 1f);

            HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 8, 8);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            string secondaryHex = ColorUtility.ToHtmlStringRGB(UIDesignTokens.TextSecondary);
            TextMeshProUGUI info = UIModalBuilder.CreateTMPText(card.transform, "Info",
                $"<b>{title}</b>\n<size=13.5><color=#{secondaryHex}>{subtitle}</color></size>", 14.5f, UIDesignTokens.TextPrimary, TextAlignmentOptions.MidlineLeft);
            info.fontSize = 14.5f;
            info.GetComponent<RectTransform>().sizeDelta = new Vector2(620f, 58f);

            Button btn = UIModalBuilder.CreateButton(card.transform, "ActionBtn", btnText, btnColor, new Vector2(150f, 42f), 14f);
            btn.interactable = interactable;
            btn.onClick.AddListener(() => onClick?.Invoke());
        }
    }
}
