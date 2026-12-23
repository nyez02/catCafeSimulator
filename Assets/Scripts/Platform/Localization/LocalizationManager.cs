using System;
using System.Collections.Generic;
using CatCafe.Core;
using CatCafe.Localization.I18n;
using UnityEngine;

namespace CatCafe.Localization
{
    [Serializable]
    public class LocalizationEntry
    {
        public string key;
        public string value;
    }

    [Serializable]
    public class LocalizationTable
    {
        public List<LocalizationEntry> entries = new List<LocalizationEntry>();
    }

    /// <summary>
    /// Facade MonoBehaviour cho framework CatCafe.Localization.I18n (chuẩn i18next-v4-flat).
    /// - Hỗ trợ Hot-Reload tức thì, fallback chain (en-US -> en -> vi), pluralization và biến đặt tên {{var}}.
    /// - Có thể đồng bộ trực tiếp từ Backend qua LoadFromRemoteI18nextJson().
    /// </summary>
    public class LocalizationManager : PersistentSingleton<LocalizationManager>
    {
        private const string PREF_LANGUAGE = GameConstants.Prefs.Language;

        public I18nService Service { get; private set; } = new I18nService();
        public string CurrentLanguage => Service.CurrentLocale;

        public event Action<string> OnLanguageChanged;

        protected override void OnSingletonAwake()
        {
            Service.OnLocaleChanged -= HandleLocaleChanged;
            Service.OnLocaleChanged += HandleLocaleChanged;

            PreloadEmbeddedBundle("vi");
            PreloadEmbeddedBundle("en");

            string saved = PlayerPrefs.GetString(PREF_LANGUAGE, "vi");
            LoadLanguage(saved, notify: false);
        }

        private void HandleLocaleChanged(string newLocale) => OnLanguageChanged?.Invoke(newLocale);

        private void PreloadEmbeddedBundle(string locale)
        {
            TextAsset asset = Resources.Load<TextAsset>($"{GameConstants.ResourcesPaths.LocalizationFolder}/{locale}");
            if (asset != null && !string.IsNullOrWhiteSpace(asset.text))
            {
                Service.LoadLegacyEntriesJson(locale, asset.text);
            }
        }

        public void SetLanguage(string languageCode)
        {
            string normalized = NormalizeBaseCode(languageCode);
            if (normalized == CurrentLanguage && EntryCount > 0) return;

            LoadLanguage(normalized, notify: true);
            PlayerPrefs.SetString(PREF_LANGUAGE, CurrentLanguage);
            PlayerPrefs.Save();
        }

        public void ToggleLanguage() => SetLanguage(CurrentLanguage == "vi" ? "en" : "vi");

        public void LoadLanguage(string languageCode, bool notify = true)
        {
            string normalized = NormalizeBaseCode(languageCode);
            if (Service.GetEntryCount(normalized) == 0)
            {
                PreloadEmbeddedBundle(normalized);
            }
            Service.SetLocale(normalized, notify: false);
            if (notify) OnLanguageChanged?.Invoke(CurrentLanguage);
        }

        /// <summary>
        /// Nạp gói i18next JSON trả về từ Backend (GET /api/i18n/{locale}) và phát sự kiện hot-reload.
        /// </summary>
        public int LoadFromRemoteI18nextJson(string locale, string json, bool switchActive = true)
        {
            int count = Service.LoadI18nextJson(locale, json);
            if (count > 0 && switchActive)
            {
                Service.SetLocale(NormalizeBaseCode(locale), notify: true);
            }
            return count;
        }

        public string Get(string key, string fallback = null)
        {
            if (Service.GetEntryCount(CurrentLanguage) == 0) PreloadEmbeddedBundle(CurrentLanguage);
            return Service.Translate(key, fallback);
        }

        public string Format(string key, params object[] args) => Service.FormatPositional(key, args);

        public string FormatNamed(string key, IReadOnlyDictionary<string, object> vars, string fallback = null)
            => Service.TranslateNamed(key, vars, fallback);

        public string Plural(string key, double count, IReadOnlyDictionary<string, object> extraVars = null, string fallback = null)
            => Service.TranslatePlural(key, count, extraVars, fallback);

        public int EntryCount => Service.GetEntryCount(CurrentLanguage);

        public static string Tr(string key, string fallback = null)
            => Instance != null ? Instance.Get(key, fallback) : (fallback ?? key);

        public static string TrPlural(string key, double count, string fallback = null)
            => Instance != null ? Instance.Plural(key, count, null, fallback) : (fallback ?? key);

        private static string NormalizeBaseCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return "vi";
            string c = I18nService.NormalizeLocale(code);
            return c.StartsWith("en") ? "en" : "vi";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Instance = null;
    }
}
