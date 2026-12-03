using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Nút Chạy Nước Rút (Sprint Button) cho Mobile / Touchscreen.
/// Phản hồi scale & màu mượt bằng unscaledDeltaTime.
/// </summary>
public class SprintButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private UnityEngine.UI.Image buttonImage;
    private readonly Color normalColor = new Color(0.95f, 0.55f, 0.2f, 0.88f);
    private readonly Color pressedColor = new Color(1f, 0.82f, 0.2f, 1f);

    private Vector3 baseScale = Vector3.one;
    private bool isPressed = false;

    private void Awake()
    {
        baseScale = transform.localScale;
        if (baseScale.sqrMagnitude < 0.0001f) baseScale = Vector3.one;

        buttonImage = GetComponent<UnityEngine.UI.Image>();
        if (buttonImage != null)
        {
            buttonImage.color = normalColor;
        }
    }

    private void Update()
    {
        float dt = Mathf.Clamp01(Time.unscaledDeltaTime * 18f);
        Vector3 targetScale = isPressed ? baseScale * 0.90f : baseScale;
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, dt);

        if (buttonImage != null)
        {
            Color targetColor = isPressed ? pressedColor : normalColor;
            buttonImage.color = Color.Lerp(buttonImage.color, targetColor, dt);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
        PlayerMove.isMobileSprintHeld = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        PlayerMove.isMobileSprintHeld = false;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isPressed = false;
        PlayerMove.isMobileSprintHeld = false;
    }

    private void OnDisable()
    {
        isPressed = false;
        PlayerMove.isMobileSprintHeld = false;
        transform.localScale = baseScale;
        if (buttonImage != null) buttonImage.color = normalColor;
    }
}
