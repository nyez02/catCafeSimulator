using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CatCafe.UI
{
    /// <summary>
    /// Sinh 9-Slice Rounded Sprite procedural (bo góc mềm mịn & dạng viên thuốc Pill) có cache sẵn,
    /// giúp toàn bộ Panel thẻ & Button uGUI mang phong cách Cozy 2026 không còn góc vuông 90 độ.
    /// </summary>
    public static class UIRoundedSpriteHelper
    {
        private static readonly Dictionary<int, Sprite> _spriteCache = new Dictionary<int, Sprite>();
        private static readonly Dictionary<int, Sprite> _styledSpriteCache = new Dictionary<int, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _spriteCache.Clear();
            _styledSpriteCache.Clear();
        }

        /// <summary>
        /// Trả về 9-Slice Sprite trắng bo tròn với bán kính góc radiusPx (dùng Image.Type.Sliced + Image.color để tô màu bất kỳ hoặc làm Mask).
        /// </summary>
        public static Sprite GetRoundedSprite(int radiusPx = 22)
        {
            radiusPx = Mathf.Clamp(radiusPx, 6, 48);
            if (_spriteCache.TryGetValue(radiusPx, out Sprite cached) && cached != null)
            {
                return cached;
            }

            int size = radiusPx * 2 + 8;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"Proc_Rounded_{radiusPx}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            float r = radiusPx - 0.5f;
            float minInner = radiusPx - 0.5f;
            float maxInner = size - radiusPx - 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x < minInner ? (minInner - x) : (x > maxInner ? (x - maxInner) : 0f);
                    float dy = y < minInner ? (minInner - y) : (y > maxInner ? (y - maxInner) : 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    // Anti-aliased 1.5px soft edge
                    float alpha = Mathf.Clamp01((r - dist + 0.75f) / 1.5f);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);

            Vector4 border = new Vector4(radiusPx, radiusPx, radiusPx, radiusPx);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sprite.name = $"RoundedSprite_{radiusPx}";
            _spriteCache[radiusPx] = sprite;
            return sprite;
        }

        /// <summary>
        /// Trả về 9-Slice Sprite bo tròn có sẵn viền sáng mảnh 2px + ánh sáng đỉnh dịu (top highlight) giúp nút và thẻ có chiều sâu tự nhiên.
        /// </summary>
        public static Sprite GetStyledRoundedSprite(int radiusPx = 22)
        {
            radiusPx = Mathf.Clamp(radiusPx, 6, 48);
            if (_styledSpriteCache.TryGetValue(radiusPx, out Sprite cached) && cached != null)
            {
                return cached;
            }

            int size = radiusPx * 2 + 12;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"Proc_StyledRounded_{radiusPx}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            float r = radiusPx - 0.5f;
            float minInner = radiusPx - 0.5f;
            float maxInner = size - radiusPx - 0.5f;

            for (int y = 0; y < size; y++)
            {
                float vNorm = y / (float)(size - 1); // 1 = top, 0 = bottom
                float topSheen = Mathf.SmoothStep(0.52f, 1.0f, vNorm) * 0.06f;
                float bottomGround = (1f - vNorm) * 0.04f;

                for (int x = 0; x < size; x++)
                {
                    float dx = x < minInner ? (minInner - x) : (x > maxInner ? (x - maxInner) : 0f);
                    float dy = y < minInner ? (minInner - y) : (y > maxInner ? (y - maxInner) : 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float sdf = dist - r; // negative inside, 0 on edge

                    float alpha = Mathf.Clamp01((-sdf + 0.75f) / 1.5f);
                    if (alpha <= 0.004f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Crisp anti-aliased 2px inner rim
                    float rimOuter = Mathf.Clamp01((-sdf - 0.35f) / 0.85f);
                    float rimInner = Mathf.Clamp01((sdf + 2.35f) / 0.90f);
                    float rimMask = Mathf.Clamp01(rimOuter * rimInner);
                    float rimBoost = rimMask * (0.10f + vNorm * 0.06f);

                    float shade = Mathf.Clamp01(0.92f + topSheen - bottomGround + rimBoost);
                    byte v = (byte)Mathf.RoundToInt(shade * 255f);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(v, v, v, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);

            Vector4 border = new Vector4(radiusPx + 2, radiusPx + 2, radiusPx + 2, radiusPx + 2);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sprite.name = $"StyledRoundedSprite_{radiusPx}";
            _styledSpriteCache[radiusPx] = sprite;
            return sprite;
        }

        public static void ApplyRounded(Image img, int radiusPx = 22)
        {
            if (img == null) return;
            img.sprite = GetStyledRoundedSprite(radiusPx);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
        }

        public static void ApplyPill(Image img)
        {
            ApplyRounded(img, 32);
        }
    }
}
