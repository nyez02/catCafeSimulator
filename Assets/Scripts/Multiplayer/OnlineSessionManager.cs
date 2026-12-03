using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CatCafe.Core;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace CatCafe.Multiplayer
{
    public enum OnlineConnectionMode
    {
        Offline,
        CloudRelaySession,
        DirectLAN
    }

    /// <summary>
    /// Trình quản lý Online Multiplayer chính thức cho Cat Cafe Simulator:
    /// - Kết hợp Unity Multiplayer Services (CreateSessionAsync / JoinSessionByCodeAsync / MatchmakeSessionAsync + Relay WSS/DTLS)
    ///   và Netcode for GameObjects (Client-Hosted Listen Server, MaxPlayers = 4).
    /// - Hỗ trợ WebSocket cho nền tảng WebGL và Direct LAN Fallback cho kiểm thử cục bộ.
    /// </summary>
    public partial class OnlineSessionManager : PersistentSingleton<OnlineSessionManager>
    {
        protected override bool ForceDestroyWholeGameObject => true;

        [Header("Network Prefabs")]
        public GameObject sharedStatePrefab;

        [Header("Runtime Status")]
        public OnlineConnectionMode connectionMode = OnlineConnectionMode.Offline;
        public string currentJoinCode = "";
        public string lastStatusMessage = "Chưa kết nối phòng Từ Xa";
        public bool isBusy = false;

        public ISession CurrentSession { get; private set; }
        public bool IsOnlineActive => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        public bool IsSessionHost => NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;

        [Header("Reconnect & Host Recovery")]
        public bool autoReconnectOnDisconnect = true;
        public bool autoPromoteHostOnDisconnect = true;
        public const int MaxReconnectAttempts = GameConstants.Network.DefaultMaxReconnectAttempts;
        public bool isReconnecting { get; private set; }
        public int reconnectAttemptCount { get; private set; }

        public event Action OnOnlineStateChanged;

        private bool servicesReady = false;
        private CafeNetworkState spawnedSharedState;
        private bool intentionalLeave = false;
        private string lastCloudJoinCode = "";

        protected override void OnSingletonAwake()
        {
            ConfigureTransportForPlatform();
            HookNetworkCallbacks(true);
        }

        private void Start()
        {
            ConfigureTransportForPlatform();
            HookNetworkCallbacks(true);
        }

        protected override void OnSingletonDestroy()
        {
            HookNetworkCallbacks(false);
        }

        private void OnApplicationQuit()
        {
            RemovePublishedPublicRoomIfAny();
            SaveProgressBeforeNetworkTransition("app_quit");
            if (CurrentSession != null)
            {
                _ = CurrentSession.LeaveAsync();
            }
        }

        private NetworkManager ResolveNetworkManager()
        {
            return NetworkManager.Singleton != null ? NetworkManager.Singleton : GetComponent<NetworkManager>();
        }

        private void HookNetworkCallbacks(bool attach)
        {
            NetworkManager nm = ResolveNetworkManager();
            if (nm == null) return;
            nm.OnServerStarted -= HandleServerStarted;
            nm.OnClientConnectedCallback -= HandleClientConnected;
            nm.OnClientDisconnectCallback -= HandleClientDisconnected;
            nm.OnServerStopped -= HandleServerStopped;

            if (attach)
            {
                nm.OnServerStarted += HandleServerStarted;
                nm.OnClientConnectedCallback += HandleClientConnected;
                nm.OnClientDisconnectCallback += HandleClientDisconnected;
                nm.OnServerStopped += HandleServerStopped;
            }
        }

        private void HandleServerStarted()
        {
            intentionalLeave = false;
            isReconnecting = false;
            reconnectAttemptCount = 0;
            EnsureSharedCafeStateSpawned();
            AchievementManager.Instance?.AddProgress("coop_host_1", 1);
            BeginPublicRoomHeartbeat();
            OnOnlineStateChanged?.Invoke();
        }

        private void HandleServerStopped(bool _)
        {
            RemovePublishedPublicRoomIfAny();
            SaveProgressBeforeNetworkTransition("server_stopped");
            if (spawnedSharedState != null)
            {
                spawnedSharedState = null;
            }
            connectionMode = OnlineConnectionMode.Offline;
            currentJoinCode = "";
            OnOnlineStateChanged?.Invoke();
        }

        private void HandleClientConnected(ulong clientId)
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && CafeNetworkState.Instance != null)
            {
                CafeNetworkState.Instance.ConnectedPlayerCount.Value = NetworkManager.Singleton.ConnectedClientsIds.Count;
            }
            CatCafe.Social.FriendManager.Instance?.SyncRoomPeersAsOnlineFriends();
            OnOnlineStateChanged?.Invoke();
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && CafeNetworkState.Instance != null)
            {
                CafeNetworkState.Instance.ConnectedPlayerCount.Value = Mathf.Max(1, NetworkManager.Singleton.ConnectedClientsIds.Count - 1);
            }

            bool localClientDropped = NetworkManager.Singleton != null &&
                                      !NetworkManager.Singleton.IsServer &&
                                      clientId == NetworkManager.Singleton.LocalClientId;

            if (localClientDropped && !intentionalLeave)
            {
                SaveProgressBeforeNetworkTransition("host_disconnected");
                if (autoReconnectOnDisconnect && !isReconnecting)
                {
                    _ = TryAutoReconnectAndRecoverAsync();
                }
            }

            OnOnlineStateChanged?.Invoke();
        }

        public async Task<bool> TryAutoReconnectAndRecoverAsync()
        {
            if (isReconnecting || intentionalLeave) return false;
            isReconnecting = true;
            reconnectAttemptCount = 0;
            string targetCode = !string.IsNullOrEmpty(lastCloudJoinCode) ? lastCloudJoinCode : currentJoinCode;

            try
            {
                if (connectionMode == OnlineConnectionMode.CloudRelaySession && !string.IsNullOrEmpty(targetCode))
                {
                    for (int attempt = 1; attempt <= MaxReconnectAttempts; attempt++)
                    {
                        if (intentionalLeave || this == null) return false;
                        reconnectAttemptCount = attempt;
                        lastStatusMessage = $"Mất kết nối Chủ Phòng — đang thử kết nối lại ({attempt}/{MaxReconnectAttempts})...";
                        ToastManager.Instance?.ShowToast(lastStatusMessage, "", new Color(0.95f, 0.72f, 0.22f, 0.96f));
                        OnOnlineStateChanged?.Invoke();

                        await Task.Delay(attempt * 1500);
                        if (intentionalLeave || this == null) return false;

                        bool rejoined = await JoinCoopRoomByCodeAsync(targetCode);
                        if (rejoined)
                        {
                            ToastManager.Instance?.ShowToast("Đã kết nối lại phòng Bằng Hữu thành công!", "", new Color(0.22f, 0.72f, 0.50f, 0.96f));
                            return true;
                        }
                    }
                }

                // Nếu Host đã đóng phòng hẳn -> tự động chuyển thành Host mới để không văng khỏi game
                if (autoPromoteHostOnDisconnect && !intentionalLeave && this != null)
                {
                    lastStatusMessage = "Chủ Phòng đã rời phòng — đang khởi tạo phòng Từ Xa mới cho bạn...";
                    ToastManager.Instance?.ShowToast("Chủ Phòng đã rời phòng — tự động mở phòng mới để bạn tiếp tục!", "", new Color(0.22f, 0.68f, 0.85f, 0.96f));
                    OnOnlineStateChanged?.Invoke();

                    bool hosted = await CreateCoopRoomAsync("Tiệm Mèo Bằng Hữu (Chủ Phòng Mới)", false);
                    if (hosted) return true;
                }

                lastStatusMessage = "Đã mất kết nối phòng Từ Xa. Hãy tạo phòng hoặc tham gia mã khác.";
                return false;
            }
            finally
            {
                isReconnecting = false;
                OnOnlineStateChanged?.Invoke();
            }
        }

        private void EnsureSharedCafeStateSpawned()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
            if (CafeNetworkState.Instance != null && CafeNetworkState.Instance.IsSpawned) return;

            GameObject prefab = sharedStatePrefab;
            if (prefab == null && NetworkManager.Singleton.NetworkConfig != null && NetworkManager.Singleton.NetworkConfig.Prefabs != null)
            {
                foreach (var list in NetworkManager.Singleton.NetworkConfig.Prefabs.NetworkPrefabsLists)
                {
                    if (list == null) continue;
                    foreach (var np in list.PrefabList)
                    {
                        if (np.Prefab != null && np.Prefab.GetComponent<CafeNetworkState>() != null)
                        {
                            prefab = np.Prefab;
                            break;
                        }
                    }
                    if (prefab != null) break;
                }
            }

            if (prefab != null)
            {
                GameObject instance = Instantiate(prefab);
                NetworkObject netObj = instance.GetComponent<NetworkObject>();
                spawnedSharedState = instance.GetComponent<CafeNetworkState>();
                netObj.Spawn(true);
            }
        }

        public void ConfigureTransportForPlatform()
        {
            NetworkManager nm = ResolveNetworkManager();
            if (nm == null) return;
            UnityTransport utp = nm.GetComponent<UnityTransport>();
            if (utp != null)
            {
#if !UNITY_SERVER
                utp.UseWebSockets = true;
#endif
            }
        }

        public async Task<bool> EnsureServicesSignedInAsync()
        {
            if (servicesReady && AuthenticationService.Instance != null && AuthenticationService.Instance.IsSignedIn)
            {
                return true;
            }

            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    await UnityServices.InitializeAsync();
                }

                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }

                servicesReady = true;
                return true;
            }
            catch (Exception ex)
            {
                lastStatusMessage = $"Lỗi khởi tạo Unity Services: {ex.Message}";
                Debug.LogWarning("[OnlineSessionManager] "+ lastStatusMessage);
                return false;
            }
        }

        private SessionOptions BuildCoopSessionOptions(string sessionName, int maxPlayers, bool isPrivate)
        {
            string branchId = CatCafe.Branches.BranchProgressionManager.Instance != null
                ? CatCafe.Branches.BranchProgressionManager.Instance.currentBranchId
                : "branch_1_vintage";

            var options = new SessionOptions
            {
                Name = string.IsNullOrWhiteSpace(sessionName) ? "Tiệm Mèo Bằng Hữu": sessionName.Trim(),
                MaxPlayers = Mathf.Clamp(maxPlayers, 2, 4),
                IsPrivate = isPrivate,
                SessionProperties = new Dictionary<string, SessionProperty>
                {
                    { "branch", new SessionProperty(branchId, VisibilityPropertyOptions.Public) }
                }
            }.WithRelayNetwork();

#if !UNITY_SERVER
            // Dùng WSS thống nhất giúp người chơi WebGL và Desktop/Mobile ghép chung 1 phòng Co-op
            options = options.WithNetworkOptions(new NetworkOptions
            {
                RelayProtocol = RelayProtocol.WSS
            });
#endif
            return options;
        }

        public async Task<bool> CreateCoopRoomAsync(string roomName = "Tiệm Mèo Bằng Hữu", bool isPrivate = false)
        {
            if (isBusy) return false;
            isBusy = true;
            lastStatusMessage = "Đang tạo phòng Từ Xa Đường Truyền...";
            OnOnlineStateChanged?.Invoke();

            try
            {
                await LeaveSessionAsync(false);
                ConfigureTransportForPlatform();

                if (!await EnsureServicesSignedInAsync())
                {
                    return false;
                }

                _isCurrentRoomPrivate = isPrivate;
                SessionOptions options = BuildCoopSessionOptions(roomName, 4, isPrivate);
                // MultiplayerService.Instance.CreateSessionAsync với WithRelayNetwork tự động khởi động NGO Host
                IHostSession hostSession = await MultiplayerService.Instance.CreateSessionAsync(options);
                CurrentSession = hostSession;
                currentJoinCode = hostSession.Code;
                connectionMode = OnlineConnectionMode.CloudRelaySession;
                lastStatusMessage = $"Đã mở phòng Từ Xa! Mã tham gia: {currentJoinCode}";

                // CreateSessionAsync gọi HandleServerStarted trước khi trả về hostSession.Code -> kích hoạt heartbeat lại khi đã có mã phòng.
                if (!isPrivate)
                {
                    BeginPublicRoomHeartbeat();
                }

                ToastManager.Instance?.ShowToast($"Đã tạo phòng Từ Xa! Mã: {currentJoinCode}", "", new Color(0.22f, 0.72f, 0.55f, 0.96f));
                return true;
            }
            catch (Exception ex)
            {
                lastStatusMessage = $"Không thể tạo phòng Vân Khố Đường Truyền ({ex.Message}). Bạn vẫn có thể dùng Chơi Nội Mạng Direct!";
                Debug.LogWarning("[OnlineSessionManager] CreateCoopRoomAsync error: "+ ex.Message);
                return false;
            }
            finally
            {
                isBusy = false;
                OnOnlineStateChanged?.Invoke();
            }
        }

    }
}
