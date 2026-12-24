using CatCafe.Core;
using CatCafe.Localization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using CatCafe.Multiplayer;

namespace CatCafe.UI
{
    /// <summary>
    /// Giao diện bước vào game 2 tầng chuẩn Cozy Espresso Signature (Nâu Espresso kính mờ #1E1510E8 - Kem ấm #FFF7EE - Vàng Kim #FFD966):
    /// - Tầng 1: Thoáng >= 75% cảnh 3D quán cà phê nắng ấm (Logo + thẻ tên góc trên trái, 1 nút lớn VÀO QUÁN + 3 nút phụ Pill phía dưới).
    /// - Tầng 2: Popup Co-op bo tròn đồng bộ tuyệt đối với Thiết Lập & Bảng Vàng khi bấm "Chơi Cùng Bạn".
    /// </summary>
    public partial class OnlineLobbyUI : MonoSingleton<OnlineLobbyUI>
    {
        private static readonly Color ColorGlassSurface = new Color(0.118f, 0.082f, 0.063f, 0.91f); // #1E1510E8 Kính Espresso ấm
        private static Color ColorGlassCard => UIDesignTokens.SurfaceElevated;
        private static Color ColorGlassCardInner => UIDesignTokens.SurfaceCard;
        private static Color ColorInputSurface => UIDesignTokens.SurfaceInput;
        private static Color ColorTextCream => UIDesignTokens.TextPrimary;                          // #FFF7EE Kem ấm
        private static Color ColorTextMuted => UIDesignTokens.TextSecondary;                        // #D8C3AE Chữ phụ ấm
        private static Color ColorGoldAccent => UIDesignTokens.TextGold;                            // #FFD966 Vàng kim
        private static Color ColorSageCta => UIDesignTokens.Secondary;                              // #3E8E68 Xanh trà ấm
        private static Color ColorAmberCta => UIDesignTokens.Primary;                               // #E68A39 Hổ phách ấm
        private static Color ColorGoldBorder => UIDesignTokens.Border;                              // #D9A76066 Viền vàng mảnh

        private GameObject windowRoot;
        private GameObject coopPopupRoot;
        private GameObject advancedSectionRoot;
        private GameObject nameEditorRow;

        private TextMeshProUGUI profileBadgeText;
        private TextMeshProUGUI authStatusText;
        private TextMeshProUGUI lobbyStatusText;
        private TMP_InputField playerNameInput;
        private TMP_InputField joinCodeInput;

        private Button enterCafeBtn;
        private Button hostOnlineBtn;
        private Button quickJoinBtn;
        private Button joinByCodeBtn;
        private Button lanHostBtn;

        private bool authStarted;
        private bool advancedExpanded;

        protected override void OnSingletonAwake() { }

        private void OnEnable()
        {
            if (OnlineSessionManager.Instance != null)
            {
                OnlineSessionManager.Instance.OnOnlineStateChanged += RefreshStatus;
            }
        }

        private void OnDisable()
        {
            if (OnlineSessionManager.Instance != null)
            {
                OnlineSessionManager.Instance.OnOnlineStateChanged -= RefreshStatus;
            }
        }

        public static void Show()
        {
            if (Instance == null)
            {
                Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
                GameObject obj = new GameObject("OnlineLobby_UI_System");
                obj.transform.SetParent(canvas.transform, false);
                Instance = obj.AddComponent<OnlineLobbyUI>();
            }
            Instance.OpenLobby();
        }

        public void OpenLobby()
        {
            BuildUIIfNeeded();
            if (windowRoot != null) windowRoot.SetActive(true);
            if (coopPopupRoot != null) coopPopupRoot.SetActive(false);

            // Ẩn lớp phủ loading cũ để lộ trọn vẹn sân khấu 3D nắng ấm
            GameObject loadingRoot = GameObject.Find("Loading_Menu_Root");
            if (loadingRoot != null) loadingRoot.SetActive(false);

            RefreshStatus();
            if (!authStarted)
            {
                authStarted = true;
                _ = ConnectOnlineIdentityAsync();
            }
        }

        private async System.Threading.Tasks.Task ConnectOnlineIdentityAsync()
        {
            if (OnlineSessionManager.Instance == null)
            {
                SetTechStatus("Chưa khởi tạo Network_System trong Sảnh Chính.");
                return;
            }

            SetTechStatus("Đang kết nối máy chủ Từ Xa (Thiên Đài Xác Thực)...");
            bool ok = await OnlineSessionManager.Instance.EnsureServicesSignedInAsync();
            if (this == null) return;

            if (ok)
            {
                string uid = Unity.Services.Authentication.AuthenticationService.Instance != null
                    ? Unity.Services.Authentication.AuthenticationService.Instance.PlayerId
                    : "online_user";
                string shortId = uid.Length > 10 ? uid.Substring(0, 10) : uid;
                SetTechStatus($"Đã kết nối Từ Xa • Danh Hiệu: {shortId} • Giao thức: Đường Truyền Mầu Nhiệm");

                if (FirebaseManager.Instance != null && FirebaseManager.Instance.CanUseCloudRest && SaveManager.Instance != null)
                {
                    SaveManager.Instance.SyncWithCloud();
                }
            }
            else
            {
                SetTechStatus("Thiên Đài Vân Khố chưa sẵn sàng. Bạn vẫn có thể vào quán hoặc mở Nội Mạng trong Kết nối nâng cao.");
            }
        }

        private void SetTechStatus(string msg)
        {
            if (authStatusText != null) authStatusText.text = msg;
        }

        private void BuildUIIfNeeded()
        {
            if (windowRoot != null) return;

            Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
            windowRoot = new GameObject("MainMenu_Cozy2026_Tier1");
            windowRoot.transform.SetParent(canvas.transform, false);
            RectTransform rootRt = windowRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.sizeDelta = Vector2.zero;

            BuildTier1Welcome(windowRoot.transform);
            BuildTier2CoopPopup(canvas.transform);
        }

        // ============================================================
        // TẦNG 1: MÀN HÌNH CHÀO THOÁNG 75%+ CẢNH 3D NẮNG ẤM
        // ============================================================
        private void BuildTier1Welcome(Transform parent)
        {
            // 1. Góc trên trái: Logo tinh gọn + Thẻ tên Pill (bấm để sửa tên nhanh)
            GameObject topLeft = new GameObject("TopLeft_BrandAndProfile");
            topLeft.transform.SetParent(parent, false);
            RectTransform tlRt = topLeft.AddComponent<RectTransform>();
            tlRt.anchorMin = new Vector2(0f, 1f);
            tlRt.anchorMax = new Vector2(0f, 1f);
            tlRt.pivot = new Vector2(0f, 1f);
            tlRt.anchoredPosition = new Vector2(36f, -28f);
            tlRt.sizeDelta = new Vector2(460f, 150f);

            // Brand Pill Badge (Warm Espresso Glass + Gold Title)
            GameObject brandCard = CreateRoundedCard(topLeft.transform, "BrandBadge", new Vector2(390f, 76f), ColorGlassSurface, 26);
            RectTransform bcRt = brandCard.GetComponent<RectTransform>();
            bcRt.anchorMin = new Vector2(0f, 1f);
            bcRt.anchorMax = new Vector2(0f, 1f);
            bcRt.pivot = new Vector2(0f, 1f);
            bcRt.anchoredPosition = Vector2.zero;

            TextMeshProUGUI titleTxt = UIModalBuilder.CreateText(brandCard.transform, "BrandTitle", LocalizationManager.Tr("app.title", "TIỂU QUÁN MIÊU TRÀ"), UIDesignTokens.FontTitle, ColorGoldAccent, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            titleTxt.rectTransform.anchorMax = Vector2.one;
            titleTxt.rectTransform.offsetMin = new Vector2(22f, 0f);
            titleTxt.rectTransform.offsetMax = new Vector2(-18f, -4f);

            TextMeshProUGUI subTxt = UIModalBuilder.CreateText(brandCard.transform, "BrandSub", LocalizationManager.Tr("app.subtitle", "Mở Quán Mèo Trong Mơ"), UIDesignTokens.FontCaption, ColorTextMuted, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            subTxt.rectTransform.anchorMin = Vector2.zero;
            subTxt.rectTransform.anchorMax = new Vector2(1f, 0.48f);
            subTxt.rectTransform.offsetMin = new Vector2(22f, 4f);
            subTxt.rectTransform.offsetMax = new Vector2(-18f, 0f);

            // Compact Profile Name Pill
            string currentName = PlayerPrefs.GetString(GameConstants.Prefs.PlayerName, "Chủ Quán Mèo");
            Button profilePill = CreatePillButton(topLeft.transform, "ProfilePillBtn", $"Chủ quán: {currentName}", ColorGlassSurface, ColorTextCream, new Vector2(270f, 42f), UIDesignTokens.FontBody);
            RectTransform ppRt = profilePill.GetComponent<RectTransform>();
            ppRt.anchorMin = new Vector2(0f, 1f);
            ppRt.anchorMax = new Vector2(0f, 1f);
            ppRt.pivot = new Vector2(0f, 1f);
            ppRt.anchoredPosition = new Vector2(0f, -86f);
            profileBadgeText = profilePill.GetComponentInChildren<TextMeshProUGUI>();
            profilePill.onClick.AddListener(() =>
            {
                if (nameEditorRow != null) nameEditorRow.SetActive(!nameEditorRow.activeSelf);
            });

            // Inline Name Editor (ẩn mặc định, hiện khi bấm vào thẻ tên)
            nameEditorRow = CreateRoundedCard(topLeft.transform, "InlineNameEditor", new Vector2(360f, 48f), ColorGlassSurface, 24);
            RectTransform neRt = nameEditorRow.GetComponent<RectTransform>();
            neRt.anchorMin = new Vector2(0f, 1f);
            neRt.anchorMax = new Vector2(0f, 1f);
            neRt.pivot = new Vector2(0f, 1f);
            neRt.anchoredPosition = new Vector2(0f, -136f);

            playerNameInput = CreateRoundedInput(nameEditorRow.transform, "PlayerNameInput", currentName, "Nhập tên chủ quán...", new Vector2(246f, 36f));
            RectTransform pnRt = playerNameInput.GetComponent<RectTransform>();
            pnRt.anchorMin = new Vector2(0f, 0.5f);
            pnRt.anchorMax = new Vector2(0f, 0.5f);
            pnRt.pivot = new Vector2(0f, 0.5f);
            pnRt.anchoredPosition = new Vector2(8f, 0f);

            Button saveNameBtn = CreatePillButton(nameEditorRow.transform, "SaveNameBtn", "Lưu", ColorSageCta, ColorTextCream, new Vector2(88f, 36f), UIDesignTokens.FontBody);
            RectTransform snRt = saveNameBtn.GetComponent<RectTransform>();
            snRt.anchorMin = new Vector2(1f, 0.5f);
            snRt.anchorMax = new Vector2(1f, 0.5f);
            snRt.pivot = new Vector2(1f, 0.5f);
            snRt.anchoredPosition = new Vector2(-8f, 0f);
            saveNameBtn.onClick.AddListener(SavePlayerName);
            nameEditorRow.SetActive(false);

            // 2. Phía dưới cùng: 1 nút chính lớn VÀO QUÁN + 3 nút phụ bo tròn Pill
            GameObject bottomDock = new GameObject("Bottom_WelcomeDock");
            bottomDock.transform.SetParent(parent, false);
            RectTransform bdRt = bottomDock.AddComponent<RectTransform>();
            bdRt.anchorMin = new Vector2(0.5f, 0f);
            bdRt.anchorMax = new Vector2(0.5f, 0f);
            bdRt.pivot = new Vector2(0.5f, 0f);
            bdRt.anchoredPosition = new Vector2(0f, 32f);
            bdRt.sizeDelta = new Vector2(720f, 134f);

            // Primary CTA Pill: VÀO QUÁN (Hổ phách ấm #E68A39)
            enterCafeBtn = CreatePillButton(bottomDock.transform, "Btn_EnterCafe", "VÀO QUÁN", ColorAmberCta, ColorTextCream, new Vector2(310f, 62f), UIDesignTokens.FontTitle);
            RectTransform ecRt = enterCafeBtn.GetComponent<RectTransform>();
            ecRt.anchorMin = new Vector2(0.5f, 1f);
            ecRt.anchorMax = new Vector2(0.5f, 1f);
            ecRt.pivot = new Vector2(0.5f, 1f);
            ecRt.anchoredPosition = Vector2.zero;
            enterCafeBtn.onClick.AddListener(OnEnterCafeDirectly);

            // Secondary Row: 3 Pill Buttons (Chơi Cùng Bạn, Bảng Xếp Hạng, Cài Đặt)
            GameObject subRow = new GameObject("Secondary_PillRow");
            subRow.transform.SetParent(bottomDock.transform, false);
            RectTransform srRt = subRow.AddComponent<RectTransform>();
            srRt.anchorMin = new Vector2(0.5f, 0f);
            srRt.anchorMax = new Vector2(0.5f, 0f);
            srRt.pivot = new Vector2(0.5f, 0f);
            srRt.anchoredPosition = Vector2.zero;
            srRt.sizeDelta = new Vector2(680f, 52f);

            HorizontalLayoutGroup hlg = subRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            Button coopBtn = CreatePillButton(subRow.transform, "Btn_CoopFriends", "Chơi Cùng Bạn", ColorGlassSurface, ColorTextCream, new Vector2(210f, 50f), UIDesignTokens.FontHeading);
            coopBtn.onClick.AddListener(OpenCoopPopup);

            Button lbBtn = CreatePillButton(subRow.transform, "Btn_Leaderboard", "Bảng Vàng Danh Tiếng", ColorGlassSurface, ColorTextCream, new Vector2(210f, 50f), UIDesignTokens.FontHeading);
            lbBtn.onClick.AddListener(() =>
            {
                LeaderboardUI lb = FindFirstObjectByType<LeaderboardUI>();
                if (lb != null) lb.OpenLeaderboard();
            });

            Button setBtn = CreatePillButton(subRow.transform, "Btn_Settings", "Thiết Lập Thiên Cơ", ColorGlassSurface, ColorTextCream, new Vector2(210f, 50f), UIDesignTokens.FontHeading);
            setBtn.onClick.AddListener(() => SettingsUI.Show());
        }

        // ============================================================
        // TẦNG 2: POPUP CO-OP BO TRÒN COZY ESPRESSO (#1E1510E8)
        // ============================================================
        private void BuildTier2CoopPopup(Transform canvasParent)
        {
            coopPopupRoot = new GameObject("MainMenu_CoopPopup_Tier2");
            coopPopupRoot.transform.SetParent(canvasParent, false);
            RectTransform pRt = coopPopupRoot.AddComponent<RectTransform>();
            pRt.anchorMin = Vector2.zero;
            pRt.anchorMax = Vector2.one;
            pRt.sizeDelta = Vector2.zero;

            Image dim = coopPopupRoot.AddComponent<Image>();
            dim.color = UIDesignTokens.Backdrop;

            GameObject dialog = CreateRoundedCard(coopPopupRoot.transform, "Center_Dialog", new Vector2(820f, 640f), ColorGlassSurface, 28);
            RectTransform dRt = dialog.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.5f, 0.5f);
            dRt.anchorMax = new Vector2(0.5f, 0.5f);
            dRt.pivot = new Vector2(0.5f, 0.5f);
            dRt.anchoredPosition = Vector2.zero;

            // Header
            TextMeshProUGUI title = UIModalBuilder.CreateText(dialog.transform, "PopupTitle", "CHƠI CÙNG BẠN BÈ", UIDesignTokens.FontTitle, ColorGoldAccent, FontStyles.Bold, TextAlignmentOptions.Center);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            title.rectTransform.sizeDelta = new Vector2(-120f, 44f);

            Button closeBtn = CreatePillButton(dialog.transform, "CloseCoopBtn", "X", UIDesignTokens.Danger, ColorTextCream, new Vector2(42f, 42f), UIDesignTokens.FontHeading);
            RectTransform cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(1f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(1f, 1f);
            cRt.anchoredPosition = new Vector2(-20f, -18f);
            closeBtn.onClick.AddListener(CloseCoopPopup);

            // 2 Large Action Cards (Mở Quán Đón Bạn / Ghé Quán Ngẫu Nhiên)
            GameObject cardsRow = new GameObject("CoopCardsRow");
            cardsRow.transform.SetParent(dialog.transform, false);
            RectTransform crRt = cardsRow.AddComponent<RectTransform>();
            crRt.anchorMin = new Vector2(0f, 1f);
            crRt.anchorMax = new Vector2(1f, 1f);
            crRt.pivot = new Vector2(0.5f, 1f);
            crRt.anchoredPosition = new Vector2(0f, -84f);
            crRt.sizeDelta = new Vector2(-64f, 168f);

            HorizontalLayoutGroup chlg = cardsRow.AddComponent<HorizontalLayoutGroup>();
            chlg.spacing = 20f;
            chlg.childControlWidth = true;
            chlg.childControlHeight = true;
            chlg.childForceExpandWidth = true;
            chlg.childForceExpandHeight = true;

            hostOnlineBtn = BuildFeatureCard(cardsRow.transform, "Card_Host", "Khai Quán Đón Bạn", "Tạo phòng 2-4 người cùng pha chế & chăm mèo", "Mở Phòng", ColorSageCta);
            hostOnlineBtn.onClick.AddListener(OnHostOnline);

            quickJoinBtn = BuildFeatureCard(cardsRow.transform, "Card_QuickJoin", "Du Ngoạn Hữu Duyên", "Tự động ghép vào quán đang mở cửa", "Ghé Ngay", ColorAmberCta);
            quickJoinBtn.onClick.AddListener(OnQuickJoinOnline);

            // 6-Character Room Code Bar
            GameObject codeCard = CreateRoundedCard(dialog.transform, "RoomCodeBar", new Vector2(716f, 64f), ColorGlassCard, 24);
            RectTransform ccRt = codeCard.GetComponent<RectTransform>();
            ccRt.anchorMin = new Vector2(0.5f, 1f);
            ccRt.anchorMax = new Vector2(0.5f, 1f);
            ccRt.pivot = new Vector2(0.5f, 1f);
            ccRt.anchoredPosition = new Vector2(0f, -270f);

            joinCodeInput = CreateRoundedInput(codeCard.transform, "JoinCodeInput", "", "Nhập mã phòng 6 ký tự (VD: ABCDEF)...", new Vector2(490f, 44f));
            joinCodeInput.characterLimit = 6;
            RectTransform jcRt = joinCodeInput.GetComponent<RectTransform>();
            jcRt.anchorMin = new Vector2(0f, 0.5f);
            jcRt.anchorMax = new Vector2(0f, 0.5f);
            jcRt.pivot = new Vector2(0f, 0.5f);
            jcRt.anchoredPosition = new Vector2(14f, 0f);

            joinByCodeBtn = CreatePillButton(codeCard.transform, "JoinCodeBtn", "Vào Phòng", ColorAmberCta, ColorTextCream, new Vector2(180f, 44f), UIDesignTokens.FontBody);
            RectTransform jbRt = joinByCodeBtn.GetComponent<RectTransform>();
            jbRt.anchorMin = new Vector2(1f, 0.5f);
            jbRt.anchorMax = new Vector2(1f, 0.5f);
            jbRt.pivot = new Vector2(1f, 0.5f);
            jbRt.anchoredPosition = new Vector2(-14f, 0f);
            joinByCodeBtn.onClick.AddListener(OnJoinByCode);

            // Friendly Status line
            lobbyStatusText = UIModalBuilder.CreateText(dialog.transform, "LobbyStatusTxt", LocalizationManager.Tr("lobby_ready_status", "Sẵn sàng kết nối cùng bằng hữu"), UIDesignTokens.FontBody, ColorTextMuted, FontStyles.Normal, TextAlignmentOptions.Center);
            lobbyStatusText.rectTransform.anchorMin = new Vector2(0f, 1f);
            lobbyStatusText.rectTransform.anchorMax = new Vector2(1f, 1f);
            lobbyStatusText.rectTransform.pivot = new Vector2(0.5f, 1f);
            lobbyStatusText.rectTransform.anchoredPosition = new Vector2(0f, -342f);
            lobbyStatusText.rectTransform.sizeDelta = new Vector2(-64f, 26f);

            // Danh sách Các Quán Đang Mở Cửa (Firebase RTDB Public Rooms)
            BuildPublicRoomsSection(dialog.transform);

            // Collapsible "Kết nối nâng cao" (giấu LAN IP / Host LAN / Player ID / WebSocket)
            Button advToggleBtn = CreatePillButton(dialog.transform, "AdvancedToggleBtn", LocalizationManager.Tr("lobby_advanced_collapsed", "Kết nối nâng cao v"), ColorGlassCard, ColorTextMuted, new Vector2(220f, 34f), UIDesignTokens.FontCaption);
            RectTransform atRt = advToggleBtn.GetComponent<RectTransform>();
            atRt.anchorMin = new Vector2(0.5f, 0f);
            atRt.anchorMax = new Vector2(0.5f, 0f);
            atRt.pivot = new Vector2(0.5f, 0f);
            atRt.anchoredPosition = new Vector2(0f, 14f);
            advToggleBtn.onClick.AddListener(() =>
            {
                advancedExpanded = !advancedExpanded;
                if (advancedSectionRoot != null) advancedSectionRoot.SetActive(advancedExpanded);
                if (publicRoomsSectionRoot != null) publicRoomsSectionRoot.SetActive(!advancedExpanded);
                TextMeshProUGUI lbl = advToggleBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl != null) lbl.text = advancedExpanded ? "Kết nối nâng cao ^" : "Kết nối nâng cao v";
            });

            advancedSectionRoot = CreateRoundedCard(dialog.transform, "AdvancedNetworkSection", new Vector2(756f, 128f), ColorGlassCard, 18);
            RectTransform advRt = advancedSectionRoot.GetComponent<RectTransform>();
            advRt.anchorMin = new Vector2(0.5f, 0f);
            advRt.anchorMax = new Vector2(0.5f, 0f);
            advRt.pivot = new Vector2(0.5f, 0f);
            advRt.anchoredPosition = new Vector2(0f, 58f);

            authStatusText = UIModalBuilder.CreateText(advancedSectionRoot.transform, "TechStatusTxt", "Đang kiểm tra kết nối Từ Xa...", UIDesignTokens.FontCaption, ColorTextMuted, FontStyles.Normal, TextAlignmentOptions.Center);
            authStatusText.rectTransform.anchorMin = new Vector2(0f, 0.58f);
            authStatusText.rectTransform.anchorMax = new Vector2(1f, 1f);
            authStatusText.rectTransform.offsetMin = new Vector2(12f, 0f);
            authStatusText.rectTransform.offsetMax = new Vector2(-12f, -4f);

            GameObject advRow = new GameObject("AdvButtonsRow");
            advRow.transform.SetParent(advancedSectionRoot.transform, false);
            RectTransform arRt = advRow.AddComponent<RectTransform>();
            arRt.anchorMin = new Vector2(0f, 0f);
            arRt.anchorMax = new Vector2(1f, 0.56f);
            arRt.offsetMin = new Vector2(14f, 8f);
            arRt.offsetMax = new Vector2(-14f, -4f);

            HorizontalLayoutGroup ahlg = advRow.AddComponent<HorizontalLayoutGroup>();
            ahlg.spacing = 12f;
            ahlg.childControlWidth = true;
            ahlg.childControlHeight = true;
            ahlg.childForceExpandWidth = true;
            ahlg.childForceExpandHeight = true;

            lanHostBtn = CreatePillButton(advRow.transform, "HostLanBtn", "Khai Quán Nội Mạng", ColorAmberCta, ColorTextCream, new Vector2(160f, 36f), UIDesignTokens.FontCaption);
            lanHostBtn.onClick.AddListener(OnHostLan);

            Button lanOptBtn = CreatePillButton(advRow.transform, "LanIpBtn", "Đường Dẫn Nội Mạng", UIDesignTokens.Neutral, ColorTextCream, new Vector2(180f, 36f), UIDesignTokens.FontCaption);
            lanOptBtn.onClick.AddListener(() => OnlineCoopUI.Show());

            Button retryBtn = CreatePillButton(advRow.transform, "RetryAuthBtn", "Kết Nối Lại", ColorSageCta, ColorTextCream, new Vector2(160f, 36f), UIDesignTokens.FontCaption);
            retryBtn.onClick.AddListener(() => { _ = ConnectOnlineIdentityAsync(); });

            advancedSectionRoot.SetActive(false);
            UIWindowAnimator.AttachTo(coopPopupRoot, CloseCoopPopup, true);
            coopPopupRoot.SetActive(false);
        }

        private Button BuildFeatureCard(Transform parent, string name, string title, string subtitle, string ctaLabel, Color ctaColor)
        {
            GameObject card = CreateRoundedCard(parent, name, new Vector2(340f, 164f), ColorGlassCard, 24);

            TextMeshProUGUI t = UIModalBuilder.CreateText(card.transform, "Title", title, UIDesignTokens.FontHeading, ColorGoldAccent, FontStyles.Bold, TextAlignmentOptions.Center);
            t.rectTransform.anchorMin = new Vector2(0f, 0.68f);
            t.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            t.rectTransform.offsetMin = new Vector2(14f, 0f);
            t.rectTransform.offsetMax = new Vector2(-14f, 0f);

            TextMeshProUGUI s = UIModalBuilder.CreateText(card.transform, "Sub", subtitle, UIDesignTokens.FontCaption, ColorTextMuted, FontStyles.Normal, TextAlignmentOptions.Center);
            s.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            s.rectTransform.anchorMax = new Vector2(1f, 0.68f);
            s.rectTransform.offsetMin = new Vector2(16f, 0f);
            s.rectTransform.offsetMax = new Vector2(-16f, 0f);

            Button btn = CreatePillButton(card.transform, name + "_Btn", ctaLabel, ctaColor, ColorTextCream, new Vector2(210f, 44f), UIDesignTokens.FontBody);
            RectTransform bRt = btn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0f);
            bRt.anchorMax = new Vector2(0.5f, 0f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.anchoredPosition = new Vector2(0f, 14f);
            return btn;
        }

    }
}
