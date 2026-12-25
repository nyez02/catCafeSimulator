using CatCafe.Core;
using CatCafe.Localization;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CatCafe.Branches;

namespace CatCafe.UI
{
    /// <summary>
    /// Bản đồ chọn 5 Chi Nhánh & 25 Mốc Thử Thách 3 Sao + Rương Mèo.
    /// Tự khởi tạo toàn bộ UI bằng code qua UIModalBuilder.
    /// </summary>
    public class BranchSelectUI : MonoSingleton<BranchSelectUI>
    {

        private GameObject windowRoot;
        private Transform branchTabsContainer;
        private Transform stageListContainer;
        private TextMeshProUGUI summaryHeaderText;
        private TextMeshProUGUI branchDetailText;
        private TextMeshProUGUI chestBtnText;
        private Button openChestBtn;
        private Button activateBranchBtn;
        private TextMeshProUGUI activateBranchBtnText;

        private string selectedBranchId = "branch_1_vintage";

        protected override void OnSingletonAwake()
        {
        }

        private void OnEnable()
        {
            if (BranchProgressionManager.Instance != null)
                BranchProgressionManager.Instance.OnProgressUpdated += RefreshIfOpen;
            if (StageChallengeManager.Instance != null)
                StageChallengeManager.Instance.OnChallengesUpdated += RefreshIfOpen;
            if (LocalizationManager.Instance != null)
                LocalizationManager.Instance.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            if (BranchProgressionManager.Instance != null)
                BranchProgressionManager.Instance.OnProgressUpdated -= RefreshIfOpen;
            if (StageChallengeManager.Instance != null)
                StageChallengeManager.Instance.OnChallengesUpdated -= RefreshIfOpen;
            if (LocalizationManager.Instance != null)
                LocalizationManager.Instance.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void HandleLanguageChanged(string _) => RefreshIfOpen();

        public static void Show(string initialBranchId = null)
        {
            if (Instance == null)
            {
                Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
                GameObject obj = new GameObject("BranchSelect_UI_System");
                obj.transform.SetParent(canvas.transform, false);
                Instance = obj.AddComponent<BranchSelectUI>();
            }

            if (!string.IsNullOrEmpty(initialBranchId))
            {
                Instance.selectedBranchId = initialBranchId;
            }
            else if (BranchProgressionManager.Instance != null)
            {
                Instance.selectedBranchId = BranchProgressionManager.Instance.currentBranchId;
            }

            Instance.OpenWindow();
        }

        public void OpenWindow()
        {
            BuildUIHierarchyIfNeeded();
            if (windowRoot != null)
            {
                UIAnimationHelper.ShowModal(this, windowRoot, null, 0.22f, 0.90f);
                RefreshAll();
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
                RefreshAll();
            }
        }

        private void BuildUIHierarchyIfNeeded()
        {
            if (windowRoot != null) return;

            Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
            var refs = UIModalBuilder.CreateScrollModal(
                canvas.transform,
                "BranchSelect_WindowRoot",
                LocalizationManager.Tr("branch_select.title", "BẢN ĐỒ 5 CHI NHÁNH & 25 THỬ THÁCH 3 SAO"),
                new Vector2(900f, 620f),
                out _,
                withScrollContent: false);

            refs.titleText?.BindI18n("branch_select.title");
            windowRoot = refs.root;
            refs.closeButton.onClick.AddListener(CloseWindow);

            Transform dialog = refs.dialog.transform;

            // Header summary row
            GameObject headerBar = new GameObject("SummaryBar");
            headerBar.transform.SetParent(dialog, false);
            RectTransform hRt = headerBar.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -62f);
            hRt.sizeDelta = new Vector2(-44f, 44f);

            Image hImg = headerBar.AddComponent<Image>();
            hImg.color = CatCafe.UI.UIDesignTokens.SurfaceElevated;

            summaryHeaderText = UIModalBuilder.CreateText(headerBar.transform, "SummaryTxt", "0 / 75 Sao   •    Tổng doanh thu: $0", 16f, Color.white, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            RectTransform shRt = summaryHeaderText.GetComponent<RectTransform>();
            shRt.anchorMin = new Vector2(0f, 0f);
            shRt.anchorMax = new Vector2(0.66f, 1f);
            shRt.offsetMin = new Vector2(14f, 0f);
            shRt.offsetMax = Vector2.zero;

            openChestBtn = UIModalBuilder.CreateButton(headerBar.transform, "OpenChestBtn", string.Format(LocalizationManager.Tr("branch_select.chest_btn_fmt", "Rương Mèo ({0})"), 0), CatCafe.UI.UIDesignTokens.Primary, new Vector2(210f, 34f), 14f);
            RectTransform ocRt = openChestBtn.GetComponent<RectTransform>();
            ocRt.anchorMin = new Vector2(1f, 0.5f);
            ocRt.anchorMax = new Vector2(1f, 0.5f);
            ocRt.pivot = new Vector2(1f, 0.5f);
            ocRt.anchoredPosition = new Vector2(-8f, 0f);
            chestBtnText = openChestBtn.GetComponentInChildren<TextMeshProUGUI>();
            openChestBtn.onClick.AddListener(() =>
            {
                StageChallengeManager.Instance?.OpenCatChest();
                RefreshAll();
            });

            // Branch Tabs Row
            GameObject tabsRow = new GameObject("BranchTabs");
            tabsRow.transform.SetParent(dialog, false);
            RectTransform tRt = tabsRow.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -114f);
            tRt.sizeDelta = new Vector2(-44f, 52f);

            HorizontalLayoutGroup thlg = tabsRow.AddComponent<HorizontalLayoutGroup>();
            thlg.spacing = 8f;
            thlg.childControlWidth = true;
            thlg.childControlHeight = true;
            thlg.childForceExpandWidth = true;
            thlg.childForceExpandHeight = true;
            branchTabsContainer = tabsRow.transform;

            // Selected Branch Info Card
            GameObject detailBox = new GameObject("BranchDetailBox");
            detailBox.transform.SetParent(dialog, false);
            RectTransform dRt = detailBox.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0f, 1f);
            dRt.anchorMax = new Vector2(1f, 1f);
            dRt.pivot = new Vector2(0.5f, 1f);
            dRt.anchoredPosition = new Vector2(0f, -174f);
            dRt.sizeDelta = new Vector2(-44f, 96f);

            Image dImg = detailBox.AddComponent<Image>();
            dImg.color = CatCafe.UI.UIDesignTokens.SurfaceElevated;

            branchDetailText = UIModalBuilder.CreateText(detailBox.transform, "DetailTxt", "", 14f, Color.white, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            RectTransform dtRt = branchDetailText.GetComponent<RectTransform>();
            dtRt.anchorMin = new Vector2(0f, 0f);
            dtRt.anchorMax = new Vector2(0.74f, 1f);
            dtRt.offsetMin = new Vector2(14f, 8f);
            dtRt.offsetMax = new Vector2(-8f, -8f);

            activateBranchBtn = UIModalBuilder.CreateButton(detailBox.transform, "ActivateBranchBtn", LocalizationManager.Tr("branch_select.btn.enter", "Vào Chi Nhánh"), CatCafe.UI.UIDesignTokens.Success, new Vector2(185f, 46f), 15f);
            RectTransform abRt = activateBranchBtn.GetComponent<RectTransform>();
            abRt.anchorMin = new Vector2(1f, 0.5f);
            abRt.anchorMax = new Vector2(1f, 0.5f);
            abRt.pivot = new Vector2(1f, 0.5f);
            abRt.anchoredPosition = new Vector2(-14f, 0f);
            activateBranchBtnText = activateBranchBtn.GetComponentInChildren<TextMeshProUGUI>();
            activateBranchBtn.onClick.AddListener(OnActivateSelectedBranch);

            // Scroll List of 5 Stage Challenges
            GameObject scrollObj = new GameObject("ChallengesScroll");
            scrollObj.transform.SetParent(dialog, false);
            RectTransform sRt = scrollObj.AddComponent<RectTransform>();
            sRt.anchorMin = Vector2.zero;
            sRt.anchorMax = Vector2.one;
            sRt.offsetMin = new Vector2(22f, 18f);
            sRt.offsetMax = new Vector2(-22f, -278f);

            ScrollRect sr = scrollObj.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 28f;

            GameObject viewObj = new GameObject("Viewport");
            viewObj.transform.SetParent(scrollObj.transform, false);
            RectTransform vRt = viewObj.AddComponent<RectTransform>();
            vRt.anchorMin = Vector2.zero;
            vRt.anchorMax = Vector2.one;
            vRt.sizeDelta = Vector2.zero;
            viewObj.AddComponent<RectMask2D>();
            Image vImg = viewObj.AddComponent<Image>();
            vImg.color = new Color(0f, 0f, 0f, 0.01f);

            GameObject contObj = new GameObject("Content");
            contObj.transform.SetParent(viewObj.transform, false);
            RectTransform cRt = contObj.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = new Vector2(0f, 300f);

            VerticalLayoutGroup vlg = contObj.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = contObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = vRt;
            sr.content = cRt;
            stageListContainer = contObj.transform;

            windowRoot.SetActive(false);
        }

        private void RefreshAll()
        {
            if (BranchProgressionManager.Instance == null) return;
            BranchProgressionManager bpm = BranchProgressionManager.Instance;
            StageChallengeManager scm = StageChallengeManager.Instance;

            int totalStars = bpm.GetTotalStarsEarned();
            float totalRev = bpm.GetTotalLifetimeRevenue();
            if (summaryHeaderText != null)
            {
                summaryHeaderText.text = string.Format(
                    LocalizationManager.Tr("branch_select.summary_fmt", "Tổng Sao: {0} / 75   •    Doanh thu tích lũy: ${1}"),
                    totalStars, totalRev.ToString("0"));
            }

            if (chestBtnText != null && scm != null)
            {
                chestBtnText.text = string.Format(LocalizationManager.Tr("branch_select.chest_btn_fmt", "Mở Rương ({0})"), scm.availableCatChests);
                if (openChestBtn != null) openChestBtn.interactable = scm.availableCatChests > 0;
            }

            // Refresh tabs
            foreach (Transform child in branchTabsContainer) Destroy(child.gameObject);
            foreach (var br in bpm.branches)
            {
                bool unlocked = bpm.IsBranchUnlocked(br.branchId);
                bool isSelected = br.branchId == selectedBranchId;
                Color tabColor = isSelected
                    ? CatCafe.UI.UIDesignTokens.Primary
                    : (unlocked ? CatCafe.UI.UIDesignTokens.SurfaceCard : CatCafe.UI.UIDesignTokens.Surface);

                string label = $"{br.badgeEmoji} CN {br.branchNumber}"+ (unlocked ? "": " ");
                Button tabBtn = UIModalBuilder.CreateButton(branchTabsContainer, "Tab_"+ br.branchId, label, tabColor, new Vector2(150f, 46f), 14f);
                string capturedId = br.branchId;
                tabBtn.onClick.AddListener(() =>
                {
                    selectedBranchId = capturedId;
                    RefreshAll();
                });
            }

            // Refresh selected branch details
            BranchDefinition selBranch = bpm.GetBranch(selectedBranchId);
            BranchProgressRecord selRec = bpm.GetProgress(selectedBranchId);
            if (selBranch != null)
            {
                bool isCurrent = bpm.currentBranchId == selBranch.branchId;
                bool isUnlocked = selRec != null && selRec.isUnlocked;
                bool canUnlock = bpm.MeetsUnlockRequirements(selBranch.branchId);

                string reqLine = isUnlocked
                    ? string.Format(LocalizationManager.Tr("branch_select.unlocked_fmt", "<color=#81C784> Đã mở khóa</color> • Bàn: {0}/{1} • Sao chi nhánh: {2}/15"), selRec.unlockedTableCount, selBranch.maxTables, selRec.GetTotalBranchStars())
                    : string.Format(LocalizationManager.Tr("branch_select.locked_fmt", "<color=#FF8A65> Yêu cầu: {0} Sao & ${1} tổng doanh thu</color>"), selBranch.requiredStars, selBranch.requiredRevenue.ToString("0"));

                if (branchDetailText != null)
                {
                    string menuPrefix = LocalizationManager.Tr("branch_select.menu_prefix", "Thực đơn: ");
                    branchDetailText.text =
                        $"<b>{selBranch.badgeEmoji} {selBranch.branchName}</b>  —  {reqLine}\n" +
                        $"<color=#CFD8DC><size=13>{selBranch.specialMechanicDesc}</size></color>\n" +
                        $"<color=#FFE082><size=12>{menuPrefix}{FormatMenuSummary(selBranch)}</size></color>";
                }

                if (activateBranchBtn != null && activateBranchBtnText != null)
                {
                    if (isCurrent)
                    {
                        activateBranchBtnText.text = LocalizationManager.Tr("branch_select.btn.active", "Đang Hoạt Động");
                        activateBranchBtn.interactable = false;
                    }
                    else if (isUnlocked)
                    {
                        activateBranchBtnText.text = LocalizationManager.Tr("branch_select.btn.switch", "Chuyển Chi Nhánh");
                        activateBranchBtn.interactable = true;
                    }
                    else if (canUnlock)
                    {
                        activateBranchBtnText.text = LocalizationManager.Tr("branch_select.btn.unlock", "Mở Khóa Ngay");
                        activateBranchBtn.interactable = true;
                    }
                    else
                    {
                        activateBranchBtnText.text = LocalizationManager.Tr("branch_select.btn.locked_req", "Chưa Đủ Điều Kiện");
                        activateBranchBtn.interactable = false;
                    }
                }
            }

            // Refresh 5 Stage Challenge rows
            foreach (Transform child in stageListContainer) Destroy(child.gameObject);
            if (scm != null)
            {
                List<StageChallengeDefinition> list = scm.GetChallengesForBranch(selectedBranchId);
                bool branchUnlocked = bpm.IsBranchUnlocked(selectedBranchId);

                foreach (var ch in list)
                {
                    CreateStageRow(ch, scm, branchUnlocked);
                }
            }
        }

        private string FormatMenuSummary(BranchDefinition br)
        {
            if (br.menuItems == null || br.menuItems.Count == 0) return "";
            List<string> parts = new List<string>();
            foreach (var m in br.menuItems)
            {
                parts.Add($"{m.iconEmoji} {m.displayName} (${m.price:0})");
            }
            return string.Join("|  ", parts);
        }

        private void CreateStageRow(StageChallengeDefinition ch, StageChallengeManager scm, bool branchUnlocked)
        {
            GameObject row = new GameObject("StageRow_"+ ch.challengeId);
            row.transform.SetParent(stageListContainer, false);

            RectTransform rRt = row.AddComponent<RectTransform>();
            rRt.sizeDelta = new Vector2(820f, 64f);
            LayoutElement le = row.AddComponent<LayoutElement>();
            le.preferredHeight = 64f;

            Image bg = row.AddComponent<Image>();
            bool isActiveChallenge = (scm.activeBranchId == ch.branchId && scm.activeStageIndex == ch.stageIndex);
            bg.color = isActiveChallenge ? CatCafe.UI.UIDesignTokens.SurfaceCard : CatCafe.UI.UIDesignTokens.SurfaceElevated;

            int stars = scm.GetStageStars(ch.branchId, ch.stageIndex);
            string starsStr = new string('*', stars) + new string('-', 3 - stars);
            string chestTag = ch.grantsCatChest ? LocalizationManager.Tr("branch_select.stage.chest_tag", " + Rương") : "";
            float currentVal = (BranchProgressionManager.Instance != null && BranchProgressionManager.Instance.currentBranchId == ch.branchId)
                ? scm.GetCurrentMetricValue(ch.objectiveType)
                : 0f;

            string rewardText = string.Format(LocalizationManager.Tr("branch_select.stage.reward_fmt", "Thưởng: +{0}{1}"), ch.rewardPawGems, chestTag);
            string currentText = string.Format(LocalizationManager.Tr("branch_select.stage.current_fmt", "Hiện tại: {0}/{1}"), currentVal.ToString("0"), ch.target3Star.ToString("0"));
            TextMeshProUGUI info = UIModalBuilder.CreateText(
                row.transform,
                "StageInfo",
                $"<color=#FFD54F><b>{starsStr}</b></color>  <b>{ch.title}</b> <size=12><color=#80CBC4>({rewardText})</color></size>\n" +
                $"<size=12><color=#CFD8DC>{ch.description}  [{currentText}]</color></size>",
                14f,
                Color.white,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft);

            RectTransform iRt = info.GetComponent<RectTransform>();
            iRt.anchorMin = new Vector2(0f, 0f);
            iRt.anchorMax = new Vector2(0.78f, 1f);
            iRt.offsetMin = new Vector2(14f, 4f);
            iRt.offsetMax = new Vector2(-6f, -4f);

            string playLabel = isActiveChallenge
                ? LocalizationManager.Tr("branch_select.stage.playing", "Đang Chơi")
                : (branchUnlocked ? LocalizationManager.Tr("branch_select.stage.play", "Chơi Màn") : LocalizationManager.Tr("branch_select.stage.locked", "Khóa"));
            Button playBtn = UIModalBuilder.CreateButton(
                row.transform,
                "PlayStageBtn",
                playLabel,
                isActiveChallenge ? CatCafe.UI.UIDesignTokens.Success : CatCafe.UI.UIDesignTokens.Primary,
                new Vector2(130f, 42f),
                14f);

            RectTransform pbRt = playBtn.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(1f, 0.5f);
            pbRt.anchorMax = new Vector2(1f, 0.5f);
            pbRt.pivot = new Vector2(1f, 0.5f);
            pbRt.anchoredPosition = new Vector2(-12f, 0f);
            playBtn.interactable = branchUnlocked;

            int stageIdx = ch.stageIndex;
            string bid = ch.branchId;
            playBtn.onClick.AddListener(() =>
            {
                if (scm.StartChallenge(bid, stageIdx))
                {
                    CloseWindow();
                }
            });
        }

        private void OnActivateSelectedBranch()
        {
            if (BranchProgressionManager.Instance == null) return;
            if (BranchProgressionManager.Instance.SwitchBranch(selectedBranchId, true))
            {
                RefreshAll();
            }
        }
    }
}
