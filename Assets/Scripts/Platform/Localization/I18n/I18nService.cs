using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CatCafe.Localization.I18n
{
    [Serializable]
    public class LegacyLocalizationEntry
    {
        public string key;
        public string value;
    }

    [Serializable]
    public class LegacyLocalizationTable
    {
        public List<LegacyLocalizationEntry> entries = new List<LegacyLocalizationEntry>();
    }

    /// <summary>
    /// Pure C# i18next-compatible localization framework (no MonoBehaviour dependency, unit-testable).
    /// Supports:
    /// - Locale fallback chain (e.g. "en-US" -> "en" -> "vi")
    /// - Pluralization suffixes (_zero, _one, _other)
    /// - Named interpolation ({{name}} / {name}) and positional placeholders ({0})
    /// - Both Unity {"entries":[...]} and i18next {"translation":{...}} JSON formats
    /// </summary>
    public sealed class I18nService
    {
        private static readonly Regex DoubleBraceRegex = new Regex(@"\{\{(\w+)\}\}", RegexOptions.Compiled);
        private static readonly Regex SingleBraceRegex = new Regex(@"\{(\w+)\}", RegexOptions.Compiled);
        private static readonly Regex JsonPairRegex = new Regex("\"((?:\\\\.|[^\"\\\\])*)\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"", RegexOptions.Compiled);

        private readonly Dictionary<string, Dictionary<string, string>> _bundles =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        public string DefaultLocale { get; set; } = "vi";
        public string CurrentLocale { get; private set; } = "vi";

        public event Action<string> OnLocaleChanged;

        public static string NormalizeLocale(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return "vi";
            return code.Trim().Replace('_', '-').ToLowerInvariant();
        }

        public List<string> BuildFallbackChain(string locale)
        {
            string norm = NormalizeLocale(locale);
            var chain = new List<string> { norm };
            int dash = norm.IndexOf('-');
            if (dash > 0)
            {
                string baseLang = norm.Substring(0, dash);
                if (!chain.Contains(baseLang)) chain.Add(baseLang);
            }
            if (!chain.Contains(DefaultLocale)) chain.Add(DefaultLocale);
            if (!chain.Contains("vi")) chain.Add("vi");
            if (!chain.Contains("en")) chain.Add("en");
            return chain;
        }

        public void SetLocale(string locale, bool notify = true)
        {
            string norm = NormalizeLocale(locale);
            if (string.Equals(norm, CurrentLocale, StringComparison.OrdinalIgnoreCase) && _bundles.ContainsKey(norm))
                return;
            CurrentLocale = norm;
            if (notify) OnLocaleChanged?.Invoke(CurrentLocale);
        }

        public void LoadLegacyEntriesJson(string locale, string json)
        {
            string norm = NormalizeLocale(locale);
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(json))
            {
                LegacyLocalizationTable parsed = JsonUtility.FromJson<LegacyLocalizationTable>(json);
                if (parsed?.entries != null)
                {
                    for (int i = 0; i < parsed.entries.Count; i++)
                    {
                        var e = parsed.entries[i];
                        if (e != null && !string.IsNullOrEmpty(e.key))
                            map[e.key] = e.value ?? string.Empty;
                    }
                }
            }
            _bundles[norm] = map;
        }

        /// <summary>
        /// Parse an i18next-v4-flat JSON bundle ({"locale":"en","translation":{...}}) fetched from backend.
        /// </summary>
        public int LoadI18nextJson(string locale, string json)
        {
            string norm = NormalizeLocale(locale);
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(json))
            {
                string section = ExtractTranslationObject(json);
                foreach (Match m in JsonPairRegex.Matches(section))
                {
                    string key = UnescapeJson(m.Groups[1].Value);
                    string val = UnescapeJson(m.Groups[2].Value);
                    if (!string.IsNullOrEmpty(key)) map[key] = val;
                }
            }
            if (map.Count > 0) _bundles[norm] = map;
            return map.Count;
        }

        public int GetEntryCount(string locale = null)
        {
            string target = string.IsNullOrEmpty(locale) ? CurrentLocale : NormalizeLocale(locale);
            return _bundles.TryGetValue(target, out var map) ? map.Count : 0;
        }

        public string Translate(string key, string fallback = null)
        {
            if (string.IsNullOrEmpty(key)) return fallback ?? string.Empty;
            string found = ResolveTemplate(CurrentLocale, key, hasCount: false, count: 0);
            return found ?? fallback ?? key;
        }

        public string TranslateNamed(string key, IReadOnlyDictionary<string, object> vars, string fallback = null)
        {
            if (string.IsNullOrEmpty(key)) return fallback ?? string.Empty;
            bool hasCount = false;
            double count = 0;
            if (vars != null && vars.TryGetValue("count", out object countObj) && countObj != null)
            {
                hasCount = double.TryParse(countObj.ToString(), out count);
            }
            string template = ResolveTemplate(CurrentLocale, key, hasCount, count) ?? fallback ?? key;
            return InterpolateNamed(template, vars);
        }

        public string TranslatePlural(string key, double count, IReadOnlyDictionary<string, object> extraVars = null, string fallback = null)
        {
            var vars = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase) { ["count"] = count };
            if (extraVars != null)
            {
                foreach (var kv in extraVars) vars[kv.Key] = kv.Value;
            }
            return TranslateNamed(key, vars, fallback);
        }

        public string FormatPositional(string key, params object[] args)
        {
            string template = Translate(key);
            if (args == null || args.Length == 0) return template;
            try { return string.Format(template, args); }
            catch { return template; }
        }

        private string ResolveTemplate(string locale, string key, bool hasCount, double count)
        {
            List<string> chain = BuildFallbackChain(locale);
            List<string> candidates = new List<string>(4);
            if (hasCount)
            {
                if (Math.Abs(count) < 0.0001) candidates.Add(key + "_zero");
                candidates.Add(Math.Abs(Math.Abs(count) - 1.0) < 0.0001 ? key + "_one" : key + "_other");
                candidates.Add(key + "_other");
            }
            candidates.Add(key);

            for (int i = 0; i < chain.Count; i++)
            {
                if (!_bundles.TryGetValue(chain[i], out var bundle)) continue;
                for (int j = 0; j < candidates.Count; j++)
                {
                    if (bundle.TryGetValue(candidates[j], out string val)) return val;
                }
            }
            return null;
        }

        private static string InterpolateNamed(string template, IReadOnlyDictionary<string, object> vars)
        {
            if (string.IsNullOrEmpty(template) || vars == null || vars.Count == 0) return template;
            string step1 = DoubleBraceRegex.Replace(template, m =>
                vars.TryGetValue(m.Groups[1].Value, out object v) && v != null ? v.ToString() : m.Value);
            return SingleBraceRegex.Replace(step1, m =>
                vars.TryGetValue(m.Groups[1].Value, out object v) && v != null ? v.ToString() : m.Value);
        }

        private static string ExtractTranslationObject(string json)
        {
            int idx = json.IndexOf("\"translation\"", StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return json;
            int start = json.IndexOf('{', idx);
            if (start < 0) return json;
            int depth = 0;
            bool inStr = false;
            bool esc = false;
            for (int i = start; i < json.Length; i++)
            {
                char c = json[i];
                if (esc) { esc = false; continue; }
                if (c == '\\' && inStr) { esc = true; continue; }
                if (c == '"') { inStr = !inStr; continue; }
                if (inStr) continue;
                if (c == '{') depth++;
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0) return json.Substring(start, i - start + 1);
                }
            }
            return json.Substring(start);
        }

        private static string UnescapeJson(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('\\') < 0) return s;
            return s.Replace("\\\"", "\"").Replace("\\n", "\n").Replace("\\r", "\r").Replace("\\t", "\t").Replace("\\\\", "\\");
        }
    }
}
