using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CatCafe.Multiplayer;

namespace CatCafe.UI
{
    /// <summary>
    /// Giao diện Phòng Chơi Online Co-op (2-4 người):
    /// - Tạo phòng Relay / WebSocket (tương thích Desktop, Mobile, WebGL)
    /// - Nhập mã phòng tham gia / Ghép nhanh / LAN Direct fallback
    /// - Tương tác Co-op (Vuốt mèo Co-op, Phụ pha cafe, Chat trực tiếp qua NGO RPC)
    /// </summary>
    public class OnlineCoopUI : MonoBehaviour
    {
        public static OnlineCoopUI Instance { get; private set; }

        private GameObject windowRoot;
        private TextMeshProUGUI statusText;
        private TextMeshProUGUI playersInfoText;
        private TMP_InputField playerNameInput;
        private TMP_InputField joinCodeInput;
        private TMP_InputField lanIpInput;
        private TMP_InputField coopChatInput;

        private Button createRoomBtn;
        private Button quickJoinBtn;
        private Button joinCodeBtn;
        private Button copyCodeBtn;
        private Button leaveBtn;
        private Button coopPetBtn;
        private Button coopServeBtn;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            if (OnlineSessionManager.Instance != null)
                OnlineSessionManager.Instance.OnOnlineStateChanged += RefreshIfOpen;
            if (CafeNetworkState.Instance != null)
                CafeNetworkState.Instance.OnSharedStateUpdated += RefreshIfOpen;
        }

        private void OnDisable()
        {
            if (OnlineSessionManager.Instance != null)
                OnlineSessionManager.Instance.OnOnlineStateChanged -= RefreshIfOpen;
            if (CafeNetworkState.Instance != null)
                CafeNetworkState.Instance.OnSharedStateUpdated -= RefreshIfOpen;
        }

        public static void Show()
        {
            if (Instance == null)
            {
                Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
                GameObject obj = new GameObject("OnlineCoop_UI_System");
                obj.transform.SetParent(canvas.transform, false);
                Instance = obj.AddComponent<OnlineCoopUI>();
            }
            Instance.OpenWindow();
        }

        public void OpenWindow()
        {
            BuildUIIfNeeded();
            if (windowRoot != null)
            {
                UIAnimationHelper.ShowModal(this, windowRoot, null, 0.22f, 0.90f);
                RefreshUI();
            }
        }

        public void CloseWindow()
        {
            if (windowRoot != null)
            {
                UIAnimationHelper.HideModal(this, windowRoot, null, 0.16f, 0.92f);
            }
        }

        private void RefreshIfOpen()
        {
            if (windowRoot != null && windowRoot.activeSelf)
            {
                RefreshUI();
            }
        }

        private void BuildUIIfNeeded()
        {
            if (windowRoot != null) return;

            Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
            var refs = UIModalBuilder.CreateScrollModal(
                canvas.transform,
                "OnlineCoop_WindowRoot",
                "🌐 PHÒNG CHƠI ONLINE CO-OP (2–4 NGƯỜI)",
                new Vector2(820f, 600f),
                out _,
                withScrollContent: false);

            windowRoot = refs.root;
            refs.closeButton.onClick.AddListener(CloseWindow);
            Transform dialog = refs.dialog.transform;

            // Status Card
            GameObject card = new GameObject("StatusCard");
            card.transform.SetParent(dialog, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.anchoredPosition = new Vector2(0f, -66f);
            cRt.sizeDelta = new Vector2(-44f, 76f);
            card.AddComponent<Image>().color = new Color(0.14f, 0.20f, 0.30f, 0.96f);

            statusText = UIModalBuilder.CreateText(card.transform, "StatusTxt", "Trạng thái: Offline", 15f, Color.white, FontStyles.Bold, TextAlignmentOptions.TopLeft);
            RectTransform stRt = statusText.GetComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0f, 0.45f);
            stRt.anchorMax = new Vector2(0.75f, 1f);
            stRt.offsetMin = new Vector2(14f, 0f);
            stRt.offsetMax = new Vector2(-8f, -8f);

            playersInfoText = UIModalBuilder.CreateText(card.transform, "PlayersTxt", "Người chơi: 1/4", 13f, new Color(0.65f, 0.92f, 1f), FontStyles.Normal, TextAlignmentOptions.BottomLeft);
            RectTransform piRt = playersInfoText.GetComponent<RectTransform>();
            piRt.anchorMin = new Vector2(0f, 0f);
            piRt.anchorMax = new Vector2(0.75f, 0.5f);
            piRt.offsetMin = new Vector2(14f, 8f);
            piRt.offsetMax = new Vector2(-8f, 0f);

            copyCodeBtn = UIModalBuilder.CreateButton(card.transform, "CopyCodeBtn", "📋 Copy Mã", new Color(0.28f, 0.55f, 0.85f), new Vector2(140f, 38f), 14f);
            RectTransform ccRt = copyCodeBtn.GetComponent<RectTransform>();
            ccRt.anchorMin = new Vector2(1f, 0.5f);
            ccRt.anchorMax = new Vector2(1f, 0.5f);
            ccRt.pivot = new Vector2(1f, 0.5f);
            ccRt.anchoredPosition = new Vector2(-12f, 0f);
            copyCodeBtn.onClick.AddListener(() =>
            {
                if (OnlineSessionManager.Instance != null && !string.IsNullOrEmpty(OnlineSessionManager.Instance.currentJoinCode))
                {
                    GUIUtility.systemCopyBuffer = OnlineSessionManager.Instance.currentJoinCode;
                    ToastManager.Instance?.ShowToast($"Đã sao chép mã: {OnlineSessionManager.Instance.currentJoinCode}", "📋");
                }
            });

            // Row 1: Player Name
            playerNameInput = CreateInputRow(dialog, "NameRow", -154f, "Tên Chủ Quán:", "Lưu Tên", FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : "Chủ Quán Mèo", nameVal =>
            {
                FirebaseManager.Instance?.SetPlayerName(nameVal);
                ToastManager.Instance?.ShowToast($"Đã cập nhật tên: {nameVal}", "✅");
            });

            // Row 2: Cloud Relay Host & Quick Match
            GameObject relayBar = new GameObject("RelayActions");
            relayBar.transform.SetParent(dialog, false);
            RectTransform rbRt = relayBar.AddComponent<RectTransform>();
            rbRt.anchorMin = new Vector2(0f, 1f);
            rbRt.anchorMax = new Vector2(1f, 1f);
            rbRt.pivot = new Vector2(0.5f, 1f);
            rbRt.anchoredPosition = new Vector2(0f, -214f);
            rbRt.sizeDelta = new Vector2(-44f, 48f);

            HorizontalLayoutGroup rHlg = relayBar.AddComponent<HorizontalLayoutGroup>();
            rHlg.spacing = 10f;
            rHlg.childControlWidth = true;
            rHlg.childControlHeight = true;
            rHlg.childForceExpandWidth = true;
            rHlg.childForceExpandHeight = true;

            createRoomBtn = UIModalBuilder.CreateButton(relayBar.transform, "CreateRoomBtn", "🏠 Tạo Phòng Online (Relay)", new Color(0.22f, 0.68f, 0.45f), new Vector2(220f, 44f), 14f);
            createRoomBtn.onClick.AddListener(async () =>
            {
                if (OnlineSessionManager.Instance != null)
                {
                    await OnlineSessionManager.Instance.CreateCoopRoomAsync();
                    RefreshUI();
                }
            });

            quickJoinBtn = UIModalBuilder.CreateButton(relayBar.transform, "QuickJoinBtn", "⚡ Ghép Nhanh Online", new Color(0.92f, 0.54f, 0.20f), new Vector2(210f, 44f), 14f);
            quickJoinBtn.onClick.AddListener(async () =>
            {
                if (OnlineSessionManager.Instance != null)
                {
                    await OnlineSessionManager.Instance.QuickJoinCoopAsync();
                    RefreshUI();
                }
            });

            leaveBtn = UIModalBuilder.CreateButton(relayBar.transform, "LeaveBtn", "🚪 Rời Phòng", new Color(0.75f, 0.25f, 0.28f), new Vector2(150f, 44f), 14f);
            leaveBtn.onClick.AddListener(async () =>
            {
                if (OnlineSessionManager.Instance != null)
                {
                    await OnlineSessionManager.Instance.LeaveSessionAsync();
                    RefreshUI();
                }
            });

            // Row 3: Join by Code
            joinCodeInput = CreateInputRow(dialog, "JoinCodeRow", -274f, "Mã phòng Online:", "🔑 Vào Bằng Mã", "", async code =>
            {
                if (OnlineSessionManager.Instance != null)
                {
                    await OnlineSessionManager.Instance.JoinCoopRoomByCodeAsync(code);
                    RefreshUI();
                }
            }, out joinCodeBtn);

            // Row 4: LAN / Direct Fallback
            GameObject lanRow = new GameObject("LanRow");
            lanRow.transform.SetParent(dialog, false);
            RectTransform lrRt = lanRow.AddComponent<RectTransform>();
            lrRt.anchorMin = new Vector2(0f, 1f);
            lrRt.anchorMax = new Vector2(1f, 1f);
            lrRt.pivot = new Vector2(0.5f, 1f);
            lrRt.anchoredPosition = new Vector2(0f, -334f);
            lrRt.sizeDelta = new Vector2(-44f, 48f);

            HorizontalLayoutGroup lanHlg = lanRow.AddComponent<HorizontalLayoutGroup>();
            lanHlg.spacing = 8f;
            lanHlg.childControlWidth = true;
            lanHlg.childControlHeight = true;
            lanHlg.childForceExpandWidth = true;
            lanHlg.childForceExpandHeight = true;

            lanIpInput = CreateCompactInput(lanRow.transform, "LanIpInput", "127.0.0.1");
            Button lanHostBtn = UIModalBuilder.CreateButton(lanRow.transform, "LanHostBtn", "📡 Mở LAN Host :7777", new Color(0.32f, 0.48f, 0.72f), new Vector2(190f, 42f), 13f);
            lanHostBtn.onClick.AddListener(() =>
            {
                OnlineSessionManager.Instance?.StartDirectHost(7777);
                RefreshUI();
            });

            Button lanJoinBtn = UIModalBuilder.CreateButton(lanRow.transform, "LanJoinBtn", "🔌 Vào LAN IP", new Color(0.28f, 0.56f, 0.78f), new Vector2(160f, 42f), 13f);
            lanJoinBtn.onClick.AddListener(() =>
            {
                string ip = lanIpInput != null ? lanIpInput.text : "127.0.0.1";
                OnlineSessionManager.Instance?.StartDirectClient(ip, 7777);
                RefreshUI();
            });

            // Row 5: Co-op Interactive Actions
            GameObject coopBar = new GameObject("CoopActions");
            coopBar.transform.SetParent(dialog, false);
            RectTransform cbRt = coopBar.AddComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(0f, 1f);
            cbRt.anchorMax = new Vector2(1f, 1f);
            cbRt.pivot = new Vector2(0.5f, 1f);
            cbRt.anchoredPosition = new Vector2(0f, -396f);
            cbRt.sizeDelta = new Vector2(-44f, 48f);

            HorizontalLayoutGroup cHlg = coopBar.AddComponent<HorizontalLayoutGroup>();
            cHlg.spacing = 10f;
            cHlg.childControlWidth = true;
            cHlg.childControlHeight = true;
            cHlg.childForceExpandWidth = true;
            cHlg.childForceExpandHeight = true;

            coopPetBtn = UIModalBuilder.CreateButton(coopBar.transform, "CoopPetBtn", "🐾 Vuốt Mèo Co-op (+8$ +1💎)", new Color(0.90f, 0.42f, 0.65f), new Vector2(260f, 44f), 14f);
            coopPetBtn.onClick.AddListener(() =>
            {
                if (CafeNetworkState.Instance != null && CafeNetworkState.Instance.IsSpawned)
                {
                    string myName = FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : "Chủ Quán";
                    CafeNetworkState.Instance.RequestCoopPetCatRpc(new FixedString64Bytes(myName), Vector3.zero);
                }
                else
                {
                    ToastManager.Instance?.ShowToast("Hãy Tạo Phòng hoặc Vào Phòng Online trước để dùng Co-op!", "🌐");
                }
            });

            coopServeBtn = UIModalBuilder.CreateButton(coopBar.transform, "CoopServeBtn", "☕ Phụ Pha Cafe Co-op (+15$)", new Color(0.84f, 0.56f, 0.24f), new Vector2(260f, 44f), 14f);
            coopServeBtn.onClick.AddListener(() =>
            {
                if (CafeNetworkState.Instance != null && CafeNetworkState.Instance.IsSpawned)
                {
                    string myName = FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : "Chủ Quán";
                    CafeNetworkState.Instance.RequestCoopServeCoffeeRpc(new FixedString64Bytes(myName), Vector3.zero);
                }
                else
                {
                    ToastManager.Instance?.ShowToast("Hãy Tạo Phòng hoặc Vào Phòng Online trước để dùng Co-op!", "🌐");
                }
            });

            // Row 6: Live Co-op Chat RPC
            coopChatInput = CreateInputRow(dialog, "CoopChatRow", -460f, "Chat Co-op trực tiếp:", "💬 Gửi Chat", "", msg =>
            {
                if (string.IsNullOrWhiteSpace(msg)) return;
                if (CafeNetworkState.Instance != null && CafeNetworkState.Instance.IsSpawned)
                {
                    string myName = FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : "Chủ Quán";
                    CafeNetworkState.Instance.SendCoopChatRpc(new FixedString64Bytes(myName), new FixedString128Bytes(msg));
                    if (coopChatInput != null) coopChatInput.text = "";
                }
                else
                {
                    ToastManager.Instance?.ShowToast("Hãy vào phòng Online để nhắn tin Co-op thời gian thực!", "💬");
                }
            });

            windowRoot.SetActive(false);
        }

        private TMP_InputField CreateInputRow(
            Transform parent, string rowName, float yOffset, string labelText, string btnLabel, string initialValue, Action<string> onSubmit)
        {
            return CreateInputRow(parent, rowName, yOffset, labelText, btnLabel, initialValue, onSubmit, out _);
        }

        private TMP_InputField CreateInputRow(
            Transform parent, string rowName, float yOffset, string labelText, string btnLabel, string initialValue, Action<string> onSubmit, out Button actionBtn)
        {
            GameObject row = new GameObject(rowName);
            row.transform.SetParent(parent, false);
            RectTransform rt = row.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yOffset);
            rt.sizeDelta = new Vector2(-44f, 46f);

            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            TextMeshProUGUI lbl = UIModalBuilder.CreateText(row.transform, "Label", labelText, 14f, Color.white, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            lbl.gameObject.AddComponent<LayoutElement>().preferredWidth = 175f;

            TMP_InputField input = CreateCompactInput(row.transform, "Input", initialValue);
            input.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            actionBtn = UIModalBuilder.CreateButton(row.transform, "SubmitBtn", btnLabel, new Color(0.28f, 0.52f, 0.85f), new Vector2(165f, 42f), 14f);
            actionBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 165f;
            actionBtn.onClick.AddListener(() => onSubmit?.Invoke(input.text));

            return input;
        }

        private static TMP_InputField CreateCompactInput(Transform parent, string name, string initialText)
        {
            GameObject box = new GameObject(name);
            box.transform.SetParent(parent, false);
            box.AddComponent<RectTransform>().sizeDelta = new Vector2(220f, 40f);
            box.AddComponent<Image>().color = new Color(0.08f, 0.10f, 0.16f, 1f);

            GameObject textArea = new GameObject("TextArea");
            textArea.transform.SetParent(box.transform, false);
            RectTransform taRt = textArea.AddComponent<RectTransform>();
            taRt.anchorMin = Vector2.zero;
            taRt.anchorMax = Vector2.one;
            taRt.offsetMin = new Vector2(10f, 4f);
            taRt.offsetMax = new Vector2(-10f, -4f);
            textArea.AddComponent<RectMask2D>();

            TextMeshProUGUI textComp = UIModalBuilder.CreateText(textArea.transform, "Text", "", 14f, Color.white, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            RectTransform tRt = textComp.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.sizeDelta = Vector2.zero;

            TMP_InputField field = box.AddComponent<TMP_InputField>();
            field.textViewport = taRt;
            field.textComponent = textComp;
            field.text = initialText ?? "";
            return field;
        }

        private void RefreshUI()
        {
            if (OnlineSessionManager.Instance == null) return;
            var osm = OnlineSessionManager.Instance;

            bool active = osm.IsOnlineActive;
            bool busy = osm.isBusy;

            if (statusText != null)
            {
                string modeBadge = osm.connectionMode switch
                {
                    OnlineConnectionMode.CloudRelaySession => osm.IsSessionHost ? "🌐 Cloud Relay (Chủ Phòng)" : "🌐 Cloud Relay (Khách)",
                    OnlineConnectionMode.DirectLAN => osm.IsSessionHost ? "📡 LAN Direct (Chủ Phòng)" : "📡 LAN Direct (Khách)",
                    _ => "📴 Đang Offline (Chơi Đơn)"
                };
                statusText.text = $"{modeBadge}\n<size=13><color=#CFD8DC>{osm.lastStatusMessage}</color></size>";
            }

            if (playersInfoText != null)
            {
                int count = CafeNetworkState.Instance != null && CafeNetworkState.Instance.IsSpawned
                    ? CafeNetworkState.Instance.ConnectedPlayerCount.Value
                    : 1;
                string codeDisplay = string.IsNullOrEmpty(osm.currentJoinCode) ? "---" : osm.currentJoinCode;
                playersInfoText.text = $"👥 Người chơi trong quán: <b>{count}/4</b>   •   🔑 Mã phòng: <b>{codeDisplay}</b>";
            }

            if (createRoomBtn != null) createRoomBtn.interactable = !busy && !active;
            if (quickJoinBtn != null) quickJoinBtn.interactable = !busy && !active;
            if (joinCodeBtn != null) joinCodeBtn.interactable = !busy && !active;
            if (leaveBtn != null) leaveBtn.interactable = !busy && active;
            if (copyCodeBtn != null) copyCodeBtn.interactable = !string.IsNullOrEmpty(osm.currentJoinCode);
        }
    }
}
