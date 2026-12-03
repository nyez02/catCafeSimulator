using TMPro;
using UnityEngine;

public class FloatingText : MonoBehaviour
{
    public float floatSpeed = 1.2f;
    public float fadeDuration = 1.5f;
    public float popDuration = 0.22f;

    private TextMeshPro tmpText;
    private Color startColor;
    private float timer;
    private Vector3 baseScale = Vector3.one;
    private bool baseScaleCaptured = false;

    private static Camera cachedMainCamera;

    private static Camera MainCamera
    {
        get
        {
            if (cachedMainCamera == null)
            {
                cachedMainCamera = Camera.main;
            }
            return cachedMainCamera;
        }
    }

    private void Awake()
    {
        CaptureBaseScale();
    }

    private void CaptureBaseScale()
    {
        if (!baseScaleCaptured)
        {
            baseScale = transform.localScale;
            if (baseScale.sqrMagnitude < 0.0001f) baseScale = Vector3.one;
            baseScaleCaptured = true;
        }
    }

    public void Setup(string message, Color color)
    {
        CaptureBaseScale();

        tmpText = GetComponent<TextMeshPro>();
        if (tmpText == null)
        {
            tmpText = gameObject.AddComponent<TextMeshPro>();
            tmpText.fontSize = 4;
            tmpText.alignment = TextAlignmentOptions.Center;
        }

        tmpText.text = message;
        tmpText.color = color;
        startColor = color;
        timer = 0f;
        transform.localScale = baseScale * 0.55f;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        transform.position += Vector3.up * (floatSpeed * dt);

        Camera cam = MainCamera;
        if (cam != null)
        {
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }

        timer += dt;

        // Pop-in scale lúc vừa xuất hiện
        if (timer <= popDuration)
        {
            float popT = UIAnimationHelper.EaseOutBack(timer / Mathf.Max(0.01f, popDuration));
            transform.localScale = Vector3.LerpUnclamped(baseScale * 0.55f, baseScale, popT);
        }
        else
        {
            transform.localScale = baseScale;
        }

        // Mờ dần mượt từ nửa sau vòng đời
        float fadeStart = fadeDuration * 0.35f;
        float alpha = timer < fadeStart
            ? 1f
            : Mathf.Lerp(1f, 0f, (timer - fadeStart) / Mathf.Max(0.01f, fadeDuration - fadeStart));

        if (tmpText != null)
        {
            Color c = startColor;
            c.a = alpha;
            tmpText.color = c;
        }

        if (timer >= fadeDuration)
        {
            transform.localScale = baseScale;
            if (ObjectPoolManager.Instance != null)
            {
                ObjectPoolManager.Instance.ReturnFloatingText(this);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
