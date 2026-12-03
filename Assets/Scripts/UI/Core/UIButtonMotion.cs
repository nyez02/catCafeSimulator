using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Gắn vào các Button uGUI để có hiệu ứng hover, press và focus mượt bằng unscaled time.
/// Tách riêng thành file độc lập để tuân thủ quy tắc 1 MonoBehaviour / file của Unity.
/// </summary>
[DisallowMultipleComponent]
public class UIButtonMotion : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    [SerializeField] private float hoverScale = 1.04f;
    [SerializeField] private float pressedScale = 0.94f;
    [SerializeField] private float transitionSpeed = 16f;
    [SerializeField] private bool playClickSound = true;

    private Vector3 baseScale = Vector3.one;
    private bool baseCaptured = false;
    private bool isHovered = false;
    private bool isPressed = false;
    private bool isSelected = false;
    private Selectable selectable;
    private Coroutine animRoutine;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
        CaptureBaseScale();
    }

    private void CaptureBaseScale()
    {
        if (!baseCaptured)
        {
            baseScale = transform.localScale;
            if (baseScale.sqrMagnitude < 0.0001f) baseScale = Vector3.one;
            baseCaptured = true;
        }
    }

    private void OnEnable()
    {
        CaptureBaseScale();
        isHovered = false;
        isPressed = false;
        isSelected = false;
        transform.localScale = baseScale;
    }

    private void OnDisable()
    {
        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
            animRoutine = null;
        }
        isHovered = false;
        isPressed = false;
        isSelected = false;
        transform.localScale = baseScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        DriveTargetScale();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
        DriveTargetScale();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
        DriveTargetScale();
        if (playClickSound && (selectable == null || selectable.IsInteractable()))
        {
            CatCafe.Audio.AudioManager.Instance?.PlayClick();
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        DriveTargetScale();
    }

    public void OnSelect(BaseEventData eventData)
    {
        isSelected = true;
        DriveTargetScale();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
        DriveTargetScale();
    }

    private void DriveTargetScale()
    {
        if (!gameObject.activeInHierarchy) return;
        if (animRoutine != null) StopCoroutine(animRoutine);
        animRoutine = StartCoroutine(AnimateToTargetScale());
    }

    private Vector3 GetTargetScale()
    {
        if (selectable != null && !selectable.IsInteractable()) return baseScale;
        if (isPressed) return baseScale * pressedScale;
        if (isHovered || isSelected) return baseScale * hoverScale;
        return baseScale;
    }

    private IEnumerator AnimateToTargetScale()
    {
        Vector3 target = GetTargetScale();
        while ((transform.localScale - target).sqrMagnitude > 0.00001f)
        {
            target = GetTargetScale();
            transform.localScale = Vector3.Lerp(transform.localScale, target, Mathf.Clamp01(Time.unscaledDeltaTime * transitionSpeed));
            yield return null;
        }
        transform.localScale = target;
        animRoutine = null;
    }
}
