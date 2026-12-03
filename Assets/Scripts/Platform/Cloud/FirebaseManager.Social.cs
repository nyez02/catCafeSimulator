using System;
using System.Collections.Generic;
using UnityEngine;
using CatCafe.Localization;
#if !UNITY_WEBGL || UNITY_EDITOR
using Firebase.Database;
using Firebase.Extensions;
#endif

[Serializable]
public class PublicCafeRoomInfo
{
    public string roomId;
    public string hostName;
    public string branchId;
    public string branchDisplayName;
    public int playerCount;
    public int maxPlayers;
    public string specialEventLabel;
    public string joinCode;
    public long lastHeartbeatUnix;
}

[Serializable]
public class PlayerPresenceInfo
{
    public string userId;
    public string playerName;
    public int statusCode; // 0 = Ngoại tuyến, 1 = Đang mở quán, 2 = Đang dạo phố
    public string joinCode;
    public string branchDisplayName;
    public long lastUpdatedUnix;
}

[Serializable]
public class RoomInvitePayload
{
    public string inviteId;
    public string fromUserId;
    public string fromPlayerName;
    public string branchDisplayName;
    public string joinCode;
    public long sentAtUnix;
}

/// <summary>
/// Phần mở rộng Social của FirebaseManager:
/// - Quản lý Sảnh Quán Công Khai (public_rooms/) kèm tự hủy quá hạn heartbeat > 45s.
/// - Quản lý Trạng Thái Bạn Bè (presence/) và Thiệp Mời Vào Quán (invites/).
/// - Chạy đồng nhất trên cả WebGL (HTTPS REST ?auth=idToken) lẫn Native SDK.
/// </summary>
public partial class FirebaseManager
{
    public const long PUBLIC_ROOM_EXPIRY_SECONDS = 45;
    public const long PRESENCE_ONLINE_WINDOW_SECONDS = 75;

    public void PublishPublicRoom(PublicCafeRoomInfo info, Action<bool> onDone = null)
    {
        if (info == null || string.IsNullOrWhiteSpace(info.roomId))
        {
            onDone?.Invoke(false);
            return;
        }

        info.lastHeartbeatUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (info.maxPlayers <= 0) info.maxPlayers = 4;
        string json = JsonUtility.ToJson(info);

        if (CanUseCloudRest)
        {
            RestPutJson($"public_rooms/{Uri.EscapeDataString(info.roomId)}", json, onDone);
            return;
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        if (IsNativeSdkInitialized && dbRef != null)
        {
            dbRef.Child("public_rooms").Child(info.roomId).SetRawJsonValueAsync(json).ContinueWithOnMainThread(t =>
            {
                onDone?.Invoke(t.IsCompleted && !t.IsFaulted);
            });
            return;
        }
#endif
        onDone?.Invoke(false);
    }

    public void HeartbeatPublicRoom(
        string roomId,
        string hostName,
        string branchId,
        string branchDisplayName,
        int playerCount,
        int maxPlayers,
        string specialEventLabel,
        string joinCode)
    {
        if (string.IsNullOrWhiteSpace(roomId)) return;

        PublicCafeRoomInfo info = new PublicCafeRoomInfo
        {
            roomId = roomId,
            hostName = string.IsNullOrWhiteSpace(hostName) ? playerName : hostName,
            branchId = string.IsNullOrWhiteSpace(branchId) ? "branch_1_vintage" : branchId,
            branchDisplayName = string.IsNullOrWhiteSpace(branchDisplayName)
                ? LocalizationManager.Tr("branch_1_name", "Tiểu Quán Trà Cổ Điển")
                : branchDisplayName,
            playerCount = Mathf.Clamp(playerCount, 1, Mathf.Max(1, maxPlayers)),
            maxPlayers = Mathf.Max(2, maxPlayers),
            specialEventLabel = string.IsNullOrWhiteSpace(specialEventLabel)
                ? LocalizationManager.Tr("room_event_peaceful", "Bình Yên Đón Khách")
                : specialEventLabel,
            joinCode = joinCode ?? string.Empty,
            lastHeartbeatUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };

        PublishPublicRoom(info);
    }

    public void RemovePublicRoom(string roomId)
    {
        if (string.IsNullOrWhiteSpace(roomId)) return;

        if (CanUseCloudRest)
        {
            RestDeleteJson($"public_rooms/{Uri.EscapeDataString(roomId)}");
            return;
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        if (IsNativeSdkInitialized && dbRef != null)
        {
            dbRef.Child("public_rooms").Child(roomId).RemoveValueAsync();
        }
#endif
    }

    public void FetchPublicRoomsAsync(Action<List<PublicCafeRoomInfo>> onLoaded)
    {
        long nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        if (CanUseCloudRest)
        {
            RestGetJson("public_rooms", raw =>
            {
                List<PublicCafeRoomInfo> rooms = FilterActivePublicRooms(ParseJsonMapItems<PublicCafeRoomInfo>(raw, 24), nowUnix);
                onLoaded?.Invoke(rooms);
            });
            return;
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        if (IsNativeSdkInitialized && dbRef != null)
        {
            dbRef.Child("public_rooms").GetValueAsync().ContinueWithOnMainThread(task =>
            {
                var all = new List<PublicCafeRoomInfo>();
                if (task.IsCompleted && !task.IsFaulted && task.Result != null && task.Result.Exists)
                {
                    foreach (DataSnapshot child in task.Result.Children)
                    {
                        try
                        {
                            PublicCafeRoomInfo item = JsonUtility.FromJson<PublicCafeRoomInfo>(child.GetRawJsonValue());
                            if (item != null) all.Add(item);
                        }
                        catch { }
                    }
                }
                onLoaded?.Invoke(FilterActivePublicRooms(all, nowUnix));
            });
            return;
        }
#endif
        onLoaded?.Invoke(new List<PublicCafeRoomInfo>());
    }

    public static List<PublicCafeRoomInfo> FilterActivePublicRooms(List<PublicCafeRoomInfo> rawRooms, long nowUnix)
    {
        var active = new List<PublicCafeRoomInfo>();
        if (rawRooms == null) return active;

        for (int i = 0; i < rawRooms.Count; i++)
        {
            PublicCafeRoomInfo room = rawRooms[i];
            if (room == null || string.IsNullOrWhiteSpace(room.joinCode)) continue;
            if (room.maxPlayers <= 0) room.maxPlayers = 4;
            if (room.playerCount >= room.maxPlayers) continue;
            if (nowUnix - room.lastHeartbeatUnix > PUBLIC_ROOM_EXPIRY_SECONDS) continue;
            active.Add(room);
        }

        active.Sort((a, b) => b.lastHeartbeatUnix.CompareTo(a.lastHeartbeatUnix));
        return active;
    }

    public void UpdateOnlinePresence(int statusCode, string joinCode = "", string branchDisplayName = "")
    {
        if (string.IsNullOrWhiteSpace(currentUserId)) return;

        PlayerPresenceInfo presence = new PlayerPresenceInfo
        {
            userId = currentUserId,
            playerName = playerName,
            statusCode = Mathf.Clamp(statusCode, 0, 2),
            joinCode = joinCode ?? string.Empty,
            branchDisplayName = branchDisplayName ?? string.Empty,
            lastUpdatedUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };

        string json = JsonUtility.ToJson(presence);
        if (CanUseCloudRest)
        {
            RestPutJson($"presence/{Uri.EscapeDataString(currentUserId)}", json);
            return;
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        if (IsNativeSdkInitialized && dbRef != null)
        {
            dbRef.Child("presence").Child(currentUserId).SetRawJsonValueAsync(json);
        }
#endif
    }

    public void FetchFriendsPresenceAsync(Action<Dictionary<string, PlayerPresenceInfo>> onLoaded)
    {
        var result = new Dictionary<string, PlayerPresenceInfo>(StringComparer.Ordinal);
        long nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        if (CanUseCloudRest)
        {
            RestGetJson("presence", raw =>
            {
                var items = ParseJsonMapItems<PlayerPresenceInfo>(raw, 64);
                for (int i = 0; i < items.Count; i++)
                {
                    PlayerPresenceInfo p = items[i];
                    if (p == null || string.IsNullOrWhiteSpace(p.userId)) continue;
                    if (nowUnix - p.lastUpdatedUnix > PRESENCE_ONLINE_WINDOW_SECONDS) p.statusCode = 0;
                    result[p.userId] = p;
                }
                onLoaded?.Invoke(result);
            });
            return;
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        if (IsNativeSdkInitialized && dbRef != null)
        {
            dbRef.Child("presence").GetValueAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsCompleted && !task.IsFaulted && task.Result != null && task.Result.Exists)
                {
                    foreach (DataSnapshot child in task.Result.Children)
                    {
                        try
                        {
                            PlayerPresenceInfo p = JsonUtility.FromJson<PlayerPresenceInfo>(child.GetRawJsonValue());
                            if (p == null || string.IsNullOrWhiteSpace(p.userId)) continue;
                            if (nowUnix - p.lastUpdatedUnix > PRESENCE_ONLINE_WINDOW_SECONDS) p.statusCode = 0;
                            result[p.userId] = p;
                        }
                        catch { }
                    }
                }
                onLoaded?.Invoke(result);
            });
            return;
        }
#endif
        onLoaded?.Invoke(result);
    }

    public void SendRoomInvite(string targetUserId, string joinCode, string branchDisplayName, Action<bool> onDone = null)
    {
        if (string.IsNullOrWhiteSpace(targetUserId) || string.IsNullOrWhiteSpace(joinCode))
        {
            onDone?.Invoke(false);
            return;
        }

        string inviteId = $"inv_{Guid.NewGuid().ToString("N").Substring(0, 8)}";
        RoomInvitePayload payload = new RoomInvitePayload
        {
            inviteId = inviteId,
            fromUserId = currentUserId,
            fromPlayerName = playerName,
            branchDisplayName = string.IsNullOrWhiteSpace(branchDisplayName)
                ? LocalizationManager.Tr("branch_1_name", "Tiểu Quán Trà Cổ Điển")
                : branchDisplayName,
            joinCode = joinCode,
            sentAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };

        string json = JsonUtility.ToJson(payload);
        if (CanUseCloudRest)
        {
            RestPutJson($"invites/{Uri.EscapeDataString(targetUserId)}/{inviteId}", json, onDone);
            return;
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        if (IsNativeSdkInitialized && dbRef != null)
        {
            dbRef.Child("invites").Child(targetUserId).Child(inviteId).SetRawJsonValueAsync(json).ContinueWithOnMainThread(t =>
            {
                onDone?.Invoke(t.IsCompleted && !t.IsFaulted);
            });
            return;
        }
#endif
        onDone?.Invoke(false);
    }

    public void PollIncomingInvitesAsync(Action<List<RoomInvitePayload>> onLoaded)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            onLoaded?.Invoke(new List<RoomInvitePayload>());
            return;
        }

        long nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (CanUseCloudRest)
        {
            RestGetJson($"invites/{Uri.EscapeDataString(currentUserId)}", raw =>
            {
                var list = ParseJsonMapItems<RoomInvitePayload>(raw, 10);
                list.RemoveAll(inv => inv == null || string.IsNullOrWhiteSpace(inv.joinCode) || (nowUnix - inv.sentAtUnix > 180));
                onLoaded?.Invoke(list);
            });
            return;
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        if (IsNativeSdkInitialized && dbRef != null)
        {
            dbRef.Child("invites").Child(currentUserId).GetValueAsync().ContinueWithOnMainThread(task =>
            {
                var list = new List<RoomInvitePayload>();
                if (task.IsCompleted && !task.IsFaulted && task.Result != null && task.Result.Exists)
                {
                    foreach (DataSnapshot child in task.Result.Children)
                    {
                        try
                        {
                            RoomInvitePayload inv = JsonUtility.FromJson<RoomInvitePayload>(child.GetRawJsonValue());
                            if (inv != null && !string.IsNullOrWhiteSpace(inv.joinCode) && (nowUnix - inv.sentAtUnix <= 180))
                            {
                                list.Add(inv);
                            }
                        }
                        catch { }
                    }
                }
                onLoaded?.Invoke(list);
            });
            return;
        }
#endif
        onLoaded?.Invoke(new List<RoomInvitePayload>());
    }

    public void ClearIncomingInvite(string inviteId)
    {
        if (string.IsNullOrWhiteSpace(currentUserId) || string.IsNullOrWhiteSpace(inviteId)) return;

        if (CanUseCloudRest)
        {
            RestDeleteJson($"invites/{Uri.EscapeDataString(currentUserId)}/{Uri.EscapeDataString(inviteId)}");
            return;
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        if (IsNativeSdkInitialized && dbRef != null)
        {
            dbRef.Child("invites").Child(currentUserId).Child(inviteId).RemoveValueAsync();
        }
#endif
    }

    public static string GetPresenceStatusLabel(int statusCode)
    {
        switch (statusCode)
        {
            case 1: return LocalizationManager.Tr("presence_hosting", "Đang mở quán");
            case 2: return LocalizationManager.Tr("presence_strolling", "Đang dạo phố");
            default: return LocalizationManager.Tr("presence_offline", "Ngoại tuyến");
        }
    }
}
