using CatCafe.Core;
using CatCafe.UI;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CatCafe.Social;

namespace CatCafe.Social
{
    public partial class SocialUI : MonoSingleton<SocialUI>
    {

        [Header("Root")]
        [SerializeField] private GameObject windowRoot;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Tab Headers")]
        [SerializeField] private Button tabFriendsBtn;
        [SerializeField] private Button tabChatBtn;
        [SerializeField] private Button tabMailboxBtn;
        [SerializeField] private Button tabCoopBtn;
        [SerializeField] private Button closeBtn;

        [Header("Tab Panels")]
        [SerializeField] private GameObject panelFriends;
        [SerializeField] private GameObject panelChat;
        [SerializeField] private GameObject panelMailbox;
        [SerializeField] private GameObject panelCoop;

        [Header("Friends Tab Elements")]
        [SerializeField] private TextMeshProUGUI myCodeText;
        [SerializeField] private Button copyCodeBtn;
        [SerializeField] private TMP_InputField addFriendInput;
        [SerializeField] private Button addFriendBtn;
        [SerializeField] private Transform friendsContent;

        [Header("Chat Tab Elements")]
        [SerializeField] private Transform chatContent;
        [SerializeField] private TMP_InputField chatInputField;
        [SerializeField] private Button sendChatBtn;

        [Header("Mailbox Tab Elements")]
        [SerializeField] private Transform mailContent;
        [SerializeField] private Button claimAllBtn;

        [Header("Co-op Quests Elements")]
        [SerializeField] private Transform coopContent;

        private string currentTab = "friends";

        protected override void OnSingletonAwake()
        {

            BuildUIHierarchyIfNeeded();
            RegisterEvents();
        }

        private void Start()
        {
            if (windowRoot != null) windowRoot.SetActive(false);
        }

        public static void Show(string defaultTab = "friends")
        {
            if (Instance == null)
            {
                // Tự sinh SocialUI nếu chưa có trên Canvas
                Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
                if (canvas != null)
                {
                    GameObject obj = new GameObject("Social_Hub_System");
                    obj.transform.SetParent(canvas.transform, false);
                    Instance = obj.AddComponent<SocialUI>();
                    Instance.BuildUIHierarchyIfNeeded();
                    Instance.RegisterEvents();
                }
            }

            if (Instance != null)
            {
                Instance.OpenWindow(defaultTab);
            }
        }

        public void OpenWindow(string tabName = "friends")
        {
            if (windowRoot != null)
            {
                UIAnimationHelper.ShowModal(this, windowRoot, null, 0.22f, 0.88f);
            }
            SwitchTab(tabName);
            RefreshAllTabs();
        }

        public void CloseWindow()
        {
            if (windowRoot != null)
            {
                UIAnimationHelper.HideModal(this, windowRoot, null, 0.16f, 0.92f);
            }
        }

        private void SwitchTab(string tabName)
        {
            currentTab = tabName;
            if (panelFriends) panelFriends.SetActive(tabName == "friends");
            if (panelChat) panelChat.SetActive(tabName == "chat");
            if (panelMailbox) panelMailbox.SetActive(tabName == "mailbox");
            if (panelCoop) panelCoop.SetActive(tabName == "coop");

            GameObject activePanel = tabName switch
            {
                "friends"=> panelFriends,
                "chat"=> panelChat,
                "mailbox"=> panelMailbox,
                "coop"=> panelCoop,
                _ => null
            };
            if (activePanel != null && windowRoot != null && windowRoot.activeInHierarchy)
            {
                UIAnimationHelper.PunchScale(this, activePanel.transform, 1.02f, 0.16f, true);
            }

            // Đổi màu highlight cho các nút tab
            HighlightTabButton(tabFriendsBtn, tabName == "friends");
            HighlightTabButton(tabChatBtn, tabName == "chat");
            HighlightTabButton(tabMailboxBtn, tabName == "mailbox");
            HighlightTabButton(tabCoopBtn, tabName == "coop");
        }

        private void HighlightTabButton(Button btn, bool isActive)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = isActive ? UIDesignTokens.Primary : UIDesignTokens.SurfaceCard;
            }
        }

        public void RefreshAllTabs()
        {
            RefreshFriendsTab();
            RefreshChatTab();
            RefreshMailboxTab();
            RefreshCoopTab();
        }

        #region Tab Friends
        private void RefreshFriendsTab()
        {
            if (myCodeText != null && FriendManager.Instance != null)
            {
                myCodeText.text = "Mã của bạn: "+ FriendManager.Instance.myFriendCode;
            }

            if (friendsContent == null || FriendManager.Instance == null) return;

            // Xóa danh sách cũ
            foreach (Transform child in friendsContent)
            {
                Destroy(child.gameObject);
            }

            foreach (var friend in FriendManager.Instance.friendsList)
            {
                CreateFriendCard(friend, friendsContent);
            }
        }

        private void CreateFriendCard(FriendProfile friend, Transform parent)
        {
            GameObject card = new GameObject("FriendCard_" + friend.friendCode);
            card.transform.SetParent(parent, false);

            RectTransform rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(560f, 68f);

            Image bg = card.AddComponent<Image>();
            bg.color = UIDesignTokens.SurfaceElevated;
            UIRoundedSpriteHelper.ApplyRounded(bg, 14);
            UIDesignTokens.ApplyBorder(card, UIDesignTokens.Border, 1f);

            HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 8, 8);
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            int presenceCode = FriendManager.Instance != null ? FriendManager.Instance.GetFriendPresenceCode(friend.userId) : (friend.isOnline ? 1 : 0);
            string presenceLabel = FriendManager.Instance != null ? FriendManager.Instance.GetFriendPresenceLabel(friend) : friend.DisplayStatus;
            string presenceColor = presenceCode == 1 ? "#66BB6A" : (presenceCode == 2 ? "#FFB74D" : "#D8C3AE");
            string summary = $"<b>{friend.playerName}</b> ({friend.friendCode})\n<color=#FFD966>Cấp {friend.cafeLevel}</color> | <color=#81C784>{friend.catCount} Mèo</color> | <color={presenceColor}>{presenceLabel}</color>";

            // Info Text (224 + 104 + 96 + 78 + 18 spacing + 20 padding = 540 <= 560px)
            TextMeshProUGUI infoTxt = UIModalBuilder.CreateTMPText(card.transform, "InfoText", summary, UIDesignTokens.FontCaption, UIDesignTokens.TextPrimary, TextAlignmentOptions.MidlineLeft);
            infoTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(224f, 52f);

            // Nút 1 chạm Đến Thăm Ngay
            Button visitBtn = UIModalBuilder.CreateButton(card.transform, "Btn_Visit", CatCafe.Localization.LocalizationManager.Tr("btn_visit_friend_now", "Đến Thăm Ngay"), UIDesignTokens.Secondary, new Vector2(104f, 42f), UIDesignTokens.FontCaption);
            visitBtn.onClick.AddListener(() =>
            {
                CloseWindow();
                FriendManager.Instance?.VisitFriendNow(friend);
            });

            // Nút Gửi Thiệp Mời
            Button inviteBtn = UIModalBuilder.CreateButton(card.transform, "Btn_Invite", CatCafe.Localization.LocalizationManager.Tr("btn_send_invite", "Gửi Thiệp Mời"), UIDesignTokens.Success, new Vector2(96f, 42f), UIDesignTokens.FontCaption);
            inviteBtn.onClick.AddListener(() =>
            {
                FriendManager.Instance?.SendInviteToFriend(friend);
            });

            // Nút Tặng Quà
            Button giftBtn = UIModalBuilder.CreateButton(card.transform, "Btn_Gift", CatCafe.Localization.LocalizationManager.Tr("btn_send_gift", "Tặng Quà"), UIDesignTokens.Primary, new Vector2(78f, 42f), UIDesignTokens.FontCaption);
            giftBtn.onClick.AddListener(() =>
            {
                GiftManager.Instance?.SendGift(friend, "treat", 5, CatCafe.Localization.LocalizationManager.Tr("gift_default_note", "Tặng bằng hữu hộp cá ngừ cho mèo!"), null);
            });
        }

        private void OnAddFriendClicked()
        {
            if (addFriendInput == null || string.IsNullOrWhiteSpace(addFriendInput.text)) return;
            string code = addFriendInput.text.Trim();

            FriendManager.Instance?.AddFriendByCode(code, (success, msg) =>
            {
                ToastManager.Instance?.ShowToast(msg, "", success ? UIDesignTokens.Success : UIDesignTokens.Warning);
                if (success)
                {
                    addFriendInput.text = "";
                    RefreshFriendsTab();
                }
            });
        }

        private void OnCopyCodeClicked()
        {
            if (FriendManager.Instance != null)
            {
                GUIUtility.systemCopyBuffer = FriendManager.Instance.myFriendCode;
                ToastManager.Instance?.ShowToast($"Đã sao chép mã {FriendManager.Instance.myFriendCode} vào bộ nhớ tạm!", "", UIDesignTokens.Secondary);
            }
        }
        #endregion

        #region Tab Chat
        private void RefreshChatTab()
        {
            if (chatContent == null || ChatManager.Instance == null) return;

            foreach (Transform child in chatContent)
            {
                Destroy(child.gameObject);
            }

            foreach (var msg in ChatManager.Instance.messages)
            {
                CreateChatMessageItem(msg, chatContent);
            }
        }

        private void CreateChatMessageItem(ChatMessage msg, Transform parent)
        {
            GameObject item = new GameObject("ChatMsg");
            item.transform.SetParent(parent, false);

            RectTransform rt = item.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(560f, 48f);

            Image bg = item.AddComponent<Image>();
            bg.color = UIDesignTokens.SurfaceElevated;
            UIRoundedSpriteHelper.ApplyRounded(bg, 12);
            UIDesignTokens.ApplyBorder(item, UIDesignTokens.Border, 1f);

            string colorName = (msg.senderId == "system") ? "#FFD966" : "#80D8FF";
            string formatted = $"<color={colorName}><b>[{msg.senderName}]</b></color> <color=#D8C3AE>({msg.FormattedTime}):</color> {msg.content}";

            TextMeshProUGUI txt = UIModalBuilder.CreateTMPText(item.transform, "Text", formatted, UIDesignTokens.FontBody, UIDesignTokens.TextPrimary, TextAlignmentOptions.MidlineLeft);
            RectTransform txtRt = txt.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(12f, 4f);
            txtRt.offsetMax = new Vector2(-12f, -4f);
        }

        private void OnSendChatClicked()
        {
            if (chatInputField == null || string.IsNullOrWhiteSpace(chatInputField.text)) return;
            string txt = chatInputField.text;
            chatInputField.text = "";

            ChatManager.Instance?.SendChatMessage(txt);
        }
        #endregion

        #region Tab Mailbox
        private void RefreshMailboxTab()
        {
            if (mailContent == null || GiftManager.Instance == null) return;

            foreach (Transform child in mailContent)
            {
                Destroy(child.gameObject);
            }

            foreach (var gift in GiftManager.Instance.inboxGifts)
            {
                CreateMailCard(gift, mailContent);
            }
        }

        private void CreateMailCard(GiftItem gift, Transform parent)
        {
            GameObject card = new GameObject("MailCard_" + gift.giftId);
            card.transform.SetParent(parent, false);

            RectTransform rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(560f, 64f);

            Image bg = card.AddComponent<Image>();
            bg.color = gift.isClaimed ? UIDesignTokens.Surface : UIDesignTokens.SurfaceCard;
            UIRoundedSpriteHelper.ApplyRounded(bg, 14);
            UIDesignTokens.ApplyBorder(card, UIDesignTokens.Border, 1f);

            HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 6, 6);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            string status = gift.isClaimed ? "<color=#D8C3AE>[Đã nhận]</color>" : "<color=#FFD966>[Chưa nhận]</color>";
            string body = $"<b>Từ {gift.senderName}:</b> {gift.message}\n{status} Thưởng: +{gift.amount} {gift.giftType}";

            TextMeshProUGUI infoTxt = UIModalBuilder.CreateTMPText(card.transform, "Info", body, UIDesignTokens.FontBody, UIDesignTokens.TextPrimary, TextAlignmentOptions.MidlineLeft);
            infoTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(380f, 48f);

            // Button
            if (!gift.isClaimed)
            {
                Button claimBtn = UIModalBuilder.CreateButton(card.transform, "Btn_Claim", "Nhận", UIDesignTokens.Success, new Vector2(100f, 40f), UIDesignTokens.FontBody);
                claimBtn.onClick.AddListener(() =>
                {
                    GiftManager.Instance?.ClaimGift(gift);
                    RefreshMailboxTab();
                });
            }
            else
            {
                TextMeshProUGUI lblTxt = UIModalBuilder.CreateTMPText(card.transform, "ClaimedLbl", "Đã nhận", UIDesignTokens.FontCaption, UIDesignTokens.TextSecondary, TextAlignmentOptions.Center);
                lblTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(100f, 40f);
            }
        }
        #endregion

        #region Tab Co-op Quests
        #endregion
    }
}
