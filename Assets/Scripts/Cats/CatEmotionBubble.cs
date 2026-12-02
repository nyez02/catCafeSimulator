using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bong bóng trạng thái World-Space Canvas mượt mà trên đầu Mèo:
/// - Hiển thị trạng thái đói (🐟), buồn ngủ/cần Spa (🛁/💤), tim khi được vuốt (❤️), và cấp sao (★).
/// </summary>
public class CatEmotionBubble : MonoBehaviour
{
    private Canvas worldCanvas;
    private Image bgImage;
    private TextMeshProUGUI tmpText;
    private Image moodBarFill;
    private CatAI catAI;
    private Camera mainCam;
    private float updateTimer = 0f;
    private Vector3 baseLocalPos;
    private string lastDisplayedText = "";

    private void Awake()
    {
        catAI = GetComponentInParent<CatAI>();
        baseLocalPos = transform.localPosition;
        EnsureWorldBubble();
    }

    private void Start()
    {
        mainCam = Camera.main;
        RefreshEmotion();
    }

    private void EnsureWorldBubble()
    {
        // Xóa TextMeshPro 3D cũ nếu có từ phiên bản trước
        TextMeshPro legacy = GetComponent<TextMeshPro>();
        if (legacy != null) DestroyImmediate(legacy);

        worldCanvas = GetComponent<Canvas>();
        if (worldCanvas == null) worldCanvas = gameObject.AddComponent<Canvas>();
        worldCanvas.renderMode = RenderMode.WorldSpace;
        worldCanvas.sortingOrder = 22;

        RectTransform rt = GetComponent<RectTransform>();
        if (rt != null) rt.sizeDelta = new Vector2(130f, 52f);
        transform.localScale = Vector3.one * 0.011f;

        if (bgImage == null)
        {
            bgImage = gameObject.GetComponent<Image>();
            if (bgImage == null) bgImage = gameObject.AddComponent<Image>();
            bgImage.color = new Color(0.10f, 0.12f, 0.18f, 0.78f);
            bgImage.raycastTarget = false;
        }

        if (tmpText == null)
        {
            Transform existingTxt = transform.Find("EmotionLabel");
            GameObject txtObj = existingTxt != null ? existingTxt.gameObject : new GameObject("EmotionLabel");
            txtObj.transform.SetParent(transform, false);
            RectTransform tRt = txtObj.GetComponent<RectTransform>();
            if (tRt == null) tRt = txtObj.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0.25f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.sizeDelta = Vector2.zero;

            tmpText = txtObj.GetComponent<TextMeshProUGUI>();
            if (tmpText == null) tmpText = txtObj.AddComponent<TextMeshProUGUI>();
            tmpText.fontSize = 22f;
            tmpText.fontStyle = FontStyles.Bold;
            tmpText.alignment = TextAlignmentOptions.Center;
            tmpText.raycastTarget = false;
        }

        if (moodBarFill == null)
        {
            GameObject barBg = new GameObject("NeedsBar");
            barBg.transform.SetParent(transform, false);
            RectTransform bRt = barBg.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.12f, 0.08f);
            bRt.anchorMax = new Vector2(0.88f, 0.20f);
            bRt.sizeDelta = Vector2.zero;
            Image bImg = barBg.AddComponent<Image>();
            bImg.color = new Color(0.22f, 0.24f, 0.30f, 0.9f);
            bImg.raycastTarget = false;

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(barBg.transform, false);
            RectTransform fRt = fillObj.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.sizeDelta = Vector2.zero;
            moodBarFill = fillObj.AddComponent<Image>();
            moodBarFill.type = Image.Type.Filled;
            moodBarFill.fillMethod = Image.FillMethod.Horizontal;
            moodBarFill.fillAmount = 1f;
            moodBarFill.raycastTarget = false;
        }
    }

    private void LateUpdate()
    {
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam != null)
        {
            transform.rotation = Quaternion.LookRotation(transform.position - mainCam.transform.position);
        }

        if (tmpText != null && !string.IsNullOrEmpty(tmpText.text))
        {
            float bob = Mathf.Sin(Time.time * 3.2f) * 0.05f;
            transform.localPosition = baseLocalPos + new Vector3(0f, bob, 0f);
        }

        updateTimer += Time.deltaTime;
        if (updateTimer >= 0.35f)
        {
            updateTimer = 0f;
            RefreshEmotion();
        }
    }

    public void RefreshEmotion()
    {
        if (catAI == null || tmpText == null) return;

        string nextText = "";
        Color nextColor = Color.white;
        float barRatio = Mathf.Clamp01(catAI.happiness / 100f);

        switch (catAI.currentState)
        {
            case CatState.Sleeping:
                nextText = "💤 Ngủ";
                nextColor = new Color(0.72f, 0.85f, 1f);
                barRatio = Mathf.Clamp01(catAI.stamina / 100f);
                break;

            case CatState.Eating:
                nextText = "🍖 Ăn";
                nextColor = Color.yellow;
                barRatio = Mathf.Clamp01(catAI.hunger / 100f);
                break;

            case CatState.Greeting:
                nextText = "❤️ Yêu!";
                nextColor = new Color(1f, 0.55f, 0.82f);
                barRatio = 1f;
                break;

            default:
                if (catAI.stamina < 25f)
                {
                    nextText = "🛁 Cần Spa";
                    nextColor = new Color(0.65f, 0.90f, 1f);
                    barRatio = Mathf.Clamp01(catAI.stamina / 100f);
                }
                else if (catAI.hunger < 30f)
                {
                    nextText = "🐟 Đói!";
                    nextColor = new Color(1f, 0.60f, 0.22f);
                    barRatio = Mathf.Clamp01(catAI.hunger / 100f);
                }
                else if (catAI.happiness >= 75f)
                {
                    nextText = catAI.starLevel > 1 ? $"✨ {catAI.starLevel}★" : "✨ Vui";
                    nextColor = new Color(0.55f, 0.96f, 0.62f);
                }
                break;
        }

        bool show = !string.IsNullOrEmpty(nextText);
        if (worldCanvas != null) worldCanvas.enabled = show;
        tmpText.text = nextText;
        tmpText.color = nextColor;

        if (moodBarFill != null)
        {
            moodBarFill.fillAmount = barRatio;
            moodBarFill.color = nextColor;
        }

        if (show && nextText != lastDisplayedText)
        {
            UIAnimationHelper.PunchScale(this, transform, 1.18f, 0.22f, false);
        }
        lastDisplayedText = nextText;
    }
}
