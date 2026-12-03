using System;
using System.Collections.Generic;
using UnityEngine;
using CatCafe.Localization;
using CatCafe.Multiplayer;

namespace CatCafe.Social
{
    /// <summary>
    /// Phần mở rộng của FriendManager quản lý Trạng Thái Trực Tuyến (Đang mở quán / Đang dạo phố / Ngoại tuyến),
    /// 1 chạm "Đến Thăm Ngay" (ưu tiên nối trực tiếp vào phòng UGS Relay) và Thiệp Mời Vào Quán theo thời gian thực.
    /// Hoạt động đồng bộ trên cả WebGL HTTPS REST lẫn Native SDK.
    /// </summary>
    public partial class FriendManager
    {
        private readonly Dictionary<string, PlayerPresenceInfo> _presenceByUid = new Dictionary<string, PlayerPresenceInfo>(StringComparer.Ordinal);
        private readonly HashSet<string> _shownInviteIds = new HashSet<string>(StringComparer.Ordinal);

        public event Action<RoomInvitePayload> OnRoomInviteReceived;
        public RoomInvitePayload LatestPendingInvite { get; private set; }

        private void StartPresenceAndInvitePolling()
        {
            PublishMyPresence();
            InvokeRepeating(nameof(PublishMyPresence), 18f, 20f);
            InvokeRepeating(nameof(PollPresenceAndInvites), 6f, 12f);
        }

        public void PublishMyPresence()
        {
            if (FirebaseManager.Instance == null) return;

            int statusCode = 1; // Đang mở quán
            if (PlayerMove.Instance != null && NetworkPlayerController.EvaluateZoneFromPosition(PlayerMove.Instance.transform.position) > 0)
            {
                statusCode = 2; // Đang dạo phố
            }

            string joinCode = OnlineSessionManager.Instance != null ? OnlineSessionManager.Instance.currentJoinCode : string.Empty;
            string branchName = CatCafe.Branches.BranchProgressionManager.Instance != null &&
                                CatCafe.Branches.BranchProgressionManager.Instance.GetCurrentBranch() != null
                ? CatCafe.Branches.BranchProgressionManager.Instance.GetCurrentBranch().branchName
                : LocalizationManager.Tr("branch_1_name", "Tiểu Quán Trà Cổ Điển");

            FirebaseManager.Instance.UpdateOnlinePresence(statusCode, joinCode, branchName);
        }

        public void PollPresenceAndInvites()
        {
            if (FirebaseManager.Instance == null) return;

            FirebaseManager.Instance.FetchFriendsPresenceAsync(map =>
            {
                if (this == null || map == null) return;
                _presenceByUid.Clear();
                foreach (var kv in map)
                {
                    _presenceByUid[kv.Key] = kv.Value;
                }

                for (int i = 0; i < friendsList.Count; i++)
                {
                    FriendProfile f = friendsList[i];
                    if (f != null && _presenceByUid.TryGetValue(f.userId, out PlayerPresenceInfo p))
                    {
                        f.isOnline = p.statusCode > 0;
                        f.lastActiveTimestamp = p.lastUpdatedUnix;
                    }
                }
                OnFriendsUpdated?.Invoke();
            });

            FirebaseManager.Instance.PollIncomingInvitesAsync(invites =>
            {
                if (this == null || invites == null || invites.Count == 0) return;
                for (int i = 0; i < invites.Count; i++)
                {
                    RoomInvitePayload inv = invites[i];
                    if (inv == null || string.IsNullOrWhiteSpace(inv.inviteId)) continue;
                    if (_shownInviteIds.Add(inv.inviteId))
                    {
                        LatestPendingInvite = inv;
                        OnRoomInviteReceived?.Invoke(inv);
                        string msg = string.Format(
                            LocalizationManager.Tr("invite_received_toast", "{0} gửi thiệp mời bạn ghé thăm {1}!"),
                            inv.fromPlayerName,
                            inv.branchDisplayName);
                        ToastManager.Instance?.ShowToast(msg, "", new Color(0.95f, 0.72f, 0.30f, 0.96f));
                    }
                }
            });
        }

        public int GetFriendPresenceCode(string userId)
        {
            if (!string.IsNullOrWhiteSpace(userId) && _presenceByUid.TryGetValue(userId, out PlayerPresenceInfo p))
            {
                return p.statusCode;
            }
            return 0;
        }

        public string GetFriendPresenceLabel(FriendProfile friend)
        {
            if (friend == null) return FirebaseManager.GetPresenceStatusLabel(0);
            int code = GetFriendPresenceCode(friend.userId);
            if (code == 0 && friend.isOnline) code = 1;
            return FirebaseManager.GetPresenceStatusLabel(code);
        }

        public string GetFriendJoinCode(string userId)
        {
            if (!string.IsNullOrWhiteSpace(userId) && _presenceByUid.TryGetValue(userId, out PlayerPresenceInfo p))
            {
                return p.joinCode;
            }
            return string.Empty;
        }

        public async void VisitFriendNow(FriendProfile friend)
        {
            if (friend == null) return;
            string liveJoinCode = GetFriendJoinCode(friend.userId);
            if (!string.IsNullOrWhiteSpace(liveJoinCode) && OnlineSessionManager.Instance != null)
            {
                bool joined = await OnlineSessionManager.Instance.JoinByCodeAndEnterAsync(liveJoinCode);
                if (joined) return;
            }

            VisitFriendCafe(friend);
        }

        public void SendInviteToFriend(FriendProfile friend)
        {
            if (friend == null || FirebaseManager.Instance == null) return;

            string joinCode = OnlineSessionManager.Instance != null ? OnlineSessionManager.Instance.currentJoinCode : string.Empty;
            if (string.IsNullOrWhiteSpace(joinCode))
            {
                ToastManager.Instance?.ShowToast(
                    LocalizationManager.Tr("invite_need_host_room", "Hãy khai quán mở phòng trực tuyến trước khi gửi thiệp mời!"),
                    "",
                    new Color(0.92f, 0.56f, 0.28f));
                return;
            }

            string branchName = CatCafe.Branches.BranchProgressionManager.Instance != null &&
                                CatCafe.Branches.BranchProgressionManager.Instance.GetCurrentBranch() != null
                ? CatCafe.Branches.BranchProgressionManager.Instance.GetCurrentBranch().branchName
                : LocalizationManager.Tr("branch_1_name", "Tiểu Quán Trà Cổ Điển");

            FirebaseManager.Instance.SendRoomInvite(friend.userId, joinCode, branchName, ok =>
            {
                string msg = ok
                    ? string.Format(LocalizationManager.Tr("invite_sent_ok", "Đã gửi thiệp mời đến {0}!"), friend.playerName)
                    : LocalizationManager.Tr("invite_sent_fail", "Chưa thể gửi thiệp mời lúc này, vui lòng thử lại sau.");
                ToastManager.Instance?.ShowToast(msg, "", ok ? new Color(0.35f, 0.78f, 0.52f) : new Color(0.92f, 0.42f, 0.35f));
            });
        }

        public async void AcceptLatestInvite()
        {
            if (LatestPendingInvite == null || OnlineSessionManager.Instance == null) return;
            RoomInvitePayload inv = LatestPendingInvite;
            LatestPendingInvite = null;
            FirebaseManager.Instance?.ClearIncomingInvite(inv.inviteId);
            await OnlineSessionManager.Instance.JoinByCodeAndEnterAsync(inv.joinCode);
        }

        protected override void OnSingletonDestroy()
        {
            CancelInvoke(nameof(PublishMyPresence));
            CancelInvoke(nameof(PollPresenceAndInvites));
            FirebaseManager.Instance?.UpdateOnlinePresence(0, string.Empty, string.Empty);
        }
    }
}
