import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(__dirname, "../..");
const unityLocDir = path.join(repoRoot, "Assets/Resources/Localization");
const backendI18nDir = path.join(repoRoot, "backend/i18n");
const checkOnly = process.argv.includes("--check");

const I18NEXT_EXTRA = {
  vi: {
    "i18n.cats_count_one": "{{count}} bé mèo đang chờ bạn vuốt ve",
    "i18n.cats_count_other": "{{count}} bé mèo đang chờ bạn vuốt ve",
    "i18n.stars_earned_one": "Đạt {{count}} sao ca làm",
    "i18n.stars_earned_other": "Đạt {{count}} sao ca làm",
    "i18n.greeting_owner": "Chào mừng {{ownerName}} quay lại {{branchName}}!",
    "i18n.error_insufficient_currency": "Cần {{required}} {{currency}}, hiện có {{actual}}.",
    "i18n.backend_mode_online": "Đang kết nối Backend logic tại {{url}}",
    "i18n.backend_mode_offline": "Đang dùng chế độ Cục Bộ dự phòng an toàn"
  },
  en: {
    "i18n.cats_count_one": "{{count}} kitten is waiting for pets",
    "i18n.cats_count_other": "{{count}} kittens are waiting for pets",
    "i18n.stars_earned_one": "Earned {{count}} shift star",
    "i18n.stars_earned_other": "Earned {{count}} shift stars",
    "i18n.greeting_owner": "Welcome back, {{ownerName}}, to {{branchName}}!",
    "i18n.error_insufficient_currency": "Requires {{required}} {{currency}}, currently have {{actual}}.",
    "i18n.backend_mode_online": "Connected to Backend logic at {{url}}",
    "i18n.backend_mode_offline": "Running in safe local fallback mode"
  }
};

function loadUnityEntries(locale) {
  const filePath = path.join(unityLocDir, `${locale}.json`);
  const parsed = JSON.parse(fs.readFileSync(filePath, "utf8"));
  const map = {};
  for (const item of parsed.entries || []) {
    if (item && item.key) map[item.key] = item.value ?? "";
  }
  return map;
}

function buildSortedObject(obj) {
  const out = {};
  for (const k of Object.keys(obj).sort()) {
    out[k] = obj[k];
  }
  return out;
}

function writeIfChanged(filePath, content) {
  if (fs.existsSync(filePath) && fs.readFileSync(filePath, "utf8") === content) {
    return false;
  }
  if (checkOnly) return true;
  fs.mkdirSync(path.dirname(filePath), { recursive: true });
  fs.writeFileSync(filePath, content, "utf8");
  return true;
}

const locales = ["vi", "en"];
const bundles = {};
let driftFound = false;

for (const locale of locales) {
  const unityMap = loadUnityEntries(locale);
  const merged = buildSortedObject({ ...unityMap, ...I18NEXT_EXTRA[locale] });
  bundles[locale] = merged;

  const unityOut = JSON.stringify(
    { entries: Object.entries(merged).map(([key, value]) => ({ key, value })) },
    null,
    2
  ) + "\n";

  const i18nextOut = JSON.stringify(
    {
      locale,
      format: "i18next-v4-flat",
      fallbackLng: locale === "vi" ? ["en"] : ["vi"],
      translation: merged
    },
    null,
    2
  ) + "\n";

  const unityChanged = writeIfChanged(path.join(unityLocDir, `${locale}.json`), unityOut);
  const beChanged = writeIfChanged(path.join(backendI18nDir, `${locale}.json`), i18nextOut);
  if (checkOnly && (unityChanged || beChanged)) {
    console.error(`[sync-i18n] Out of sync for locale '${locale}' (unityChanged=${unityChanged}, beChanged=${beChanged})`);
    driftFound = true;
  }
}

const viKeys = new Set(Object.keys(bundles.vi));
const enKeys = new Set(Object.keys(bundles.en));
const missingInEn = [...viKeys].filter((k) => !enKeys.has(k));
const missingInVi = [...enKeys].filter((k) => !viKeys.has(k));

if (missingInEn.length > 0 || missingInVi.length > 0) {
  console.error(`[sync-i18n] Parity mismatch! missingInEn=${missingInEn.length} missingInVi=${missingInVi.length}`);
  if (missingInEn.length) console.error("  missingInEn:", missingInEn.slice(0, 20));
  if (missingInVi.length) console.error("  missingInVi:", missingInVi.slice(0, 20));
  process.exit(1);
}

if (driftFound) {
  console.error("[sync-i18n] Run `npm run sync:i18n` inside backend/ to resync.");
  process.exit(1);
}

console.log(`[sync-i18n] OK: vi=${viKeys.size} keys, en=${enKeys.size} keys (0 missing, i18next-v4-flat synced).`);
