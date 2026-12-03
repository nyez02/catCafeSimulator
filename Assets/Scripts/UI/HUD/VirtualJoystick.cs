using CatCafe.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Virtual Joystick cho Mobile & Touchscreen.
/// Hỗ trợ kéo thả ngón tay/chuột mượt mà, tự động ẩn trên PC nếu muốn.
/// </summary>
public class VirtualJoystick : MonoSingleton<VirtualJoystick>, IDragHandler, IPointerUpHandler, IPointerDownHandler
{

    [Header("UI References")]
    [SerializeField] private RectTransform backgroundRect;
    [SerializeField] private RectTransform handleRect;

    [Header("Settings")]
    [SerializeField] private float handleRange = 70f;
    [SerializeField] private bool autoHideOnStandalone = false;

    private Vector2 inputVector = Vector2.zero;
    private Canvas parentCanvas;

    public Vector2 InputDirection => inputVector;
    public Vector2 Direction => inputVector;
    public float Horizontal => inputVector.x;
    public float Vertical => inputVector.y;
    public bool IsActive => inputVector.sqrMagnitude > 0.001f;

    protected override void OnSingletonAwake()
    {

        parentCanvas = GetComponentInParent<Canvas>();
        if (backgroundRect == null) backgroundRect = GetComponent<RectTransform>();
        if (handleRect == null && transform.childCount > 0)
        {
            handleRect = transform.GetChild(0) as RectTransform;
        }

        Image bgImg = GetComponent<Image>();
        if (bgImg != null)
        {
            bgImg.color = new Color(0.14f, 0.10f, 0.08f, 0.80f);
            CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(bgImg);
            CatCafe.UI.UIDesignTokens.ApplyBorder(gameObject, CatCafe.UI.UIDesignTokens.Border, 1.5f);
        }
        if (handleRect != null)
        {
            Image hImg = handleRect.GetComponent<Image>();
            if (hImg != null)
            {
                hImg.color = CatCafe.UI.UIDesignTokens.TextGold;
                CatCafe.UI.UIRoundedSpriteHelper.ApplyPill(hImg);
            }
        }

        // Tự động kiểm tra nếu là PC thuần thì có thể để mờ hoặc ẩn
        if (autoHideOnStandalone && Application.platform == RuntimePlatform.WindowsPlayer)
        {
            gameObject.SetActive(false);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (backgroundRect == null || handleRect == null) return;

        Camera cam = (parentCanvas != null && parentCanvas.renderMode == RenderMode.ScreenSpaceCamera) ? parentCanvas.worldCamera : null;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(backgroundRect, eventData.position, cam, out Vector2 localPoint))
        {
            // Chuẩn hóa tọa độ theo kích thước background
            Vector2 size = backgroundRect.sizeDelta;
            float radius = handleRange > 0 ? handleRange : (size.x * 0.5f);

            inputVector = Vector2.ClampMagnitude(localPoint / radius, 1f);
            handleRect.anchoredPosition = inputVector * radius;
        }
    }

    public void SetVisible(bool visible)
    {
        if (!visible)
        {
            inputVector = Vector2.zero;
            if (handleRect != null)
            {
                handleRect.anchoredPosition = Vector2.zero;
            }
        }
        gameObject.SetActive(visible);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        inputVector = Vector2.zero;
        if (handleRect != null)
        {
            handleRect.anchoredPosition = Vector2.zero;
        }
    }

    private void OnDisable()
    {
        inputVector = Vector2.zero;
        if (handleRect != null)
        {
            handleRect.anchoredPosition = Vector2.zero;
        }
    }
}
