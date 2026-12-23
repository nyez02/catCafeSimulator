import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(__dirname, "../../..");

function readJson(relPath) {
  return JSON.parse(fs.readFileSync(path.join(repoRoot, relPath), "utf8"));
}

/**
 * Single Source of Truth loader sharing Assets/Resources/Data/*.json directly
 * between the standalone Backend and the Unity presentation client.
 */
export function loadGameCatalog() {
  const balance = readJson("Assets/Resources/Data/game-balance.json");
  const recipesData = readJson("Assets/Resources/Data/recipes.json");
  const wardrobeData = readJson("Assets/Resources/Data/wardrobe.json");
  const cutscenesData = readJson("Assets/Resources/Data/cutscenes.json");
  const branches = readJson("backend/src/config/branches.json");
  const progression = readJson("backend/src/config/progression.json");
  const gacha = readJson("backend/src/config/gacha-catalog.json");

  return {
    balance,
    recipes: recipesData.recipes || [],
    equipment: recipesData.equipment || [],
    wardrobe: wardrobeData.items || [],
    cutscenes: cutscenesData.sequences || [],
    branches: branches.branches || [],
    progression,
    gacha
  };
}
