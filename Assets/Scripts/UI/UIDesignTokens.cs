using System;
using UnityEngine;

namespace CatCafe.UI
{
    [Serializable]
    public class DesignTokenData
    {
        public string surface = "#161B26F2";
        public string surfaceElevated = "#1E2636FA";
        public string surfaceCard = "#232D40F5";
        public string surfaceInput = "#111622FF";
        public string primary = "#268C6BFF";
        public string primaryHover = "#2FA880FF";
        public string secondary = "#2E7AC7FF";
        public string accent = "#E68A39FF";
        public string accentPurple = "#7A5CC4FF";
        public string success = "#2EA86EFF";
        public string warning = "#D9942BFF";
        public string danger = "#C94343FF";
        public string neutral = "#3A4458FF";
        public string textPrimary = "#F5F7FAFF";
        public string textSecondary = "#B8C7DCFF";
        public string textGold = "#FFD966FF";
        public string border = "#36445EFF";
        public float fontSizeTitle = 22f;
        public float fontSizeHeading = 16f;
        public float fontSizeBody = 14f;
        public float fontSizeCaption = 12f;
        public float spacingSm = 6f;
        public float spacingMd = 12f;
        public float spacingLg = 20f;
    }

    /// <summary>
    /// Kiến trúc 3 tầng Design Tokens (Primitive -> Semantic -> Component) nạp từ Resources/UI/design-tokens.json.
    /// Thay thế toàn bộ màu sắc/spacing hardcode trong giao diện uGUI.
    /// </summary>
    public static class UIDesignTokens
    {
        private static DesignTokenData cached;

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
            TextAsset asset = Resources.Load<TextAsset>(CatCafe.Data.GameConstants.ResourcesPaths.DesignTokens);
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

        public static Color Surface => Parse(Data.surface, new Color(0.09f, 0.11f, 0.15f, 0.95f));
        public static Color SurfaceElevated => Parse(Data.surfaceElevated, new Color(0.12f, 0.15f, 0.21f, 0.98f));
        public static Color SurfaceCard => Parse(Data.surfaceCard, new Color(0.14f, 0.18f, 0.25f, 0.96f));
        public static Color SurfaceInput => Parse(Data.surfaceInput, new Color(0.07f, 0.09f, 0.13f, 1f));
        public static Color Primary => Parse(Data.primary, new Color(0.15f, 0.55f, 0.42f, 1f));
        public static Color Secondary => Parse(Data.secondary, new Color(0.18f, 0.48f, 0.78f, 1f));
        public static Color Accent => Parse(Data.accent, new Color(0.90f, 0.54f, 0.22f, 1f));
        public static Color AccentPurple => Parse(Data.accentPurple, new Color(0.48f, 0.36f, 0.77f, 1f));
        public static Color Success => Parse(Data.success, new Color(0.18f, 0.66f, 0.43f, 1f));
        public static Color Warning => Parse(Data.warning, new Color(0.85f, 0.58f, 0.17f, 1f));
        public static Color Danger => Parse(Data.danger, new Color(0.79f, 0.26f, 0.26f, 1f));
        public static Color Neutral => Parse(Data.neutral, new Color(0.23f, 0.27f, 0.35f, 1f));
        public static Color TextPrimary => Parse(Data.textPrimary, Color.white);
        public static Color TextSecondary => Parse(Data.textSecondary, new Color(0.72f, 0.78f, 0.86f, 1f));
        public static Color TextGold => Parse(Data.textGold, new Color(1f, 0.85f, 0.40f, 1f));
    }
}
