using System;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CatCafe.Localization;
using CatCafe.UI;

namespace CatCafe.Multiplayer
{
    public enum NetworkQualityTier
    {
        Smooth = 0,   // Thông Suốt (< 90ms)
        Stable = 1,   // Ổn Định (90..180ms)
        Unstable = 2  // Chập Chờn (> 180ms)
    }

    /// <summary>
    /// Phần mở rộng Độ Bền Đường Truyền của OnlineSessionManager:
    /// - Tự động lưu toàn bộ Kim Xu / Ngọc Trảo / Tu Vi vào SaveManager + FirebaseManager trước khi ngắt kết nối hoặc khi Chủ Quán thoát đột ngột.
    /// - Gửi nhịp tim (Heartbeat) mỗi 20 giây lên Firebase public_rooms/ khi làm Chủ Quán và tự gỡ phòng khi rời đi.
    /// - Đo độ trễ RTT từ UnityTransport để hiển thị huy hiệu Độ Ổn Định Đường Truyền (Thông Suốt / Ổn Định / Chập Chờn) trên HUD.
    /// </summary>
    public partial class OnlineSessionManager
    {
        private const float PUBLIC_ROOM_HEARTBEAT_INTERVAL = 20f;
        private const float PING_SAMPLE_INTERVAL = 2.0f;

        public ulong CurrentPingMs { get; private set; }
        public NetworkQualityTier CurrentQualityTier { get; private set; } = NetworkQualityTier.Smooth;
        public event Action<ulong, NetworkQualityTier> OnNetworkQualityUpdated;

        private string _publishedPublicRoomId = string.Empty;
        private bool _isCurrentRoomPrivate;
        private float _nextHeartbeatTime;
        private float _nextPingSampleTime;
        private GameObject _qualityBadgeRoot;
        private Image _qualityDot;
        private TextMeshProUGUI _qualityLabel;

        private void Update()
        {
            if (IsOnlineActive)
            {
                TickPublicRoomHeartbeat();
                TickNetworkQualityMonitor();
            }
            else if (_qualityBadgeRoot != null && _qualityBadgeRoot.activeSelf)
            {
                _qualityBadgeRoot.SetActive(false);
            }
        }

        public void SaveProgressBeforeNetworkTransition(string reasonTag)
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.SaveGameAndForceCloudSync();
            }

            if (reasonTag == "host_disconnected")
            {
                ToastManager.Instance?.ShowToast(
                    LocalizationManager.Tr("disconnect_saved_notice", "Chủ quán tạm đóng cửa — toàn bộ Kim Xu, Ngọc Trảo và Tu Vi của bạn đã được bảo toàn an toàn!"),
                    "",
                    new Color(0.95f, 0.76f, 0.30f, 0.96f));
            }
        }

        private void BeginPublicRoomHeartbeat()
        {
            if (_isCurrentRoomPrivate || !IsSessionHost || string.IsNullOrWhiteSpace(currentJoinCode)) return;
            _publishedPublicRoomId = FirebaseManager.Instance != null && !string.IsNullOrWhiteSpace(FirebaseManager.Instance.currentUserId)
                ? $"room_{FirebaseManager.Instance.currentUserId}"
                : $"room_{currentJoinCode}";
            _nextHeartbeatTime = Time.unscaledTime + PUBLIC_ROOM_HEARTBEAT_INTERVAL;
            SendPublicRoomHeartbeatNow();
        }

        private void TickPublicRoomHeartbeat()
        {
            if (!IsSessionHost || string.IsNullOrWhiteSpace(_publishedPublicRoomId)) return;
            if (Time.unscaledTime < _nextHeartbeatTime) return;
            _nextHeartbeatTime = Time.unscaledTime + PUBLIC_ROOM_HEARTBEAT_INTERVAL;
            SendPublicRoomHeartbeatNow();
        }

        private void SendPublicRoomHeartbeatNow()
        {
            if (FirebaseManager.Instance == null || string.IsNullOrWhiteSpace(currentJoinCode)) return;

            var bpm = CatCafe.Branches.BranchProgressionManager.Instance;
            string branchId = bpm != null && !string.IsNullOrWhiteSpace(bpm.currentBranchId) ? bpm.currentBranchId : "branch_1_vintage";
            string branchName = bpm != null && bpm.GetCurrentBranch() != null
                ? bpm.GetCurrentBranch().branchName
                : LocalizationManager.Tr("branch_1_name", "Tiểu Quán Trà Cổ Điển");

            string eventLabel = LocalizationManager.Tr("room_event_peaceful", "Bình Yên Đón Khách");
            if (bpm != null && bpm.isNightGalaActive)
            {
                eventLabel = LocalizationManager.Tr("room_event_gala", "Dạ Tiệc Tinh Tú");
            }
            else if (CustomerManager.Instance != null && CustomerManager.Instance.spawnInterval <= 4.5f)
            {
                eventLabel = LocalizationManager.Tr("room_event_rush", "Cơn Lốc Thực Khách");
            }

            int players = NetworkManager.Singleton != null ? NetworkManager.Singleton.ConnectedClientsIds.Count : 1;
            FirebaseManager.Instance.HeartbeatPublicRoom(
                _publishedPublicRoomId,
                FirebaseManager.Instance.playerName,
                branchId,
                branchName,
                players,
                4,
                eventLabel,
                currentJoinCode);
        }

        private void RemovePublishedPublicRoomIfAny()
        {
            if (string.IsNullOrWhiteSpace(_publishedPublicRoomId)) return;
            string roomToDelete = _publishedPublicRoomId;
            _publishedPublicRoomId = string.Empty;
            FirebaseManager.Instance?.RemovePublicRoom(roomToDelete);
        }

        private void TickNetworkQualityMonitor()
        {
            if (Time.unscaledTime < _nextPingSampleTime) return;
            _nextPingSampleTime = Time.unscaledTime + PING_SAMPLE_INTERVAL;

            ulong rtt = 0UL;
            NetworkManager nm = ResolveNetworkManager();
            if (nm != null && nm.NetworkConfig != null && nm.NetworkConfig.NetworkTransport is UnityTransport utp)
            {
                try
                {
                    rtt = nm.IsHost ? 12UL : utp.GetCurrentRtt(NetworkManager.ServerClientId);
                }
                catch
                {
                    rtt = 0UL;
                }
            }

            CurrentPingMs = rtt;
            CurrentQualityTier = EvaluateQualityTier(rtt);
            OnNetworkQualityUpdated?.Invoke(CurrentPingMs, CurrentQualityTier);
            UpdateQualityBadgeVisual();
        }

        public static NetworkQualityTier EvaluateQualityTier(ulong pingMs)
        {
            if (pingMs < 90UL) return NetworkQualityTier.Smooth;
            if (pingMs <= 180UL) return NetworkQualityTier.Stable;
            return NetworkQualityTier.Unstable;
        }

        public static string GetQualityTierLabel(NetworkQualityTier tier)
        {
            switch (tier)
            {
                case NetworkQualityTier.Smooth: return LocalizationManager.Tr("net_quality_smooth", "Thông Suốt");
                case NetworkQualityTier.Stable: return LocalizationManager.Tr("net_quality_stable", "Ổn Định");
                default: return LocalizationManager.Tr("net_quality_unstable", "Chập Chờn");
            }
        }

        private void UpdateQualityBadgeVisual()
        {
            if (_qualityBadgeRoot == null) BuildQualityBadge();
            if (_qualityBadgeRoot == null) return;

            if (!_qualityBadgeRoot.activeSelf) _qualityBadgeRoot.SetActive(true);

            if (_qualityDot != null)
            {
                _qualityDot.color = CurrentQualityTier == NetworkQualityTier.Smooth
                    ? new Color(0.32f, 0.78f, 0.48f)
                    : (CurrentQualityTier == NetworkQualityTier.Stable
                        ? new Color(0.95f, 0.72f, 0.26f)
                        : new Color(0.88f, 0.34f, 0.30f));
            }

            if (_qualityLabel != null)
            {
                _qualityLabel.text = $"{GetQualityTierLabel(CurrentQualityTier)} ({CurrentPingMs}ms)";
            }
        }

        private void BuildQualityBadge()
        {
            Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
            _qualityBadgeRoot = new GameObject("NetworkQuality_Badge");
            _qualityBadgeRoot.transform.SetParent(canvas.transform, false);

            RectTransform rt = _qualityBadgeRoot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            // Đặt ngay dưới TopHUD_Bar (chiều cao 64px + top 12px = 76px) để không bao giờ đè nút Cài Đặt
            rt.anchoredPosition = new Vector2(-18f, -82f);
            rt.sizeDelta = new Vector2(168f, 28f);

            Image bg = _qualityBadgeRoot.AddComponent<Image>();
            bg.color = new Color(1.00f, 0.973f, 0.941f, 0.92f);
            UIRoundedSpriteHelper.ApplyPill(bg);

            GameObject dotObj = new GameObject("Dot");
            dotObj.transform.SetParent(_qualityBadgeRoot.transform, false);
            RectTransform dRt = dotObj.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0f, 0.5f);
            dRt.anchorMax = new Vector2(0f, 0.5f);
            dRt.pivot = new Vector2(0f, 0.5f);
            dRt.anchoredPosition = new Vector2(10f, 0f);
            dRt.sizeDelta = new Vector2(10f, 10f);
            _qualityDot = dotObj.AddComponent<Image>();
            UIRoundedSpriteHelper.ApplyPill(_qualityDot);

            _qualityLabel = UIModalBuilder.CreateText(
                _qualityBadgeRoot.transform,
                "Label",
                GetQualityTierLabel(NetworkQualityTier.Smooth),
                UIDesignTokens.FontCaption,
                new Color(0.290f, 0.208f, 0.145f, 1f),
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft);
            _qualityLabel.rectTransform.anchorMin = Vector2.zero;
            _qualityLabel.rectTransform.anchorMax = Vector2.one;
            _qualityLabel.rectTransform.offsetMin = new Vector2(26f, 2f);
            _qualityLabel.rectTransform.offsetMax = new Vector2(-10f, -2f);
        }
    }
}
