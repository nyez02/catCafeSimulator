import test from "node:test";
import assert from "node:assert/strict";
import http from "node:http";
import { loadGameCatalog } from "../src/config/gameConfig.mjs";
import { I18nEngine } from "../src/i18n/i18nEngine.mjs";
import { EconomyEngine } from "../src/domain/economyEngine.mjs";
import { GachaEngine } from "../src/domain/gachaEngine.mjs";
import { ProgressionEngine } from "../src/domain/progressionEngine.mjs";
import { SaveIntegrityEngine } from "../src/domain/saveIntegrityEngine.mjs";
import { createAppHandler } from "../src/server/router.mjs";

test("I18nEngine supports fallback chain, pluralization, and named/positional interpolation", () => {
  const i18n = new I18nEngine();
  assert.deepEqual(i18n.listLocales(), ["en", "vi"]);
  assert.equal(i18n.t("en-US", "i18n.cats_count", { count: 1 }), "1 kitten is waiting for pets");
  assert.equal(i18n.t("en-US", "i18n.cats_count", { count: 3 }), "3 kittens are waiting for pets");
  assert.equal(
    i18n.t("vi", "i18n.greeting_owner", { ownerName: "Miu", branchName: "Vườn Trà Anh Đào" }),
    "Chào mừng Miu quay lại Vườn Trà Anh Đào!"
  );
  assert.equal(i18n.t("fr-FR", "guide.title"), "HƯỚNG DẪN NHẬP MÔN TRÀ QUÁN");
});

test("EconomyEngine enforces prices, staff hire, piggy bank, and VIP/Gala multipliers", () => {
  const catalog = loadGameCatalog();
  const econ = new EconomyEngine(catalog);

  const vipGala = econ.calculateServePayout({
    basePrice: 20,
    baseTip: 10,
    recipeStar: 2,
    pastryLevel: 1,
    isVip: true,
    isCriticSatisfied: false,
    isNightGala: true,
    isSynergyActive: false
  });
  assert.ok(vipGala.totalMoney > 200);
  assert.equal(vipGala.expGain, 30);

  const hireFail = econ.hireStaff({ staffId: "staff_barista_miu", currentMoney: 50, hiredStaffIds: [] });
  assert.equal(hireFail.ok, false);
  assert.equal(hireFail.code, "INSUFFICIENT_MONEY");

  const hireOk = econ.hireStaff({ staffId: "staff_barista_miu", currentMoney: 250, hiredStaffIds: [] });
  assert.equal(hireOk.ok, true);
  assert.equal(hireOk.newMoney, 50);

  const piggy = econ.breakPiggyBank({ balance: 150, maxCapacity: 150, bonusGemsOnBreak: 10 });
  assert.equal(piggy.ok, true);
  assert.equal(piggy.rewardedGems, 10);
});

test("GachaEngine enforces 10-pull guarantee, pity, duplicate shards, and breakthrough", () => {
  const catalog = loadGameCatalog();
  const alwaysCommonRng = () => 0.99;
  const gacha = new GachaEngine(catalog.gacha, alwaysCommonRng);

  const roll10 = gacha.roll({ count: 10, currentGems: 200, epicPity: 0, mythicPity: 0, ownedIds: [] });
  assert.equal(roll10.ok, true);
  assert.equal(roll10.newGems, 65);
  assert.equal(roll10.results.length, 10);
  assert.ok(roll10.results.some((r) => r.rarity === "Epic" || r.rarity === "Mythic"));

  const dup = gacha.roll({ count: 1, currentGems: 20, epicPity: 0, mythicPity: 0, ownedIds: ["cat_muop_vang"] });
  assert.equal(dup.ok, true);
  assert.ok(dup.results[0].isDuplicate);
  assert.equal(dup.shards.cat_muop_vang, 10);

  const bt = gacha.breakthrough({ currentStar: 1, currentShards: 25 });
  assert.equal(bt.ok, true);
  assert.equal(bt.newStar, 2);
  assert.equal(bt.remainingShards, 5);
});

test("ProgressionEngine evaluates shift stars, EXP curve, and 7-day reward wrapping", () => {
  const catalog = loadGameCatalog();
  const prog = new ProgressionEngine(catalog);

  const shift = prog.evaluateShiftComplete({ branchId: "branch_1_vintage", shiftRevenue: 450 });
  assert.equal(shift.stars, 3);
  assert.equal(shift.expReward, 120);

  const lv = prog.applyExp(1, 0, 250);
  assert.ok(lv.level >= 2);
  assert.ok(lv.expToNextLevel > 100);

  const d1 = prog.getDailyReward(0);
  const d8 = prog.getDailyReward(7);
  assert.equal(d1.day, d8.day);
});

test("SaveIntegrityEngine detects tampering and merges multi-device saves without data loss", () => {
  const engine = new SaveIntegrityEngine();
  const local = engine.signSave({
    currentMoney: 300,
    pawGems: 20,
    cafeLevel: 2,
    lastSaveTimestamp: 100,
    unlockedDecorations: ["decor_1"],
    achievementRecords: [{ id: "serve_10", currentProgress: 5, isClaimed: false }],
    dailyActivityPoints: 25
  });
  assert.equal(engine.verifySave(local).valid, true);

  const tampered = { ...local, currentMoney: 999999 };
  assert.equal(engine.verifySave(tampered).valid, false);

  const cloud = engine.signSave({
    currentMoney: 250,
    pawGems: 40,
    cafeLevel: 3,
    lastSaveTimestamp: 200,
    unlockedDecorations: ["decor_2"],
    achievementRecords: [{ id: "serve_10", currentProgress: 10, isClaimed: true }],
    dailyActivityPoints: 50
  });
  const merged = engine.mergeSaves(local, cloud);
  assert.equal(merged.currentMoney, 300);
  assert.equal(merged.pawGems, 40);
  assert.equal(merged.cafeLevel, 3);
  assert.deepEqual(merged.unlockedDecorations.sort(), ["decor_1", "decor_2"]);
  assert.equal(merged.achievementRecords[0].currentProgress, 10);
  assert.equal(merged.achievementRecords[0].isClaimed, true);
  assert.equal(merged.dailyActivityPoints, 50);
});

test("HTTP REST router serves /health, /api/i18n, /api/economy/serve, and /api/gacha/roll", async () => {
  const server = http.createServer(createAppHandler({ rng: () => 0.99 }));
  await new Promise((resolve) => server.listen(0, "127.0.0.1", resolve));
  const { port } = server.address();
  const base = `http://127.0.0.1:${port}`;

  try {
    const health = await (await fetch(`${base}/health`)).json();
    assert.equal(health.status, "ok");

    const enBundle = await (await fetch(`${base}/api/i18n/en`)).json();
    assert.equal(enBundle.format, "i18next-v4-flat");
    assert.ok(Object.keys(enBundle.translation).length >= 309);

    const serve = await (
      await fetch(`${base}/api/economy/serve`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ basePrice: 20, baseTip: 5, isVip: true })
      })
    ).json();
    assert.equal(serve.expGain, 30);

    const rollFail = await fetch(`${base}/api/gacha/roll`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ count: 10, currentGems: 5 })
    });
    assert.equal(rollFail.status, 400);
  } finally {
    await new Promise((resolve) => server.close(resolve));
  }
});
