using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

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
    /// Quản lý song ngữ Tiếng Việt (vi) / English (en) với Hot-Reload tức thì không cần tải lại Scene.
    /// Đọc từ Resources/Localization/vi.json và Resources/Localization/en.json.
    /// </summary>
    public class LocalizationManager : MonoBehaviour
    {
        public static LocalizationManager Instance { get; private set; }

        private const string PREF_LANGUAGE = CatCafe.Data.GameConstants.Prefs.Language;
        public string CurrentLanguage { get; private set; } = "vi";

        private readonly Dictionary<string, string> table = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public event Action<string> OnLanguageChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            string saved = PlayerPrefs.GetString(PREF_LANGUAGE, "vi");
            LoadLanguage(saved, notify: false);
        }

        public void SetLanguage(string languageCode)
        {
            string normalized = NormalizeCode(languageCode);
            if (normalized == CurrentLanguage && table.Count > 0) return;

            LoadLanguage(normalized, notify: true);
            PlayerPrefs.SetString(PREF_LANGUAGE, CurrentLanguage);
            PlayerPrefs.Save();
        }

        public void ToggleLanguage()
        {
            SetLanguage(CurrentLanguage == "vi"? "en": "vi");
        }

        public void LoadLanguage(string languageCode, bool notify = true)
        {
            CurrentLanguage = NormalizeCode(languageCode);
            table.Clear();

            TextAsset asset = Resources.Load<TextAsset>($"Localization/{CurrentLanguage}");
            if (asset != null && !string.IsNullOrWhiteSpace(asset.text))
            {
                try
                {
                    LocalizationTable parsed = JsonUtility.FromJson<LocalizationTable>(asset.text);
                    if (parsed != null && parsed.entries != null)
                    {
                        for (int i = 0; i < parsed.entries.Count; i++)
                        {
                            var e = parsed.entries[i];
                            if (e != null && !string.IsNullOrEmpty(e.key))
                            {
                                table[e.key] = e.value ?? "";
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[LocalizationManager] Lỗi nạp {CurrentLanguage}.json: {ex.Message}");
                }
            }

            if (notify)
            {
                OnLanguageChanged?.Invoke(CurrentLanguage);
            }
        }

        public string Get(string key, string fallback = null)
        {
            if (string.IsNullOrEmpty(key)) return fallback ?? string.Empty;
            if (table.Count == 0) LoadLanguage(CurrentLanguage, notify: false);
            if (table.TryGetValue(key, out string val)) return val;
            return fallback ?? key;
        }

        public string Format(string key, params object[] args)
        {
            string template = Get(key);
            if (args == null || args.Length == 0) return template;
            try { return string.Format(template, args); }
            catch { return template; }
        }

        public int EntryCount => table.Count;

        public static string Tr(string key, string fallback = null)
        {
            if (Instance != null) return Instance.Get(key, fallback);
            return fallback ?? key;
        }

        private static string NormalizeCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return "vi";
            string c = code.Trim().ToLowerInvariant();
            return c.StartsWith("en") ? "en": "vi";
        }
    }

    /// <summary>
    /// Gắn lên bất kỳ TextMeshProUGUI nào để tự động cập nhật ngay khi đổi ngôn ngữ (Hot-Reload).
    /// </summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class LocalizedText : MonoBehaviour
    {
        public string localizationKey;
        public string prefix = "";
        public string suffix = "";
        private TextMeshProUGUI label;

        private void Awake()
        {
            label = GetComponent<TextMeshProUGUI>();
        }

        private void OnEnable()
        {
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged -= HandleLanguageChanged;
                LocalizationManager.Instance.OnLanguageChanged += HandleLanguageChanged;
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged -= HandleLanguageChanged;
            }
        }

        private void HandleLanguageChanged(string _) => Refresh();

        public void Refresh()
        {
            if (label == null || string.IsNullOrEmpty(localizationKey)) return;
            string translated = LocalizationManager.Tr(localizationKey, label.text);
            label.text = prefix + translated + suffix;
        }
    }
}
