using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatCafe.UI
{
    [Serializable]
    public class DesignTokenData
    {
        public string themeName = "Cozy Espresso Signature";
        public string backdrop = "#110B08BA";
        public string surface = "#1E1510F5";
        public string surfaceElevated = "#291D16FA";
        public string surfaceCard = "#33241CF5";
        public string surfaceInput = "#150E0AFF";
        public string primary = "#E68A39FF";
        public string primaryHover = "#F29F4BFF";
        public string secondary = "#3E8E68FF";
        public string accent = "#FFD966FF";
        public string accentPurple = "#9B72CFFF";
        public string success = "#3E8E68FF";
        public string warning = "#E6A139FF";
        public string danger = "#C94A3DFF";
        public string neutral = "#4A372BFF";
        public string textPrimary = "#FFF7EEFF";
        public string textSecondary = "#D8C3AEFF";
        public string textGold = "#FFD966FF";
        public string border = "#D9A76066";
        public float fontSizeTitle = 26f;
        public float fontSizeHeading = 18f;
        public float fontSizeBody = 15f;
        public float fontSizeCaption = 12f;
        public float spacingSm = 8f;
        public float spacingMd = 16f;
        public float spacingLg = 24f;
    }

    /// <summary>
    /// Kiến trúc 3 tầng Design Tokens (Primitive -> Semantic -> Component) nạp từ Resources/UI/design-tokens.json.
    /// Nguồn chân lý duy nhất cho màu sắc Cozy Espresso Signature, 4 bậc cỡ chữ, spacing bội số 8px và bảng layer Canvas.
    /// </summary>
    public static class UIDesignTokens
    {
        // Bảng sortingOrder chuẩn thống nhất toàn game (scenario-unity-ui)
        public const int LayerHud = 0;
        public const int LayerWorldBubble = 5;
        public const int LayerMenu = 10;
        public const int LayerModal = 20;
        public const int LayerToast = 900;
        public const int LayerLoading = 998;

        private static DesignTokenData cached;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => cached = null;

        public static DesignTokenData Data
        {
            get
            {
                if (cached == null) Reload();
                return cached;
            }
        }

        public static void Reload()
        {
            TextAsset asset = Resources.Load<TextAsset>(CatCafe.Core.GameConstants.ResourcesPaths.DesignTokens);
            if (asset != null && !string.IsNullOrWhiteSpace(asset.text))
            {
                try
                {
                    cached = JsonUtility.FromJson<DesignTokenData>(asset.text);
                }
                catch { cached = null; }
            }
            if (cached == null) cached = new DesignTokenData();
        }

        public static Color Parse(string hex, Color fallback)
        {
            if (!string.IsNullOrWhiteSpace(hex) && ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return fallback;
        }

        // Semantic Palette — Cozy Espresso Signature
        public static Color Backdrop => Parse(Data.backdrop, new Color(0.07f, 0.04f, 0.03f, 0.73f));
        public static Color Surface => Parse(Data.surface, new Color(0.12f, 0.08f, 0.06f, 0.96f));
        public static Color SurfaceElevated => Parse(Data.surfaceElevated, new Color(0.16f, 0.11f, 0.09f, 0.98f));
        public static Color SurfaceCard => Parse(Data.surfaceCard, new Color(0.20f, 0.14f, 0.11f, 0.96f));
        public static Color SurfaceInput => Parse(Data.surfaceInput, new Color(0.08f, 0.05f, 0.04f, 1f));
        public static Color Primary => Parse(Data.primary, new Color(0.90f, 0.54f, 0.22f, 1f));
        public static Color PrimaryHover => Parse(Data.primaryHover, new Color(0.95f, 0.62f, 0.29f, 1f));
        public static Color Secondary => Parse(Data.secondary, new Color(0.24f, 0.56f, 0.41f, 1f));
        public static Color Accent => Parse(Data.accent, new Color(1f, 0.85f, 0.40f, 1f));
        public static Color AccentPurple => Parse(Data.accentPurple, new Color(0.61f, 0.45f, 0.81f, 1f));
        public static Color Success => Parse(Data.success, new Color(0.24f, 0.56f, 0.41f, 1f));
        public static Color Warning => Parse(Data.warning, new Color(0.90f, 0.63f, 0.22f, 1f));
        public static Color Danger => Parse(Data.danger, new Color(0.79f, 0.29f, 0.24f, 1f));
        public static Color Neutral => Parse(Data.neutral, new Color(0.29f, 0.22f, 0.17f, 1f));
        public static Color TextPrimary => Parse(Data.textPrimary, new Color(1f, 0.97f, 0.93f, 1f));
        public static Color TextSecondary => Parse(Data.textSecondary, new Color(0.85f, 0.76f, 0.68f, 1f));
        public static Color TextGold => Parse(Data.textGold, new Color(1f, 0.85f, 0.40f, 1f));
        public static Color Border => Parse(Data.border, new Color(0.85f, 0.65f, 0.38f, 0.40f));

        // 4-step Typography Scale
        public static float FontTitle => Data.fontSizeTitle > 0f ? Data.fontSizeTitle : 26f;
        public static float FontHeading => Data.fontSizeHeading > 0f ? Data.fontSizeHeading : 18f;
        public static float FontBody => Data.fontSizeBody > 0f ? Data.fontSizeBody : 15f;
        public static float FontCaption => Data.fontSizeCaption > 0f ? Data.fontSizeCaption : 12f;

        // 8px Spacing Scale
        public static float SpacingSm => Data.spacingSm > 0f ? Data.spacingSm : 8f;
        public static float SpacingMd => Data.spacingMd > 0f ? Data.spacingMd : 16f;
        public static float SpacingLg => Data.spacingLg > 0f ? Data.spacingLg : 24f;

        /// <summary>
        /// Gắn phong cách thẻ Cozy Espresso (nền SurfaceCard + viền mảnh Gold Hairline).
        /// </summary>
        public static void ApplyCardStyle(GameObject cardObj, Color? backgroundOverride = null)
        {
            if (cardObj == null) return;
            Image img = cardObj.GetComponent<Image>();
            if (img == null) img = cardObj.AddComponent<Image>();
            img.color = backgroundOverride ?? SurfaceCard;

            ApplyBorder(cardObj, Border, 1.5f);
        }

        public static void ApplyBorder(GameObject target, Color? colorOverride = null, float width = 1.5f)
        {
            if (target == null) return;
            Outline outline = target.GetComponent<Outline>();
            if (outline == null) outline = target.AddComponent<Outline>();
            Color borderColor = colorOverride ?? Border;
            // Cap alpha and distance so Unity's 4-pass Outline stays a clean hairline rim without muddy jagged corners
            borderColor.a = Mathf.Min(borderColor.a, 0.32f);
            float clampedWidth = Mathf.Clamp(width, 0.75f, 1.25f);
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(clampedWidth, -clampedWidth);
            outline.useGraphicAlpha = true;
        }

        /// <summary>
        /// Chuẩn hóa cỡ chữ bất kỳ về 1 trong 4 bậc Typography chính thức (Title / Heading / Body / Caption).
        /// </summary>
        public static float SnapFontSize(float requested)
        {
            if (requested >= 22f) return FontTitle;
            if (requested >= 17f) return FontHeading;
            if (requested >= 13.5f) return FontBody;
            return FontCaption;
        }
    }
}
