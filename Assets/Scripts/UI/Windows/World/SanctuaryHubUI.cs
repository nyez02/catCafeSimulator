using CatCafe.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCafe.UI
{
    /// <summary>
    /// Đại Sảnh Quản Quán Toàn Màn Hình ([Tab] hoặc icon Đại Sảnh):
    /// - Thay thế 20+ nút bám hai bên màn hình bằng một trung tâm điều hướng gọn gàng chuẩn Cozy Open-World 2026.
    /// - Cho phép truy cập tức thời 6 phân khu quản lý (Chi nhánh, Thương xá, Mèo & Tủ đồ, Nhân sự & Món, Nhiệm vụ & Thành tựu, Cộng đồng).
    /// </summary>
    public class SanctuaryHubUI : MonoBehaviour
    {
        public static SanctuaryHubUI Instance { get; private set; }

        private GameObject _root;
        private RectTransform _dialogRt;
        private TextMeshProUGUI _summaryText;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Instance = null;

        public static void Toggle()
        {
            if (Instance != null && Instance._root != null && Instance._root.activeSelf)
            {
                Instance.Hide();
            }
            else
            {
                Show();
            }
        }

        public static void Show()
        {
            if (Instance == null)
            {
                Canvas canvas = UIModalBuilder.EnsureFullscreenMenuCanvas();
                GameObject host = new GameObject("SanctuaryHub_Controller");
                host.transform.SetParent(canvas.transform, false);
                Instance = host.AddComponent<SanctuaryHubUI>();
            }
            Instance.BuildIfNeeded();
            Instance.RefreshSummary();
            Instance._root.transform.SetAsLastSibling();
            UIAnimationHelper.ShowModal(Instance, Instance._root, Instance._dialogRt);
            UIAnimationHelper.AttachButtonMotion(Instance._root);
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
        }

        private static readonly Color AccentCaramel = new Color(0.75f, 0.46f, 0.24f, 1f);
        private static readonly Color AccentRoseTea = new Color(0.76f, 0.43f, 0.50f, 1f);
        private static readonly Color AccentPlum = new Color(0.55f, 0.39f, 0.62f, 1f);
        private static readonly Color AccentSlateTeal = new Color(0.28f, 0.52f, 0.58f, 1f);
        private static readonly Color AccentHoneyGold = new Color(0.78f, 0.57f, 0.24f, 1f);

        private void BuildIfNeeded()
        {
            if (_root != null) return;
            Canvas canvas = UIModalBuilder.EnsureFullscreenMenuCanvas();
            var refs = UIModalBuilder.CreateScrollModal(
                canvas.transform,
                "SanctuaryHub_FullscreenRoot",
                LocalizationManager.Tr("hub.title", "ĐẠI SẢNH QUẢN QUÁN"),
                new Vector2(968f, 590f),
                out _,
                withScrollContent: false);

            _root = refs.root;
            _dialogRt = refs.dialog.GetComponent<RectTransform>();
            refs.closeButton.onClick.AddListener(Hide);

            GameObject body = new GameObject("HubBody");
            body.transform.SetParent(refs.dialog.transform, false);
            RectTransform bRt = body.AddComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(18f, 20f);
            bRt.offsetMax = new Vector2(-18f, -74f);

            // Top summary strip
            _summaryText = UIModalBuilder.CreateTMPText(body.transform, "SummaryStrip", "", 14f, UIDesignTokens.TextSecondary, TextAlignmentOptions.MidlineLeft);
            RectTransform sRt = _summaryText.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 1f);
            sRt.anchorMax = new Vector2(1f, 1f);
            sRt.pivot = new Vector2(0.5f, 1f);
            sRt.anchoredPosition = Vector2.zero;
            sRt.sizeDelta = new Vector2(-36f, 34f);

            // Clean 4-column grid of Sanctuary Cards (4*208 + 3*12 = 868px inside 932px body with 18px side padding)
            GameObject gridObj = new GameObject("SanctuaryGrid");
            gridObj.transform.SetParent(body.transform, false);
            RectTransform gRt = gridObj.AddComponent<RectTransform>();
            gRt.anchorMin = Vector2.zero;
            gRt.anchorMax = Vector2.one;
            gRt.offsetMin = new Vector2(0f, 0f);
            gRt.offsetMax = new Vector2(0f, -44f);

            GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(208f, 102f);
            grid.spacing = new Vector2(12f, 12f);
            grid.padding = new RectOffset(18, 18, 4, 4);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.childAlignment = TextAnchor.UpperCenter;

            AddCard(gridObj.transform, UIIconKind.Map, "5 Chi Nhánh & 25 Màn", "Mở rộng chuỗi trà quán từ Đầu Ngõ tới Vân Đỉnh Các", UIDesignTokens.Primary, () => { Hide(); UIManager.Instance?.OnOpenBranchSelectClicked(); });
            AddCard(gridObj.transform, UIIconKind.Gacha, "Miêu Duyên Chiêu Triệu", "Gieo quẻ hữu duyên chiêu mộ Linh Miêu & Đột phá 5 Sao", UIDesignTokens.AccentPurple, () => { Hide(); UIManager.Instance?.OnOpenGachaClicked(); });
            AddCard(gridObj.transform, UIIconKind.Coffee, "Thương Xá Quán Trà", "Mở thêm bàn mới, thức ăn & đón mèo cưng", UIDesignTokens.Secondary, () => { Hide(); UIManager.Instance?.OnToggleShopButtonClicked(); });
            AddCard(gridObj.transform, UIIconKind.Coffee, "Tinh Luyện Thực Đơn", "Nâng cấp 11 công thức món & 3 thiết bị quầy pha chế", AccentCaramel, () => { Hide(); UIManager.Instance?.OnOpenMenuUpgradeClicked(); });
            AddCard(gridObj.transform, UIIconKind.Heart, "Dưỡng Tâm Các", "Chăm sóc Thể Lực, Bồn Tắm Spa & Độ Hoan Hỉ", AccentRoseTea, () => { Hide(); UIManager.Instance?.OnOpenPlaygroundSpaClicked(); });
            AddCard(gridObj.transform, UIIconKind.Sanctuary, "Sổ Lưu Niệm & Tủ Đồ", "Xem tiểu sử đàn mèo & thay 16 phụ kiện 3D", AccentPlum, () => { Hide(); UIManager.Instance?.OnToggleCatAlbumButtonClicked(); });
            AddCard(gridObj.transform, UIIconKind.Sanctuary, "Miêu Thị Vệ", "Thuê nhân viên mèo tự động pha chế & dọn dẹp", UIDesignTokens.Neutral, () => { Hide(); UIManager.Instance?.OnToggleStaffShopButtonClicked(); });
            AddCard(gridObj.transform, UIIconKind.Friends, "Bằng Hữu & Hội Quán", "Mở phòng Co-op, thăm quán bạn bè, gửi quà & trò chuyện", AccentSlateTeal, () => { Hide(); UIManager.Instance?.OnOpenFriendsButtonClicked(); });
            AddCard(gridObj.transform, UIIconKind.Ticket, "Ủy Thác & Chiến Tích", "Nhiệm vụ ngày, 25 thử thách 3 sao & Rương Mèo", AccentHoneyGold, () => { Hide(); UIManager.Instance?.OnToggleDailyQuestButtonClicked(); });
            AddCard(gridObj.transform, UIIconKind.Ticket, "Điểm Danh Thất Nhật", "Nhận thưởng Kim Xu & Ngọc Trảo mỗi ngày", UIDesignTokens.Success, () => { Hide(); UIManager.Instance?.OnOpenDailyRewardClicked(); });
            AddCard(gridObj.transform, UIIconKind.Camera, "Bài Trí & Sắc Thái", "Tùy biến nội thất chi nhánh & tăng phúc lợi vĩnh viễn", UIDesignTokens.Warning, () => { Hide(); UIManager.Instance?.OnToggleDecorationShopButtonClicked(); });
            AddCard(gridObj.transform, UIIconKind.Settings, "Bảng Vàng & Thiết Lập", "Xếp hạng Quán Chủ, Lưu Đám Mây & Tùy chỉnh", UIDesignTokens.SurfaceElevated, () => { Hide(); UIManager.Instance?.OnOpenLeaderboardButtonClicked(); });
        }

        private static void AddCard(Transform parent, UIIconKind icon, string title, string desc, Color accent, System.Action onClick)
        {
            GameObject card = new GameObject("Card_" + title);
            card.transform.SetParent(parent, false);
            Image bg = card.AddComponent<Image>();
            bg.color = UIDesignTokens.SurfaceCard;
            UIArtPackGenerator.ApplyOrnateCard(bg);
            UIDesignTokens.ApplyBorder(card, UIDesignTokens.Border, 1.3f);

            Button btn = card.AddComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                SoundManager.Instance?.PlayClick();
                onClick?.Invoke();
            });
            if (card.GetComponent<UIButtonMotion>() == null) card.AddComponent<UIButtonMotion>();

            GameObject badge = new GameObject("IconBadge");
            badge.transform.SetParent(card.transform, false);
            RectTransform bRt = badge.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.5f);
            bRt.anchorMax = new Vector2(0f, 0.5f);
            bRt.pivot = new Vector2(0f, 0.5f);
            bRt.anchoredPosition = new Vector2(14f, 0f);
            bRt.sizeDelta = new Vector2(46f, 46f);
            Image bBg = badge.AddComponent<Image>();
            bBg.color = accent;
            UIRoundedSpriteHelper.ApplyRounded(bBg, 14);
            bBg.raycastTarget = false;

            GameObject icObj = new GameObject("Icon");
            icObj.transform.SetParent(badge.transform, false);
            RectTransform icRt = icObj.AddComponent<RectTransform>();
            icRt.anchorMin = new Vector2(0.18f, 0.18f);
            icRt.anchorMax = new Vector2(0.82f, 0.82f);
            icRt.sizeDelta = Vector2.zero;
            Image icImg = icObj.AddComponent<Image>();
            icImg.sprite = UIArtPackGenerator.GetIcon(icon);
            icImg.color = Color.white;
            icImg.raycastTarget = false;

            TextMeshProUGUI tTxt = UIModalBuilder.CreateTMPText(card.transform, "Title", title, 14f, UIDesignTokens.TextGold, TextAlignmentOptions.TopLeft);
            RectTransform tRt = tTxt.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0.5f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.offsetMin = new Vector2(72f, 4f);
            tRt.offsetMax = new Vector2(-10f, -10f);

            TextMeshProUGUI dTxt = UIModalBuilder.CreateTMPText(card.transform, "Desc", desc, 13f, UIDesignTokens.TextSecondary, TextAlignmentOptions.TopLeft);
            dTxt.fontSize = 13f;
            RectTransform dRt = dTxt.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0f, 0f);
            dRt.anchorMax = new Vector2(1f, 0.54f);
            dRt.offsetMin = new Vector2(72f, 6f);
            dRt.offsetMax = new Vector2(-10f, 0f);
        }

        private void RefreshSummary()
        {
            if (_summaryText == null) return;
            float money = MoneyManager.Instance != null ? MoneyManager.Instance.CurrentMoney : 0f;
            int gems = GameManager.Instance != null ? GameManager.Instance.pawGems : 0;
            int lvl = LevelManager.Instance != null ? LevelManager.Instance.cafeLevel : 1;
            _summaryText.text = $"<color=#FFD966>Quán Chủ Cấp {lvl}</color>   •   Kim Xu: <color=#FFF7EE>{money:N0}</color>   •   Ngọc Trảo: <color=#8CE8B8>{gems}</color>   •   Phím tắt: [Tab] Đại Sảnh  |  [M] Hải Đồ";
        }
    }
}
