using UnityEngine;

namespace CatCafe.VFX
{
    /// <summary>
    /// Tự động viền sáng / highlight mềm (chuẩn URP 17.6, zero-GC MaterialPropertyBlock)
    /// khi người chơi tiến lại gần (<= proximityRadius) hoặc di chuột lên Bàn khách, Quầy bar, Bát thức ăn, Mèo.
    /// </summary>
    public class InteractableHighlighter : MonoBehaviour
    {
        public float proximityRadius = 3.2f;
        public Color highlightColor = new Color(1.15f, 0.82f, 0.35f, 1f);
        public float fadeSpeed = 8f;

        private static readonly int PropHighlightIntensity = Shader.PropertyToID("_HighlightIntensity");
        private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int PropOutlineColor = Shader.PropertyToID("_OutlineColor");

        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;
        private float _currentIntensity;
        private bool _isHovered;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _mpb = new MaterialPropertyBlock();
        }

        private void OnMouseEnter()
        {
            if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                return;
            _isHovered = true;
        }

        private void OnMouseExit() => _isHovered = false;

        private void OnDisable()
        {
            _isHovered = false;
            if (_currentIntensity > 0f)
            {
                _currentIntensity = 0f;
                ApplyHighlight(0f);
            }
        }

        private void Update()
        {
            if (_renderers == null || _renderers.Length == 0) return;

            bool nearPlayer = false;
            if (PlayerMove.Instance != null)
            {
                Vector3 delta = PlayerMove.Instance.transform.position - transform.position;
                delta.y = 0f;
                nearPlayer = delta.sqrMagnitude <= proximityRadius * proximityRadius;
            }

            float target = (_isHovered || nearPlayer) ? 1.0f : 0f;
            if (Mathf.Approximately(_currentIntensity, target)) return;

            _currentIntensity = Mathf.MoveTowards(_currentIntensity, target, Time.deltaTime * fadeSpeed);
            ApplyHighlight(_currentIntensity);
        }

        private void ApplyHighlight(float intensity)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null || r is ParticleSystemRenderer || r is TrailRenderer || r is SpriteRenderer) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetFloat(PropHighlightIntensity, intensity);
                _mpb.SetColor(PropOutlineColor, highlightColor);
                _mpb.SetColor(PropEmissionColor, highlightColor * (intensity * 0.22f));
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
