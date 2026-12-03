using CatCafe.Core;
using System;
using System.Collections.Generic;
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
        [SerializeField] private Text myCodeText;
        [SerializeField] private Button copyCodeBtn;
        [SerializeField] private InputField addFriendInput;
        [SerializeField] private Button addFriendBtn;
        [SerializeField] private Transform friendsContent;

        [Header("Chat Tab Elements")]
        [SerializeField] private Transform chatContent;
        [SerializeField] private InputField chatInputField;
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
                Canvas canvas = FindFirstObjectByType<Canvas>();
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
            var img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = isActive ? CatCafe.UI.UIDesignTokens.Danger : CatCafe.UI.UIDesignTokens.SurfaceCard;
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
            GameObject card = new GameObject("FriendCard_"+ friend.friendCode);
            card.transform.SetParent(parent, false);

            var rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(560, 68);

            var bg = card.AddComponent<Image>();
            bg.color = CatCafe.UI.UIDesignTokens.SurfaceElevated;

            var hlg = card.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 8, 8);
            hlg.spacing = 6;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            // Info Text (224 + 104 + 96 + 78 + 18 spacing + 20 padding = 540 <= 560px)
            GameObject infoObj = new GameObject("InfoText");
            infoObj.transform.SetParent(card.transform, false);
            var infoRt = infoObj.AddComponent<RectTransform>();
            infoRt.sizeDelta = new Vector2(224, 52);
            var infoTxt = infoObj.AddComponent<Text>();
            infoTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (infoTxt.font == null) infoTxt.font = Font.CreateDynamicFontFromOSFont("Arial", 14);
            infoTxt.fontSize = (int)CatCafe.UI.UIDesignTokens.FontCaption;
            infoTxt.color = Color.white;
            infoTxt.alignment = TextAnchor.MiddleLeft;

            int presenceCode = FriendManager.Instance != null ? FriendManager.Instance.GetFriendPresenceCode(friend.userId) : (friend.isOnline ? 1 : 0);
            string presenceLabel = FriendManager.Instance != null ? FriendManager.Instance.GetFriendPresenceLabel(friend) : friend.DisplayStatus;
            string presenceColor = presenceCode == 1 ? "#66BB6A" : (presenceCode == 2 ? "#FFB74D" : "#B0BEC5");
            infoTxt.text = $"<b>{friend.playerName}</b> ({friend.friendCode})\n<color=#FFD54F>Cấp {friend.cafeLevel}</color> | <color=#81C784>{friend.catCount} Mèo</color> | <color={presenceColor}>{presenceLabel}</color>";

            // Nút 1 chạm Đến Thăm Ngay
            GameObject visitBtnObj = CreateButton(card.transform, CatCafe.Localization.LocalizationManager.Tr("btn_visit_friend_now", "Đến Thăm Ngay"), CatCafe.UI.UIDesignTokens.Secondary, 104, 42);
            visitBtnObj.GetComponent<Button>().onClick.AddListener(() =>
            {
                CloseWindow();
                FriendManager.Instance?.VisitFriendNow(friend);
            });

            // Nút Gửi Thiệp Mời
            GameObject inviteBtnObj = CreateButton(card.transform, CatCafe.Localization.LocalizationManager.Tr("btn_send_invite", "Gửi Thiệp Mời"), CatCafe.UI.UIDesignTokens.Success, 96, 42);
            inviteBtnObj.GetComponent<Button>().onClick.AddListener(() =>
            {
                FriendManager.Instance?.SendInviteToFriend(friend);
            });

            // Nút Tặng Quà
            GameObject giftBtnObj = CreateButton(card.transform, CatCafe.Localization.LocalizationManager.Tr("btn_send_gift", "Tặng Quà"), CatCafe.UI.UIDesignTokens.Primary, 78, 42);
            giftBtnObj.GetComponent<Button>().onClick.AddListener(() =>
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
                ToastManager.Instance?.ShowToast(msg, success ? "": "");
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
                ToastManager.Instance?.ShowToast($"Đã sao chép mã {FriendManager.Instance.myFriendCode} vào bộ nhớ tạm!", "", Color.cyan);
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

            var rt = item.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(560, 48);

            var bg = item.AddComponent<Image>();
            bg.color = CatCafe.UI.UIDesignTokens.SurfaceElevated;

            var txtObj = new GameObject("Text");
            txtObj.transform.SetParent(item.transform, false);
            var txtRt = txtObj.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(12, 4);
            txtRt.offsetMax = new Vector2(-12, -4);

            var txt = txtObj.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (txt.font == null) txt.font = Font.CreateDynamicFontFromOSFont("Arial", 14);
            txt.fontSize = (int)CatCafe.UI.UIDesignTokens.FontBody;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleLeft;

            string colorName = (msg.senderId == "system") ? "#FFD54F": "#80D8FF";
            txt.text = $"<color={colorName}><b>[{msg.senderName}]</b></color> <color=#9E9E9E>({msg.FormattedTime}):</color> {msg.content}";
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
            GameObject card = new GameObject("MailCard_"+ gift.giftId);
            card.transform.SetParent(parent, false);

            var rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(560, 64);

            var bg = card.AddComponent<Image>();
            bg.color = gift.isClaimed ? CatCafe.UI.UIDesignTokens.Surface : CatCafe.UI.UIDesignTokens.SurfaceCard;

            var hlg = card.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 6, 6);
            hlg.spacing = 10;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            // Info
            GameObject infoObj = new GameObject("Info");
            infoObj.transform.SetParent(card.transform, false);
            var infoRt = infoObj.AddComponent<RectTransform>();
            infoRt.sizeDelta = new Vector2(380, 48);
            var infoTxt = infoObj.AddComponent<Text>();
            infoTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (infoTxt.font == null) infoTxt.font = Font.CreateDynamicFontFromOSFont("Arial", 14);
            infoTxt.fontSize = (int)CatCafe.UI.UIDesignTokens.FontBody;
            infoTxt.color = Color.white;
            infoTxt.alignment = TextAnchor.MiddleLeft;

            string status = gift.isClaimed ? "<color=#9E9E9E>[Đã nhận]</color>": "<color=#FFD54F>[Chưa nhận]</color>";
            infoTxt.text = $"<b>Từ {gift.senderName}:</b> {gift.message}\n{status} Thưởng: +{gift.amount} {gift.giftType}";

            // Button
            if (!gift.isClaimed)
            {
                GameObject claimBtnObj = CreateButton(card.transform, "Nhận ", CatCafe.UI.UIDesignTokens.Success, 100, 40);
                claimBtnObj.GetComponent<Button>().onClick.AddListener(() =>
                {
                    GiftManager.Instance?.ClaimGift(gift);
                    RefreshMailboxTab();
                });
            }
            else
            {
                GameObject claimedLabel = new GameObject("ClaimedLbl");
                claimedLabel.transform.SetParent(card.transform, false);
                var lblRt = claimedLabel.AddComponent<RectTransform>();
                lblRt.sizeDelta = new Vector2(100, 40);
                var lblTxt = claimedLabel.AddComponent<Text>();
                lblTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (lblTxt.font == null) lblTxt.font = Font.CreateDynamicFontFromOSFont("Arial", 14);
                lblTxt.fontSize = (int)CatCafe.UI.UIDesignTokens.FontCaption;
                lblTxt.color = Color.gray;
                lblTxt.alignment = TextAnchor.MiddleCenter;
                lblTxt.text = "Đã nhận ";
            }
        }
        #endregion

        #region Tab Co-op Quests
        #endregion
    }
}
