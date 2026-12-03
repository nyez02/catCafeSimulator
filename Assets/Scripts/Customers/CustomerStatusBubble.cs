using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCafe.UI
{
    /// <summary>
    /// Bong bóng UI World-Space nổi mượt trên đầu Khách hàng:
    /// - Hiển thị món đang gọi & icon VIP / Nhà phê bình Hoàng Gia.
    /// - Thanh thời gian kiên nhẫn tự chuyển màu mượt: Xanh lá -> Vàng -> Đỏ.
    /// </summary>
    public class CustomerStatusBubble : MonoBehaviour
    {
        private Canvas worldCanvas;
        private TextMeshProUGUI labelText;
        private Image patienceFill;
        private GameObject barRoot;
        private Camera mainCam;

        private string currentOrderText = "";
        private float currentRatio = 1f;
        private bool isVisible = false;

        private void Awake()
        {
            BuildWorldSpaceCanvas();
        }

        private void BuildWorldSpaceCanvas()
        {
            worldCanvas = gameObject.GetComponent<Canvas>();
            if (worldCanvas == null) worldCanvas = gameObject.AddComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            worldCanvas.sortingOrder = 25;

            RectTransform rt = GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(190f, 54f);
            transform.localScale = Vector3.one * 0.0065f;
            transform.localPosition = new Vector3(0f, 2.3f, 0f);

            GameObject bgObj = new GameObject("BubbleBg");
            bgObj.transform.SetParent(transform, false);
            RectTransform bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.sizeDelta = Vector2.zero;
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = UIDesignTokens.Surface;
            bgImg.raycastTarget = false;
            UIDesignTokens.ApplyBorder(bgObj, UIDesignTokens.Border, 1.5f);

            GameObject txtObj = new GameObject("OrderLabel");
            txtObj.transform.SetParent(transform, false);
            RectTransform tRt = txtObj.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0.34f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.offsetMin = new Vector2(8f, 0f);
            tRt.offsetMax = new Vector2(-8f, -4f);

            labelText = txtObj.AddComponent<TextMeshProUGUI>();
            labelText.fontSize = 18f;
            labelText.fontStyle = FontStyles.Bold;
            labelText.color = Color.white;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.overflowMode = TextOverflowModes.Ellipsis;
            labelText.raycastTarget = false;

            barRoot = new GameObject("PatienceBarBg");
            barRoot.transform.SetParent(transform, false);
            RectTransform bRt = barRoot.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.08f, 0.12f);
            bRt.anchorMax = new Vector2(0.92f, 0.28f);
            bRt.sizeDelta = Vector2.zero;
            Image bImg = barRoot.AddComponent<Image>();
            bImg.color = new Color(0.22f, 0.25f, 0.32f, 0.95f);
            bImg.raycastTarget = false;

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(barRoot.transform, false);
            RectTransform fRt = fillObj.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.sizeDelta = Vector2.zero;
            patienceFill = fillObj.AddComponent<Image>();
            patienceFill.color = new Color(0.26f, 0.84f, 0.45f);
            patienceFill.type = Image.Type.Filled;
            patienceFill.fillMethod = Image.FillMethod.Horizontal;
            patienceFill.fillOrigin = 0;
            patienceFill.fillAmount = 1f;
            patienceFill.raycastTarget = false;
        }

        private void LateUpdate()
        {
            if (!isVisible) return;
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam != null)
            {
                // Billboard thẳng đứng theo trục Camera để bong bóng không bị nghiêng đè lên đầu khách
                transform.rotation = mainCam.transform.rotation;
            }
        }

        public void SetOrderState(string displayText, float patienceRatio, bool showPatienceBar = true)
        {
            if (labelText == null) BuildWorldSpaceCanvas();

            isVisible = !string.IsNullOrEmpty(displayText);
            if (worldCanvas != null) worldCanvas.enabled = isVisible;

            if (!isVisible) return;

            currentOrderText = displayText;
            currentRatio = Mathf.Clamp01(patienceRatio);
            labelText.text = currentOrderText;

            if (barRoot != null) barRoot.SetActive(showPatienceBar);
            if (patienceFill != null && showPatienceBar)
            {
                patienceFill.fillAmount = currentRatio;
                patienceFill.color = EvaluatePatienceColor(currentRatio);
            }
        }

        public void Hide()
        {
            isVisible = false;
            if (worldCanvas != null) worldCanvas.enabled = false;
        }

        public static Color EvaluatePatienceColor(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            if (ratio >= 0.5f)
            {
                float t = (ratio - 0.5f) * 2f;
                return Color.Lerp(new Color(0.98f, 0.80f, 0.20f), new Color(0.25f, 0.86f, 0.45f), t);
            }
            else
            {
                float t = ratio * 2f;
                return Color.Lerp(new Color(0.94f, 0.24f, 0.24f), new Color(0.98f, 0.80f, 0.20f), t);
            }
        }
    }
}
