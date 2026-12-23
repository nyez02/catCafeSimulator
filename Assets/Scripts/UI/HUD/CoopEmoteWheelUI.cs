using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TMPro;
using CatCafe.Core;
using CatCafe.Localization;
using CatCafe.Multiplayer;
using CatCafe.OpenWorld;

namespace CatCafe.UI
{
    /// <summary>
    /// Vòng Tròn 6 Biểu Cảm (Emote Wheel) bo tròn 9-Slice phong cách Kem Sữa - Nâu Espresso:
    /// Mở/tắt bằng phím [B] hoặc nút trên HUD. Phát biểu cảm đồng bộ qua CafeNetworkState.BroadcastPlayerEmoteRpc
    /// hiển thị ngay trên đầu nhân vật 2.5D của người gửi kèm hạt VFX ấm áp.
    /// </summary>
    public class CoopEmoteWheelUI : MonoSingleton<CoopEmoteWheelUI>
    {
        private static readonly Color ColorCream = new Color(1.00f, 0.973f, 0.941f, 0.96f);
        private static readonly Color ColorEspresso = new Color(0.290f, 0.208f, 0.145f, 1f);
        private static readonly Color ColorSoftBorder = new Color(0.84f, 0.76f, 0.67f, 0.90f);

        private GameObject _wheelRoot;
        private bool _isOpen;
        private float _lastEmoteSentTime = -10f;

        protected override void OnSingletonAwake() { }

        private void Update()
        {
            if (Keyboard.current == null) return;
            if (_isOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseWheel();
                return;
            }
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null
                && EventSystem.current.currentSelectedGameObject.GetComponent<TMP_InputField>() != null)
            {
                return;
            }
            if (Keyboard.current.bKey.wasPressedThisFrame)
            {
                ToggleWheel();
            }
        }

        public static void Toggle()
        {
            if (Instance == null)
            {
                Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
                GameObject go = new GameObject("CoopEmoteWheel_UI");
                go.transform.SetParent(canvas.transform, false);
                Instance = go.AddComponent<CoopEmoteWheelUI>();
            }
            Instance.ToggleWheel();
        }

        public void ToggleWheel()
        {
            BuildUIIfNeeded();
            _isOpen = !_isOpen;
            if (_wheelRoot != null)
            {
                _wheelRoot.SetActive(_isOpen);
            }
        }

        public void CloseWheel()
        {
            _isOpen = false;
            if (_wheelRoot != null)
            {
                _wheelRoot.SetActive(false);
            }
        }

        public void TriggerEmote(byte emoteId)
        {
            if (Time.unscaledTime - _lastEmoteSentTime < 1.2f) return;
            _lastEmoteSentTime = Time.unscaledTime;
            PlayerMove.Instance?.PlayActionFeedback(CatCafe.Animation.PlayerActionKind.Emote);

            string myName = FirebaseManager.Instance != null && !string.IsNullOrWhiteSpace(FirebaseManager.Instance.playerName)
                ? FirebaseManager.Instance.playerName
                : LocalizationManager.Tr("default_owner_name", "Chủ Quán");
            if (myName.Length > 28) myName = myName.Substring(0, 28);

            if (CafeNetworkState.Instance != null && CafeNetworkState.Instance.IsSpawned)
            {
                ulong myClientId = NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : 0UL;
                CafeNetworkState.Instance.BroadcastPlayerEmoteRpc(myClientId, emoteId, new FixedString64Bytes(NetworkPlayerController.TrimForFixed64(myName)));
            }
            else if (PlayerMove.Instance != null)
            {
                string label = CafeNetworkState.GetEmoteLocalizedLabel(emoteId);
                Color accent = CafeNetworkState.GetEmoteAccentColor(emoteId);
                Anime2DBillboardCharacter bb = PlayerMove.Instance.GetComponent<Anime2DBillboardCharacter>();
                if (bb != null)
                {
                    bb.ShowEmoteOverhead(label, accent);
                }
                else
                {
                    UIManager.Instance?.ShowFloatingText(label, PlayerMove.Instance.transform.position + Vector3.up * 2.1f, accent);
                }
                if (emoteId == 1 || emoteId == 5)
                {
                    CatVFXManager.Instance?.SpawnHeartBurst(PlayerMove.Instance.transform.position + Vector3.up * 1.4f);
                }
                else
                {
                    CatVFXManager.Instance?.SpawnCoinSparkle(PlayerMove.Instance.transform.position + Vector3.up * 1.4f);
                }
            }

            CloseWheel();
        }

        private void BuildUIIfNeeded()
        {
            if (_wheelRoot != null) return;

            Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
            _wheelRoot = new GameObject("CoopEmoteWheel_Panel");
            _wheelRoot.transform.SetParent(canvas.transform, false);

            RectTransform rt = _wheelRoot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(380f, 380f);

            Image centerHub = _wheelRoot.AddComponent<Image>();
            centerHub.color = new Color(ColorCream.r, ColorCream.g, ColorCream.b, 0.90f);
            UIRoundedSpriteHelper.ApplyRounded(centerHub, 36);
            UIDesignTokens.ApplyBorder(_wheelRoot, ColorSoftBorder, 2f);

            TextMeshProUGUI title = UIModalBuilder.CreateText(
                _wheelRoot.transform,
                "EmoteWheelTitle",
                LocalizationManager.Tr("emote_wheel_title", "Biểu Cảm Bằng Hữu"),
                UIDesignTokens.FontBody,
                ColorEspresso,
                FontStyles.Bold,
                TextAlignmentOptions.Center);
            title.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            title.rectTransform.sizeDelta = new Vector2(140f, 48f);

            const float radius = 122f;
            for (byte i = 0; i < 6; i++)
            {
                float angleRad = (90f - i * 60f) * Mathf.Deg2Rad;
                Vector2 pos = new Vector2(Mathf.Cos(angleRad) * radius, Mathf.Sin(angleRad) * radius);
                CreateEmoteButton(_wheelRoot.transform, i, pos);
            }

            _wheelRoot.SetActive(false);
        }

        private void CreateEmoteButton(Transform parent, byte emoteId, Vector2 anchoredPos)
        {
            GameObject btnObj = new GameObject($"EmoteBtn_{emoteId}");
            btnObj.transform.SetParent(parent, false);

            RectTransform rt = btnObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(124f, 44f);

            Image bg = btnObj.AddComponent<Image>();
            bg.color = Color.Lerp(ColorCream, CafeNetworkState.GetEmoteAccentColor(emoteId), 0.28f);
            UIRoundedSpriteHelper.ApplyPill(bg);
            UIDesignTokens.ApplyBorder(btnObj, ColorSoftBorder, 1.5f);

            Button btn = btnObj.AddComponent<Button>();
            btnObj.AddComponent<UIButtonMotion>();
            byte capturedId = emoteId;
            btn.onClick.AddListener(() => TriggerEmote(capturedId));

            TextMeshProUGUI lbl = UIModalBuilder.CreateText(
                btnObj.transform,
                "Label",
                CafeNetworkState.GetEmoteLocalizedLabel(emoteId),
                UIDesignTokens.FontCaption,
                ColorEspresso,
                FontStyles.Bold,
                TextAlignmentOptions.Center);
            lbl.rectTransform.anchorMin = Vector2.zero;
            lbl.rectTransform.anchorMax = Vector2.one;
            lbl.rectTransform.offsetMin = new Vector2(6f, 2f);
            lbl.rectTransform.offsetMax = new Vector2(-6f, -2f);
        }
    }
}
