using CatCafe.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using CatCafe.Multiplayer;

namespace CatCafe.UI
{
    /// <summary>
    /// Giao diện bước vào game 2 tầng chuẩn Cozy 3D 2026 (Kem Sữa #FFF8F0 - Nâu Espresso #4A3525 - Xanh Matcha #58A57C):
    /// - Tầng 1: Thoáng >= 75% cảnh 3D quán cà phê nắng ấm (Logo + thẻ tên góc trên trái, 1 nút lớn VÀO QUÁN + 3 nút phụ Pill phía dưới).
    /// - Tầng 2: Popup Co-op bo tròn khi bấm "Chơi Cùng Bạn" (2 thẻ lớn Mở Quán / Ghé Quán, mã phòng 6 ký tự, mục thu gọn "Kết nối nâng cao").
    /// </summary>
    public class OnlineLobbyUI : MonoSingleton<OnlineLobbyUI>
    {
        private static readonly Color ColorCream = new Color(1.00f, 0.973f, 0.941f, 0.96f);       // #FFF8F0 Kem Sữa
        private static readonly Color ColorCreamCard = new Color(0.96f, 0.925f, 0.878f, 0.98f);   // Thẻ Kem ấm
        private static readonly Color ColorEspresso = new Color(0.290f, 0.208f, 0.145f, 1f);      // #4A3525 Nâu Espresso
        private static readonly Color ColorEspressoSoft = new Color(0.45f, 0.34f, 0.26f, 1f);     // Chữ phụ ấm
        private static readonly Color ColorMatcha = new Color(0.345f, 0.647f, 0.486f, 1f);        // #58A57C Xanh Matcha
        private static readonly Color ColorCaramel = new Color(0.902f, 0.541f, 0.224f, 1f);       // #E68A39 Caramel ấm
        private static readonly Color ColorSoftBorder = new Color(0.84f, 0.76f, 0.67f, 0.85f);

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
                SetTechStatus("Chưa khởi tạo Network_System trong MainMenu.");
                return;
            }

            SetTechStatus("Đang kết nối máy chủ Online (UGS Authentication & Relay)...");
            bool ok = await OnlineSessionManager.Instance.EnsureServicesSignedInAsync();
            if (this == null) return;

            if (ok)
            {
                string uid = Unity.Services.Authentication.AuthenticationService.Instance != null
                    ? Unity.Services.Authentication.AuthenticationService.Instance.PlayerId
                    : "online_user";
                string shortId = uid.Length > 10 ? uid.Substring(0, 10) : uid;
                SetTechStatus($"Đã kết nối Online • Danh Hiệu: {shortId} • Giao thức: Đường Truyền Mầu Nhiệm");

                if (FirebaseManager.Instance != null && FirebaseManager.Instance.CanUseCloudRest && SaveManager.Instance != null)
                {
                    SaveManager.Instance.SyncWithCloud();
                }
            }
            else
            {
                SetTechStatus("UGS Cloud chưa sẵn sàng. Bạn vẫn có thể vào quán hoặc mở LAN trong Kết nối nâng cao.");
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

            // Brand Pill Badge
            GameObject brandCard = CreateRoundedCard(topLeft.transform, "BrandBadge", new Vector2(390f, 76f), ColorCream, 26);
            RectTransform bcRt = brandCard.GetComponent<RectTransform>();
            bcRt.anchorMin = new Vector2(0f, 1f);
            bcRt.anchorMax = new Vector2(0f, 1f);
            bcRt.pivot = new Vector2(0f, 1f);
            bcRt.anchoredPosition = Vector2.zero;

            TextMeshProUGUI titleTxt = UIModalBuilder.CreateText(brandCard.transform, "BrandTitle", "CAT CAFE SIMULATOR", UIDesignTokens.FontTitle, ColorEspresso, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            titleTxt.rectTransform.anchorMax = Vector2.one;
            titleTxt.rectTransform.offsetMin = new Vector2(22f, 0f);
            titleTxt.rectTransform.offsetMax = new Vector2(-18f, -4f);

            TextMeshProUGUI subTxt = UIModalBuilder.CreateText(brandCard.transform, "BrandSub", "Mở Quán Mèo Trong Mơ", UIDesignTokens.FontBody, ColorEspressoSoft, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            subTxt.rectTransform.anchorMin = Vector2.zero;
            subTxt.rectTransform.anchorMax = new Vector2(1f, 0.48f);
            subTxt.rectTransform.offsetMin = new Vector2(22f, 4f);
            subTxt.rectTransform.offsetMax = new Vector2(-18f, 0f);

            // Compact Profile Name Pill
            string currentName = PlayerPrefs.GetString(GameConstants.Prefs.PlayerName, "Chủ Quán Mèo");
            Button profilePill = CreatePillButton(topLeft.transform, "ProfilePillBtn", $"Chủ quán: {currentName}", ColorCream, ColorEspresso, new Vector2(270f, 42f), UIDesignTokens.FontBody);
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
            nameEditorRow = CreateRoundedCard(topLeft.transform, "InlineNameEditor", new Vector2(360f, 48f), ColorCream, 24);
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

            Button saveNameBtn = CreatePillButton(nameEditorRow.transform, "SaveNameBtn", "Lưu", ColorMatcha, Color.white, new Vector2(88f, 36f), UIDesignTokens.FontBody);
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

            // Primary CTA Pill: VÀO QUÁN (Xanh Matcha #58A57C)
            enterCafeBtn = CreatePillButton(bottomDock.transform, "Btn_EnterCafe", "VÀO QUÁN", ColorMatcha, Color.white, new Vector2(310f, 62f), UIDesignTokens.FontTitle);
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

            Button coopBtn = CreatePillButton(subRow.transform, "Btn_CoopFriends", "Chơi Cùng Bạn", ColorCream, ColorEspresso, new Vector2(210f, 50f), UIDesignTokens.FontHeading);
            coopBtn.onClick.AddListener(OpenCoopPopup);

            Button lbBtn = CreatePillButton(subRow.transform, "Btn_Leaderboard", "Bảng Vàng Danh Tiếng", ColorCream, ColorEspresso, new Vector2(210f, 50f), UIDesignTokens.FontHeading);
            lbBtn.onClick.AddListener(() =>
            {
                LeaderboardUI lb = FindFirstObjectByType<LeaderboardUI>();
                if (lb != null) lb.OpenLeaderboard();
            });

            Button setBtn = CreatePillButton(subRow.transform, "Btn_Settings", "Thiết Lập Thiên Cơ", ColorCream, ColorEspresso, new Vector2(210f, 50f), UIDesignTokens.FontHeading);
            setBtn.onClick.AddListener(() => SettingsUI.Show());
        }

        // ============================================================
        // TẦNG 2: POPUP CO-OP BO TRÒN KEM SỮA (#FFF8F0)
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
            dim.color = new Color(0.14f, 0.09f, 0.06f, 0.52f);

            GameObject dialog = CreateRoundedCard(coopPopupRoot.transform, "Center_Dialog", new Vector2(780f, 540f), ColorCream, 28);
            RectTransform dRt = dialog.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.5f, 0.5f);
            dRt.anchorMax = new Vector2(0.5f, 0.5f);
            dRt.pivot = new Vector2(0.5f, 0.5f);
            dRt.anchoredPosition = Vector2.zero;

            // Header
            TextMeshProUGUI title = UIModalBuilder.CreateText(dialog.transform, "PopupTitle", "CHƠI CÙNG BẠN BÈ", UIDesignTokens.FontTitle, ColorEspresso, FontStyles.Bold, TextAlignmentOptions.Center);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            title.rectTransform.sizeDelta = new Vector2(-120f, 44f);

            Button closeBtn = CreatePillButton(dialog.transform, "CloseCoopBtn", "X", ColorEspresso, ColorCream, new Vector2(42f, 42f), UIDesignTokens.FontHeading);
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

            hostOnlineBtn = BuildFeatureCard(cardsRow.transform, "Card_Host", "Khai Quán Đón Bạn", "Tạo phòng 2-4 người cùng pha chế & chăm mèo", "Mở Phòng", ColorMatcha);
            hostOnlineBtn.onClick.AddListener(OnHostOnline);

            quickJoinBtn = BuildFeatureCard(cardsRow.transform, "Card_QuickJoin", "Du Ngoạn Hữu Duyên", "Tự động ghép vào quán đang mở cửa", "Ghé Ngay", ColorCaramel);
            quickJoinBtn.onClick.AddListener(OnQuickJoinOnline);

            // 6-Character Room Code Bar
            GameObject codeCard = CreateRoundedCard(dialog.transform, "RoomCodeBar", new Vector2(716f, 64f), ColorCreamCard, 24);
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

            joinByCodeBtn = CreatePillButton(codeCard.transform, "JoinCodeBtn", "Vào Phòng", ColorEspresso, ColorCream, new Vector2(180f, 44f), UIDesignTokens.FontBody);
            RectTransform jbRt = joinByCodeBtn.GetComponent<RectTransform>();
            jbRt.anchorMin = new Vector2(1f, 0.5f);
            jbRt.anchorMax = new Vector2(1f, 0.5f);
            jbRt.pivot = new Vector2(1f, 0.5f);
            jbRt.anchoredPosition = new Vector2(-14f, 0f);
            joinByCodeBtn.onClick.AddListener(OnJoinByCode);

            // Friendly Status line
            lobbyStatusText = UIModalBuilder.CreateText(dialog.transform, "LobbyStatusTxt", "Sẵn sàng kết nối cùng bạn bè", UIDesignTokens.FontBody, ColorEspressoSoft, FontStyles.Normal, TextAlignmentOptions.Center);
            lobbyStatusText.rectTransform.anchorMin = new Vector2(0f, 1f);
            lobbyStatusText.rectTransform.anchorMax = new Vector2(1f, 1f);
            lobbyStatusText.rectTransform.pivot = new Vector2(0.5f, 1f);
            lobbyStatusText.rectTransform.anchoredPosition = new Vector2(0f, -346f);
            lobbyStatusText.rectTransform.sizeDelta = new Vector2(-64f, 30f);

            // Collapsible "Kết nối nâng cao" (giấu LAN IP / Host LAN / Player ID / WebSocket)
            Button advToggleBtn = CreatePillButton(dialog.transform, "AdvancedToggleBtn", "Kết nối nâng cao v", ColorCreamCard, ColorEspressoSoft, new Vector2(220f, 36f), UIDesignTokens.FontCaption);
            RectTransform atRt = advToggleBtn.GetComponent<RectTransform>();
            atRt.anchorMin = new Vector2(0.5f, 1f);
            atRt.anchorMax = new Vector2(0.5f, 1f);
            atRt.pivot = new Vector2(0.5f, 1f);
            atRt.anchoredPosition = new Vector2(0f, -384f);
            advToggleBtn.onClick.AddListener(() =>
            {
                advancedExpanded = !advancedExpanded;
                if (advancedSectionRoot != null) advancedSectionRoot.SetActive(advancedExpanded);
                TextMeshProUGUI lbl = advToggleBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl != null) lbl.text = advancedExpanded ? "Kết nối nâng cao ^" : "Kết nối nâng cao v";
            });

            advancedSectionRoot = CreateRoundedCard(dialog.transform, "AdvancedNetworkSection", new Vector2(716f, 94f), ColorCreamCard, 18);
            RectTransform advRt = advancedSectionRoot.GetComponent<RectTransform>();
            advRt.anchorMin = new Vector2(0.5f, 0f);
            advRt.anchorMax = new Vector2(0.5f, 0f);
            advRt.pivot = new Vector2(0.5f, 0f);
            advRt.anchoredPosition = new Vector2(0f, 20f);

            authStatusText = UIModalBuilder.CreateText(advancedSectionRoot.transform, "TechStatusTxt", "Đang kiểm tra kết nối Online...", UIDesignTokens.FontCaption, ColorEspressoSoft, FontStyles.Normal, TextAlignmentOptions.Center);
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

            lanHostBtn = CreatePillButton(advRow.transform, "HostLanBtn", "Khai Quán Nội Mạng", ColorCaramel, Color.white, new Vector2(160f, 36f), UIDesignTokens.FontCaption);
            lanHostBtn.onClick.AddListener(OnHostLan);

            Button lanOptBtn = CreatePillButton(advRow.transform, "LanIpBtn", "Đường Dẫn Nội Mạng", ColorEspresso, ColorCream, new Vector2(180f, 36f), UIDesignTokens.FontCaption);
            lanOptBtn.onClick.AddListener(() => OnlineCoopUI.Show());

            Button retryBtn = CreatePillButton(advRow.transform, "RetryAuthBtn", "Kết Nối Lại", ColorMatcha, Color.white, new Vector2(160f, 36f), UIDesignTokens.FontCaption);
            retryBtn.onClick.AddListener(() => { _ = ConnectOnlineIdentityAsync(); });

            advancedSectionRoot.SetActive(false);
            UIWindowAnimator.AttachTo(coopPopupRoot, CloseCoopPopup, true);
            coopPopupRoot.SetActive(false);
        }

        private Button BuildFeatureCard(Transform parent, string name, string title, string subtitle, string ctaLabel, Color ctaColor)
        {
            GameObject card = CreateRoundedCard(parent, name, new Vector2(340f, 164f), ColorCreamCard, 24);

            TextMeshProUGUI t = UIModalBuilder.CreateText(card.transform, "Title", title, UIDesignTokens.FontHeading, ColorEspresso, FontStyles.Bold, TextAlignmentOptions.Center);
            t.rectTransform.anchorMin = new Vector2(0f, 0.68f);
            t.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            t.rectTransform.offsetMin = new Vector2(14f, 0f);
            t.rectTransform.offsetMax = new Vector2(-14f, 0f);

            TextMeshProUGUI s = UIModalBuilder.CreateText(card.transform, "Sub", subtitle, UIDesignTokens.FontCaption, ColorEspressoSoft, FontStyles.Normal, TextAlignmentOptions.Center);
            s.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            s.rectTransform.anchorMax = new Vector2(1f, 0.68f);
            s.rectTransform.offsetMin = new Vector2(16f, 0f);
            s.rectTransform.offsetMax = new Vector2(-16f, 0f);

            Button btn = CreatePillButton(card.transform, name + "_Btn", ctaLabel, ctaColor, Color.white, new Vector2(210f, 44f), UIDesignTokens.FontBody);
            RectTransform bRt = btn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0f);
            bRt.anchorMax = new Vector2(0.5f, 0f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.anchoredPosition = new Vector2(0f, 14f);
            return btn;
        }

        private void OpenCoopPopup()
        {
            if (coopPopupRoot != null) UIAnimationHelper.ShowModal(this, coopPopupRoot, null, 0.2f, 0.94f);
            RefreshStatus();
        }

        private void CloseCoopPopup()
        {
            if (coopPopupRoot != null) UIAnimationHelper.HideModal(this, coopPopupRoot, null, 0.16f, 0.92f);
        }

        private void OnEnterCafeDirectly()
        {
            SavePlayerName();
            if (OnlineSessionManager.Instance != null)
            {
                _ = EnterOrHostAsync();
            }
            else
            {
                SceneManager.LoadScene(GameConstants.Scenes.CafeScene);
            }
        }

        private async System.Threading.Tasks.Task EnterOrHostAsync()
        {
            SetButtonsInteractable(false);
            bool hosted = await OnlineSessionManager.Instance.HostOnlineCafeAndEnterAsync("Tiệm Mèo Co-op", false);
            if (!hosted && this != null)
            {
                // Fallback mượt vào thẳng CafeScene nếu chưa kết nối mạng
                SceneManager.LoadScene(GameConstants.Scenes.CafeScene);
            }
        }

        private void SavePlayerName()
        {
            if (playerNameInput == null) return;
            string cleanName = string.IsNullOrWhiteSpace(playerNameInput.text) ? "Chủ Quán Mèo" : playerNameInput.text.Trim();
            PlayerPrefs.SetString(GameConstants.Prefs.PlayerName, cleanName);
            PlayerPrefs.Save();
            if (FirebaseManager.Instance != null) FirebaseManager.Instance.playerName = cleanName;
            if (profileBadgeText != null) profileBadgeText.text = $"Chủ quán: {cleanName}";
            if (nameEditorRow != null) nameEditorRow.SetActive(false);
            ToastManager.Instance?.ShowToast($"Đã lưu tên: {cleanName}", "");
        }

        private async void OnHostOnline()
        {
            if (OnlineSessionManager.Instance == null) return;
            SavePlayerName();
            SetButtonsInteractable(false);
            bool ok = await OnlineSessionManager.Instance.HostOnlineCafeAndEnterAsync("Tiệm Mèo Co-op", false);
            if (!ok && this != null) SetButtonsInteractable(true);
        }

        private async void OnQuickJoinOnline()
        {
            if (OnlineSessionManager.Instance == null) return;
            SavePlayerName();
            SetButtonsInteractable(false);
            bool ok = await OnlineSessionManager.Instance.QuickJoinAndEnterAsync();
            if (!ok && this != null) SetButtonsInteractable(true);
        }

        private async void OnJoinByCode()
        {
            if (OnlineSessionManager.Instance == null || joinCodeInput == null) return;
            string code = joinCodeInput.text.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(code))
            {
                if (lobbyStatusText != null) lobbyStatusText.text = "Vui lòng nhập mã phòng 6 ký tự của bạn bè!";
                return;
            }
            SavePlayerName();
            SetButtonsInteractable(false);
            bool ok = await OnlineSessionManager.Instance.JoinByCodeAndEnterAsync(code);
            if (!ok && this != null) SetButtonsInteractable(true);
        }

        private void OnHostLan()
        {
            if (OnlineSessionManager.Instance == null) return;
            SavePlayerName();
            SetButtonsInteractable(false);
            bool ok = OnlineSessionManager.Instance.StartDirectHostAndEnter(7777);
            if (!ok) SetButtonsInteractable(true);
        }

        private void SetButtonsInteractable(bool state)
        {
            if (enterCafeBtn != null) enterCafeBtn.interactable = state;
            if (hostOnlineBtn != null) hostOnlineBtn.interactable = state;
            if (quickJoinBtn != null) quickJoinBtn.interactable = state;
            if (joinByCodeBtn != null) joinByCodeBtn.interactable = state;
            if (lanHostBtn != null) lanHostBtn.interactable = state;
        }

        private void RefreshStatus()
        {
            if (lobbyStatusText == null || OnlineSessionManager.Instance == null) return;
            var mgr = OnlineSessionManager.Instance;
            lobbyStatusText.text = string.IsNullOrEmpty(mgr.currentJoinCode)
                ? mgr.lastStatusMessage
                : $"{mgr.lastStatusMessage} | Mật Lệnh Quán: {mgr.currentJoinCode}";
        }

        private static GameObject CreateRoundedCard(Transform parent, string name, Vector2 size, Color bgColor, int radiusPx)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            UIRoundedSpriteHelper.ApplyRounded(img, radiusPx);
            UIDesignTokens.ApplyBorder(go, ColorSoftBorder, 1.5f);
            return go;
        }

        private static Button CreatePillButton(Transform parent, string name, string label, Color bgColor, Color textColor, Vector2 size, float fontSize)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            UIRoundedSpriteHelper.ApplyPill(img);

            Button btn = go.AddComponent<Button>();
            go.AddComponent<UIButtonMotion>();

            TextMeshProUGUI tmp = UIModalBuilder.CreateText(go.transform, "Text", label, fontSize, textColor, FontStyles.Bold, TextAlignmentOptions.Center);
            tmp.rectTransform.anchorMin = Vector2.zero;
            tmp.rectTransform.anchorMax = Vector2.one;
            tmp.rectTransform.sizeDelta = Vector2.zero;
            return btn;
        }

        private static TMP_InputField CreateRoundedInput(Transform parent, string name, string initialText, string placeholder, Vector2 size)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.sizeDelta = size;

            Image bg = obj.AddComponent<Image>();
            bg.color = Color.white;
            UIRoundedSpriteHelper.ApplyPill(bg);

            TMP_InputField input = obj.AddComponent<TMP_InputField>();
            GameObject textArea = new GameObject("Text Area");
            textArea.transform.SetParent(obj.transform, false);
            RectTransform taRt = textArea.AddComponent<RectTransform>();
            taRt.anchorMin = Vector2.zero;
            taRt.anchorMax = Vector2.one;
            taRt.offsetMin = new Vector2(16f, 4f);
            taRt.offsetMax = new Vector2(-16f, -4f);
            textArea.AddComponent<RectMask2D>();

            TextMeshProUGUI ph = UIModalBuilder.CreateText(textArea.transform, "Placeholder", placeholder, UIDesignTokens.FontBody, ColorEspressoSoft, FontStyles.Italic, TextAlignmentOptions.MidlineLeft);
            ph.rectTransform.anchorMin = Vector2.zero;
            ph.rectTransform.anchorMax = Vector2.one;
            ph.rectTransform.sizeDelta = Vector2.zero;

            TextMeshProUGUI txt = UIModalBuilder.CreateText(textArea.transform, "Text", initialText, UIDesignTokens.FontBody, ColorEspresso, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.sizeDelta = Vector2.zero;

            input.textViewport = taRt;
            input.textComponent = txt;
            input.placeholder = ph;
            input.text = initialText;
            return input;
        }
    }
}
