using TMPro;
using UnityEngine;

namespace CatCafe.Localization
{
    /// <summary>
    /// Gắn lên bất kỳ TextMeshProUGUI nào để tự động cập nhật ngay khi đổi ngôn ngữ (Hot-Reload).
    /// Tách riêng thành file độc lập để tuân thủ quy tắc 1 MonoBehaviour / file của Unity.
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
