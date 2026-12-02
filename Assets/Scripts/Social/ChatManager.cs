using System;
using System.Collections.Generic;
using UnityEngine;
using CatCafe.Social;
#if !UNITY_WEBGL || UNITY_EDITOR
using Firebase.Database;
using Firebase.Extensions;
#endif

namespace CatCafe.Social
{
    public class ChatManager : MonoBehaviour
    {
        public static ChatManager Instance { get; private set; }

        [Header("Chat State")]
        public List<ChatMessage> messages = new List<ChatMessage>();
        public int maxHistory = 60;

        public event Action<ChatMessage> OnMessageReceived;

#if !UNITY_WEBGL || UNITY_EDITOR
        private DatabaseReference chatDbRef;
#endif
        private bool isListening = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            SetupFirebaseChatListener();

            // Tin nhắn chào mừng mặc định
            AddLocalMessage("Hệ Thống Online", "Chào mừng đến Kênh Trò Chuyện Online! Hãy vào phòng Co-op hoặc cấu hình Firebase để chat trực tiếp cùng các chủ quán thật! 🌐🐱", "system");

            if (FirebaseManager.Instance != null && FirebaseManager.Instance.CanUseCloudRest)
            {
                PollGlobalChatRest();
                InvokeRepeating(nameof(PollGlobalChatRest), 4f, 4f);
            }
        }

        private void PollGlobalChatRest()
        {
            if (FirebaseManager.Instance == null || !FirebaseManager.Instance.CanUseCloudRest) return;
            FirebaseManager.Instance.RestGetJson("chat/global", raw =>
            {
                var remote = FirebaseManager.ParseJsonMapItems<ChatMessage>(raw, 30);
                remote.Sort((a, b) => a.timestamp.CompareTo(b.timestamp));
                foreach (var msg in remote)
                {
                    if (msg != null && !string.IsNullOrEmpty(msg.messageId) && !messages.Exists(m => m.messageId == msg.messageId))
                    {
                        messages.Add(msg);
                        if (messages.Count > maxHistory) messages.RemoveAt(0);
                        OnMessageReceived?.Invoke(msg);
                    }
                }
            });
        }

        private void SetupFirebaseChatListener()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if (FirebaseManager.Instance != null && FirebaseManager.Instance.IsNativeSdkInitialized && !isListening)
            {
                try
                {
                    chatDbRef = FirebaseDatabase.DefaultInstance.RootReference.Child("chat").Child("global");
                    chatDbRef.LimitToLast(30).ChildAdded += HandleFirebaseChildAdded;
                    isListening = true;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[ChatManager] Không thể gắn listener chat Firebase: " + ex.Message);
                }
            }
#endif
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        private void HandleFirebaseChildAdded(object sender, ChildChangedEventArgs args)
        {
            if (args.DatabaseError != null) return;

            try
            {
                string json = args.Snapshot.GetRawJsonValue();
                ChatMessage msg = JsonUtility.FromJson<ChatMessage>(json);
                if (msg != null && !messages.Exists(m => m.messageId == msg.messageId))
                {
                    messages.Add(msg);
                    if (messages.Count > maxHistory) messages.RemoveAt(0);
                    OnMessageReceived?.Invoke(msg);

                    // Hiển thị bong bóng thoại nếu có người chơi xung quanh
                    ShowSpeechBubbleForSender(msg.senderName, msg.content);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ChatManager] Parse chat error: " + ex.Message);
            }
        }
#endif

        public void SendChatMessage(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            text = text.Trim();

            string senderUid = FirebaseManager.Instance != null ? FirebaseManager.Instance.currentUserId : "local_user";
            string senderName = FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : "Tôi";

            ChatMessage newMsg = new ChatMessage
            {
                messageId = Guid.NewGuid().ToString().Substring(0, 10),
                senderId = senderUid,
                senderName = senderName,
                content = text,
                channel = "global",
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };

            bool sentOnline = false;

            // 1. Gửi trực tiếp qua NGO Co-op Room nếu đang chơi chung phòng Online
            if (CatCafe.Multiplayer.CafeNetworkState.Instance != null && CatCafe.Multiplayer.CafeNetworkState.Instance.IsSpawned)
            {
                CatCafe.Multiplayer.CafeNetworkState.Instance.SendCoopChatRpc(
                    new Unity.Collections.FixedString64Bytes(senderName.Length > 28 ? senderName.Substring(0, 28) : senderName),
                    new Unity.Collections.FixedString128Bytes(text.Length > 60 ? text.Substring(0, 60) : text));
                sentOnline = true;
            }

            // 2. Đẩy lên Kênh Thế Giới Online (Firebase REST / Native SDK)
            if (FirebaseManager.Instance != null && FirebaseManager.Instance.CanUseCloudRest)
            {
                string json = JsonUtility.ToJson(newMsg);
                FirebaseManager.Instance.RestPutJson($"chat/global/{newMsg.messageId}", json);
                if (!sentOnline)
                {
                    messages.Add(newMsg);
                    if (messages.Count > maxHistory) messages.RemoveAt(0);
                    OnMessageReceived?.Invoke(newMsg);
                    ShowSpeechBubbleForSender(senderName, text);
                }
                sentOnline = true;
            }
#if !UNITY_WEBGL || UNITY_EDITOR
            else if (FirebaseManager.Instance != null && FirebaseManager.Instance.isInitialized && chatDbRef != null)
            {
                string json = JsonUtility.ToJson(newMsg);
                chatDbRef.Child(newMsg.messageId).SetRawJsonValueAsync(json);
                sentOnline = true;
            }
#endif

            if (!sentOnline)
            {
                messages.Add(newMsg);
                if (messages.Count > maxHistory) messages.RemoveAt(0);
                OnMessageReceived?.Invoke(newMsg);
                ShowSpeechBubbleForSender(senderName, text);
                AddLocalMessage("Hệ Thống Online", "Bạn chưa vào phòng Co-op hoặc cấu hình Firebase Cloud — hãy kết nối Online để người chơi khác nhận được tin nhắn!", "system");
            }

            // Ghi nhận nhiệm vụ tương tác
            DailyQuestManager.Instance?.AddQuestProgress("quest_chat", 1);
        }

        public void AddLocalMessage(string sender, string content, string type = "local")
        {
            ChatMessage localMsg = new ChatMessage
            {
                messageId = Guid.NewGuid().ToString().Substring(0, 8),
                senderId = type,
                senderName = sender,
                content = content,
                channel = "global",
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };

            messages.Add(localMsg);
            if (messages.Count > maxHistory) messages.RemoveAt(0);
            OnMessageReceived?.Invoke(localMsg);
        }

        private void ShowSpeechBubbleForSender(string sender, string text)
        {
            // Tìm Player trong scene để hiện bong bóng thoại
            var player = FindFirstObjectByType<PlayerMove>();
            if (player != null)
            {
                ChatBubble.ShowBubble(player.transform, text);
            }
        }

        private void OnDestroy()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if (chatDbRef != null && isListening)
            {
                chatDbRef.ChildAdded -= HandleFirebaseChildAdded;
            }
#endif
        }
    }
}
