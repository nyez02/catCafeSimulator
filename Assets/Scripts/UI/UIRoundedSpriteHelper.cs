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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => _spriteCache.Clear();

        /// <summary>
        /// Trả về 9-Slice Sprite trắng bo tròn với bán kính góc radiusPx (dùng Image.Type.Sliced + Image.color để tô màu bất kỳ).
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

        public static void ApplyRounded(Image img, int radiusPx = 22)
        {
            if (img == null) return;
            img.sprite = GetRoundedSprite(radiusPx);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
        }

        public static void ApplyPill(Image img)
        {
            ApplyRounded(img, 32);
        }
    }
}
