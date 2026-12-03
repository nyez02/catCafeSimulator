using CatCafe.Core;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CatCafe.Social;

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

            var rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(560, 66);

            var bg = card.AddComponent<Image>();
            bg.color = CatCafe.UI.UIDesignTokens.SurfaceElevated;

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
            infoRt.sizeDelta = new Vector2(380, 50);
            var infoTxt = infoObj.AddComponent<Text>();
            infoTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (infoTxt.font == null) infoTxt.font = Font.CreateDynamicFontFromOSFont("Arial", 14);
            infoTxt.fontSize = (int)CatCafe.UI.UIDesignTokens.FontBody;
            infoTxt.color = Color.white;
            infoTxt.alignment = TextAnchor.MiddleLeft;

            float pct = Mathf.Clamp01((float)cur / target) * 100f;
            infoTxt.text = $"<b>{title}</b>\nTiến độ: <color=#64B5F6>{cur}/{target} ({pct:F0}%)</color> | Thưởng: <color=#FFD54F>+{rewardGems} </color> & <color=#81C784>+${rewardMoney}</color>";

            // Button
            bool canClaim = cur >= target;
            GameObject btnObj = CreateButton(card.transform, canClaim ? "Nhận ": "Chưa xong", canClaim ? CatCafe.UI.UIDesignTokens.Success : CatCafe.UI.UIDesignTokens.Neutral, 100, 40);
            if (canClaim)
            {
                btnObj.GetComponent<Button>().onClick.AddListener(() =>
                {
                    ToastManager.Instance?.ShowToast($"Đã nhận thưởng đồng đội: +{rewardGems} !", "", Color.green);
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

            // Modal Dim Background
            var dimBg = windowRoot.AddComponent<Image>();
            dimBg.color = CatCafe.UI.UIDesignTokens.Backdrop;

            // Center Panel
            GameObject panelObj = new GameObject("Center_Dialog");
            panelObj.transform.SetParent(windowRoot.transform, false);
            RectTransform panelRt = panelObj.AddComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(640, 520);

            var panelBg = panelObj.AddComponent<Image>();
            panelBg.color = CatCafe.UI.UIDesignTokens.Surface;

            // Title Bar
            GameObject titleObj = new GameObject("TitleBar");
            titleObj.transform.SetParent(panelObj.transform, false);
            RectTransform titleRt = titleObj.AddComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0, 1);
            titleRt.anchorMax = new Vector2(1, 1);
            titleRt.pivot = new Vector2(0.5f, 1);
            titleRt.anchoredPosition = Vector2.zero;
            titleRt.sizeDelta = new Vector2(0, 55);

            var titleTxt = titleObj.AddComponent<Text>();
            titleTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (titleTxt.font == null) titleTxt.font = Font.CreateDynamicFontFromOSFont("Arial", 18);
            titleTxt.fontSize = (int)CatCafe.UI.UIDesignTokens.FontHeading;
            titleTxt.color = CatCafe.UI.UIDesignTokens.TextGold;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.text = "HỘI QUÁN BẠN BÈ & TRÒ CHUYỆN ";

            // Close Button
            GameObject closeObj = CreateButton(panelObj.transform, "", CatCafe.UI.UIDesignTokens.Danger, 44, 44);
            RectTransform closeRt = closeObj.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1, 1);
            closeRt.anchorMax = new Vector2(1, 1);
            closeRt.anchoredPosition = new Vector2(-28, -28);
            closeBtn = closeObj.GetComponent<Button>();
            closeBtn.onClick.AddListener(CloseWindow);

            // Tab Bar
            GameObject tabBarObj = new GameObject("TabBar");
            tabBarObj.transform.SetParent(panelObj.transform, false);
            RectTransform tabRt = tabBarObj.AddComponent<RectTransform>();
            tabRt.anchorMin = new Vector2(0, 1);
            tabRt.anchorMax = new Vector2(1, 1);
            tabRt.pivot = new Vector2(0.5f, 1);
            tabRt.anchoredPosition = new Vector2(0, -60);
            tabRt.sizeDelta = new Vector2(-40, 42);

            var tabHlg = tabBarObj.AddComponent<HorizontalLayoutGroup>();
            tabHlg.spacing = 8;
            tabHlg.childControlWidth = true;
            tabHlg.childControlHeight = true;

            tabFriendsBtn = CreateButton(tabBarObj.transform, "Bằng Hữu", Color.gray, 0, 42).GetComponent<Button>();
            tabChatBtn = CreateButton(tabBarObj.transform, "Trò Chuyện Nội Quán", Color.gray, 0, 42).GetComponent<Button>();
            tabMailboxBtn = CreateButton(tabBarObj.transform, "Hòm Thư", Color.gray, 0, 42).GetComponent<Button>();
            tabCoopBtn = CreateButton(tabBarObj.transform, "Đồng Đội", Color.gray, 0, 42).GetComponent<Button>();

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
            contRt.offsetMin = new Vector2(20, 20);
            contRt.offsetMax = new Vector2(-20, -110);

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

            // ScrollRect
            ScrollRect sr = p.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;

            GameObject view = new GameObject("Viewport");
            view.transform.SetParent(p.transform, false);
            RectTransform vrt = view.AddComponent<RectTransform>();
            vrt.anchorMin = Vector2.zero;
            vrt.anchorMax = Vector2.one;
            vrt.sizeDelta = Vector2.zero;
            view.AddComponent<Mask>().showMaskGraphic = false;
            view.AddComponent<Image>();

            GameObject contObj = new GameObject("Content");
            contObj.transform.SetParent(view.transform, false);
            RectTransform crt = contObj.AddComponent<RectTransform>();
            crt.anchorMin = new Vector2(0, 1);
            crt.anchorMax = new Vector2(1, 1);
            crt.pivot = new Vector2(0.5f, 1);
            crt.sizeDelta = new Vector2(0, 400);

            var vlg = contObj.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(6, 6, 6, 6);
            vlg.spacing = 8;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            var csf = contObj.AddComponent<ContentSizeFitter>();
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
            var rt = headerObj.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(580, 48);

            var hlg = headerObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            // Code Text
            GameObject codeTxtObj = new GameObject("MyCodeTxt");
            codeTxtObj.transform.SetParent(headerObj.transform, false);
            var codeRt = codeTxtObj.AddComponent<RectTransform>();
            codeRt.sizeDelta = new Vector2(210, 42);
            myCodeText = codeTxtObj.AddComponent<Text>();
            myCodeText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (myCodeText.font == null) myCodeText.font = Font.CreateDynamicFontFromOSFont("Arial", 14);
            myCodeText.fontSize = (int)CatCafe.UI.UIDesignTokens.FontBody;
            myCodeText.color = CatCafe.UI.UIDesignTokens.TextGold;
            myCodeText.alignment = TextAnchor.MiddleLeft;

            // Copy button
            GameObject copyObj = CreateButton(headerObj.transform, "Chép", CatCafe.UI.UIDesignTokens.Secondary, 75, 42);
            copyCodeBtn = copyObj.GetComponent<Button>();
            copyCodeBtn.onClick.AddListener(OnCopyCodeClicked);

            // Add Friend input
            GameObject inObj = new GameObject("AddInput");
            inObj.transform.SetParent(headerObj.transform, false);
            var inRt = inObj.AddComponent<RectTransform>();
            inRt.sizeDelta = new Vector2(160, 42);
            var inBg = inObj.AddComponent<Image>();
            inBg.color = CatCafe.UI.UIDesignTokens.SurfaceCard;

            GameObject inTxtObj = new GameObject("Text");
            inTxtObj.transform.SetParent(inObj.transform, false);
            var inTxtRt = inTxtObj.AddComponent<RectTransform>();
            inTxtRt.anchorMin = Vector2.zero;
            inTxtRt.anchorMax = Vector2.one;
            inTxtRt.offsetMin = new Vector2(8, 2);
            inTxtRt.offsetMax = new Vector2(-8, -2);
            var inTxt = inTxtObj.AddComponent<Text>();
            inTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (inTxt.font == null) inTxt.font = Font.CreateDynamicFontFromOSFont("Arial", 14);
            inTxt.fontSize = (int)CatCafe.UI.UIDesignTokens.FontBody;
            inTxt.color = Color.white;
            inTxt.alignment = TextAnchor.MiddleLeft;

            addFriendInput = inObj.AddComponent<InputField>();
            addFriendInput.textComponent = inTxt;

            // Add Button
            GameObject addObj = CreateButton(headerObj.transform, "Kết Bạn", CatCafe.UI.UIDesignTokens.Success, 100, 42);
            addFriendBtn = addObj.GetComponent<Button>();
            addFriendBtn.onClick.AddListener(OnAddFriendClicked);
        }

        private void CreateChatBottomControls(Transform parent)
        {
            GameObject botObj = new GameObject("ChatControls");
            botObj.transform.SetParent(parent, false);
            var rt = botObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = new Vector2(0, -48);
            rt.sizeDelta = new Vector2(0, 44);

            var hlg = botObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            // Input
            GameObject inObj = new GameObject("ChatInput");
            inObj.transform.SetParent(botObj.transform, false);
            var inRt = inObj.AddComponent<RectTransform>();
            inRt.sizeDelta = new Vector2(460, 42);
            var inBg = inObj.AddComponent<Image>();
            inBg.color = CatCafe.UI.UIDesignTokens.SurfaceElevated;

            GameObject inTxtObj = new GameObject("Text");
            inTxtObj.transform.SetParent(inObj.transform, false);
            var inTxtRt = inTxtObj.AddComponent<RectTransform>();
            inTxtRt.anchorMin = Vector2.zero;
            inTxtRt.anchorMax = Vector2.one;
            inTxtRt.offsetMin = new Vector2(10, 2);
            inTxtRt.offsetMax = new Vector2(-10, -2);
            var inTxt = inTxtObj.AddComponent<Text>();
            inTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (inTxt.font == null) inTxt.font = Font.CreateDynamicFontFromOSFont("Arial", 14);
            inTxt.fontSize = (int)CatCafe.UI.UIDesignTokens.FontBody;
            inTxt.color = Color.white;
            inTxt.alignment = TextAnchor.MiddleLeft;

            chatInputField = inObj.AddComponent<InputField>();
            chatInputField.textComponent = inTxt;

            // Send Button
            GameObject sendObj = CreateButton(botObj.transform, "Gửi ", CatCafe.UI.UIDesignTokens.Danger, 100, 42);
            sendChatBtn = sendObj.GetComponent<Button>();
            sendChatBtn.onClick.AddListener(OnSendChatClicked);
        }

        private void CreateMailboxTopControls(Transform parent)
        {
            GameObject topObj = new GameObject("MailboxTopControls");
            topObj.transform.SetParent(parent, false);
            topObj.transform.SetAsFirstSibling();
            var rt = topObj.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(580, 44);

            var hlg = topObj.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleRight;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            GameObject claimAllObj = CreateButton(topObj.transform, "Nhận Tất Cả Quà", CatCafe.UI.UIDesignTokens.Success, 180, 40);
            claimAllBtn = claimAllObj.GetComponent<Button>();
            claimAllBtn.onClick.AddListener(() =>
            {
                GiftManager.Instance?.ClaimAllGifts();
                RefreshMailboxTab();
            });
        }

        private GameObject CreateButton(Transform parent, string label, Color color, float width, float height)
        {
            GameObject btnObj = new GameObject("Btn_"+ label);
            btnObj.transform.SetParent(parent, false);

            var rt = btnObj.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, height);

            var img = btnObj.AddComponent<Image>();
            img.color = color;

            var btn = btnObj.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = color * 1.15f;
            colors.pressedColor = color * 0.85f;
            btn.colors = colors;
            btnObj.AddComponent<UIButtonMotion>();

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);
            var txtRt = txtObj.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.sizeDelta = Vector2.zero;

            var txt = txtObj.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (txt.font == null) txt.font = Font.CreateDynamicFontFromOSFont("Arial", 14);
            txt.fontSize = (int)CatCafe.UI.UIDesignTokens.FontBody;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.text = label;

            return btnObj;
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
