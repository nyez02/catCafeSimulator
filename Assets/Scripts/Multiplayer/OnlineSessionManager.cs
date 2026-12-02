using System;
using System.Collections.Generic;
using System.Threading.Tasks;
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
    public class OnlineSessionManager : MonoBehaviour
    {
        public static OnlineSessionManager Instance { get; private set; }

        [Header("Network Prefabs")]
        public GameObject sharedStatePrefab;

        [Header("Runtime Status")]
        public OnlineConnectionMode connectionMode = OnlineConnectionMode.Offline;
        public string currentJoinCode = "";
        public string lastStatusMessage = "Chưa kết nối phòng Online";
        public bool isBusy = false;

        public ISession CurrentSession { get; private set; }
        public bool IsOnlineActive => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        public bool IsSessionHost => NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;

        [Header("Reconnect & Host Recovery")]
        public bool autoReconnectOnDisconnect = true;
        public bool autoPromoteHostOnDisconnect = true;
        public const int MaxReconnectAttempts = 3;
        public bool isReconnecting { get; private set; }
        public int reconnectAttemptCount { get; private set; }

        public event Action OnOnlineStateChanged;

        private bool servicesReady = false;
        private CafeNetworkState spawnedSharedState;
        private bool intentionalLeave = false;
        private string lastCloudJoinCode = "";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            ConfigureTransportForPlatform();
            HookNetworkCallbacks(true);
        }

        private void Start()
        {
            ConfigureTransportForPlatform();
            HookNetworkCallbacks(true);
        }

        private void OnDestroy()
        {
            HookNetworkCallbacks(false);
        }

        private void OnApplicationQuit()
        {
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
            OnOnlineStateChanged?.Invoke();
        }

        private void HandleServerStopped(bool _)
        {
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

            if (localClientDropped && !intentionalLeave && autoReconnectOnDisconnect && !isReconnecting)
            {
                _ = TryAutoReconnectAndRecoverAsync();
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
                        lastStatusMessage = $"Mất kết nối Host — đang thử kết nối lại ({attempt}/{MaxReconnectAttempts})...";
                        ToastManager.Instance?.ShowToast(lastStatusMessage, "🔄", new Color(0.95f, 0.72f, 0.22f, 0.96f));
                        OnOnlineStateChanged?.Invoke();

                        await Task.Delay(attempt * 1500);
                        if (intentionalLeave || this == null) return false;

                        bool rejoined = await JoinCoopRoomByCodeAsync(targetCode);
                        if (rejoined)
                        {
                            ToastManager.Instance?.ShowToast("Đã kết nối lại phòng Co-op thành công!", "✅", new Color(0.22f, 0.72f, 0.50f, 0.96f));
                            return true;
                        }
                    }
                }

                // Nếu Host đã đóng phòng hẳn -> tự động chuyển thành Host mới để không văng khỏi game
                if (autoPromoteHostOnDisconnect && !intentionalLeave && this != null)
                {
                    lastStatusMessage = "Host đã rời phòng — đang khởi tạo phòng Online mới cho bạn...";
                    ToastManager.Instance?.ShowToast("Host đã rời phòng — tự động mở phòng mới để bạn tiếp tục!", "👑", new Color(0.22f, 0.68f, 0.85f, 0.96f));
                    OnOnlineStateChanged?.Invoke();

                    bool hosted = await CreateCoopRoomAsync("Tiệm Mèo Co-op (Host Mới)", false);
                    if (hosted) return true;
                }

                lastStatusMessage = "Đã mất kết nối phòng Online. Hãy tạo phòng hoặc tham gia mã khác.";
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
                Debug.LogWarning("[OnlineSessionManager] " + lastStatusMessage);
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
                Name = string.IsNullOrWhiteSpace(sessionName) ? "Tiệm Mèo Co-op" : sessionName.Trim(),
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

        public async Task<bool> CreateCoopRoomAsync(string roomName = "Tiệm Mèo Co-op", bool isPrivate = false)
        {
            if (isBusy) return false;
            isBusy = true;
            lastStatusMessage = "Đang tạo phòng Online Relay...";
            OnOnlineStateChanged?.Invoke();

            try
            {
                await LeaveSessionAsync(false);
                ConfigureTransportForPlatform();

                if (!await EnsureServicesSignedInAsync())
                {
                    return false;
                }

                SessionOptions options = BuildCoopSessionOptions(roomName, 4, isPrivate);
                // MultiplayerService.Instance.CreateSessionAsync với WithRelayNetwork tự động khởi động NGO Host
                IHostSession hostSession = await MultiplayerService.Instance.CreateSessionAsync(options);
                CurrentSession = hostSession;
                currentJoinCode = hostSession.Code;
                connectionMode = OnlineConnectionMode.CloudRelaySession;
                lastStatusMessage = $"Đã mở phòng Online! Mã tham gia: {currentJoinCode}";

                ToastManager.Instance?.ShowToast($"Đã tạo phòng Online! Mã: {currentJoinCode}", "🌐", new Color(0.22f, 0.72f, 0.55f, 0.96f));
                return true;
            }
            catch (Exception ex)
            {
                lastStatusMessage = $"Không thể tạo phòng Cloud Relay ({ex.Message}). Bạn vẫn có thể dùng Chơi LAN Direct!";
                Debug.LogWarning("[OnlineSessionManager] CreateCoopRoomAsync error: " + ex.Message);
                return false;
            }
            finally
            {
                isBusy = false;
                OnOnlineStateChanged?.Invoke();
            }
        }

        public async Task<bool> JoinCoopRoomByCodeAsync(string joinCode)
        {
            if (isBusy || string.IsNullOrWhiteSpace(joinCode)) return false;
            isBusy = true;
            string cleanCode = joinCode.Trim().ToUpperInvariant();
            lastStatusMessage = $"Đang tham gia phòng {cleanCode}...";
            OnOnlineStateChanged?.Invoke();

            try
            {
                await LeaveSessionAsync(false);
                ConfigureTransportForPlatform();

                if (!await EnsureServicesSignedInAsync())
                {
                    return false;
                }

                JoinSessionOptions joinOptions = new JoinSessionOptions();
#if !UNITY_SERVER
                joinOptions = joinOptions.WithNetworkOptions(new NetworkOptions
                {
                    RelayProtocol = RelayProtocol.WSS
                });
#endif
                CurrentSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(cleanCode, joinOptions);
                intentionalLeave = false;
                currentJoinCode = CurrentSession.Code;
                lastCloudJoinCode = currentJoinCode;
                connectionMode = OnlineConnectionMode.CloudRelaySession;
                lastStatusMessage = $"Đã vào phòng {currentJoinCode}!";

                ToastManager.Instance?.ShowToast($"Đã tham gia quán Online #{currentJoinCode}!", "🌐", new Color(0.25f, 0.65f, 0.95f, 0.96f));
                return true;
            }
            catch (Exception ex)
            {
                lastStatusMessage = $"Không thể vào phòng {cleanCode}: {ex.Message}";
                Debug.LogWarning("[OnlineSessionManager] JoinCoopRoomByCodeAsync error: " + ex.Message);
                return false;
            }
            finally
            {
                isBusy = false;
                OnOnlineStateChanged?.Invoke();
            }
        }

        public async Task<bool> QuickJoinCoopAsync()
        {
            if (isBusy) return false;
            isBusy = true;
            lastStatusMessage = "Đang tìm phòng trống (Quick Join)...";
            OnOnlineStateChanged?.Invoke();

            try
            {
                await LeaveSessionAsync(false);
                ConfigureTransportForPlatform();

                if (!await EnsureServicesSignedInAsync())
                {
                    return false;
                }

                SessionOptions sessionOptions = BuildCoopSessionOptions("Tiệm Mèo Cộng Đồng", 4, false);
                QuickJoinOptions quickOptions = new QuickJoinOptions
                {
                    CreateSession = true
                };

                CurrentSession = await MultiplayerService.Instance.MatchmakeSessionAsync(quickOptions, sessionOptions);
                currentJoinCode = CurrentSession.Code;
                connectionMode = OnlineConnectionMode.CloudRelaySession;
                lastStatusMessage = $"Đã ghép phòng thành công! Mã: {currentJoinCode}";

                ToastManager.Instance?.ShowToast($"Ghép trận Online thành công! Mã: {currentJoinCode}", "⚡", new Color(0.25f, 0.72f, 0.55f, 0.96f));
                return true;
            }
            catch (Exception ex)
            {
                lastStatusMessage = $"Quick Join lỗi: {ex.Message}";
                Debug.LogWarning("[OnlineSessionManager] QuickJoinCoopAsync error: " + ex.Message);
                return false;
            }
            finally
            {
                isBusy = false;
                OnOnlineStateChanged?.Invoke();
            }
        }

        public bool StartDirectHost(ushort port = 7777)
        {
            if (NetworkManager.Singleton == null) return false;
            if (NetworkManager.Singleton.IsListening) NetworkManager.Singleton.Shutdown();

            ConfigureTransportForPlatform();
            UnityTransport utp = NetworkManager.Singleton.GetComponent<UnityTransport>();
            if (utp != null)
            {
                utp.SetConnectionData("127.0.0.1", port, "0.0.0.0");
            }

            HookNetworkCallbacks(true);
            bool started = NetworkManager.Singleton.StartHost();
            if (started)
            {
                connectionMode = OnlineConnectionMode.DirectLAN;
                currentJoinCode = $"LAN:{port}";
                lastStatusMessage = $"Đang mở phòng Direct LAN trên cổng {port}";
                ToastManager.Instance?.ShowToast(lastStatusMessage, "📡");
            }
            OnOnlineStateChanged?.Invoke();
            return started;
        }

        public bool StartDirectClient(string ipAddress = "127.0.0.1", ushort port = 7777)
        {
            if (NetworkManager.Singleton == null) return false;
            if (NetworkManager.Singleton.IsListening) NetworkManager.Singleton.Shutdown();

            ConfigureTransportForPlatform();
            UnityTransport utp = NetworkManager.Singleton.GetComponent<UnityTransport>();
            if (utp != null)
            {
                utp.SetConnectionData(string.IsNullOrWhiteSpace(ipAddress) ? "127.0.0.1" : ipAddress.Trim(), port);
            }

            HookNetworkCallbacks(true);
            bool started = NetworkManager.Singleton.StartClient();
            if (started)
            {
                connectionMode = OnlineConnectionMode.DirectLAN;
                currentJoinCode = $"{ipAddress}:{port}";
                lastStatusMessage = $"Đang kết nối tới {currentJoinCode}...";
                ToastManager.Instance?.ShowToast(lastStatusMessage, "📡");
            }
            OnOnlineStateChanged?.Invoke();
            return started;
        }

        public async Task LeaveSessionAsync(bool userInitiated = true)
        {
            if (userInitiated)
            {
                intentionalLeave = true;
                isReconnecting = false;
                reconnectAttemptCount = 0;
            }
            try
            {
                if (CurrentSession != null)
                {
                    ISession toLeave = CurrentSession;
                    CurrentSession = null;
                    await toLeave.LeaveAsync();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[OnlineSessionManager] LeaveSession error: " + ex.Message);
            }

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }

            connectionMode = OnlineConnectionMode.Offline;
            currentJoinCode = "";
            lastStatusMessage = "Đã rời phòng Online (Chưa kết nối)";
            OnOnlineStateChanged?.Invoke();
        }

        public async Task<bool> HostOnlineCafeAndEnterAsync(string roomName = "Tiệm Mèo Co-op", bool isPrivate = false)
        {
            bool ok = await CreateCoopRoomAsync(roomName, isPrivate);
            if (!ok) return false;

            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "CafeScene" &&
                NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
            {
                NetworkManager.Singleton.SceneManager.LoadScene("CafeScene", UnityEngine.SceneManagement.LoadSceneMode.Single);
            }
            return true;
        }

        public async Task<bool> QuickJoinAndEnterAsync()
        {
            bool ok = await QuickJoinCoopAsync();
            if (!ok) return false;

            // Nếu QuickJoin vừa tự tạo phòng mới (làm Host) -> chuyển cả phòng sang CafeScene
            if (IsSessionHost && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "CafeScene" &&
                NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
            {
                NetworkManager.Singleton.SceneManager.LoadScene("CafeScene", UnityEngine.SceneManagement.LoadSceneMode.Single);
            }
            return true;
        }

        public async Task<bool> JoinByCodeAndEnterAsync(string joinCode)
        {
            bool ok = await JoinCoopRoomByCodeAsync(joinCode);
            return ok;
        }

        public bool StartDirectHostAndEnter(ushort port = 7777)
        {
            bool ok = StartDirectHost(port);
            if (!ok) return false;

            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "CafeScene" &&
                NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
            {
                NetworkManager.Singleton.SceneManager.LoadScene("CafeScene", UnityEngine.SceneManagement.LoadSceneMode.Single);
            }
            return true;
        }
    }
}
