using UnityEngine;

namespace CatCafe.OpenWorld
{
    /// <summary>
    /// Biến hình thể nhân vật chính sang phong cách 2.5D HD-2D Anime (nhân vật 2D Anime sprite đứng chạy mượt trong thế giới 3D,
    /// kiểu Cult of the Lamb / Paper Mario / Octopath Traveler):
    /// - Luôn hướng billboard mượt về Camera, tự lật trái/phải theo hướng chạy.
    /// - Chuyển động mềm mại: thở nhẹ khi đứng yên, nhún bước + squash-and-stretch khi chạy/dừng, bóng tròn mềm dưới chân.
    /// </summary>
    public class Anime2DBillboardCharacter : MonoBehaviour
    {
        [Header("2.5D Anime Sprite Settings")]
        public string spriteResourcePath = "Characters/anime_barista";
        public float spriteHeight = 1.95f;
        public float walkHopHeight = 0.14f;
        public float walkHopSpeed = 12f;

        private Transform _billboardPivot;
        private Transform _spriteQuad;
        private Camera _mainCam;
        private Vector3 _lastWorldPos;
        private float _facingSign = 1f;
        private float _currentScaleX = 1f;
        private float _hopPhase;
        private float _moveBlend;
        private bool _built;

        private void Start()
        {
            BuildBillboardRig();
            _lastWorldPos = transform.position;
        }

        public void BuildBillboardRig()
        {
            if (_built) return;
            Texture2D tex = Resources.Load<Texture2D>(spriteResourcePath);
            if (tex == null) return;

            _built = true;

            // Ẩn các mesh 3D cũ của nhân vật để hiển thị hoàn toàn nhân vật 2D Anime sắc nét
            Renderer[] legacyRenderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < legacyRenderers.Length; i++)
            {
                if (legacyRenderers[i] != null && !(legacyRenderers[i] is ParticleSystemRenderer) && !(legacyRenderers[i] is TrailRenderer))
                {
                    legacyRenderers[i].enabled = false;
                }
            }

            _billboardPivot = new GameObject("Anime2D_BillboardPivot").transform;
            _billboardPivot.SetParent(transform, false);
            _billboardPivot.localPosition = Vector3.zero;

            // Quad dựng đứng chứa sprite 2D Anime (cắt nền trong suốt Alpha Clip / Transparent)
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Anime2D_CharacterSprite";
            quad.transform.SetParent(_billboardPivot, false);
            Destroy(quad.GetComponent<Collider>());

            float aspect = tex.height > 0 ? (float)tex.width / tex.height : 1f;
            float width = spriteHeight * aspect;
            quad.transform.localScale = new Vector3(width, spriteHeight, 1f);
            quad.transform.localPosition = new Vector3(0f, spriteHeight * 0.5f, 0f);
            _spriteQuad = quad.transform;

            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            Material mat = new Material(sh) { name = "Anime2D_BaristaSprite_Mat" };
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.35f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            quad.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // Bóng tròn mềm dưới chân giúp nhân vật 2D bám chắc mặt sàn 3D
            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shadow.name = "Anime2D_GroundShadow";
            shadow.transform.SetParent(transform, false);
            Destroy(shadow.GetComponent<Collider>());
            shadow.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            shadow.transform.localScale = new Vector3(0.88f, 0.005f, 0.88f);
            Material shadowMat = new Material(sh) { name = "Anime2D_Shadow_Mat" };
            Color sc = new Color(0.08f, 0.05f, 0.03f, 0.34f);
            shadowMat.color = sc;
            if (shadowMat.HasProperty("_BaseColor")) shadowMat.SetColor("_BaseColor", sc);
            if (shadowMat.HasProperty("_Surface")) shadowMat.SetFloat("_Surface", 1f);
            shadowMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            shadowMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            shadowMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 1;
            shadow.GetComponent<MeshRenderer>().sharedMaterial = shadowMat;
        }

        private void LateUpdate()
        {
            if (!_built || _billboardPivot == null || _spriteQuad == null) return;
            if (_mainCam == null) _mainCam = Camera.main;

            // 1. Billboard mượt hướng thẳng về Camera
            if (_mainCam != null)
            {
                _billboardPivot.rotation = _mainCam.transform.rotation;
            }

            // 2. Đo vận tốc thực tế để lật trái/phải & tạo nhịp nhún 2.5D mềm mại
            Vector3 vel = (transform.position - _lastWorldPos) / Mathf.Max(0.001f, Time.deltaTime);
            _lastWorldPos = transform.position;
            float speed = new Vector2(vel.x, vel.z).magnitude;
            bool moving = speed > 0.25f;

            if (moving && _mainCam != null)
            {
                float rightDot = Vector3.Dot(vel.normalized, _mainCam.transform.right);
                if (Mathf.Abs(rightDot) > 0.12f)
                {
                    _facingSign = rightDot >= 0f ? 1f : -1f;
                }
            }

            // Lật ngang mượt kiểu Paper Mario (scaleX lerp)
            _currentScaleX = Mathf.Lerp(_currentScaleX, _facingSign, Time.deltaTime * 14f);
            _moveBlend = Mathf.MoveTowards(_moveBlend, moving ? 1f : 0f, Time.deltaTime * 7f);

            if (moving) _hopPhase += Time.deltaTime * walkHopSpeed;
            else _hopPhase = Mathf.Lerp(_hopPhase, 0f, Time.deltaTime * 8f);

            float hopY = Mathf.Abs(Mathf.Sin(_hopPhase)) * walkHopHeight * _moveBlend;
            float breath = Mathf.Sin(Time.time * 2.4f) * 0.025f * (1f - _moveBlend);
            float squash = 1f + Mathf.Cos(_hopPhase * 2f) * 0.06f * _moveBlend;

            Vector3 baseScale = _spriteQuad.localScale;
            float absW = Mathf.Abs(baseScale.x);
            _spriteQuad.localScale = new Vector3(Mathf.Sign(_currentScaleX) * Mathf.Max(0.15f, Mathf.Abs(_currentScaleX)) * absW, spriteHeight * (squash + breath), 1f);
            _spriteQuad.localPosition = new Vector3(0f, spriteHeight * 0.5f + hopY, 0f);
        }
    }
}
