/**
 * Server-authoritative Gacha engine with dual pity (10 Epic / 50 Mythic),
 * 10-pull guarantee, duplicate -> Star Shards, and 1* -> 5* breakthrough.
 */
export class GachaEngine {
  /**
   * @param {object} gachaCatalog
   * @param {() => number} [rng] injectable RNG returning [0, 1)
   */
  constructor(gachaCatalog, rng = Math.random) {
    this.cfg = gachaCatalog;
    this.rng = rng;
  }

  roll(input) {
    const count = input.count === 10 ? 10 : 1;
    const gemsCost = count === 10 ? this.cfg.tenCostGems : this.cfg.singleCostGems;
    const currentGems = Number(input.currentGems ?? 0);
    const useTickets = Boolean(input.useTickets);
    const currentTickets = Number(input.currentTickets ?? 0);

    if (useTickets) {
      if (currentTickets < count) {
        return { ok: false, code: "INSUFFICIENT_TICKETS", error: `Cần ${count} Vé Chiêu Mèo, hiện có ${currentTickets}.` };
      }
    } else if (currentGems < gemsCost) {
      return { ok: false, code: "INSUFFICIENT_GEMS", error: `Cần ${gemsCost} Ngọc Trảo, hiện có ${currentGems}.` };
    }

    let epicPity = Math.max(0, Number(input.epicPity ?? 0));
    let mythicPity = Math.max(0, Number(input.mythicPity ?? 0));
    const ownedIds = new Set(Array.isArray(input.ownedIds) ? input.ownedIds : []);
    const shardMap = { ...(input.shards || {}) };
    const results = [];
    let gotEpicOrHigherInBatch = false;

    for (let i = 0; i < count; i++) {
      epicPity++;
      mythicPity++;

      let rarity = this.pickRarity(epicPity, mythicPity);
      if (count === 10 && i === 9 && !gotEpicOrHigherInBatch && (rarity === "Common" || rarity === "Rare")) {
        rarity = "Epic";
      }

      if (rarity === "Mythic") {
        mythicPity = 0;
        epicPity = 0;
        gotEpicOrHigherInBatch = true;
      } else if (rarity === "Epic") {
        epicPity = 0;
        gotEpicOrHigherInBatch = true;
      }

      const candidates = this.cfg.pool.filter((p) => p.rarity === rarity);
      const picked = candidates[Math.floor(this.rng() * candidates.length) % candidates.length] || this.cfg.pool[0];
      const isDuplicate = ownedIds.has(picked.id);
      const shardsAwarded = isDuplicate ? (this.cfg.duplicateShards[picked.rarity] || 10) : 0;

      if (isDuplicate) {
        shardMap[picked.id] = (shardMap[picked.id] || 0) + shardsAwarded;
      } else {
        ownedIds.add(picked.id);
      }

      results.push({
        id: picked.id,
        rarity: picked.rarity,
        nameKey: picked.nameKey,
        isDuplicate,
        shardsAwarded
      });
    }

    return {
      ok: true,
      count,
      results,
      newGems: useTickets ? currentGems : currentGems - gemsCost,
      newTickets: useTickets ? currentTickets - count : currentTickets,
      epicPity,
      mythicPity,
      ownedIds: [...ownedIds],
      shards: shardMap
    };
  }

  pickRarity(epicPity, mythicPity) {
    if (mythicPity >= this.cfg.mythicPityThreshold) return "Mythic";
    if (epicPity >= this.cfg.epicPityThreshold) return "Epic";
    const r = this.rng();
    const { Mythic, Epic, Rare } = this.cfg.rates;
    if (r < Mythic) return "Mythic";
    if (r < Mythic + Epic) return "Epic";
    if (r < Mythic + Epic + Rare) return "Rare";
    return "Common";
  }

  breakthrough(input) {
    const currentStar = Math.max(1, Number(input.currentStar ?? 1));
    const currentShards = Math.max(0, Number(input.currentShards ?? 0));
    if (currentStar >= 5) {
      return { ok: false, code: "MAX_STAR", error: "Linh miêu đã đạt đỉnh 5 sao." };
    }
    const cost = this.cfg.starBreakthroughShardCost[String(currentStar)] || 999;
    if (currentShards < cost) {
      return { ok: false, code: "INSUFFICIENT_SHARDS", error: `Cần ${cost} Linh Hồn Sao, hiện có ${currentShards}.` };
    }
    return {
      ok: true,
      newStar: currentStar + 1,
      costShards: cost,
      remainingShards: currentShards - cost
    };
  }
}
