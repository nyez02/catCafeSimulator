using CatCafe.Animation;
using UnityEngine;
using TMPro;

namespace CatCafe.OpenWorld
{
    /// <summary>
    /// Biến hình thể nhân vật chính sang phong cách 2.5D HD-2D Anime (nhân vật 2D Anime sprite đứng chạy mượt trong thế giới 3D,
    /// kiểu Cult of the Lamb / Paper Mario / Octopath Traveler):
    /// - Luôn hướng billboard mượt về Camera, tự lật trái/phải theo hướng chạy.
    /// - Hỗ trợ chế độ Remote Controlled cho NetworkPlayerController (đồng bộ 10Hz không giật).
    /// - Bổ sung bong bóng trò chuyện, biểu tượng trạng thái và biểu cảm (Emote) nổi ngay trên đầu nhân vật 2.5D.
    /// </summary>
    public class Anime2DBillboardCharacter : MonoBehaviour
    {
        [Header("2.5D Anime Sprite Settings")]
        public string spriteResourcePath = "Characters/anime_barista";
        public float spriteHeight = 1.95f;
        public float walkHopHeight = 0.14f;
        public float walkHopSpeed = 12f;

        [Header("Multiplayer Remote Mode")]
        public bool isRemoteDriven = false;

        private Transform _billboardPivot;
        private Transform _spriteQuad;
        private Material _spriteMaterial;
        private Camera _mainCam;
        private Vector3 _lastWorldPos;
        private float _facingSign = 1f;
        private float _currentScaleX = 1f;
        private float _hopPhase;
        private float _moveBlend;
        private byte _remoteMoveState; // 0 = Idle, 1 = Walk, 2 = Sprint
        private float _baseSpriteWidth = 1.4f;
        private bool _built;

        private TextMeshPro _statusBadgeText;
        private TextMeshPro _emoteText;
        private float _emoteTimer;
        private PlayerActionKind _activeAction = PlayerActionKind.None;
        private PlayerActionKind _lastTriggeredAction = PlayerActionKind.None;
        private float _actionTimer;
        private float _actionDuration = 0.65f;
        private byte _localActionSequence;
        private byte _lastSyncedRemoteSeq;

        public float CurrentFacingSign => _facingSign;
        public PlayerActionKind CurrentAction => _actionTimer > 0f ? _activeAction : PlayerActionKind.None;
        public PlayerActionKind LastTriggeredAction => _lastTriggeredAction;
        public byte ActionSequence => _localActionSequence;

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

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Anime2D_CharacterSprite";
            quad.transform.SetParent(_billboardPivot, false);
            Collider quadCol = quad.GetComponent<Collider>();
            if (quadCol != null) Destroy(quadCol);

            float aspect = tex.height > 0 ? (float)tex.width / tex.height : 1f;
            _baseSpriteWidth = spriteHeight * aspect;
            quad.transform.localScale = new Vector3(_baseSpriteWidth, spriteHeight, 1f);
            quad.transform.localPosition = new Vector3(0f, spriteHeight * 0.5f, 0f);
            _spriteQuad = quad.transform;

            Shader spriteShader = Shader.Find("CatCafe/CozyAnimeBillboard") ?? Shader.Find("Sprites/Default");
            _spriteMaterial = new Material(spriteShader) { name = "Anime2D_BaristaSprite_Mat" };
            _spriteMaterial.mainTexture = tex;
            if (_spriteMaterial.HasProperty("_BaseMap")) _spriteMaterial.SetTexture("_BaseMap", tex);
            if (_spriteMaterial.HasProperty("_BaseColor")) _spriteMaterial.SetColor("_BaseColor", Color.white);
            if (_spriteMaterial.HasProperty("_Cutoff")) _spriteMaterial.SetFloat("_Cutoff", 0.25f);
            MeshRenderer quadRenderer = quad.GetComponent<MeshRenderer>();
            quadRenderer.sharedMaterial = _spriteMaterial;
            quadRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            BuildGroundShadow();
            BuildOverheadAttachments();
        }

        private void BuildGroundShadow()
        {
            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadow.name = "Anime2D_GroundShadow";
            shadow.transform.SetParent(transform, false);
            Collider shadowCol = shadow.GetComponent<Collider>();
            if (shadowCol != null) Destroy(shadowCol);
            shadow.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.transform.localScale = new Vector3(1.05f, 0.72f, 1f);

            Texture2D radialTex = CreateSoftShadowTexture(48);
            Shader shadowShader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Material shadowMat = new Material(shadowShader) { name = "Anime2D_Shadow_Mat" };
            shadowMat.mainTexture = radialTex;
            Color sc = new Color(0.14f, 0.09f, 0.06f, 0.42f);
            shadowMat.color = sc;
            if (shadowMat.HasProperty("_BaseMap")) shadowMat.SetTexture("_BaseMap", radialTex);
            if (shadowMat.HasProperty("_BaseColor")) shadowMat.SetColor("_BaseColor", sc);
            shadowMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 1;
            MeshRenderer mr = shadow.GetComponent<MeshRenderer>();
            mr.sharedMaterial = shadowMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Texture2D CreateSoftShadowTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color32[] px = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), 1.8f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private void BuildOverheadAttachments()
        {
            if (_billboardPivot == null) return;

            GameObject statusObj = new GameObject("Anime2D_StatusBadge");
            statusObj.transform.SetParent(_billboardPivot, false);
            statusObj.transform.localPosition = new Vector3(0f, spriteHeight + 0.32f, 0f);
            _statusBadgeText = statusObj.AddComponent<TextMeshPro>();
            _statusBadgeText.fontSize = 2.2f;
            _statusBadgeText.alignment = TextAlignmentOptions.Center;
            _statusBadgeText.color = new Color(1f, 0.94f, 0.78f);
            _statusBadgeText.outlineWidth = 0.22f;
            _statusBadgeText.outlineColor = new Color(0.18f, 0.11f, 0.08f, 0.95f);
            _statusBadgeText.text = string.Empty;

            GameObject emoteObj = new GameObject("Anime2D_EmotePop");
            emoteObj.transform.SetParent(_billboardPivot, false);
            emoteObj.transform.localPosition = new Vector3(0f, spriteHeight + 0.78f, 0f);
            _emoteText = emoteObj.AddComponent<TextMeshPro>();
            _emoteText.fontSize = 2.8f;
            _emoteText.alignment = TextAlignmentOptions.Center;
            _emoteText.color = new Color(1f, 0.86f, 0.35f);
            _emoteText.outlineWidth = 0.25f;
            _emoteText.outlineColor = new Color(0.20f, 0.10f, 0.08f, 0.95f);
            _emoteText.text = string.Empty;
        }

        public void SetRemoteMotionState(sbyte facingSign, byte moveState)
        {
            isRemoteDriven = true;
            if (facingSign != 0)
            {
                _facingSign = facingSign >= 0 ? 1f : -1f;
            }
            _remoteMoveState = moveState;
        }

        public void SetRemoteActionState(PlayerActionKind action, byte sequence)
        {
            if (sequence == 0 || sequence == _lastSyncedRemoteSeq) return;
            _lastSyncedRemoteSeq = sequence;
            if (action != PlayerActionKind.None)
            {
                TriggerAction(action);
            }
        }

        public void TriggerAction(PlayerActionKind action, float duration = 0.65f)
        {
            if (action == PlayerActionKind.None) return;
            _activeAction = action;
            _lastTriggeredAction = action;
            _actionDuration = Mathf.Max(0.25f, duration);
            _actionTimer = _actionDuration;
            _localActionSequence = (byte)(_localActionSequence >= 254 ? 1 : _localActionSequence + 1);
        }

        public void SetOutfitAccent(Color tintColor)
        {
            if (_spriteMaterial == null) return;
            _spriteMaterial.color = tintColor;
            if (_spriteMaterial.HasProperty("_BaseColor"))
            {
                _spriteMaterial.SetColor("_BaseColor", tintColor);
            }
        }

        public void SetStatusLabel(string label)
        {
            if (_statusBadgeText != null)
            {
                _statusBadgeText.text = label ?? string.Empty;
            }
        }

        public void ShowEmoteOverhead(string emoteLabel, Color accentColor, float duration = 3.2f)
        {
            if (_emoteText == null || string.IsNullOrEmpty(emoteLabel)) return;
            _emoteText.text = emoteLabel;
            _emoteText.color = accentColor;
            _emoteTimer = duration;
        }

        public void ShowChatOverhead(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            CatCafe.Social.ChatBubble.ShowBubble(transform, message);
        }

        private void LateUpdate()
        {
            if (!_built || _billboardPivot == null || _spriteQuad == null) return;
            if (_mainCam == null) _mainCam = Camera.main;

            if (_mainCam != null)
            {
                _billboardPivot.rotation = _mainCam.transform.rotation;
            }

            bool moving;
            float speedMultiplier = 1f;

            if (isRemoteDriven)
            {
                moving = _remoteMoveState > 0;
                speedMultiplier = _remoteMoveState >= 2 ? 1.45f : 1f;
            }
            else
            {
                Vector3 vel = (transform.position - _lastWorldPos) / Mathf.Max(0.001f, Time.deltaTime);
                _lastWorldPos = transform.position;
                float speed = new Vector2(vel.x, vel.z).magnitude;
                moving = speed > 0.25f;
                speedMultiplier = speed > 8.5f ? 1.4f : 1f;

                if (moving && _mainCam != null)
                {
                    float rightDot = Vector3.Dot(vel.normalized, _mainCam.transform.right);
                    if (Mathf.Abs(rightDot) > 0.12f)
                    {
                        _facingSign = rightDot >= 0f ? 1f : -1f;
                    }
                }
            }

            _currentScaleX = Mathf.Lerp(_currentScaleX, _facingSign, Time.deltaTime * 14f);
            _moveBlend = Mathf.MoveTowards(_moveBlend, moving ? 1f : 0f, Time.deltaTime * 7f);

            if (moving) _hopPhase += Time.deltaTime * walkHopSpeed * speedMultiplier;
            else _hopPhase = Mathf.Lerp(_hopPhase, 0f, Time.deltaTime * 8f);

            float hopY = Mathf.Abs(Mathf.Sin(_hopPhase)) * walkHopHeight * _moveBlend;
            float breath = Mathf.Sin(Time.time * 2.4f) * 0.025f * (1f - _moveBlend);
            float squash = 1f + Mathf.Cos(_hopPhase * 2f) * 0.06f * _moveBlend;

            EvaluateActionPose(out float actionY, out float actionScaleX, out float actionScaleY, out float actionTiltZ);

            float signedScaleX = Mathf.Sign(_currentScaleX) * Mathf.Max(0.15f, Mathf.Abs(_currentScaleX)) * _baseSpriteWidth * actionScaleX;
            _spriteQuad.localScale = new Vector3(signedScaleX, spriteHeight * (squash + breath) * actionScaleY, 1f);
            _spriteQuad.localPosition = new Vector3(0f, spriteHeight * 0.5f + hopY + actionY, 0f);
            _spriteQuad.localRotation = Quaternion.Euler(0f, 0f, actionTiltZ * Mathf.Sign(_currentScaleX));

            UpdateEmoteTimer();
        }

        private void EvaluateActionPose(out float offsetY, out float scaleXMult, out float scaleYMult, out float tiltZDeg)
        {
            offsetY = 0f;
            scaleXMult = 1f;
            scaleYMult = 1f;
            tiltZDeg = 0f;

            if (_actionTimer <= 0f || _activeAction == PlayerActionKind.None)
            {
                _activeAction = PlayerActionKind.None;
                return;
            }

            _actionTimer = Mathf.Max(0f, _actionTimer - Time.deltaTime);
            float p = 1f - (_actionTimer / Mathf.Max(0.01f, _actionDuration));
            float arch = Mathf.Sin(p * Mathf.PI);

            switch (_activeAction)
            {
                case PlayerActionKind.Serve:
                    offsetY = arch * 0.12f;
                    scaleYMult = 1f + arch * 0.08f;
                    tiltZDeg = -arch * 9f;
                    break;
                case PlayerActionKind.Pet:
                    offsetY = -arch * 0.09f;
                    scaleYMult = 1f - arch * 0.10f;
                    tiltZDeg = Mathf.Sin(p * Mathf.PI * 3f) * 7f;
                    break;
                case PlayerActionKind.Forage:
                    offsetY = -arch * 0.14f;
                    scaleYMult = 1f - arch * 0.14f;
                    tiltZDeg = -arch * 12f;
                    break;
                case PlayerActionKind.Emote:
                    offsetY = arch * 0.22f;
                    scaleXMult = 1f + arch * 0.06f;
                    tiltZDeg = Mathf.Sin(p * Mathf.PI * 2f) * 10f;
                    break;
            }
        }

        private void UpdateEmoteTimer()
        {
            if (_emoteTimer <= 0f || _emoteText == null) return;
            _emoteTimer -= Time.deltaTime;
            float bob = Mathf.Sin(Time.time * 6f) * 0.08f;
            _emoteText.transform.localPosition = new Vector3(0f, spriteHeight + 0.78f + bob, 0f);
            if (_emoteTimer <= 0f)
            {
                _emoteText.text = string.Empty;
            }
        }
    }
}
