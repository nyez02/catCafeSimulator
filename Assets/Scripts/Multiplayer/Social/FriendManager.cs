using CatCafe.Core;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using CatCafe.Social;
#if !UNITY_WEBGL || UNITY_EDITOR
using Firebase.Database;
using Firebase.Extensions;
#endif

namespace CatCafe.Social
{
    public partial class FriendManager : PersistentSingleton<FriendManager>
    {

        [Header("Player Identity")]
        public string myFriendCode = "CAT-8888";
        public bool isVisitingFriend = false;
        public string currentVisitingFriendUid = "";
        public string currentVisitingFriendName = "";

        [Header("Friends State")]
        public List<FriendProfile> friendsList = new List<FriendProfile>();
        public List<VisitorInteraction> recentVisitorLogs = new List<VisitorInteraction>();

        public event Action OnFriendsUpdated;
        public event Action<string> OnCafeVisitStarted;
        public event Action OnCafeVisitEnded;

        private const string PREF_FRIEND_CODE = GameConstants.Prefs.FriendCode;
        private const string PREF_FRIENDS_CACHE = GameConstants.Prefs.FriendsCache;

        // Backup dữ liệu quán của chính mình trước khi sang thăm quán bạn
        private string myCafeDataBackup = "";

        protected override void OnSingletonAwake()
        {

            InitializeFriendCode();
            LoadCachedFriends();
        }

        private void Start()
        {
            PublishMyProfile();
            StartPresenceAndInvitePolling();
        }

        private void InitializeFriendCode()
        {
            if (PlayerPrefs.HasKey(PREF_FRIEND_CODE))
            {
                myFriendCode = PlayerPrefs.GetString(PREF_FRIEND_CODE);
            }
            else
            {
                int codeNum = UnityEngine.Random.Range(1000, 9999);
                myFriendCode = "CAT-"+ codeNum;
                PlayerPrefs.SetString(PREF_FRIEND_CODE, myFriendCode);
                PlayerPrefs.Save();
            }
        }

        /// <summary>
        /// Đồng bộ thông tin cá nhân lên Firebase để người khác có thể tìm kiếm
        /// </summary>
        public void PublishMyProfile()
        {
            string uid = FirebaseManager.Instance != null ? FirebaseManager.Instance.currentUserId : "guest_"+ myFriendCode;
            string pName = FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : "Chủ Quán Mèo";

            int lvl = LevelManager.Instance != null ? LevelManager.Instance.cafeLevel : 1;
            int catCount = CatManager.Instance != null ? CatManager.Instance.GetCatCount() : 3;
            float money = MoneyManager.Instance != null ? MoneyManager.Instance.CurrentMoney : 100f;

            FriendProfile myProfile = new FriendProfile
            {
                userId = uid,
                friendCode = myFriendCode,
                playerName = pName,
                cafeLevel = lvl,
                catCount = catCount,
                totalMoney = money,
                isOnline = true,
                lastActiveTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };

            string json = JsonUtility.ToJson(myProfile);
#if !UNITY_WEBGL || UNITY_EDITOR
            if (FirebaseManager.Instance != null && FirebaseManager.Instance.IsNativeSdkInitialized)
            {
                try
                {
                    var db = FirebaseDatabase.DefaultInstance.RootReference;
                    db.Child("profiles").Child(uid).SetRawJsonValueAsync(json);
                    db.Child("friend_codes").Child(myFriendCode).SetValueAsync(uid);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[FriendManager] Publish profile error: "+ ex.Message);
                }
            }
#endif
            if (FirebaseManager.Instance != null && FirebaseManager.Instance.CanUseCloudRest)
            {
                FirebaseManager.Instance.RestPutJson($"profiles/{Uri.EscapeDataString(uid)}", json);
                FirebaseManager.Instance.RestPutJson($"friend_codes/{Uri.EscapeDataString(myFriendCode)}", $"\"{uid}\"");
            }
        }

        public void SyncRoomPeersAsOnlineFriends()
        {
            var osm = CatCafe.Multiplayer.OnlineSessionManager.Instance;
            if (osm == null || osm.CurrentSession == null || osm.CurrentSession.Players == null) return;

            string myId = Unity.Services.Authentication.AuthenticationService.Instance != null &&
                          Unity.Services.Authentication.AuthenticationService.Instance.IsSignedIn
                ? Unity.Services.Authentication.AuthenticationService.Instance.PlayerId
                : "";

            bool changed = false;
            foreach (var p in osm.CurrentSession.Players)
            {
                if (p == null || string.IsNullOrEmpty(p.Id) || p.Id == myId) continue;
                var existing = friendsList.Find(f => f.userId == p.Id);
                string shortTag = p.Id.Length > 6 ? p.Id.Substring(0, 6).ToUpperInvariant() : p.Id;
                if (existing == null)
                {
                    friendsList.Add(new FriendProfile
                    {
                        userId = p.Id,
                        friendCode = "ROOM-"+ shortTag,
                        playerName = $"Bạn Bằng Hữu #{shortTag}",
                        cafeLevel = LevelManager.Instance != null ? LevelManager.Instance.cafeLevel : 1,
                        catCount = CatManager.Instance != null ? CatManager.Instance.GetCatCount() : 3,
                        isOnline = true,
                        lastActiveTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                    });
                    changed = true;
                }
                else
                {
                    existing.isOnline = true;
                    existing.lastActiveTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    changed = true;
                }
            }

            if (changed)
            {
                SaveFriendsCache();
                OnFriendsUpdated?.Invoke();
            }
        }

        public void RefreshOnlineDirectoryFromLeaderboard(Action<int> onLoaded = null)
        {
            if (FirebaseManager.Instance == null || !FirebaseManager.Instance.isInitialized)
            {
                SyncRoomPeersAsOnlineFriends();
                onLoaded?.Invoke(friendsList.Count);
                return;
            }

            string myUid = FirebaseManager.Instance.currentUserId;
            FirebaseManager.Instance.FetchLeaderboard(20, entries =>
            {
                int added = 0;
                if (entries != null)
                {
                    foreach (var e in entries)
                    {
                        if (e == null || string.IsNullOrEmpty(e.userId) || e.userId == myUid) continue;
                        if (!friendsList.Exists(f => f.userId == e.userId))
                        {
                            friendsList.Add(new FriendProfile
                            {
                                userId = e.userId,
                                friendCode = "ONL-"+ (e.userId.Length > 4 ? e.userId.Substring(0, 4).ToUpperInvariant() : "USER"),
                                playerName = e.playerName,
                                cafeLevel = e.cafeLevel,
                                catCount = e.catCount,
                                totalMoney = e.totalMoney,
                                isOnline = true,
                                lastActiveTimestamp = e.timestamp
                            });
                            added++;
                        }
                    }
                }
                if (added > 0)
                {
                    SaveFriendsCache();
                    OnFriendsUpdated?.Invoke();
                }
                onLoaded?.Invoke(added);
            });
        }

        /// <summary>
        /// Kết bạn bằng Mã Bạn Bè (Friend Code) trên máy chủ Online
        /// </summary>
        public void AddFriendByCode(string targetCode, Action<bool, string> onComplete)
        {
            if (string.IsNullOrWhiteSpace(targetCode))
            {
                onComplete?.Invoke(false, "Vui lòng nhập Mã Bằng Hữu!");
                return;
            }

            targetCode = targetCode.Trim().ToUpper();
            if (targetCode == myFriendCode)
            {
                onComplete?.Invoke(false, "Không thể tự kết bạn với chính mình!");
                return;
            }

            if (friendsList.Exists(f => f.friendCode == targetCode))
            {
                onComplete?.Invoke(false, "Bạn đã có người này trong danh sách bạn bè rồi!");
                return;
            }

            if (FirebaseManager.Instance != null && FirebaseManager.Instance.CanUseCloudRest)
            {
                FirebaseManager.Instance.RestGetJson($"friend_codes/{Uri.EscapeDataString(targetCode)}", uidRaw =>
                {
                    string targetUid = uidRaw != null ? uidRaw.Trim().Trim('"') : "";
                    if (string.IsNullOrEmpty(targetUid) || targetUid == "null")
                    {
                        onComplete?.Invoke(false, "Không tìm thấy Mã Bằng Hữu này trên máy chủ Từ Xa!");
                        return;
                    }
                    FirebaseManager.Instance.RestGetJson($"profiles/{Uri.EscapeDataString(targetUid)}", profJson =>
                    {
                        FriendProfile newFriend = !string.IsNullOrWhiteSpace(profJson) && profJson.Trim() != "null"
                            ? JsonUtility.FromJson<FriendProfile>(profJson)
                            : null;
                        if (newFriend != null)
                        {
                            AddFriendToList(newFriend);
                            onComplete?.Invoke(true, $"Đã kết bạn Từ Xa với {newFriend.playerName}!");
                        }
                        else
                        {
                            onComplete?.Invoke(false, "Không thể tải hồ sơ người chơi!");
                        }
                    });
                });
                return;
            }

#if !UNITY_WEBGL || UNITY_EDITOR
            if (FirebaseManager.Instance != null && FirebaseManager.Instance.IsNativeSdkInitialized)
            {
                var db = FirebaseDatabase.DefaultInstance.RootReference;
                db.Child("friend_codes").Child(targetCode).GetValueAsync().ContinueWithOnMainThread(task =>
                {
                    if (task.IsCompleted && !task.IsFaulted && task.Result.Exists)
                    {
                        string targetUid = task.Result.Value.ToString();
                        db.Child("profiles").Child(targetUid).GetValueAsync().ContinueWithOnMainThread(profTask =>
                        {
                            if (profTask.IsCompleted && !profTask.IsFaulted && profTask.Result.Exists)
                            {
                                string json = profTask.Result.GetRawJsonValue();
                                FriendProfile newFriend = JsonUtility.FromJson<FriendProfile>(json);
                                if (newFriend != null)
                                {
                                    AddFriendToList(newFriend);
                                    onComplete?.Invoke(true, $"Đã kết bạn Từ Xa với {newFriend.playerName}!");
                                    return;
                                }
                            }
                            onComplete?.Invoke(false, "Không thể tải thông tin bạn bè!");
                        });
                    }
                    else
                    {
                        onComplete?.Invoke(false, "Không tìm thấy Mã Bằng Hữu này trên hệ thống!");
                    }
                });
                return;
            }
#endif
            onComplete?.Invoke(false, "Cần kết nối Từ Xa (Firebase DB / Phòng Bằng Hữu) để tra cứu Mã Bằng Hữu!");
        }

        private void AddFriendToList(FriendProfile friend)
        {
            if (!friendsList.Exists(f => f.userId == friend.userId))
            {
                friendsList.Add(friend);
                SaveFriendsCache();
                OnFriendsUpdated?.Invoke();

                // Ghi nhận nhiệm vụ bạn bè
                DailyQuestManager.Instance?.AddQuestProgress("quest_friend", 1);
            }
        }

    }
}
