using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CatCafe.Multiplayer;

namespace CatCafe.UI
{
    /// <summary>
    /// Sảnh Chơi Online chính thức ngay tại MainMenu:
    /// - Tự động kết nối Unity Gaming Services / Online Auth khi vào game.
    /// - Đặt chế độ Online-First làm trung tâm: Mở Quán Online (Host), Ghép Nhanh (Quick Join), Vào Bằng Mã Phòng / LAN.
    /// - Đồng bộ tên người chơi & hiển thị BXH / Điểm danh / Cài đặt.
    /// </summary>
    public class OnlineLobbyUI : MonoBehaviour
    {
        public static OnlineLobbyUI Instance { get; private set; }

        private GameObject windowRoot;
        private TextMeshProUGUI authStatusText;
        private TextMeshProUGUI lobbyStatusText;
        private TMP_InputField playerNameInput;
        private TMP_InputField joinCodeInput;

        private Button hostOnlineBtn;
        private Button quickJoinBtn;
        private Button joinByCodeBtn;
        private Button lanHostBtn;

        private bool authStarted = false;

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
            if (windowRoot != null)
            {
                UIAnimationHelper.ShowModal(this, windowRoot, null, 0.24f, 0.94f);
            }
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
                if (authStatusText != null)
                    authStatusText.text = "🟠 Chưa khởi tạo Network_System trong MainMenu.";
                return;
            }

            if (authStatusText != null)
                authStatusText.text = "⏳ Đang kết nối máy chủ Online (UGS Authentication & Relay)...";

            bool ok = await OnlineSessionManager.Instance.EnsureServicesSignedInAsync();
            if (this == null) return;

            if (ok)
            {
                string uid = Unity.Services.Authentication.AuthenticationService.Instance != null
                    ? Unity.Services.Authentication.AuthenticationService.Instance.PlayerId
                    : "online_user";
                string shortId = uid.Length > 10 ? uid.Substring(0, 10) : uid;
                if (authStatusText != null)
                    authStatusText.text = $"🟢 Đã đăng nhập Online • Player ID: {shortId} • Giao thức: WebSocket/Relay";

                // Nạp tiến độ Cloud nếu có cấu hình REST / Firebase
                if (FirebaseManager.Instance != null && FirebaseManager.Instance.CanUseCloudRest && SaveManager.Instance != null)
                {
                    SaveManager.Instance.SyncWithCloud();
                }
            }
            else
            {
                if (authStatusText != null)
                    authStatusText.text = $"🟡 Máy chủ UGS Cloud chưa sẵn sàng (có thể thiếu mạng / chưa link Unity Dashboard). Bạn vẫn có thể mở Phòng LAN Direct bên dưới.";
            }
        }

        private void BuildUIIfNeeded()
        {
            if (windowRoot != null) return;

            Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
            var refs = UIModalBuilder.CreateScrollModal(
                canvas.transform,
                "MainMenu_OnlineLobby",
                "🌐 SẢNH CHƠI ONLINE — TIỆM CÀ PHÊ MÈO CO-OP",
                new Vector2(880f, 620f),
                out _,
                withScrollContent: false);

            windowRoot = refs.root;
            // Sảnh chính không đóng hẳn trừ khi bấm mở panel khác; dấu X mở lại sau hoặc làm mới
            refs.closeButton.onClick.AddListener(() =>
            {
                if (windowRoot != null) UIAnimationHelper.HideModal(this, windowRoot, null, 0.16f, 0.92f);
            });

            Transform dialog = refs.dialog.transform;

            // 1. Auth & Server Badge
            GameObject authCard = new GameObject("OnlineIdentityCard");
            authCard.transform.SetParent(dialog, false);
            RectTransform acRt = authCard.AddComponent<RectTransform>();
            acRt.anchorMin = new Vector2(0f, 1f);
            acRt.anchorMax = new Vector2(1f, 1f);
            acRt.pivot = new Vector2(0.5f, 1f);
            acRt.anchoredPosition = new Vector2(0f, -66f);
            acRt.sizeDelta = new Vector2(-48f, 52f);
            authCard.AddComponent<Image>().color = new Color(0.11f, 0.19f, 0.28f, 0.96f);

            authStatusText = UIModalBuilder.CreateText(authCard.transform, "AuthStatusTxt", "⏳ Đang kết nối máy chủ Online...", 14f, new Color(0.72f, 0.95f, 1f), FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            RectTransform asRt = authStatusText.GetComponent<RectTransform>();
            asRt.anchorMin = Vector2.zero;
            asRt.anchorMax = Vector2.one;
            asRt.offsetMin = new Vector2(14f, 4f);
            asRt.offsetMax = new Vector2(-14f, -4f);

            // 2. Player Name Bar
            TextMeshProUGUI nameLabel = UIModalBuilder.CreateText(dialog, "NameLbl", "Tên Chủ Quán Online:", 15f, Color.white, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            RectTransform nlRt = nameLabel.GetComponent<RectTransform>();
            nlRt.anchorMin = new Vector2(0f, 1f);
            nlRt.anchorMax = new Vector2(0f, 1f);
            nlRt.pivot = new Vector2(0f, 1f);
            nlRt.anchoredPosition = new Vector2(28f, -132f);
            nlRt.sizeDelta = new Vector2(200f, 38f);

            playerNameInput = CreateInputField(dialog, "LobbyNameInput", "Nhập tên hiển thị...", 236f, -132f, 390f);
            if (FirebaseManager.Instance != null)
            {
                playerNameInput.text = FirebaseManager.Instance.playerName;
            }
            playerNameInput.onEndEdit.AddListener(val =>
            {
                FirebaseManager.Instance?.SetPlayerName(val);
            });

            Button saveNameBtn = UIModalBuilder.CreateButton(dialog, "SaveNameBtn", "Lưu Tên", new Color(0.28f, 0.62f, 0.48f), new Vector2(130f, 38f), 14f);
            RectTransform snRt = saveNameBtn.GetComponent<RectTransform>();
            snRt.anchorMin = new Vector2(0f, 1f);
            snRt.anchorMax = new Vector2(0f, 1f);
            snRt.pivot = new Vector2(0f, 1f);
            snRt.anchoredPosition = new Vector2(640f, -132f);
            saveNameBtn.onClick.AddListener(() =>
            {
                FirebaseManager.Instance?.SetPlayerName(playerNameInput.text);
                ToastManager.Instance?.ShowToast("Đã cập nhật tên Chủ Quán Online!", "✅");
            });

            // 3. Main Online Entry Buttons
            hostOnlineBtn = UIModalBuilder.CreateButton(dialog, "HostOnlineBtn", "🌐 MỞ QUÁN ONLINE (HOST PHÒNG 2–4 NGƯỜI)", new Color(0.16f, 0.66f, 0.48f), new Vector2(820f, 62f), 19f);
            PlaceTopCentered(hostOnlineBtn.GetComponent<RectTransform>(), -192f);
            hostOnlineBtn.onClick.AddListener(OnHostOnlineClicked);

            quickJoinBtn = UIModalBuilder.CreateButton(dialog, "QuickJoinOnlineBtn", "⚡ GHÉP QUÁN NGẪU NHIÊN (QUICK JOIN ONLINE)", new Color(0.20f, 0.56f, 0.88f), new Vector2(820f, 54f), 17f);
            PlaceTopCentered(quickJoinBtn.GetComponent<RectTransform>(), -266f);
            quickJoinBtn.onClick.AddListener(OnQuickJoinClicked);

            // 4. Join by Room Code row
            joinCodeInput = CreateInputField(dialog, "LobbyJoinCodeInput", "Nhập mã phòng bạn bè (VD: ABCDEF)...", 28f, -338f, 440f);
            joinByCodeBtn = UIModalBuilder.CreateButton(dialog, "LobbyJoinCodeBtn", "🔑 Vào Phòng Mã", new Color(0.76f, 0.46f, 0.88f), new Vector2(180f, 44f), 15f);
            RectTransform jcRt = joinByCodeBtn.GetComponent<RectTransform>();
            jcRt.anchorMin = new Vector2(0f, 1f);
            jcRt.anchorMax = new Vector2(0f, 1f);
            jcRt.pivot = new Vector2(0f, 1f);
            jcRt.anchoredPosition = new Vector2(482f, -338f);
            joinByCodeBtn.onClick.AddListener(OnJoinByCodeClicked);

            lanHostBtn = UIModalBuilder.CreateButton(dialog, "LobbyLanHostBtn", "📡 Host LAN", new Color(0.84f, 0.56f, 0.22f), new Vector2(170f, 44f), 15f);
            RectTransform lhRt = lanHostBtn.GetComponent<RectTransform>();
            lhRt.anchorMin = new Vector2(0f, 1f);
            lhRt.anchorMax = new Vector2(0f, 1f);
            lhRt.pivot = new Vector2(0f, 1f);
            lhRt.anchoredPosition = new Vector2(676f, -338f);
            lanHostBtn.onClick.AddListener(OnLanHostClicked);

            // 5. Status feedback line
            lobbyStatusText = UIModalBuilder.CreateText(dialog, "LobbyStatusTxt", "Chọn Mở Quán Online, Ghép Nhanh hoặc Nhập Mã Phòng để vào Cafe cùng mọi người!", 14f, new Color(1f, 0.90f, 0.55f), FontStyles.Normal, TextAlignmentOptions.Center);
            RectTransform lsRt = lobbyStatusText.GetComponent<RectTransform>();
            lsRt.anchorMin = new Vector2(0f, 1f);
            lsRt.anchorMax = new Vector2(1f, 1f);
            lsRt.pivot = new Vector2(0.5f, 1f);
            lsRt.anchoredPosition = new Vector2(0f, -402f);
            lsRt.sizeDelta = new Vector2(-48f, 52f);

            // 6. Bottom Utility Bar
            Button lbBtn = UIModalBuilder.CreateButton(dialog, "LobbyLeaderboardBtn", "🏆 BXH Toàn Cầu", new Color(0.26f, 0.42f, 0.66f), new Vector2(195f, 46f), 14f);
            PlaceBottomLeft(lbBtn.GetComponent<RectTransform>(), 30f, 28f);
            lbBtn.onClick.AddListener(() =>
            {
                SoundManager.Instance?.PlayClick();
                if (LeaderboardUI.Instance != null) LeaderboardUI.Instance.OpenLeaderboard();
                else ToastManager.Instance?.ShowToast("Đang tải Bảng Xếp Hạng Online...", "🏆");
            });

            Button coopModalBtn = UIModalBuilder.CreateButton(dialog, "LobbyDirectClientBtn", "📡 LAN IP / Tuỳ Chọn", new Color(0.32f, 0.36f, 0.46f), new Vector2(215f, 46f), 14f);
            PlaceBottomLeft(coopModalBtn.GetComponent<RectTransform>(), 239f, 28f);
            coopModalBtn.onClick.AddListener(() =>
            {
                SoundManager.Instance?.PlayClick();
                OnlineCoopUI.Show();
            });

            Button retryAuthBtn = UIModalBuilder.CreateButton(dialog, "LobbyRetryBtn", "🔄 Kết Nối Lại", new Color(0.24f, 0.54f, 0.54f), new Vector2(185f, 46f), 14f);
            PlaceBottomLeft(retryAuthBtn.GetComponent<RectTransform>(), 468f, 28f);
            retryAuthBtn.onClick.AddListener(() =>
            {
                SoundManager.Instance?.PlayClick();
                _ = ConnectOnlineIdentityAsync();
            });

            Button settingsBtn = UIModalBuilder.CreateButton(dialog, "LobbySettingsBtn", "⚙️ Cài Đặt", new Color(0.26f, 0.32f, 0.44f), new Vector2(178f, 46f), 14f);
            PlaceBottomLeft(settingsBtn.GetComponent<RectTransform>(), 667f, 28f);
            settingsBtn.onClick.AddListener(() =>
            {
                SoundManager.Instance?.PlayClick();
                SettingsUI.Show();
            });
        }

        private async void OnHostOnlineClicked()
        {
            SoundManager.Instance?.PlayClick();
            FirebaseManager.Instance?.SetPlayerName(playerNameInput != null ? playerNameInput.text : "");
            if (OnlineSessionManager.Instance == null) return;

            string owner = FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : "Chủ Quán";
            bool ok = await OnlineSessionManager.Instance.HostOnlineCafeAndEnterAsync($"Quán của {owner}", false);
            RefreshStatus();
            if (!ok && lobbyStatusText != null)
            {
                lobbyStatusText.text = $"❌ Không mở được phòng Cloud Relay ({OnlineSessionManager.Instance.lastStatusMessage}). Thử bấm '📡 Host LAN' để chạy mạng nội bộ!";
            }
        }

        private async void OnQuickJoinClicked()
        {
            SoundManager.Instance?.PlayClick();
            FirebaseManager.Instance?.SetPlayerName(playerNameInput != null ? playerNameInput.text : "");
            if (OnlineSessionManager.Instance == null) return;

            bool ok = await OnlineSessionManager.Instance.QuickJoinAndEnterAsync();
            RefreshStatus();
            if (!ok && lobbyStatusText != null)
            {
                lobbyStatusText.text = $"❌ Ghép nhanh thất bại: {OnlineSessionManager.Instance.lastStatusMessage}";
            }
        }

        private async void OnJoinByCodeClicked()
        {
            SoundManager.Instance?.PlayClick();
            FirebaseManager.Instance?.SetPlayerName(playerNameInput != null ? playerNameInput.text : "");
            if (OnlineSessionManager.Instance == null || joinCodeInput == null) return;

            bool ok = await OnlineSessionManager.Instance.JoinByCodeAndEnterAsync(joinCodeInput.text);
            RefreshStatus();
            if (!ok && lobbyStatusText != null)
            {
                lobbyStatusText.text = $"❌ Không vào được phòng: {OnlineSessionManager.Instance.lastStatusMessage}";
            }
        }

        private void OnLanHostClicked()
        {
            SoundManager.Instance?.PlayClick();
            FirebaseManager.Instance?.SetPlayerName(playerNameInput != null ? playerNameInput.text : "");
            if (OnlineSessionManager.Instance == null) return;

            bool ok = OnlineSessionManager.Instance.StartDirectHostAndEnter(7777);
            RefreshStatus();
            if (!ok && lobbyStatusText != null)
            {
                lobbyStatusText.text = "❌ Không khởi động được phòng LAN Host!";
            }
        }

        private void RefreshStatus()
        {
            var osm = OnlineSessionManager.Instance;
            if (osm == null) return;

            if (lobbyStatusText != null && !string.IsNullOrEmpty(osm.lastStatusMessage))
            {
                lobbyStatusText.text = osm.lastStatusMessage;
            }

            bool busy = osm.isBusy;
            if (hostOnlineBtn != null) hostOnlineBtn.interactable = !busy;
            if (quickJoinBtn != null) quickJoinBtn.interactable = !busy;
            if (joinByCodeBtn != null) joinByCodeBtn.interactable = !busy;
            if (lanHostBtn != null) lanHostBtn.interactable = !busy;
        }

        private static void PlaceTopCentered(RectTransform rt, float y)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
        }

        private static void PlaceBottomLeft(RectTransform rt, float x, float y)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(x, y);
        }

        private static TMP_InputField CreateInputField(Transform parent, string name, string placeholder, float x, float y, float width)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, 44f);
            go.AddComponent<Image>().color = new Color(0.10f, 0.13f, 0.19f, 1f);

            GameObject vp = new GameObject("Text Area");
            vp.transform.SetParent(go.transform, false);
            RectTransform vpRt = vp.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(12f, 4f);
            vpRt.offsetMax = new Vector2(-12f, -4f);
            vp.AddComponent<RectMask2D>();

            GameObject phObj = new GameObject("Placeholder");
            phObj.transform.SetParent(vp.transform, false);
            RectTransform phRt = phObj.AddComponent<RectTransform>();
            phRt.anchorMin = Vector2.zero;
            phRt.anchorMax = Vector2.one;
            phRt.sizeDelta = Vector2.zero;
            TextMeshProUGUI phTxt = phObj.AddComponent<TextMeshProUGUI>();
            phTxt.text = placeholder;
            phTxt.fontSize = 14f;
            phTxt.fontStyle = FontStyles.Italic;
            phTxt.color = new Color(0.55f, 0.60f, 0.68f);
            phTxt.alignment = TextAlignmentOptions.MidlineLeft;

            GameObject txObj = new GameObject("Text");
            txObj.transform.SetParent(vp.transform, false);
            RectTransform txRt = txObj.AddComponent<RectTransform>();
            txRt.anchorMin = Vector2.zero;
            txRt.anchorMax = Vector2.one;
            txRt.sizeDelta = Vector2.zero;
            TextMeshProUGUI tx = txObj.AddComponent<TextMeshProUGUI>();
            tx.fontSize = 15f;
            tx.color = Color.white;
            tx.alignment = TextAlignmentOptions.MidlineLeft;

            TMP_InputField input = go.AddComponent<TMP_InputField>();
            input.textViewport = vpRt;
            input.textComponent = tx;
            input.placeholder = phTxt;
            return input;
        }
    }
}
