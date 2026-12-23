using System.Collections.Generic;
using Coffee.UIEffects;
using UnityEngine;
using UnityEngine.UI;

namespace CatCafe.UI
{
    public enum UIIconKind
    {
        Map,
        Gacha,
        Sanctuary,
        Friends,
        Settings,
        Help,
        Coffee,
        Heart,
        Camera,
        Coin,
        Gem,
        Ticket,
        Sun,
        Moon
    }

    /// <summary>
    /// Bộ sinh đồ họa UI thủ công (Art Pack) chuẩn Cozy Open-World 2026:
    /// - Tạo Sprite 9-Slice khung thẻ có vân giấy ấm & viền chỉ vàng Á Đông + góc chạm khắc.
    /// - Tạo bộ Icon hình học sắc nét (thay thế hoàn toàn ký tự Unicode dễ lỗi □) và vòng Minimap 24 giờ.
    /// - Tích hợp nhẹ Coffee.UIEffects.UIEffect cho các điểm nhấn cao cấp.
    /// </summary>
    public static class UIArtPackGenerator
    {
        private static Sprite _ornateCardSprite;
        private static Sprite _minimapRingSprite;
        private static readonly Dictionary<UIIconKind, Sprite> _iconCache = new Dictionary<UIIconKind, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _ornateCardSprite = null;
            _minimapRingSprite = null;
            _iconCache.Clear();
        }

        public static Sprite GetOrnateCardSprite()
        {
            if (_ornateCardSprite != null) return _ornateCardSprite;

            const int size = 72;
            const int radius = 18;
            Texture2D tex = CreateTex("Proc_OrnateCard", size, size);
            Color32[] px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = RoundedBoxDistance(x, y, size, size, radius);
                    float alpha = Mathf.Clamp01(1.2f - d);
                    if (alpha <= 0.01f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Subtle paper grain + subtle inner gold rim
                    float grain = ((x * 17 + y * 31) % 7) * 0.008f;
                    bool innerRim = d > -3.2f && d < -1.1f;
                    float shade = innerRim ? 1.0f : Mathf.Clamp01(0.92f + grain);
                    byte v = (byte)Mathf.RoundToInt(shade * 255f);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    px[y * size + x] = new Color32(v, v, v, a);
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            Vector4 border = new Vector4(radius + 4, radius + 4, radius + 4, radius + 4);
            _ornateCardSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            _ornateCardSprite.name = "OrnateCard_9Slice";
            return _ornateCardSprite;
        }

        public static Sprite GetMinimapRingSprite()
        {
            if (_minimapRingSprite != null) return _minimapRingSprite;

            const int size = 128;
            Texture2D tex = CreateTex("Proc_MinimapRing", size, size);
            Color32[] px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            float outerR = c - 1f;
            float innerR = c - 7.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > outerR + 1f || r < innerR - 1f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float edgeOuter = Mathf.Clamp01(outerR + 0.8f - r);
                    float edgeInner = Mathf.Clamp01(r - (innerR - 0.8f));
                    float a = Mathf.Min(edgeOuter, edgeInner);

                    // 12 compass notches along ring
                    float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    float mod30 = Mathf.Abs(((angle + 360f) % 30f) - 15f);
                    bool tick = mod30 > 13.4f && r > innerR + 1.2f && r < outerR - 1.2f;
                    Color col = tick ? new Color(1f, 0.92f, 0.62f, a) : new Color(0.88f, 0.72f, 0.44f, a);
                    px[y * size + x] = col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            _minimapRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _minimapRingSprite.name = "MinimapRing_Ornament";
            return _minimapRingSprite;
        }

        public static Sprite GetIcon(UIIconKind kind)
        {
            if (_iconCache.TryGetValue(kind, out Sprite cached) && cached != null)
            {
                return cached;
            }

            if (TryGetAtlasIconRect(kind, out int row, out int col))
            {
                Texture2D atlasTex = Resources.Load<Texture2D>("UI/Icons/ui_icons_atlas");
                if (atlasTex != null)
                {
                    const int cell = 170;
                    float y = Mathf.Max(0f, atlasTex.height - (row + 1) * cell);
                    Sprite loadedSp = Sprite.Create(atlasTex, new Rect(col * cell, y, cell, cell), new Vector2(0.5f, 0.5f), 100f);
                    loadedSp.name = $"Icon_{kind}";
                    _iconCache[kind] = loadedSp;
                    return loadedSp;
                }
            }

            const int size = 48;
            Texture2D tex = CreateTex($"Proc_Icon_{kind}", size, size);
            Color32[] px = new Color32[size * size];
            DrawIconPixels(kind, px, size);
            tex.SetPixels32(px);
            tex.Apply(false, false);

            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sp.name = $"Icon_{kind}";
            _iconCache[kind] = sp;
            return sp;
        }

        public static void ApplyOrnateCard(Image img)
        {
            if (img == null) return;
            img.sprite = GetOrnateCardSprite();
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
        }

        public static void ApplyElevatedGlow(GameObject target, Color glowColor, float edgeWidth = 0.28f)
        {
            if (target == null || !Application.isPlaying) return;
            UIEffect effect = target.GetComponent<UIEffect>() ?? target.AddComponent<UIEffect>();
            effect.shadowMode = ShadowMode.Shadow;
            effect.shadowFade = 0.35f;
            effect.edgeMode = EdgeMode.Plain;
            effect.edgeColor = glowColor;
            effect.edgeWidth = edgeWidth;
        }

        private static Texture2D CreateTex(string name, int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
        }

        private static float RoundedBoxDistance(int x, int y, int w, int h, int radius)
        {
            float minInner = radius - 0.5f;
            float maxInnerX = w - radius - 0.5f;
            float maxInnerY = h - radius - 0.5f;
            float dx = x < minInner ? (minInner - x) : (x > maxInnerX ? (x - maxInnerX) : 0f);
            float dy = y < minInner ? (minInner - y) : (y > maxInnerY ? (y - maxInnerY) : 0f);
            return Mathf.Sqrt(dx * dx + dy * dy) - (radius - 0.5f);
        }

        private static void DrawIconPixels(UIIconKind kind, Color32[] px, int size)
        {
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - c) / c;
                    float ny = (y - c) / c;
                    float alpha = EvaluateIconShape(kind, nx, ny);
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
        }

        private static float EvaluateIconShape(UIIconKind kind, float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            switch (kind)
            {
                case UIIconKind.Coin:
                case UIIconKind.Sun:
                    return Mathf.Clamp01((0.76f - r) * 8f);
                case UIIconKind.Moon:
                    float outer = Mathf.Clamp01((0.74f - r) * 8f);
                    float cut = Mathf.Clamp01((0.58f - Mathf.Sqrt((x - 0.30f) * (x - 0.30f) + (y - 0.20f) * (y - 0.20f))) * 8f);
                    return Mathf.Clamp01(outer - cut);
                case UIIconKind.Gem:
                case UIIconKind.Gacha:
                    float diamond = Mathf.Abs(x) + Mathf.Abs(y);
                    return Mathf.Clamp01((0.78f - diamond) * 8f);
                case UIIconKind.Map:
                    bool fold = Mathf.Abs(x) < 0.72f && Mathf.Abs(y) < 0.56f;
                    bool pin = Mathf.Sqrt(x * x + (y - 0.12f) * (y - 0.12f)) < 0.22f;
                    return fold ? (pin ? 0.35f : 1f) : 0f;
                case UIIconKind.Sanctuary:
                    float roof = (y > 0.05f && y < 0.72f && Mathf.Abs(x) < (0.76f - y) * 1.15f) ? 1f : 0f;
                    float body = (y >= -0.68f && y <= 0.10f && Mathf.Abs(x) < 0.54f) ? 1f : 0f;
                    return Mathf.Max(roof, body);
                case UIIconKind.Friends:
                    float h1 = Mathf.Clamp01((0.26f - Mathf.Sqrt((x + 0.28f) * (x + 0.28f) + (y - 0.22f) * (y - 0.22f))) * 8f);
                    float h2 = Mathf.Clamp01((0.24f - Mathf.Sqrt((x - 0.28f) * (x - 0.28f) + (y - 0.20f) * (y - 0.20f))) * 8f);
                    float s1 = (y < -0.05f && y > -0.65f && Mathf.Abs(x + 0.26f) < 0.30f) ? 1f : 0f;
                    float s2 = (y < -0.05f && y > -0.65f && Mathf.Abs(x - 0.26f) < 0.28f) ? 1f : 0f;
                    return Mathf.Max(Mathf.Max(h1, h2), Mathf.Max(s1, s2));
                case UIIconKind.Settings:
                    float ring = (r < 0.72f && r > 0.34f) ? 1f : 0f;
                    return ring;
                case UIIconKind.Heart:
                    float hx = Mathf.Abs(x);
                    float hy = y - 0.1f;
                    float eq = (hx * hx + (hy - Mathf.Sqrt(hx) * 0.55f) * (hy - Mathf.Sqrt(hx) * 0.55f));
                    return Mathf.Clamp01((0.46f - eq) * 6f);
                case UIIconKind.Coffee:
                    bool cup = Mathf.Abs(x) < 0.48f && y < 0.22f && y > -0.62f;
                    bool handle = Mathf.Sqrt((x - 0.52f) * (x - 0.52f) + (y + 0.16f) * (y + 0.16f)) < 0.22f;
                    return (cup || handle) ? 1f : 0f;
                case UIIconKind.Camera:
                    bool camBody = Mathf.Abs(x) < 0.72f && Mathf.Abs(y + 0.05f) < 0.46f;
                    bool lens = r < 0.22f;
                    return camBody ? (lens ? 0.35f : 1f) : 0f;
                case UIIconKind.Ticket:
                    bool rect = Mathf.Abs(x) < 0.76f && Mathf.Abs(y) < 0.44f;
                    bool notch = Mathf.Sqrt((Mathf.Abs(x) - 0.76f) * (Mathf.Abs(x) - 0.76f) + y * y) < 0.18f;
                    return (rect && !notch) ? 1f : 0f;
                default:
                    return Mathf.Clamp01((0.68f - r) * 8f);
            }
        }

        private static bool TryGetAtlasIconRect(UIIconKind kind, out int row, out int col)
        {
            switch (kind)
            {
                case UIIconKind.Coin: row = 0; col = 0; return true;
                case UIIconKind.Gem: row = 0; col = 1; return true;
                case UIIconKind.Ticket: row = 0; col = 2; return true;
                case UIIconKind.Map: row = 1; col = 0; return true;
                case UIIconKind.Sanctuary: row = 1; col = 1; return true;
                case UIIconKind.Gacha: row = 1; col = 2; return true;
                case UIIconKind.Friends: row = 2; col = 0; return true;
                case UIIconKind.Settings: row = 2; col = 1; return true;
                case UIIconKind.Help: row = 2; col = 2; return true;
                default: row = 0; col = 0; return false;
            }
        }
    }
}
