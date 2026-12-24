using CatCafe.Core;
using CatCafe.Multiplayer;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CatCafe.UI
{
    public partial class OnlineLobbyUI
    {
        private void OpenCoopPopup()
        {
            if (coopPopupRoot != null) UIAnimationHelper.ShowModal(this, coopPopupRoot, null, 0.2f, 0.94f);
            RefreshStatus();
            RefreshPublicRoomsIfReady(false);
        }

        private void CloseCoopPopup()
        {
            if (coopPopupRoot != null) UIAnimationHelper.HideModal(this, coopPopupRoot, null, 0.16f, 0.92f);
        }

        private void OnEnterCafeDirectly()
        {
            SavePlayerName();
            if (OnlineSessionManager.Instance != null)
            {
                _ = EnterOrHostAsync();
            }
            else
            {
                SceneManager.LoadScene(GameConstants.Scenes.CafeScene);
            }
        }

        private async System.Threading.Tasks.Task EnterOrHostAsync()
        {
            SetButtonsInteractable(false);
            bool hosted = await OnlineSessionManager.Instance.HostOnlineCafeAndEnterAsync("Tiệm Mèo Bằng Hữu", false);
            if (!hosted && this != null)
            {
                SceneManager.LoadScene(GameConstants.Scenes.CafeScene);
            }
        }

        private void SavePlayerName()
        {
            if (playerNameInput == null) return;
            string cleanName = string.IsNullOrWhiteSpace(playerNameInput.text) ? "Chủ Quán Mèo" : playerNameInput.text.Trim();
            PlayerPrefs.SetString(GameConstants.Prefs.PlayerName, cleanName);
            PlayerPrefs.Save();
            if (FirebaseManager.Instance != null) FirebaseManager.Instance.playerName = cleanName;
            if (profileBadgeText != null) profileBadgeText.text = $"Chủ quán: {cleanName}";
            if (nameEditorRow != null) nameEditorRow.SetActive(false);
            ToastManager.Instance?.ShowToast($"Đã lưu tên: {cleanName}", "");
        }

        private async void OnHostOnline()
        {
            if (OnlineSessionManager.Instance == null) return;
            SavePlayerName();
            SetButtonsInteractable(false);
            bool ok = await OnlineSessionManager.Instance.HostOnlineCafeAndEnterAsync("Tiệm Mèo Bằng Hữu", false);
            if (!ok && this != null) SetButtonsInteractable(true);
        }

        private async void OnQuickJoinOnline()
        {
            if (OnlineSessionManager.Instance == null) return;
            SavePlayerName();
            SetButtonsInteractable(false);
            bool ok = await OnlineSessionManager.Instance.QuickJoinAndEnterAsync();
            if (!ok && this != null) SetButtonsInteractable(true);
        }

        private async void OnJoinByCode()
        {
            if (OnlineSessionManager.Instance == null || joinCodeInput == null) return;
            string code = joinCodeInput.text.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(code))
            {
                if (lobbyStatusText != null) lobbyStatusText.text = "Vui lòng nhập mã phòng 6 ký tự của bạn bè!";
                return;
            }
            SavePlayerName();
            SetButtonsInteractable(false);
            bool ok = await OnlineSessionManager.Instance.JoinByCodeAndEnterAsync(code);
            if (!ok && this != null) SetButtonsInteractable(true);
        }

        private void OnHostLan()
        {
            if (OnlineSessionManager.Instance == null) return;
            SavePlayerName();
            SetButtonsInteractable(false);
            bool ok = OnlineSessionManager.Instance.StartDirectHostAndEnter(7777);
            if (!ok) SetButtonsInteractable(true);
        }

        private void SetButtonsInteractable(bool state)
        {
            if (enterCafeBtn != null) enterCafeBtn.interactable = state;
            if (hostOnlineBtn != null) hostOnlineBtn.interactable = state;
            if (quickJoinBtn != null) quickJoinBtn.interactable = state;
            if (joinByCodeBtn != null) joinByCodeBtn.interactable = state;
            if (lanHostBtn != null) lanHostBtn.interactable = state;
        }

        private void RefreshStatus()
        {
            if (lobbyStatusText == null || OnlineSessionManager.Instance == null) return;
            var mgr = OnlineSessionManager.Instance;
            lobbyStatusText.text = string.IsNullOrEmpty(mgr.currentJoinCode)
                ? mgr.lastStatusMessage
                : $"{mgr.lastStatusMessage} | Mật Lệnh Quán: {mgr.currentJoinCode}";
        }

        private static GameObject CreateRoundedCard(Transform parent, string name, Vector2 size, Color bgColor, int radiusPx)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            UIRoundedSpriteHelper.ApplyRounded(img, radiusPx);
            UIDesignTokens.ApplyBorder(go, ColorGoldBorder, 1.5f);
            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.03f, 0.01f, 0.01f, 0.45f);
            shadow.effectDistance = new Vector2(0f, -5f);
            return go;
        }

        private static Button CreatePillButton(Transform parent, string name, string label, Color bgColor, Color textColor, Vector2 size, float fontSize)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            UIRoundedSpriteHelper.ApplyPill(img);
            UIDesignTokens.ApplyBorder(go, ColorGoldBorder, 1.1f);
            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.03f, 0.01f, 0.01f, 0.40f);
            shadow.effectDistance = new Vector2(0f, -3f);

            Button btn = go.AddComponent<Button>();
            go.AddComponent<UIButtonMotion>();

            TextMeshProUGUI tmp = UIModalBuilder.CreateText(go.transform, "Text", label, fontSize, textColor, FontStyles.Bold, TextAlignmentOptions.Center);
            tmp.rectTransform.anchorMin = Vector2.zero;
            tmp.rectTransform.anchorMax = Vector2.one;
            tmp.rectTransform.sizeDelta = Vector2.zero;
            return btn;
        }

        private static TMP_InputField CreateRoundedInput(Transform parent, string name, string initialText, string placeholder, Vector2 size)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.sizeDelta = size;

            Image bg = obj.AddComponent<Image>();
            bg.color = ColorInputSurface;
            UIRoundedSpriteHelper.ApplyPill(bg);
            UIDesignTokens.ApplyBorder(obj, ColorGoldBorder, 1.2f);

            TMP_InputField input = obj.AddComponent<TMP_InputField>();
            GameObject textArea = new GameObject("Text Area");
            textArea.transform.SetParent(obj.transform, false);
            RectTransform taRt = textArea.AddComponent<RectTransform>();
            taRt.anchorMin = Vector2.zero;
            taRt.anchorMax = Vector2.one;
            taRt.offsetMin = new Vector2(16f, 4f);
            taRt.offsetMax = new Vector2(-16f, -4f);
            textArea.AddComponent<RectMask2D>();

            TextMeshProUGUI ph = UIModalBuilder.CreateText(textArea.transform, "Placeholder", placeholder, UIDesignTokens.FontBody, ColorTextMuted, FontStyles.Italic, TextAlignmentOptions.MidlineLeft);
            ph.rectTransform.anchorMin = Vector2.zero;
            ph.rectTransform.anchorMax = Vector2.one;
            ph.rectTransform.sizeDelta = Vector2.zero;

            TextMeshProUGUI txt = UIModalBuilder.CreateText(textArea.transform, "Text", initialText, UIDesignTokens.FontBody, ColorTextCream, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.sizeDelta = Vector2.zero;

            input.textViewport = taRt;
            input.textComponent = txt;
            input.placeholder = ph;
            input.text = initialText;
            return input;
        }
    }
}
