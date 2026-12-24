using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCafe.Social
{
    public class ChatBubble : MonoBehaviour
    {
        private Transform targetTransform;
        private Vector3 offset = new Vector3(0, 2.2f, 0);
        private TextMeshProUGUI messageText;
        private CanvasGroup canvasGroup;
        private float lifeTimer = 3.5f;
        private float popTimer = 0f;
        private const float BASE_WORLD_SCALE = 0.012f;

        public static void ShowBubble(Transform target, string message)
        {
            if (target == null || string.IsNullOrEmpty(message)) return;

            // Tìm xem target đã có bubble chưa, nếu có thì tận dụng
            var existing = target.GetComponentInChildren<ChatBubble>();
            if (existing != null)
            {
                existing.SetMessage(message);
                return;
            }

            GameObject bubbleObj = new GameObject("ChatBubble_World");
            bubbleObj.transform.SetParent(target, false);
            bubbleObj.transform.localPosition = new Vector3(0, 2.2f, 0);

            var bubble = bubbleObj.AddComponent<ChatBubble>();
            bubble.SetupUI(target, message);
        }

        private void SetupUI(Transform target, string msg)
        {
            targetTransform = target;

            // Setup World Space Canvas
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = CatCafe.UI.UIDesignTokens.LayerWorldBubble;

            RectTransform rt = GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(240, 70);
            rt.localScale = Vector3.one * 0.012f; // Tỉ lệ hợp lý trong không gian 3D

            canvasGroup = gameObject.AddComponent<CanvasGroup>();

            // Background panel
            GameObject bgObj = new GameObject("Bubble_BG");
            bgObj.transform.SetParent(transform, false);
            RectTransform bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.sizeDelta = Vector2.zero;

            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = CatCafe.UI.UIDesignTokens.Surface;
            CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(bgImg);
            bgImg.raycastTarget = false;

            Shadow shadow = bgObj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.03f, 0.01f, 0.01f, 0.48f);
            shadow.effectDistance = new Vector2(0f, -4f);
            CatCafe.UI.UIDesignTokens.ApplyBorder(bgObj, CatCafe.UI.UIDesignTokens.Border, 1f);

            // Text (TextMeshProUGUI for crisp Vietnamese diacritics)
            GameObject txtObj = new GameObject("Bubble_Text");
            txtObj.transform.SetParent(bgObj.transform, false);
            RectTransform txtRt = txtObj.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(14f, 6f);
            txtRt.offsetMax = new Vector2(-14f, -6f);

            messageText = txtObj.AddComponent<TextMeshProUGUI>();
            messageText.fontSize = CatCafe.UI.UIDesignTokens.FontBody;
            messageText.enableAutoSizing = true;
            messageText.fontSizeMin = 12f;
            messageText.fontSizeMax = CatCafe.UI.UIDesignTokens.FontHeading;
            messageText.fontStyle = FontStyles.Bold;
            messageText.color = CatCafe.UI.UIDesignTokens.TextPrimary;
            messageText.alignment = TextAlignmentOptions.Center;
            messageText.raycastTarget = false;

            SetMessage(msg);
        }

        public void SetMessage(string msg)
        {
            if (messageText != null)
            {
                messageText.text = msg;
            }
            lifeTimer = 4.0f;
            popTimer = 0f;
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            transform.localScale = Vector3.one * (BASE_WORLD_SCALE * 0.4f);
        }

        private void LateUpdate()
        {
            // Luôn xoay mặt về Camera
            Camera cam = Camera.main;
            if (cam != null)
            {
                transform.rotation = cam.transform.rotation;
            }

            if (popTimer < 0.22f)
            {
                popTimer += Time.unscaledDeltaTime;
                float t = UIAnimationHelper.EaseOutBack(popTimer / 0.22f);
                transform.localScale = Vector3.LerpUnclamped(
                    Vector3.one * (BASE_WORLD_SCALE * 0.4f),
                    Vector3.one * BASE_WORLD_SCALE,
                    t);
            }
            else
            {
                transform.localScale = Vector3.one * BASE_WORLD_SCALE;
            }

            lifeTimer -= Time.deltaTime;
            if (lifeTimer <= 1.0f && canvasGroup != null)
            {
                canvasGroup.alpha = Mathf.Clamp01(lifeTimer);
            }

            if (lifeTimer <= 0f)
            {
                Destroy(gameObject);
            }
        }
    }
}
