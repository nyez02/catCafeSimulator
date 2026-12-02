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
    public class BranchSelectUI : MonoBehaviour
    {
        public static BranchSelectUI Instance { get; private set; }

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

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            if (BranchProgressionManager.Instance != null)
                BranchProgressionManager.Instance.OnProgressUpdated += RefreshIfOpen;
            if (StageChallengeManager.Instance != null)
                StageChallengeManager.Instance.OnChallengesUpdated += RefreshIfOpen;
        }

        private void OnDisable()
        {
            if (BranchProgressionManager.Instance != null)
                BranchProgressionManager.Instance.OnProgressUpdated -= RefreshIfOpen;
            if (StageChallengeManager.Instance != null)
                StageChallengeManager.Instance.OnChallengesUpdated -= RefreshIfOpen;
        }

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
                "🏢 BẢN ĐỒ 5 CHI NHÁNH & 25 THỬ THÁCH 3 SAO ⭐",
                new Vector2(900f, 620f),
                out _,
                withScrollContent: false);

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
            hImg.color = new Color(0.15f, 0.19f, 0.29f, 0.95f);

            summaryHeaderText = UIModalBuilder.CreateText(headerBar.transform, "SummaryTxt", "⭐ 0 / 75 Sao   •   💰 Tổng doanh thu: $0", 16f, Color.white, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            RectTransform shRt = summaryHeaderText.GetComponent<RectTransform>();
            shRt.anchorMin = new Vector2(0f, 0f);
            shRt.anchorMax = new Vector2(0.66f, 1f);
            shRt.offsetMin = new Vector2(14f, 0f);
            shRt.offsetMax = Vector2.zero;

            openChestBtn = UIModalBuilder.CreateButton(headerBar.transform, "OpenChestBtn", "🎁 Rương Mèo (0)", new Color(0.88f, 0.56f, 0.14f), new Vector2(210f, 34f), 14f);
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
            dImg.color = new Color(0.14f, 0.17f, 0.26f, 0.95f);

            branchDetailText = UIModalBuilder.CreateText(detailBox.transform, "DetailTxt", "", 14f, Color.white, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            RectTransform dtRt = branchDetailText.GetComponent<RectTransform>();
            dtRt.anchorMin = new Vector2(0f, 0f);
            dtRt.anchorMax = new Vector2(0.74f, 1f);
            dtRt.offsetMin = new Vector2(14f, 8f);
            dtRt.offsetMax = new Vector2(-8f, -8f);

            activateBranchBtn = UIModalBuilder.CreateButton(detailBox.transform, "ActivateBranchBtn", "Vào Chi Nhánh", new Color(0.22f, 0.68f, 0.42f), new Vector2(185f, 46f), 15f);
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
                summaryHeaderText.text = $"⭐ Tổng Sao: {totalStars} / 75   •   💰 Doanh thu tích lũy: ${totalRev:0}";
            }

            if (chestBtnText != null && scm != null)
            {
                chestBtnText.text = $"🎁 Mở Rương ({scm.availableCatChests})";
                if (openChestBtn != null) openChestBtn.interactable = scm.availableCatChests > 0;
            }

            // Refresh tabs
            foreach (Transform child in branchTabsContainer) Destroy(child.gameObject);
            foreach (var br in bpm.branches)
            {
                bool unlocked = bpm.IsBranchUnlocked(br.branchId);
                bool isSelected = br.branchId == selectedBranchId;
                Color tabColor = isSelected
                    ? new Color(0.95f, 0.56f, 0.22f)
                    : (unlocked ? new Color(0.22f, 0.30f, 0.44f) : new Color(0.18f, 0.18f, 0.22f));

                string label = $"{br.badgeEmoji} CN {br.branchNumber}" + (unlocked ? "" : " 🔒");
                Button tabBtn = UIModalBuilder.CreateButton(branchTabsContainer, "Tab_" + br.branchId, label, tabColor, new Vector2(150f, 46f), 14f);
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
                    ? $"<color=#81C784>✓ Đã mở khóa</color> • Bàn: {selRec.unlockedTableCount}/{selBranch.maxTables} • Sao chi nhánh: {selRec.GetTotalBranchStars()}/15"
                    : $"<color=#FF8A65>🔒 Yêu cầu: {selBranch.requiredStars}⭐ & ${selBranch.requiredRevenue:0} tổng doanh thu</color>";

                if (branchDetailText != null)
                {
                    branchDetailText.text =
                        $"<b>{selBranch.badgeEmoji} {selBranch.branchName}</b>  —  {reqLine}\n" +
                        $"<color=#CFD8DC><size=13>{selBranch.specialMechanicDesc}</size></color>\n" +
                        $"<color=#FFE082><size=12>Thực đơn: {FormatMenuSummary(selBranch)}</size></color>";
                }

                if (activateBranchBtn != null && activateBranchBtnText != null)
                {
                    if (isCurrent)
                    {
                        activateBranchBtnText.text = "✓ Đang Hoạt Động";
                        activateBranchBtn.interactable = false;
                    }
                    else if (isUnlocked)
                    {
                        activateBranchBtnText.text = "🚀 Chuyển Chi Nhánh";
                        activateBranchBtn.interactable = true;
                    }
                    else if (canUnlock)
                    {
                        activateBranchBtnText.text = "🔓 Mở Khóa Ngay";
                        activateBranchBtn.interactable = true;
                    }
                    else
                    {
                        activateBranchBtnText.text = "🔒 Chưa Đủ Điều Kiện";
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
            return string.Join("  |  ", parts);
        }

        private void CreateStageRow(StageChallengeDefinition ch, StageChallengeManager scm, bool branchUnlocked)
        {
            GameObject row = new GameObject("StageRow_" + ch.challengeId);
            row.transform.SetParent(stageListContainer, false);

            RectTransform rRt = row.AddComponent<RectTransform>();
            rRt.sizeDelta = new Vector2(820f, 64f);
            LayoutElement le = row.AddComponent<LayoutElement>();
            le.preferredHeight = 64f;

            Image bg = row.AddComponent<Image>();
            bool isActiveChallenge = (scm.activeBranchId == ch.branchId && scm.activeStageIndex == ch.stageIndex);
            bg.color = isActiveChallenge ? new Color(0.18f, 0.30f, 0.46f, 0.95f) : new Color(0.13f, 0.16f, 0.24f, 0.92f);

            int stars = scm.GetStageStars(ch.branchId, ch.stageIndex);
            string starsStr = new string('★', stars) + new string('☆', 3 - stars);
            string chestTag = ch.grantsCatChest ? " + 🎁Rương" : "";
            float currentVal = (BranchProgressionManager.Instance != null && BranchProgressionManager.Instance.currentBranchId == ch.branchId)
                ? scm.GetCurrentMetricValue(ch.objectiveType)
                : 0f;

            TextMeshProUGUI info = UIModalBuilder.CreateText(
                row.transform,
                "StageInfo",
                $"<color=#FFD54F><b>{starsStr}</b></color>  <b>{ch.title}</b> <size=12><color=#80CBC4>(Thưởng: +{ch.rewardPawGems}🐾{chestTag})</color></size>\n" +
                $"<size=12><color=#CFD8DC>{ch.description}  [Hiện tại: {currentVal:0}/{ch.target3Star:0}]</color></size>",
                14f,
                Color.white,
                FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft);

            RectTransform iRt = info.GetComponent<RectTransform>();
            iRt.anchorMin = new Vector2(0f, 0f);
            iRt.anchorMax = new Vector2(0.78f, 1f);
            iRt.offsetMin = new Vector2(14f, 4f);
            iRt.offsetMax = new Vector2(-6f, -4f);

            Button playBtn = UIModalBuilder.CreateButton(
                row.transform,
                "PlayStageBtn",
                isActiveChallenge ? "Đang Chơi" : (branchUnlocked ? "Chơi Màn" : "Khóa"),
                isActiveChallenge ? new Color(0.25f, 0.65f, 0.35f) : new Color(0.92f, 0.50f, 0.25f),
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
