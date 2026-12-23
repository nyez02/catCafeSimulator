using TMPro;

namespace CatCafe.Localization
{
    /// <summary>
    /// Helper gắn binding i18n phản ứng (hot-reload) chỉ bằng 1 dòng cho các UI builder.
    /// </summary>
    public static class I18nBindingExtensions
    {
        public static LocalizedText BindI18n(this TextMeshProUGUI label, string key, string prefix = "", string suffix = "")
        {
            if (label == null || string.IsNullOrEmpty(key)) return null;
            LocalizedText comp = label.GetComponent<LocalizedText>();
            if (comp == null) comp = label.gameObject.AddComponent<LocalizedText>();
            comp.prefix = prefix;
            comp.suffix = suffix;
            comp.usePlural = false;
            comp.SetKey(key);
            return comp;
        }
    }
}
