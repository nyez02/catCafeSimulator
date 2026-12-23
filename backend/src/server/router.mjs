import { loadGameCatalog } from "../config/gameConfig.mjs";
import { I18nEngine } from "../i18n/i18nEngine.mjs";
import { EconomyEngine } from "../domain/economyEngine.mjs";
import { GachaEngine } from "../domain/gachaEngine.mjs";
import { ProgressionEngine } from "../domain/progressionEngine.mjs";
import { SaveIntegrityEngine } from "../domain/saveIntegrityEngine.mjs";

const MAX_BODY_BYTES = 1024 * 1024; // 1 MB guard

function sendJson(res, statusCode, payload) {
  const body = JSON.stringify(payload);
  res.writeHead(statusCode, {
    "Content-Type": "application/json; charset=utf-8",
    "Access-Control-Allow-Origin": "*",
    "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
    "Access-Control-Allow-Headers": "Content-Type, Accept-Language",
    "Content-Length": Buffer.byteLength(body)
  });
  res.end(body);
}

function readJsonBody(req) {
  return new Promise((resolve, reject) => {
    let total = 0;
    const chunks = [];
    req.on("data", (chunk) => {
      total += chunk.length;
      if (total > MAX_BODY_BYTES) {
        reject(new Error("BODY_TOO_LARGE"));
        req.destroy();
        return;
      }
      chunks.push(chunk);
    });
    req.on("end", () => {
      if (chunks.length === 0) return resolve({});
      try {
        resolve(JSON.parse(Buffer.concat(chunks).toString("utf8")));
      } catch {
        reject(new Error("INVALID_JSON"));
      }
    });
    req.on("error", reject);
  });
}

/**
 * Create a self-contained request handler hosting all Cat Cafe Backend endpoints.
 * @param {object} [overrides]
 */
export function createAppHandler(overrides = {}) {
  const catalog = overrides.catalog || loadGameCatalog();
  const i18n = overrides.i18n || new I18nEngine();
  const economy = overrides.economy || new EconomyEngine(catalog);
  const gacha = overrides.gacha || new GachaEngine(catalog.gacha, overrides.rng);
  const progression = overrides.progression || new ProgressionEngine(catalog);
  const saveEngine = overrides.saveEngine || new SaveIntegrityEngine();

  return async function handleRequest(req, res) {
    if (req.method === "OPTIONS") {
      res.writeHead(204, {
        "Access-Control-Allow-Origin": "*",
        "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
        "Access-Control-Allow-Headers": "Content-Type, Accept-Language"
      });
      res.end();
      return;
    }

    const url = new URL(req.url || "/", `http://${req.headers.host || "localhost"}`);
    const pathname = url.pathname;

    try {
      if (req.method === "GET" && pathname === "/health") {
        return sendJson(res, 200, {
          status: "ok",
          service: "cat-cafe-backend",
          locales: i18n.listLocales(),
          branches: catalog.branches.length
        });
      }

      if (req.method === "GET" && pathname === "/api/catalog") {
        return sendJson(res, 200, catalog);
      }

      const i18nMatch = pathname.match(/^\/api\/i18n\/([a-zA-Z_-]+)$/);
      if (req.method === "GET" && i18nMatch) {
        return sendJson(res, 200, i18n.getBundle(i18nMatch[1]));
      }

      const trMatch = pathname.match(/^\/api\/i18n\/([a-zA-Z_-]+)\/translate$/);
      if (req.method === "GET" && trMatch) {
        const key = url.searchParams.get("key") || "";
        const vars = {};
        for (const [k, v] of url.searchParams.entries()) {
          if (k === "key") continue;
          vars[k] = k === "count" ? Number(v) : v;
        }
        return sendJson(res, 200, { key, locale: trMatch[1], value: i18n.t(trMatch[1], key, vars) });
      }

      if (req.method !== "POST") {
        return sendJson(res, 404, { error: `Không tìm thấy route ${req.method} ${pathname}`, code: "NOT_FOUND" });
      }

      const body = await readJsonBody(req);

      switch (pathname) {
        case "/api/economy/serve":
          return sendJson(res, 200, economy.calculateServePayout(body));
        case "/api/economy/buy-table": {
          const out = economy.buyTableUnlock(body);
          return sendJson(res, out.ok ? 200 : 400, out);
        }
        case "/api/economy/hire-staff": {
          const out = economy.hireStaff(body);
          return sendJson(res, out.ok ? 200 : 400, out);
        }
        case "/api/economy/piggy-break": {
          const out = economy.breakPiggyBank(body);
          return sendJson(res, out.ok ? 200 : 400, out);
        }
        case "/api/economy/offline-earnings":
          return sendJson(res, 200, economy.calculateOfflineEarnings(body));
        case "/api/gacha/roll": {
          const out = gacha.roll(body);
          return sendJson(res, out.ok ? 200 : 400, out);
        }
        case "/api/gacha/breakthrough": {
          const out = gacha.breakthrough(body);
          return sendJson(res, out.ok ? 200 : 400, out);
        }
        case "/api/progression/shift-complete":
          return sendJson(res, 200, progression.evaluateShiftComplete(body));
        case "/api/progression/level-req":
          return sendJson(res, 200, progression.applyExp(body.level, body.exp, body.addedExp));
        case "/api/progression/branch-unlock": {
          const out = progression.checkBranchUnlock(body);
          return sendJson(res, out.ok ? 200 : 400, out);
        }
        case "/api/progression/daily-reward":
          return sendJson(res, 200, { reward: progression.getDailyReward(body.streakIndex) });
        case "/api/save/sign":
          return sendJson(res, 200, saveEngine.signSave(body.save || body));
        case "/api/save/verify":
          return sendJson(res, 200, saveEngine.verifySave(body.save || body));
        case "/api/save/merge":
          return sendJson(res, 200, saveEngine.mergeSaves(body.localSave, body.cloudSave));
        default:
          return sendJson(res, 404, { error: `Không tìm thấy route POST ${pathname}`, code: "NOT_FOUND" });
      }
    } catch (err) {
      const code = err?.message === "BODY_TOO_LARGE" ? 413 : err?.message === "INVALID_JSON" ? 400 : 500;
      return sendJson(res, code, { error: err?.message || "INTERNAL_ERROR", code: err?.message || "INTERNAL_ERROR" });
    }
  };
}
