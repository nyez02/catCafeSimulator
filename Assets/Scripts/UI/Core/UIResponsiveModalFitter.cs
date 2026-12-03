using UnityEngine;

namespace CatCafe.UI
{
    /// <summary>
    /// Tự động co giãn kích thước Modal theo kích thước Canvas thực tế (Desktop 1280x720 hay Mobile dọc 390x844),
    /// đảm bảo hộp thoại không bao giờ bị tràn hoặc cắt mép trái/phải.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UIResponsiveModalFitter : MonoBehaviour
    {
        public Vector2 desiredSize = new Vector2(820f, 620f);
        public float horizontalMargin = 24f;
        public float verticalMargin = 36f;

        private RectTransform _rectTransform;
        private RectTransform _canvasRect;
        private Vector2 _lastAppliedCanvasSize;
        private int _lastScreenW;
        private int _lastScreenH;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        private void OnEnable()
        {
            ApplyFit();
        }

        private void Update()
        {
            if (Screen.width != _lastScreenW || Screen.height != _lastScreenH)
            {
                _lastScreenW = Screen.width;
                _lastScreenH = Screen.height;
                _lastAppliedCanvasSize = Vector2.zero;
                ApplyFit();
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            ApplyFit();
        }

        public void Configure(Vector2 targetSize)
        {
            desiredSize = targetSize;
            _lastAppliedCanvasSize = Vector2.zero;
            ApplyFit();
        }

        public void ApplyFit()
        {
            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
            if (_canvasRect == null)
            {
                Canvas canvas = GetComponentInParent<Canvas>();
                if (canvas != null) _canvasRect = canvas.GetComponent<RectTransform>();
            }
            if (_rectTransform == null || _canvasRect == null) return;

            Vector2 canvasSize = _canvasRect.rect.size;
            if (canvasSize.x <= 1f || canvasSize.y <= 1f) return;
            if (Vector2.Distance(canvasSize, _lastAppliedCanvasSize) < 0.5f && _rectTransform.sizeDelta.x > 0f) return;

            _lastAppliedCanvasSize = canvasSize;
            float maxW = Mathf.Max(280f, canvasSize.x - horizontalMargin);
            float maxH = Mathf.Max(320f, canvasSize.y - verticalMargin);
            _rectTransform.sizeDelta = new Vector2(
                Mathf.Min(desiredSize.x, maxW),
                Mathf.Min(desiredSize.y, maxH));
        }
    }
}
