using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CatCafe.Localization;
using CatCafe.Multiplayer;

namespace CatCafe.UI
{
    /// <summary>
    /// Phần mở rộng của OnlineLobbyUI hiển thị danh sách "Các Quán Đang Mở Cửa" (Firebase RTDB public_rooms/).
    /// 1 chạm "Ghé Thăm" tự động lấy mật lệnh kết nối ngầm qua UGS Relay, tuyệt đối không lộ mã kỹ thuật trên UI.
    /// </summary>
    public partial class OnlineLobbyUI
    {
        private const float PUBLIC_ROOMS_REFRESH_COOLDOWN = 3.0f;

        private GameObject publicRoomsSectionRoot;
        private Transform publicRoomsListContent;
        private TextMeshProUGUI publicRoomsEmptyLabel;
        private Button refreshPublicRoomsBtn;
        private float nextPublicRoomsRefreshTime;

        private void BuildPublicRoomsSection(Transform dialogParent)
        {
            GameObject sectionCard = CreateRoundedCard(dialogParent, "PublicRoomsSection", new Vector2(756f, 198f), ColorGlassCard, 20);
            publicRoomsSectionRoot = sectionCard;
            RectTransform scRt = sectionCard.GetComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0.5f, 1f);
            scRt.anchorMax = new Vector2(0.5f, 1f);
            scRt.pivot = new Vector2(0.5f, 1f);
            scRt.anchoredPosition = new Vector2(0f, -374f);

            // Header Row
            TextMeshProUGUI headerTxt = UIModalBuilder.CreateText(
                sectionCard.transform,
                "PublicRoomsHeader",
                LocalizationManager.Tr("public_rooms_title", "Các Quán Đang Mở Cửa"),
                UIDesignTokens.FontHeading,
                ColorGoldAccent,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft);
            headerTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            headerTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            headerTxt.rectTransform.pivot = new Vector2(0f, 1f);
            headerTxt.rectTransform.anchoredPosition = new Vector2(16f, -8f);
            headerTxt.rectTransform.sizeDelta = new Vector2(-150f, 32f);

            refreshPublicRoomsBtn = CreatePillButton(
                sectionCard.transform,
                "RefreshPublicRoomsBtn",
                LocalizationManager.Tr("btn_refresh", "Làm Mới"),
                UIDesignTokens.Neutral,
                ColorTextCream,
                new Vector2(116f, 30f),
                UIDesignTokens.FontCaption);
            RectTransform rbRt = refreshPublicRoomsBtn.GetComponent<RectTransform>();
            rbRt.anchorMin = new Vector2(1f, 1f);
            rbRt.anchorMax = new Vector2(1f, 1f);
            rbRt.pivot = new Vector2(1f, 1f);
            rbRt.anchoredPosition = new Vector2(-12f, -8f);
            refreshPublicRoomsBtn.onClick.AddListener(() => RefreshPublicRoomsIfReady(true));

            // ScrollRect Container
            GameObject scrollObj = new GameObject("PublicRoomsScroll");
            scrollObj.transform.SetParent(sectionCard.transform, false);
            RectTransform srRt = scrollObj.AddComponent<RectTransform>();
            srRt.anchorMin = Vector2.zero;
            srRt.anchorMax = Vector2.one;
            srRt.offsetMin = new Vector2(10f, 8f);
            srRt.offsetMax = new Vector2(-10f, -44f);

            ScrollRect sr = scrollObj.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 24f;

            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollObj.transform, false);
            RectTransform vpRt = viewport.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.sizeDelta = Vector2.zero;
            viewport.AddComponent<RectMask2D>();

            GameObject content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            RectTransform cRt = content.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = new Vector2(0f, 0f);

            VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(2, 2, 2, 2);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;

            ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = vpRt;
            sr.content = cRt;
            publicRoomsListContent = content.transform;

            publicRoomsEmptyLabel = UIModalBuilder.CreateText(
                scrollObj.transform,
                "PublicRoomsEmptyTxt",
                LocalizationManager.Tr("public_rooms_empty", "Hiện chưa có tiểu quán công khai nào. Hãy là người đầu tiên khai quán đón bằng hữu!"),
                UIDesignTokens.FontCaption,
                ColorTextMuted,
                FontStyles.Italic,
                TextAlignmentOptions.Center);
            publicRoomsEmptyLabel.rectTransform.anchorMin = Vector2.zero;
            publicRoomsEmptyLabel.rectTransform.anchorMax = Vector2.one;
            publicRoomsEmptyLabel.rectTransform.offsetMin = new Vector2(16f, 8f);
            publicRoomsEmptyLabel.rectTransform.offsetMax = new Vector2(-16f, -8f);
        }

        public void RefreshPublicRoomsIfReady(bool manualTrigger)
        {
            if (manualTrigger && Time.unscaledTime < nextPublicRoomsRefreshTime)
            {
                return;
            }
            nextPublicRoomsRefreshTime = Time.unscaledTime + PUBLIC_ROOMS_REFRESH_COOLDOWN;

            if (FirebaseManager.Instance == null)
            {
                RenderPublicRooms(null);
                return;
            }

            if (publicRoomsEmptyLabel != null)
            {
                publicRoomsEmptyLabel.gameObject.SetActive(true);
                publicRoomsEmptyLabel.text = LocalizationManager.Tr("public_rooms_loading", "Đang dò tìm các tiểu quán đang mở cửa...");
            }

            FirebaseManager.Instance.FetchPublicRoomsAsync(rooms =>
            {
                if (this == null) return;
                RenderPublicRooms(rooms);
            });
        }

        private void RenderPublicRooms(List<PublicCafeRoomInfo> rooms)
        {
            if (publicRoomsListContent == null) return;

            for (int i = publicRoomsListContent.childCount - 1; i >= 0; i--)
            {
                Destroy(publicRoomsListContent.GetChild(i).gameObject);
            }

            if (rooms == null || rooms.Count == 0)
            {
                if (publicRoomsEmptyLabel != null)
                {
                    publicRoomsEmptyLabel.gameObject.SetActive(true);
                    publicRoomsEmptyLabel.text = LocalizationManager.Tr("public_rooms_empty", "Hiện chưa có tiểu quán công khai nào. Hãy là người đầu tiên khai quán đón bằng hữu!");
                }
                return;
            }

            if (publicRoomsEmptyLabel != null)
            {
                publicRoomsEmptyLabel.gameObject.SetActive(false);
            }

            for (int i = 0; i < rooms.Count; i++)
            {
                CreatePublicRoomRow(rooms[i]);
            }
        }

        private void CreatePublicRoomRow(PublicCafeRoomInfo room)
        {
            if (room == null) return;

            GameObject row = CreateRoundedCard(publicRoomsListContent, $"PublicRoom_{room.roomId}", new Vector2(720f, 54f), ColorGlassCardInner, 16);
            LayoutElement le = row.AddComponent<LayoutElement>();
            le.preferredHeight = 54f;

            string eventLabel = string.IsNullOrWhiteSpace(room.specialEventLabel)
                ? LocalizationManager.Tr("room_event_peaceful", "Bình Yên Đón Khách")
                : room.specialEventLabel;
            string branchLabel = string.IsNullOrWhiteSpace(room.branchDisplayName)
                ? LocalizationManager.Tr("branch_1_name", "Tiểu Quán Trà Cổ Điển")
                : room.branchDisplayName;

            string summary = $"<color=#FFD966><b>{room.hostName}</b></color> • {branchLabel}\n<size=84%><color=#D8C3AE>{room.playerCount}/{room.maxPlayers} • {eventLabel}</color></size>";
            TextMeshProUGUI infoTxt = UIModalBuilder.CreateText(row.transform, "RoomInfo", summary, UIDesignTokens.FontCaption, ColorTextCream, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            infoTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            infoTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            infoTxt.rectTransform.offsetMin = new Vector2(14f, 4f);
            infoTxt.rectTransform.offsetMax = new Vector2(-134f, -4f);

            Button visitBtn = CreatePillButton(
                row.transform,
                "VisitRoomBtn",
                LocalizationManager.Tr("btn_visit_now", "Ghé Thăm"),
                ColorSageCta,
                ColorTextCream,
                new Vector2(114f, 36f),
                UIDesignTokens.FontCaption);
            RectTransform vRt = visitBtn.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(1f, 0.5f);
            vRt.anchorMax = new Vector2(1f, 0.5f);
            vRt.pivot = new Vector2(1f, 0.5f);
            vRt.anchoredPosition = new Vector2(-10f, 0f);

            string targetJoinCode = room.joinCode;
            visitBtn.onClick.AddListener(() => OnJoinPublicRoomClicked(targetJoinCode));
        }

        private async void OnJoinPublicRoomClicked(string joinCode)
        {
            if (OnlineSessionManager.Instance == null || string.IsNullOrWhiteSpace(joinCode)) return;
            SavePlayerName();
            SetButtonsInteractable(false);
            bool ok = await OnlineSessionManager.Instance.JoinByCodeAndEnterAsync(joinCode);
            if (!ok && this != null)
            {
                SetButtonsInteractable(true);
            }
        }
    }
}
