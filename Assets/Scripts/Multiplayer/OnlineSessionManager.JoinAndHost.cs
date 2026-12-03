using System;
using System.Threading.Tasks;
using CatCafe.Core;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace CatCafe.Multiplayer
{
    public partial class OnlineSessionManager
    {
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

                ToastManager.Instance?.ShowToast($"Đã tham gia quán Từ Xa #{currentJoinCode}!", "", new Color(0.25f, 0.65f, 0.95f, 0.96f));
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
            lastStatusMessage = "Đang tìm phòng trống (Du Ngoạn Hữu Duyên)...";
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

                _isCurrentRoomPrivate = false;
                CurrentSession = await MultiplayerService.Instance.MatchmakeSessionAsync(quickOptions, sessionOptions);
                currentJoinCode = CurrentSession.Code;
                connectionMode = OnlineConnectionMode.CloudRelaySession;
                lastStatusMessage = $"Đã ghép phòng thành công! Mã: {currentJoinCode}";

                if (IsSessionHost)
                {
                    BeginPublicRoomHeartbeat();
                }

                ToastManager.Instance?.ShowToast($"Ghép trận Từ Xa thành công! Mã: {currentJoinCode}", "", new Color(0.25f, 0.72f, 0.55f, 0.96f));
                return true;
            }
            catch (Exception ex)
            {
                lastStatusMessage = $"Du Ngoạn Hữu Duyên lỗi: {ex.Message}";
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
                lastStatusMessage = $"Đang mở phòng Direct Nội Mạng trên cổng {port}";
                ToastManager.Instance?.ShowToast(lastStatusMessage, "");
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
                ToastManager.Instance?.ShowToast(lastStatusMessage, "");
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
                RemovePublishedPublicRoomIfAny();
                SaveProgressBeforeNetworkTransition("leave_session");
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
            lastStatusMessage = "Đã rời phòng Từ Xa (Chưa kết nối)";
            OnOnlineStateChanged?.Invoke();
        }

        public async Task<bool> HostOnlineCafeAndEnterAsync(string roomName = "Tiệm Mèo Bằng Hữu", bool isPrivate = false)
        {
            bool ok = await CreateCoopRoomAsync(roomName, isPrivate);
            if (!ok) return false;

            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != GameConstants.Scenes.CafeScene &&
                NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
            {
                NetworkManager.Singleton.SceneManager.LoadScene(GameConstants.Scenes.CafeScene, UnityEngine.SceneManagement.LoadSceneMode.Single);
            }
            return true;
        }

        public async Task<bool> QuickJoinAndEnterAsync()
        {
            bool ok = await QuickJoinCoopAsync();
            if (!ok) return false;

            if (IsSessionHost && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != GameConstants.Scenes.CafeScene &&
                NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
            {
                NetworkManager.Singleton.SceneManager.LoadScene(GameConstants.Scenes.CafeScene, UnityEngine.SceneManagement.LoadSceneMode.Single);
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

            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != GameConstants.Scenes.CafeScene &&
                NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
            {
                NetworkManager.Singleton.SceneManager.LoadScene(GameConstants.Scenes.CafeScene, UnityEngine.SceneManagement.LoadSceneMode.Single);
            }
            return true;
        }
    }
}
