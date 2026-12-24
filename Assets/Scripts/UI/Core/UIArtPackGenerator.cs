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

            const int size = 96;
            const int radius = 20;
            Texture2D tex = CreateTex("Proc_OrnateCard", size, size);
            Color32[] px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float vNorm = y / (float)(size - 1); // 1 = top, 0 = bottom
                float topHighlight = Mathf.SmoothStep(0.55f, 1.0f, vNorm) * 0.06f;
                float bottomShade = (1f - vNorm) * 0.045f;

                for (int x = 0; x < size; x++)
                {
                    float d = RoundedBoxDistance(x, y, size, size, radius);
                    float alpha = Mathf.Clamp01((-d + 0.75f) / 1.5f);
                    if (alpha <= 0.005f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Crisp anti-aliased 2px inner bevel border + subtle top highlight & fine grain
                    float rimOuter = Mathf.Clamp01((-d - 0.35f) / 0.85f);
                    float rimInner = Mathf.Clamp01((d + 2.55f) / 0.90f);
                    float rimMask = Mathf.Clamp01(rimOuter * rimInner);
                    float grain = ((x * 17 + y * 31) % 7) * 0.004f;

                    float baseShade = 0.91f + topHighlight - bottomShade + grain;
                    float rimShade = 1.0f;
                    float shade = Mathf.Clamp01(Mathf.Lerp(baseShade, rimShade, rimMask * (0.78f + 0.22f * vNorm)));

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

            const int size = 96;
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
            float aa = 2.2f / size;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - c) / c;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - c) / c;
                    px[y * size + x] = EvaluateIconPixel(kind, nx, ny, aa);
                }
            }
        }

        private static Color EvaluateIconPixel(UIIconKind kind, float x, float y, float aa)
        {
            switch (kind)
            {
                case UIIconKind.Coffee: return EvalCoffeeIcon(x, y, aa);
                case UIIconKind.Heart: return EvalHeartIcon(x, y, aa);
                case UIIconKind.Camera: return EvalCameraIcon(x, y, aa);
                case UIIconKind.Sun: return EvalSunIcon(x, y, aa);
                case UIIconKind.Moon: return EvalMoonIcon(x, y, aa);
                default:
                    float a = EvaluateLegacyFallbackShape(kind, x, y);
                    Color warmGold = Color.Lerp(new Color(0.88f, 0.68f, 0.34f, 1f), new Color(1f, 0.94f, 0.78f, 1f), Mathf.Clamp01(y * 0.5f + 0.5f));
                    warmGold.a = Mathf.Clamp01(a);
                    return warmGold;
            }
        }

        private static float SdfBox(float px, float py, float bx, float by, float r)
        {
            float qx = Mathf.Abs(px) - bx + r;
            float qy = Mathf.Abs(py) - by + r;
            return Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                   + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        private static float SmoothCov(float sdf, float aa) => Mathf.Clamp01(0.5f - sdf / aa);

        private static Color AlphaOver(Color under, Color over)
        {
            float outA = over.a + under.a * (1f - over.a);
            if (outA <= 0.0001f) return Color.clear;
            Color res = (over * over.a + under * under.a * (1f - over.a)) / outA;
            res.a = outA;
            return res;
        }

        private static Color EvalCoffeeIcon(float x, float y, float aa)
        {
            Color col = Color.clear;
            // Saucer ellipse
            float saucerD = Mathf.Sqrt((x * x) / (0.68f * 0.68f) + ((y + 0.64f) * (y + 0.64f)) / (0.14f * 0.14f)) - 1f;
            col = AlphaOver(col, new Color(0.86f, 0.66f, 0.36f, SmoothCov(saucerD * 0.25f, aa)));

            // Handle ring on right
            float hDist = Mathf.Abs(Mathf.Sqrt((x - 0.44f) * (x - 0.44f) + (y + 0.12f) * (y + 0.12f)) - 0.22f) - 0.075f;
            float handleA = SmoothCov(hDist, aa) * (x > 0.28f ? 1f : 0f);
            col = AlphaOver(col, new Color(0.95f, 0.84f, 0.64f, handleA));

            // Cup body (warm cream ceramic with espresso top rim & gold trim)
            float cupD = SdfBox(x + 0.04f, y + 0.14f, 0.44f, 0.44f, 0.18f);
            float cupA = SmoothCov(cupD, aa);
            if (cupA > 0.001f)
            {
                float shade = Mathf.Clamp01(0.85f + (-x * 0.18f) + (y * 0.14f));
                Color ceramic = Color.Lerp(new Color(0.84f, 0.68f, 0.48f, 1f), new Color(1f, 0.96f, 0.88f, 1f), shade);
                if (y > 0.16f) ceramic = new Color(0.45f, 0.24f, 0.12f, 1f); // coffee surface
                if (Mathf.Abs(y - 0.14f) < 0.055f) ceramic = new Color(0.96f, 0.78f, 0.38f, 1f); // gold band
                ceramic.a = cupA;
                col = AlphaOver(col, ceramic);
            }

            // Two curved rising steam wisps
            for (int i = -1; i <= 1; i += 2)
            {
                float cx = -0.04f + i * 0.16f + Mathf.Sin((y - 0.38f) * 9f) * 0.05f;
                float steamD = Mathf.Sqrt((x - cx) * (x - cx) * 3.5f + (y - 0.56f) * (y - 0.56f) * 0.55f) - 0.13f;
                float sA = SmoothCov(steamD, aa * 1.4f) * (y > 0.36f && y < 0.84f ? 0.85f : 0f);
                col = AlphaOver(col, new Color(1f, 0.93f, 0.74f, sA));
            }
            return col;
        }

        private static Color EvalHeartIcon(float x, float y, float aa)
        {
            float hx = Mathf.Abs(x);
            float hy = y - 0.06f;
            float eq = hx * hx + (hy - Mathf.Sqrt(hx) * 0.58f) * (hy - Mathf.Sqrt(hx) * 0.58f) - 0.42f;
            float rimA = SmoothCov(eq - 0.04f, aa * 1.5f);
            float fillA = SmoothCov(eq + 0.03f, aa * 1.5f);
            Color col = new Color(0.98f, 0.80f, 0.44f, rimA); // warm gold outline

            float grad = Mathf.Clamp01(0.55f + y * 0.45f - x * 0.25f);
            Color rose = Color.Lerp(new Color(0.76f, 0.22f, 0.30f, 1f), new Color(0.98f, 0.50f, 0.56f, 1f), grad);
            rose.a = fillA;
            col = AlphaOver(col, rose);

            // Soft specular highlight on upper-left lobe
            float specD = Mathf.Sqrt((x + 0.26f) * (x + 0.26f) + (y - 0.26f) * (y - 0.26f)) - 0.13f;
            col = AlphaOver(col, new Color(1f, 0.96f, 0.92f, SmoothCov(specD, aa * 2f) * 0.65f * fillA));
            return col;
        }

        private static Color EvalCameraIcon(float x, float y, float aa)
        {
            Color col = Color.clear;
            // Top viewfinder hump
            float topD = SdfBox(x, y - 0.36f, 0.26f, 0.16f, 0.08f);
            col = AlphaOver(col, new Color(0.88f, 0.68f, 0.36f, SmoothCov(topD, aa)));

            // Main rounded body with warm bronze/espresso tone
            float bodyD = SdfBox(x, y + 0.06f, 0.72f, 0.46f, 0.16f);
            float bodyA = SmoothCov(bodyD, aa);
            if (bodyA > 0.001f)
            {
                Color body = Color.Lerp(new Color(0.32f, 0.21f, 0.15f, 1f), new Color(0.54f, 0.37f, 0.24f, 1f), Mathf.Clamp01(y * 0.7f + 0.6f));
                if (bodyD > -0.07f) body = new Color(0.94f, 0.76f, 0.42f, 1f); // gold bezel
                body.a = bodyA;
                col = AlphaOver(col, body);
            }

            // Lens outer gold ring + dark glass + highlight glint
            float lr = Mathf.Sqrt(x * x + (y + 0.06f) * (y + 0.06f));
            col = AlphaOver(col, new Color(0.98f, 0.84f, 0.48f, SmoothCov(lr - 0.31f, aa)));
            col = AlphaOver(col, new Color(0.14f, 0.18f, 0.24f, SmoothCov(lr - 0.22f, aa)));
            float glintD = Mathf.Sqrt((x + 0.08f) * (x + 0.08f) + (y - 0.02f) * (y - 0.02f)) - 0.065f;
            col = AlphaOver(col, new Color(1f, 0.98f, 0.90f, SmoothCov(glintD, aa) * 0.9f));

            // Flash indicator dot
            float flashD = Mathf.Sqrt((x - 0.48f) * (x - 0.48f) + (y - 0.22f) * (y - 0.22f)) - 0.06f;
            col = AlphaOver(col, new Color(1f, 0.92f, 0.62f, SmoothCov(flashD, aa)));
            return col;
        }

        private static Color EvalSunIcon(float x, float y, float aa)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float angle = Mathf.Atan2(y, x);
            float rayWave = Mathf.Cos(angle * 8f);
            float rayR = 0.56f + Mathf.Max(0f, rayWave) * 0.28f;
            float raysA = SmoothCov(r - rayR, aa * 1.4f);
            Color col = new Color(0.96f, 0.72f, 0.24f, raysA);

            float coreA = SmoothCov(r - 0.44f, aa);
            Color core = Color.Lerp(new Color(0.98f, 0.78f, 0.30f, 1f), new Color(1f, 0.97f, 0.80f, 1f), Mathf.Clamp01(1f - r * 1.8f));
            core.a = coreA;
            return AlphaOver(col, core);
        }

        private static Color EvalMoonIcon(float x, float y, float aa)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float cutR = Mathf.Sqrt((x - 0.28f) * (x - 0.28f) + (y - 0.18f) * (y - 0.18f));
            float outerA = SmoothCov(r - 0.72f, aa);
            float cutA = SmoothCov(cutR - 0.56f, aa);
            float moonA = Mathf.Clamp01(outerA * (1f - cutA));

            Color col = Color.Lerp(new Color(0.84f, 0.74f, 0.46f, 1f), new Color(1f, 0.96f, 0.80f, 1f), Mathf.Clamp01(0.55f - x * 0.4f + y * 0.3f));
            col.a = moonA;

            // Small 4-point star sparkle inside the crescent curve
            float sx = Mathf.Abs(x - 0.28f);
            float sy = Mathf.Abs(y - 0.22f);
            float starD = (sx + sy) * 0.7f - 0.12f;
            float starA = SmoothCov(starD, aa) * (Mathf.Min(sx, sy) < 0.055f ? 1f : 0.4f);
            return AlphaOver(col, new Color(1f, 0.97f, 0.84f, starA * 0.92f));
        }

        private static float EvaluateLegacyFallbackShape(UIIconKind kind, float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            switch (kind)
            {
                case UIIconKind.Coin:
                    return Mathf.Clamp01((0.76f - r) * 8f);
                case UIIconKind.Gem:
                case UIIconKind.Gacha:
                    return Mathf.Clamp01((0.78f - (Mathf.Abs(x) + Mathf.Abs(y))) * 8f);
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
                    return (r < 0.72f && r > 0.34f) ? 1f : 0f;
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
