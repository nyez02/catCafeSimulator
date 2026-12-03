using System.Globalization;
using UnityEngine;

namespace CatCafe.Core
{
    /// <summary>
    /// Shared formatting utilities for currency, gems, timers, and star ratings.
    /// Uses InvariantCulture to ensure consistent formatting across all device locales.
    /// </summary>
    public static class GameFormatHelper
    {
        public static string FormatMoney(float amount, bool includeSymbol = true)
        {
            string prefix = includeSymbol ? "$" : string.Empty;
            float abs = Mathf.Abs(amount);
            string sign = amount < 0f ? "-" : string.Empty;

            if (abs >= 1_000_000f)
                return string.Format(CultureInfo.InvariantCulture, "{0}{1}{2:0.##}M", sign, prefix, abs / 1_000_000f);
            if (abs >= 10_000f)
                return string.Format(CultureInfo.InvariantCulture, "{0}{1}{2:0.#}K", sign, prefix, abs / 1_000f);
            if (abs >= 1_000f)
                return string.Format(CultureInfo.InvariantCulture, "{0}{1}{2:N0}", sign, prefix, abs);
            return string.Format(CultureInfo.InvariantCulture, "{0}{1}{2}", sign, prefix, Mathf.FloorToInt(abs));
        }

        public static string FormatGems(int amount)
        {
            string sign = amount < 0 ? "-" : string.Empty;
            int abs = Mathf.Abs(amount);
            if (abs >= 10_000)
                return string.Format(CultureInfo.InvariantCulture, "{0}{1:0.#}K", sign, abs / 1000f);
            return string.Format(CultureInfo.InvariantCulture, "{0}{1:N0}", sign, abs);
        }

        public static string FormatDuration(float totalSeconds)
        {
            int clamped = Mathf.Max(0, Mathf.CeilToInt(totalSeconds));
            int hours = clamped / 3600;
            int minutes = (clamped % 3600) / 60;
            int seconds = clamped % 60;

            if (hours > 0)
                return $"{hours}h {minutes:00}m";
            return $"{minutes:00}:{seconds:00}";
        }

        public static string FormatStars(int current, int max = 5)
        {
            int c = Mathf.Clamp(current, 0, Mathf.Max(1, max));
            int m = Mathf.Max(1, max);
            return $"{c}/{m}*";
        }
    }
}
