using CatCafe.Core;
using CatCafe.UI;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCafe.Social
{
    public partial class SocialUI
    {
        private void RefreshCoopTab()
        {
            if (coopContent == null) return;

            foreach (Transform child in coopContent)
            {
                Destroy(child.gameObject);
            }

            // Tạo các mục nhiệm vụ đồng đội / cộng đồng
            CreateCoopQuestCard(coopContent, "Ghé thăm 2 tiểu quán trà của bạn bè", 2, DailyQuestManager.Instance != null ? 1 : 0, 10, 200f);
            CreateCoopQuestCard(coopContent, "Vuốt ve & chăm sóc 5 bé mèo ở quán bạn", 5, 2, 15, 350f);
            CreateCoopQuestCard(coopContent, "Gửi tặng 3 hộp quà kết thân", 3, 1, 10, 150f);
            CreateCoopQuestCard(coopContent, "Toàn thiên đài tích lũy 100 ly trà quán", 100, 46, 50, 1000f);
        }

        private void CreateCoopQuestCard(Transform parent, string title, int target, int cur, int rewardGems, float rewardMoney)
        {
            GameObject card = new GameObject("CoopQuestCard");
            card.transform.SetParent(parent, false);

            RectTransform rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(560f, 66f);

            Image bg = card.AddComponent<Image>();
            bg.color = UIDesignTokens.SurfaceElevated;
            UIRoundedSpriteHelper.ApplyRounded(bg, 14);
            UIDesignTokens.ApplyBorder(card, UIDesignTokens.Border, 1f);

            HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 6, 6);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            float pct = Mathf.Clamp01((float)cur / target) * 100f;
            string info = $"<b>{title}</b>\nTiến độ: <color=#8CE8B8>{cur}/{target} ({pct:F0}%)</color> | Thưởng: <color=#FFD966>+{rewardGems} Ngọc Trảo</color> & <color=#81C784>+${rewardMoney:0}</color>";

            TextMeshProUGUI infoTxt = UIModalBuilder.CreateTMPText(card.transform, "Info", info, UIDesignTokens.FontBody, UIDesignTokens.TextPrimary, TextAlignmentOptions.MidlineLeft);
            infoTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(380f, 50f);

            bool canClaim = cur >= target;
            Button btn = UIModalBuilder.CreateButton(
                card.transform,
                canClaim ? "Btn_ClaimCoop" : "Btn_PendingCoop",
                canClaim ? "Nhận" : "Chưa xong",
                canClaim ? UIDesignTokens.Success : UIDesignTokens.Neutral,
                new Vector2(100f, 40f),
                UIDesignTokens.FontBody);
            btn.interactable = canClaim;
            if (canClaim)
            {
                btn.onClick.AddListener(() =>
                {
                    ToastManager.Instance?.ShowToast($"Đã nhận thưởng đồng đội: +{rewardGems} Ngọc Trảo!", "", UIDesignTokens.Success);
                    GameManager.Instance?.AddGems(rewardGems);
                    MoneyManager.Instance?.AddMoney(rewardMoney);
                });
            }
        }

        #region UI Generator & Helpers
        private void BuildUIHierarchyIfNeeded()
        {
            if (windowRoot != null) return;

            // Root Window Overlay
            windowRoot = new GameObject("SocialUI_WindowRoot");
            windowRoot.transform.SetParent(transform, false);
            RectTransform rootRt = windowRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.sizeDelta = Vector2.zero;

            Image dimBg = windowRoot.AddComponent<Image>();
            dimBg.color = UIDesignTokens.Backdrop;

            // Center Panel (Cozy Espresso Rounded Card)
            GameObject panelObj = new GameObject("Center_Dialog");
            panelObj.transform.SetParent(windowRoot.transform, false);
            RectTransform panelRt = panelObj.AddComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(640f, 540f);

            Image panelBg = panelObj.AddComponent<Image>();
            panelBg.color = UIDesignTokens.Surface;
            UIRoundedSpriteHelper.ApplyRounded(panelBg, 24);
            UIDesignTokens.ApplyBorder(panelObj, UIDesignTokens.Border, 2f);
            Shadow panelShadow = panelObj.AddComponent<Shadow>();
            panelShadow.effectColor = new Color(0.03f, 0.01f, 0.01f, 0.55f);
            panelShadow.effectDistance = new Vector2(0f, -8f);

            // Title Bar
            TextMeshProUGUI titleTxt = UIModalBuilder.CreateText(
                panelObj.transform,
                "TitleBar",
                "HỘI QUÁN BẠN BÈ & TRÒ CHUYỆN",
                UIDesignTokens.FontHeading,
                UIDesignTokens.TextGold,
                FontStyles.Bold,
                TextAlignmentOptions.Center);
            RectTransform titleRt = titleTxt.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = Vector2.zero;
            titleRt.sizeDelta = new Vector2(-112f, 56f);

            // Close Button
            closeBtn = UIModalBuilder.CreateButton(panelObj.transform, "CloseBtn", "X", UIDesignTokens.Danger, new Vector2(44f, 44f), UIDesignTokens.FontHeading);
            RectTransform closeRt = closeBtn.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-28f, -28f);
            closeBtn.onClick.AddListener(CloseWindow);

            // Tab Bar
            GameObject tabBarObj = new GameObject("TabBar");
            tabBarObj.transform.SetParent(panelObj.transform, false);
            RectTransform tabRt = tabBarObj.AddComponent<RectTransform>();
            tabRt.anchorMin = new Vector2(0f, 1f);
            tabRt.anchorMax = new Vector2(1f, 1f);
            tabRt.pivot = new Vector2(0.5f, 1f);
            tabRt.anchoredPosition = new Vector2(0f, -62f);
            tabRt.sizeDelta = new Vector2(-40f, 42f);

            HorizontalLayoutGroup tabHlg = tabBarObj.AddComponent<HorizontalLayoutGroup>();
            tabHlg.spacing = 8f;
            tabHlg.childControlWidth = true;
            tabHlg.childControlHeight = true;
            tabHlg.childForceExpandWidth = true;

            tabFriendsBtn = UIModalBuilder.CreateButton(tabBarObj.transform, "Tab_Friends", "Bằng Hữu", UIDesignTokens.SurfaceCard, new Vector2(120f, 42f), UIDesignTokens.FontBody);
            tabChatBtn = UIModalBuilder.CreateButton(tabBarObj.transform, "Tab_Chat", "Trò Chuyện Nội Quán", UIDesignTokens.SurfaceCard, new Vector2(160f, 42f), UIDesignTokens.FontBody);
            tabMailboxBtn = UIModalBuilder.CreateButton(tabBarObj.transform, "Tab_Mailbox", "Hòm Thư", UIDesignTokens.SurfaceCard, new Vector2(120f, 42f), UIDesignTokens.FontBody);
            tabCoopBtn = UIModalBuilder.CreateButton(tabBarObj.transform, "Tab_Coop", "Đồng Đội", UIDesignTokens.SurfaceCard, new Vector2(120f, 42f), UIDesignTokens.FontBody);

            tabFriendsBtn.onClick.AddListener(() => SwitchTab("friends"));
            tabChatBtn.onClick.AddListener(() => SwitchTab("chat"));
            tabMailboxBtn.onClick.AddListener(() => SwitchTab("mailbox"));
            tabCoopBtn.onClick.AddListener(() => SwitchTab("coop"));

            // Container for panels
            GameObject contentContainer = new GameObject("ContentContainer");
            contentContainer.transform.SetParent(panelObj.transform, false);
            RectTransform contRt = contentContainer.AddComponent<RectTransform>();
            contRt.anchorMin = Vector2.zero;
            contRt.anchorMax = Vector2.one;
            contRt.offsetMin = new Vector2(20f, 20f);
            contRt.offsetMax = new Vector2(-20f, -112f);

            // 1. Panel Friends
            panelFriends = CreateScrollableTabPanel(contentContainer.transform, "Panel_Friends", out friendsContent);
            CreateFriendsHeaderControls(panelFriends.transform);

            // 2. Panel Chat
            panelChat = CreateScrollableTabPanel(contentContainer.transform, "Panel_Chat", out chatContent);
            CreateChatBottomControls(panelChat.transform);

            // 3. Panel Mailbox
            panelMailbox = CreateScrollableTabPanel(contentContainer.transform, "Panel_Mailbox", out mailContent);
            CreateMailboxTopControls(panelMailbox.transform);

            // 4. Panel Co-op
            panelCoop = CreateScrollableTabPanel(contentContainer.transform, "Panel_Coop", out coopContent);

            SwitchTab("friends");
        }

        private GameObject CreateScrollableTabPanel(Transform parent, string name, out Transform content)
        {
            GameObject p = new GameObject(name);
            p.transform.SetParent(parent, false);
            RectTransform prt = p.AddComponent<RectTransform>();
            prt.anchorMin = Vector2.zero;
            prt.anchorMax = Vector2.one;
            prt.sizeDelta = Vector2.zero;

            ScrollRect sr = p.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 26f;

            GameObject view = new GameObject("Viewport");
            view.transform.SetParent(p.transform, false);
            RectTransform vrt = view.AddComponent<RectTransform>();
            vrt.anchorMin = Vector2.zero;
            vrt.anchorMax = Vector2.one;
            vrt.sizeDelta = Vector2.zero;
            view.AddComponent<RectMask2D>();
            Image vImg = view.AddComponent<Image>();
            vImg.color = new Color(0f, 0f, 0f, 0.01f);

            GameObject contObj = new GameObject("Content");
            contObj.transform.SetParent(view.transform, false);
            RectTransform crt = contObj.AddComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.sizeDelta = new Vector2(0f, 400f);

            VerticalLayoutGroup vlg = contObj.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(6, 6, 6, 6);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            ContentSizeFitter csf = contObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = vrt;
            sr.content = crt;
            content = contObj.transform;

            return p;
        }

        private void CreateFriendsHeaderControls(Transform parent)
        {
            GameObject headerObj = new GameObject("FriendsHeader");
            headerObj.transform.SetParent(parent, false);
            headerObj.transform.SetAsFirstSibling();
            RectTransform rt = headerObj.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(580f, 48f);

            HorizontalLayoutGroup hlg = headerObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            myCodeText = UIModalBuilder.CreateTMPText(headerObj.transform, "MyCodeTxt", "", UIDesignTokens.FontBody, UIDesignTokens.TextGold, TextAlignmentOptions.MidlineLeft);
            myCodeText.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 42f);

            copyCodeBtn = UIModalBuilder.CreateButton(headerObj.transform, "Btn_CopyCode", "Chép", UIDesignTokens.Secondary, new Vector2(75f, 42f), UIDesignTokens.FontBody);
            copyCodeBtn.onClick.AddListener(OnCopyCodeClicked);

            addFriendInput = CreateTMPInputField(headerObj.transform, "AddInput", "Nhập mã kết bạn...", new Vector2(160f, 42f));

            addFriendBtn = UIModalBuilder.CreateButton(headerObj.transform, "Btn_AddFriend", "Kết Bạn", UIDesignTokens.Success, new Vector2(100f, 42f), UIDesignTokens.FontBody);
            addFriendBtn.onClick.AddListener(OnAddFriendClicked);
        }

        private void CreateChatBottomControls(Transform parent)
        {
            GameObject botObj = new GameObject("ChatControls");
            botObj.transform.SetParent(parent, false);
            RectTransform rt = botObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, -48f);
            rt.sizeDelta = new Vector2(0f, 44f);

            HorizontalLayoutGroup hlg = botObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            chatInputField = CreateTMPInputField(botObj.transform, "ChatInput", "Nhập tin nhắn trò chuyện...", new Vector2(460f, 42f));

            sendChatBtn = UIModalBuilder.CreateButton(botObj.transform, "Btn_SendChat", "Gửi", UIDesignTokens.Primary, new Vector2(100f, 42f), UIDesignTokens.FontBody);
            sendChatBtn.onClick.AddListener(OnSendChatClicked);
        }

        private void CreateMailboxTopControls(Transform parent)
        {
            GameObject topObj = new GameObject("MailboxTopControls");
            topObj.transform.SetParent(parent, false);
            topObj.transform.SetAsFirstSibling();
            RectTransform rt = topObj.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(580f, 44f);

            HorizontalLayoutGroup hlg = topObj.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleRight;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            claimAllBtn = UIModalBuilder.CreateButton(topObj.transform, "Btn_ClaimAll", "Nhận Tất Cả Quà", UIDesignTokens.Success, new Vector2(180f, 40f), UIDesignTokens.FontBody);
            claimAllBtn.onClick.AddListener(() =>
            {
                GiftManager.Instance?.ClaimAllGifts();
                RefreshMailboxTab();
            });
        }

        private static TMP_InputField CreateTMPInputField(Transform parent, string name, string placeholderText, Vector2 size)
        {
            GameObject inObj = new GameObject(name);
            inObj.transform.SetParent(parent, false);
            RectTransform inRt = inObj.AddComponent<RectTransform>();
            inRt.sizeDelta = size;

            Image inBg = inObj.AddComponent<Image>();
            inBg.color = UIDesignTokens.SurfaceInput;
            UIRoundedSpriteHelper.ApplyRounded(inBg, 12);
            UIDesignTokens.ApplyBorder(inObj, UIDesignTokens.Border, 1.2f);

            GameObject textArea = new GameObject("TextArea");
            textArea.transform.SetParent(inObj.transform, false);
            RectTransform taRt = textArea.AddComponent<RectTransform>();
            taRt.anchorMin = Vector2.zero;
            taRt.anchorMax = Vector2.one;
            taRt.offsetMin = new Vector2(10f, 4f);
            taRt.offsetMax = new Vector2(-10f, -4f);
            textArea.AddComponent<RectMask2D>();

            TextMeshProUGUI ph = UIModalBuilder.CreateTMPText(textArea.transform, "Placeholder", placeholderText, UIDesignTokens.FontBody, UIDesignTokens.TextSecondary, TextAlignmentOptions.MidlineLeft);
            ph.fontStyle = FontStyles.Italic;
            RectTransform phRt = ph.GetComponent<RectTransform>();
            phRt.anchorMin = Vector2.zero;
            phRt.anchorMax = Vector2.one;
            phRt.sizeDelta = Vector2.zero;

            TextMeshProUGUI inTxt = UIModalBuilder.CreateTMPText(textArea.transform, "Text", "", UIDesignTokens.FontBody, UIDesignTokens.TextPrimary, TextAlignmentOptions.MidlineLeft);
            RectTransform inTxtRt = inTxt.GetComponent<RectTransform>();
            inTxtRt.anchorMin = Vector2.zero;
            inTxtRt.anchorMax = Vector2.one;
            inTxtRt.sizeDelta = Vector2.zero;

            TMP_InputField input = inObj.AddComponent<TMP_InputField>();
            input.textViewport = taRt;
            input.textComponent = inTxt;
            input.placeholder = ph;
            return input;
        }

        private void RegisterEvents()
        {
            if (FriendManager.Instance != null)
            {
                FriendManager.Instance.OnFriendsUpdated += RefreshFriendsTab;
            }
            if (ChatManager.Instance != null)
            {
                ChatManager.Instance.OnMessageReceived += (msg) =>
                {
                    if (currentTab == "chat") RefreshChatTab();
                };
            }
            if (GiftManager.Instance != null)
            {
                GiftManager.Instance.OnMailboxUpdated += RefreshMailboxTab;
            }
        }
        #endregion
    }
}
