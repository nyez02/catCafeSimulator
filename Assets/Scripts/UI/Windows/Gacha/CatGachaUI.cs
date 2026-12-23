using System.Collections.Generic;
using CatCafe.Core;
using CatCafe.Gacha;
using CatCafe.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCafe.UI
{
    /// <summary>
    /// Giao diện Miêu Duyên Chiêu Triệu (Quẻ Mèo Hữu Duyên):
    /// - Chuyển đổi Quẻ Thường Trực / Quẻ Sự Kiện Chi Nhánh / Đột Phá Linh Hồn Sao (1-5 Sao).
    /// - Hiển thị Ngọc Trảo, Vé Chiêu Mèo, mốc Bảo Hiểm Hữu Duyên (10 / 50) và bảng tỷ lệ 4 phẩm chất.
    /// - Phong cách Cozy Espresso 9-Slice, 100% thuần Hán Việt qua LocalizationManager.Tr.
    /// </summary>
    public partial class CatGachaUI : MonoSingleton<CatGachaUI>
    {
        private GameObject windowRoot;
        private Transform contentRoot;
        private TextMeshProUGUI titleText;
        private TextMeshProUGUI currencySummaryText;
        private TextMeshProUGUI pitySummaryText;

        private Button tabPermanentBtn;
        private Button tabEventBtn;
        private Button tabBreakthroughBtn;

        private string selectedBannerId = CatGachaCatalog.PermanentBannerId;
        private int activeTabIndex = 0; // 0 = Quẻ Thường Trực, 1 = Quẻ Sự Kiện, 2 = Đột Phá Sao

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Instance = null;

        protected override void OnSingletonAwake()
        {
        }

        public static void Show(int initialTab = 0)
        {
            if (Instance == null)
            {
                Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
                GameObject obj = new GameObject("CatGacha_UI_System");
                obj.transform.SetParent(canvas.transform, false);
                Instance = obj.AddComponent<CatGachaUI>();
            }
            Instance.Open(initialTab);
        }

        public void Open(int initialTab = 0)
        {
            EnsureManagerExists();
            BuildUIIfNeeded();
            activeTabIndex = Mathf.Clamp(initialTab, 0, 2);
            SyncSelectedBannerFromTab();

            if (windowRoot != null)
            {
                UIAnimationHelper.ShowModal(this, windowRoot, null, 0.22f, 0.90f);
                RefreshView();
            }
        }

        public void Close()
        {
            CloseRevealOverlay();
            if (windowRoot != null)
            {
                UIAnimationHelper.HideModal(this, windowRoot, null, 0.16f, 0.92f);
            }
        }

        public bool IsOpen => windowRoot != null && windowRoot.activeSelf;

        private static CatGachaManager EnsureManagerExists()
        {
            if (CatGachaManager.Instance != null) return CatGachaManager.Instance;
            GameObject go = new GameObject("CatGachaManager_Runtime");
            return go.AddComponent<CatGachaManager>();
        }

        private void SyncSelectedBannerFromTab()
        {
            CatGachaManager mgr = EnsureManagerExists();
            if (activeTabIndex == 1)
            {
                selectedBannerId = mgr.GetActiveEventBanner().bannerId;
            }
            else
            {
                selectedBannerId = CatGachaCatalog.PermanentBannerId;
            }
        }

        private void BuildUIIfNeeded()
        {
            if (windowRoot != null) return;

            Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
            var refs = UIModalBuilder.CreateScrollModal(
                canvas.transform,
                "CatGacha_WindowRoot",
                LocalizationManager.Tr("gacha.title", "MIÊU DUYÊN CHIÊU TRIỆU"),
                new Vector2(900f, 640f),
                out ScrollRect scrollRect);

            windowRoot = refs.root;
            contentRoot = refs.content;
            titleText = refs.titleText;
            refs.closeButton.onClick.AddListener(Close);

            if (scrollRect != null)
            {
                RectTransform sRt = scrollRect.GetComponent<RectTransform>();
                sRt.offsetMin = new Vector2(22f, 20f);
                sRt.offsetMax = new Vector2(-22f, -152f);
            }

            BuildTopStatusStrip(refs.dialog.transform);
            BuildTabBar(refs.dialog.transform);
            BuildRevealOverlayIfNeeded(refs.root.transform);
        }

        private void BuildTopStatusStrip(Transform dialog)
        {
            GameObject strip = new GameObject("StatusStrip");
            strip.transform.SetParent(dialog, false);
            RectTransform rt = strip.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -68f);
            rt.sizeDelta = new Vector2(-44f, 34f);

            Image bg = strip.AddComponent<Image>();
            bg.color = UIDesignTokens.SurfaceElevated;
            UIRoundedSpriteHelper.ApplyRounded(bg, 12);

            currencySummaryText = UIModalBuilder.CreateTMPText(strip.transform, "CurrencyTxt", "", 14f, UIDesignTokens.TextGold, TextAlignmentOptions.MidlineLeft);
            RectTransform cRt = currencySummaryText.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 0f);
            cRt.anchorMax = new Vector2(0.48f, 1f);
            cRt.offsetMin = new Vector2(14f, 0f);
            cRt.offsetMax = Vector2.zero;

            pitySummaryText = UIModalBuilder.CreateTMPText(strip.transform, "PityTxt", "", 13f, UIDesignTokens.TextSecondary, TextAlignmentOptions.MidlineRight);
            RectTransform pRt = pitySummaryText.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.48f, 0f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = new Vector2(-14f, 0f);
        }

        private void BuildTabBar(Transform dialog)
        {
            GameObject bar = new GameObject("TabBar");
            bar.transform.SetParent(dialog, false);
            RectTransform rt = bar.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -108f);
            rt.sizeDelta = new Vector2(-44f, 38f);

            HorizontalLayoutGroup hlg = bar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            tabPermanentBtn = UIModalBuilder.CreateButton(
                bar.transform, "Tab_Permanent",
                LocalizationManager.Tr("gacha.tab.permanent", "Quẻ Thường Trực"),
                UIDesignTokens.Primary, new Vector2(240f, 36f), 15f);
            tabPermanentBtn.onClick.AddListener(() => SelectTab(0));

            tabEventBtn = UIModalBuilder.CreateButton(
                bar.transform, "Tab_Event",
                LocalizationManager.Tr("gacha.tab.event", "Quẻ Sự Kiện Chi Nhánh"),
                UIDesignTokens.SurfaceElevated, new Vector2(240f, 36f), 15f);
            tabEventBtn.onClick.AddListener(() => SelectTab(1));

            tabBreakthroughBtn = UIModalBuilder.CreateButton(
                bar.transform, "Tab_Breakthrough",
                LocalizationManager.Tr("gacha.tab.breakthrough", "Đột Phá Phẩm Cấp"),
                UIDesignTokens.SurfaceElevated, new Vector2(240f, 36f), 15f);
            tabBreakthroughBtn.onClick.AddListener(() => SelectTab(2));
        }

        public void SelectTab(int tabIndex)
        {
            activeTabIndex = Mathf.Clamp(tabIndex, 0, 2);
            SyncSelectedBannerFromTab();
            SoundManager.Instance?.PlayClick();
            RefreshView();
        }

        public void RefreshView()
        {
            if (contentRoot == null) return;
            CatGachaManager mgr = EnsureManagerExists();

            if (titleText != null)
            {
                titleText.text = LocalizationManager.Tr("gacha.title", "MIÊU DUYÊN CHIÊU TRIỆU");
            }

            int gems = GameManager.Instance != null ? GameManager.Instance.pawGems : 0;
            if (currencySummaryText != null)
            {
                currencySummaryText.text = string.Format(
                    LocalizationManager.Tr("gacha.currency_bar", "Ngọc Trảo: {0}  •  Vé Chiêu Mèo: {1}"),
                    gems,
                    mgr.summonTickets);
            }

            if (pitySummaryText != null)
            {
                pitySummaryText.text = string.Format(
                    LocalizationManager.Tr("gacha.pity_bar", "Bảo Hiểm Hữu Duyên: Còn {0} lượt Trân Phẩm • Còn {1} lượt Thần Phẩm"),
                    mgr.GetPullsUntilEpicPity(),
                    mgr.GetPullsUntilMythicPity());
            }

            StyleTabButton(tabPermanentBtn, activeTabIndex == 0);
            StyleTabButton(tabEventBtn, activeTabIndex == 1);
            StyleTabButton(tabBreakthroughBtn, activeTabIndex == 2);

            ClearChildren(contentRoot);

            if (activeTabIndex == 2)
            {
                BuildBreakthroughSection(mgr);
            }
            else
            {
                BuildBannerSection(mgr, mgr.GetBanner(selectedBannerId));
            }
        }

        private static void StyleTabButton(Button btn, bool active)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = active ? UIDesignTokens.Primary : UIDesignTokens.SurfaceCard;
            }
        }

        private void BuildBannerSection(CatGachaManager mgr, GachaBannerDef banner)
        {
            // 1. Thẻ Banner nổi bật (tự co giãn chiều cao theo nội dung để không tràn đè nút Chiêu Triệu)
            GameObject heroCard = new GameObject("BannerHeroCard");
            heroCard.transform.SetParent(contentRoot, false);
            Image heroBg = heroCard.AddComponent<Image>();
            heroBg.color = UIDesignTokens.SurfaceElevated;
            UIArtPackGenerator.ApplyOrnateCard(heroBg);
            Color accent = banner.bannerType == GachaBannerType.EventBranch
                ? CatRarityHelper.GetRarityColor(CatRarity.Mythic)
                : UIDesignTokens.Border;
            UIDesignTokens.ApplyBorder(heroCard, accent, 2f);

            VerticalLayoutGroup vlg = heroCard.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 14, 14);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter heroCsf = heroCard.AddComponent<ContentSizeFitter>();
            heroCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TextMeshProUGUI bTitle = UIModalBuilder.CreateTMPText(
                heroCard.transform, "BannerTitle",
                LocalizationManager.Tr(banner.titleKey, banner.fallbackTitle),
                20f, UIDesignTokens.TextGold, TextAlignmentOptions.Left);
            bTitle.fontStyle = FontStyles.Bold;
            bTitle.textWrappingMode = TextWrappingModes.Normal;

            TextMeshProUGUI bSub = UIModalBuilder.CreateTMPText(
                heroCard.transform, "BannerSub",
                LocalizationManager.Tr(banner.subtitleKey, banner.fallbackSubtitle),
                14f, UIDesignTokens.TextPrimary, TextAlignmentOptions.Left);
            bSub.textWrappingMode = TextWrappingModes.Normal;

            string rateLine = LocalizationManager.Tr(
                "gacha.rates_summary",
                "Tỷ lệ hữu duyên: Thường 55%  •  Hiếm 30%  •  Trân Phẩm 12%  •  Thần Phẩm 3%");
            TextMeshProUGUI bRates = UIModalBuilder.CreateTMPText(
                heroCard.transform, "BannerRates", rateLine, 13f, UIDesignTokens.TextSecondary, TextAlignmentOptions.Left);
            bRates.textWrappingMode = TextWrappingModes.Normal;

            string dupLine = LocalizationManager.Tr(
                "gacha.duplicate_hint",
                "Trùng mèo tự động hóa thành Linh Hồn Sao để đột phá phẩm cấp từ 1 đến 5 Sao.");
            TextMeshProUGUI bDup = UIModalBuilder.CreateTMPText(
                heroCard.transform, "BannerDupHint", dupLine, 12f, CatRarityHelper.GetRarityColor(CatRarity.Rare), TextAlignmentOptions.Left);
            bDup.textWrappingMode = TextWrappingModes.Normal;

            // 2. Hàng nút Chiêu Triệu 1 lần & 10 lần
            GameObject actionRow = new GameObject("SummonActionRow");
            actionRow.transform.SetParent(contentRoot, false);
            AddLayoutHeight(actionRow, 74f);

            HorizontalLayoutGroup rowHlg = actionRow.AddComponent<HorizontalLayoutGroup>();
            rowHlg.spacing = 16f;
            rowHlg.childControlWidth = true;
            rowHlg.childControlHeight = true;
            rowHlg.childForceExpandWidth = true;
            rowHlg.childForceExpandHeight = true;

            string singleLabel = mgr.summonTickets >= 1
                ? LocalizationManager.Tr("gacha.btn.pull_single_ticket", "Chiêu Triệu Đơn (1 Vé Chiêu Mèo)")
                : LocalizationManager.Tr("gacha.btn.pull_single_gem", "Chiêu Triệu Đơn (15 Ngọc Trảo)");

            Button pull1Btn = UIModalBuilder.CreateButton(
                actionRow.transform, "Btn_PullSingle", singleLabel,
                UIDesignTokens.Secondary, new Vector2(320f, 64f), 16f);
            pull1Btn.onClick.AddListener(OnPullSingleClicked);

            string tenLabel = mgr.summonTickets >= 10
                ? LocalizationManager.Tr("gacha.btn.pull_ten_ticket", "Thập Liên Chiêu Triệu (10 Vé • Bảo Đảm Trân Phẩm)")
                : LocalizationManager.Tr("gacha.btn.pull_ten_gem", "Thập Liên Chiêu Triệu (135 Ngọc Trảo • Bảo Đảm Trân Phẩm)");

            Button pull10Btn = UIModalBuilder.CreateButton(
                actionRow.transform, "Btn_PullTen", tenLabel,
                UIDesignTokens.Primary, new Vector2(360f, 64f), 16f);
            UIArtPackGenerator.ApplyElevatedGlow(pull10Btn.gameObject, UIDesignTokens.TextGold);
            pull10Btn.onClick.AddListener(OnPullTenClicked);

            // 3. Danh sách tiêu biểu theo 4 tầng Phẩm Chất
            BuildPoolPreviewCards(mgr);
        }

        private void BuildPoolPreviewCards(CatGachaManager mgr)
        {
            TextMeshProUGUI secHeader = UIModalBuilder.CreateTMPText(
                contentRoot, "PoolHeader",
                LocalizationManager.Tr("gacha.pool_header", "Danh Mục Linh Miêu & Bảo Vật Trong Quẻ"),
                16f, UIDesignTokens.TextGold, TextAlignmentOptions.Left);
            secHeader.fontStyle = FontStyles.Bold;
            AddLayoutHeight(secHeader.gameObject, 26f);

            List<GachaPoolEntry> pool = mgr.GetPool();
            CatRarity[] displayOrder = { CatRarity.Mythic, CatRarity.Epic, CatRarity.Rare, CatRarity.Common };

            for (int r = 0; r < displayOrder.Length; r++)
            {
                CatRarity rarity = displayOrder[r];
                Color rarityCol = CatRarityHelper.GetRarityColor(rarity);
                string rarityTitle = CatRarityHelper.GetLocalizedName(rarity);

                for (int i = 0; i < pool.Count; i++)
                {
                    GachaPoolEntry entry = pool[i];
                    if (entry == null || entry.rarity != rarity) continue;

                    GameObject card = CreateCard(contentRoot, $"PoolRow_{entry.entryId}", 62f, UIDesignTokens.SurfaceCard);
                    UIDesignTokens.ApplyBorder(card, rarityCol, 1.5f);

                    string entryName = LocalizationManager.Tr(entry.nameKey, entry.fallbackName);
                    string passive = LocalizationManager.Tr(entry.passiveKey, entry.fallbackPassive);
                    bool owned = entry.kind == GachaRewardKind.Cat && mgr.IsCatOwned(entry.entryId, entryName);
                    string ownedTag = owned ? LocalizationManager.Tr("gacha.tag.owned", " [Đã Hữu Duyên]") : string.Empty;

                    TextMeshProUGUI txt = UIModalBuilder.CreateTMPText(
                        card.transform, "Info",
                        $"[{rarityTitle}] <b>{entryName}</b>{ownedTag}\n<size=13>{passive}</size>",
                        15f, UIDesignTokens.TextPrimary, TextAlignmentOptions.MidlineLeft);
                    txt.textWrappingMode = TextWrappingModes.Normal;
                    RectTransform tRt = txt.GetComponent<RectTransform>();
                    tRt.anchorMin = Vector2.zero;
                    tRt.anchorMax = Vector2.one;
                    tRt.offsetMin = new Vector2(14f, 4f);
                    tRt.offsetMax = new Vector2(-14f, -4f);
                }
            }
        }

        private void OnPullSingleClicked()
        {
            SoundManager.Instance?.PlayClick();
            CatGachaManager mgr = EnsureManagerExists();
            GachaPullResult res = mgr.PullSingle(selectedBannerId);
            if (res == null) return;

            RefreshView();
            ShowRevealOverlay(new List<GachaPullResult> { res });
        }

        private void OnPullTenClicked()
        {
            SoundManager.Instance?.PlayClick();
            CatGachaManager mgr = EnsureManagerExists();
            List<GachaPullResult> results = mgr.PullTen(selectedBannerId);
            if (results == null || results.Count == 0) return;

            RefreshView();
            ShowRevealOverlay(results);
        }
    }
}
