using UnityEngine;

namespace CatCafe.MainMenu
{
    /// <summary>
    /// Điều khiển chuyển động sống động nhẹ nhàng cho sân khấu 3D MainMenu:
    /// - Camera thở/lắc nhẹ (cozy drift) nhìn vào góc quán nắng ấm.
    /// - 2-3 chú mèo cuộn tròn thở nhịp nhàng và vẫy đuôi mềm mại.
    /// </summary>
    public class MainMenuDioramaAnimator : MonoBehaviour
    {
        public Transform cameraRig;
        public Transform[] dioramaCats;
        public Transform[] dioramaTails;

        [Header("Cozy Motion Settings")]
        public float cameraSwayAmplitude = 0.28f;
        public float cameraSwaySpeed = 0.35f;
        public float breathSpeed = 1.6f;
        public float tailWagSpeed = 2.4f;

        private Vector3 _camBasePos;
        private Vector3 _camLookTarget = new Vector3(0f, 1.05f, 0.5f);
        private Vector3[] _catBaseScales;
        private Quaternion[] _tailBaseRots;
        private bool _initialized;

        private void Start()
        {
            CacheRestTransforms();
        }

        private void CacheRestTransforms()
        {
            if (_initialized) return;
            if (cameraRig == null && Camera.main != null) cameraRig = Camera.main.transform;
            if (cameraRig != null) _camBasePos = cameraRig.position;

            if (dioramaCats != null)
            {
                _catBaseScales = new Vector3[dioramaCats.Length];
                for (int i = 0; i < dioramaCats.Length; i++)
                {
                    _catBaseScales[i] = dioramaCats[i] != null ? dioramaCats[i].localScale : Vector3.one;
                }
            }

            if (dioramaTails != null)
            {
                _tailBaseRots = new Quaternion[dioramaTails.Length];
                for (int i = 0; i < dioramaTails.Length; i++)
                {
                    _tailBaseRots[i] = dioramaTails[i] != null ? dioramaTails[i].localRotation : Quaternion.identity;
                }
            }
            _initialized = true;
        }

        private void Update()
        {
            if (!_initialized) CacheRestTransforms();
            float t = Time.unscaledTime;

            // 1. Subtle cozy camera drift looking at the sunlit cafe corner
            if (cameraRig != null)
            {
                float sx = Mathf.Sin(t * cameraSwaySpeed) * cameraSwayAmplitude;
                float sy = Mathf.Sin(t * cameraSwaySpeed * 0.7f) * (cameraSwayAmplitude * 0.25f);
                cameraRig.position = _camBasePos + new Vector3(sx, sy, 0f);
                cameraRig.LookAt(_camLookTarget);
            }

            // 2. Soft breathing on sleeping/curled cats
            if (dioramaCats != null && _catBaseScales != null)
            {
                for (int i = 0; i < dioramaCats.Length; i++)
                {
                    Transform cat = dioramaCats[i];
                    if (cat == null) continue;
                    float phase = t * breathSpeed + i * 1.4f;
                    float breath = 1f + Mathf.Sin(phase) * 0.035f;
                    float invSqrt = 1f / Mathf.Sqrt(Mathf.Max(0.25f, breath));
                    Vector3 b = _catBaseScales[i];
                    cat.localScale = new Vector3(b.x * invSqrt, b.y * breath, b.z * invSqrt);
                }
            }

            // 3. Gentle relaxed tail wag
            if (dioramaTails != null && _tailBaseRots != null)
            {
                for (int i = 0; i < dioramaTails.Length; i++)
                {
                    Transform tail = dioramaTails[i];
                    if (tail == null) continue;
                    float wag = Mathf.Sin(t * tailWagSpeed + i * 1.9f) * 24f;
                    tail.localRotation = _tailBaseRots[i] * Quaternion.Euler(0f, wag, wag * 0.25f);
                }
            }
        }
    }
}
