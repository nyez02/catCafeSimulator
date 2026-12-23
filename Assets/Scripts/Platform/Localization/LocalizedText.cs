using TMPro;
using UnityEngine;

namespace CatCafe.Localization
{
    /// <summary>
    /// Gắn lên bất kỳ TextMeshProUGUI nào để tự động cập nhật ngay khi đổi ngôn ngữ (Hot-Reload).
    /// Hỗ trợ cả pluralization (usePlural + pluralCount) và tiền tố/hậu tố.
    /// </summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class LocalizedText : MonoBehaviour
    {
        public string localizationKey;
        public string prefix = "";
        public string suffix = "";
        public bool usePlural = false;
        public double pluralCount = 1;

        private TextMeshProUGUI _label;
        private bool _subscribed;

        private void Awake() => _label = GetComponent<TextMeshProUGUI>();

        private void OnEnable()
        {
            EnsureSubscribed();
            Refresh();
        }

        private void Start()
        {
            EnsureSubscribed();
            Refresh();
        }

        private void OnDisable()
        {
            if (_subscribed && LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.OnLanguageChanged -= HandleLanguageChanged;
                _subscribed = false;
            }
        }

        private void EnsureSubscribed()
        {
            if (_subscribed || LocalizationManager.Instance == null) return;
            LocalizationManager.Instance.OnLanguageChanged += HandleLanguageChanged;
            _subscribed = true;
        }

        private void HandleLanguageChanged(string _) => Refresh();

        public void SetKey(string key)
        {
            localizationKey = key;
            Refresh();
        }

        public void SetPlural(string key, double count)
        {
            localizationKey = key;
            usePlural = true;
            pluralCount = count;
            Refresh();
        }

        public void Refresh()
        {
            if (_label == null) _label = GetComponent<TextMeshProUGUI>();
            if (_label == null || string.IsNullOrEmpty(localizationKey)) return;

            string translated = usePlural
                ? LocalizationManager.TrPlural(localizationKey, pluralCount, _label.text)
                : LocalizationManager.Tr(localizationKey, _label.text);
            _label.text = prefix + translated + suffix;
        }
    }
}
