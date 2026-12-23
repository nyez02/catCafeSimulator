import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const DEFAULT_I18N_DIR = path.resolve(__dirname, "../../i18n");

/**
 * Lightweight i18next-compatible engine:
 * - Locale normalization and fallback chain (e.g. "en-US" -> ["en-US", "en", "vi"])
 * - Plural suffixes (_zero, _one, _other)
 * - Named interpolation ({{name}} / {name}) and positional placeholders ({0})
 */
export class I18nEngine {
  /**
   * @param {object} [options]
   * @param {string} [options.i18nDir]
   * @param {string} [options.defaultLocale]
   */
  constructor(options = {}) {
    this.i18nDir = options.i18nDir || DEFAULT_I18N_DIR;
    this.defaultLocale = this.normalizeLocale(options.defaultLocale || "vi");
    /** @type {Map<string, Record<string, string>>} */
    this.bundles = new Map();
    this.loadAllBundles();
  }

  normalizeLocale(code) {
    if (!code || typeof code !== "string") return "vi";
    return code.trim().replace("_", "-").toLowerCase();
  }

  buildFallbackChain(locale) {
    const norm = this.normalizeLocale(locale);
    const chain = [norm];
    const base = norm.split("-")[0];
    if (base && !chain.includes(base)) chain.push(base);
    if (!chain.includes(this.defaultLocale)) chain.push(this.defaultLocale);
    if (!chain.includes("vi")) chain.push("vi");
    if (!chain.includes("en")) chain.push("en");
    return chain;
  }

  loadAllBundles() {
    this.bundles.clear();
    if (!fs.existsSync(this.i18nDir)) return;
    for (const file of fs.readdirSync(this.i18nDir)) {
      if (!file.endsWith(".json")) continue;
      const locale = this.normalizeLocale(path.basename(file, ".json"));
      const raw = JSON.parse(fs.readFileSync(path.join(this.i18nDir, file), "utf8"));
      const map = raw.translation || this.entriesToMap(raw.entries);
      this.bundles.set(locale, map);
    }
  }

  entriesToMap(entries) {
    const map = {};
    if (!Array.isArray(entries)) return map;
    for (const e of entries) {
      if (e && e.key) map[e.key] = e.value ?? "";
    }
    return map;
  }

  getBundle(locale) {
    const chain = this.buildFallbackChain(locale);
    const resolved = chain.find((c) => this.bundles.has(c)) || this.defaultLocale;
    const baseMap = this.bundles.get(resolved) || {};
    return {
      locale: resolved,
      format: "i18next-v4-flat",
      fallbackLng: chain.filter((c) => c !== resolved),
      translation: baseMap
    };
  }

  /**
   * Resolve a translation key with pluralization and interpolation.
   * @param {string} locale
   * @param {string} key
   * @param {Record<string, unknown>} [vars]
   */
  t(locale, key, vars = {}) {
    if (!key) return "";
    const chain = this.buildFallbackChain(locale);
    const hasCount = typeof vars.count === "number" && Number.isFinite(vars.count);
    const pluralCandidates = hasCount
      ? [
          vars.count === 0 ? `${key}_zero` : null,
          Math.abs(vars.count) === 1 ? `${key}_one` : `${key}_other`,
          `${key}_other`,
          key
        ].filter(Boolean)
      : [key];

    let template = null;
    for (const loc of chain) {
      const bundle = this.bundles.get(loc);
      if (!bundle) continue;
      for (const candidate of pluralCandidates) {
        if (Object.prototype.hasOwnProperty.call(bundle, candidate)) {
          template = bundle[candidate];
          break;
        }
      }
      if (template !== null) break;
    }

    if (template === null) return key;
    return this.interpolate(template, vars);
  }

  interpolate(template, vars = {}) {
    if (!template || !vars || typeof vars !== "object") return template;
    return template
      .replace(/\{\{(\w+)\}\}/g, (_, k) => (vars[k] !== undefined ? String(vars[k]) : `{{${k}}}`))
      .replace(/\{(\w+)\}/g, (_, k) => (vars[k] !== undefined ? String(vars[k]) : `{${k}}`));
  }

  listLocales() {
    return [...this.bundles.keys()].sort();
  }
}
