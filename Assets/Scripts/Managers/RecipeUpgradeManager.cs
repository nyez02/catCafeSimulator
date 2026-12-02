using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatCafe.Upgrades
{
    [Serializable]
    public class RecipeCatalogJson
    {
        public List<RecipeUpgradeDef> recipes = new List<RecipeUpgradeDef>();
        public List<BarEquipmentDef> equipment = new List<BarEquipmentDef>();
    }

    [Serializable]
    public class RecipeUpgradeDef
    {
        public string recipeId;
        public string branchId;
        public string displayName;
        public float basePrice;
        public float baseUpgradeCost;
        public int starLevel = 1;
    }

    [Serializable]
    public class BarEquipmentDef
    {
        public string equipmentId;
        public string displayName;
        public string effectDesc;
        public float baseUpgradeCost;
        public int level = 1;
    }

    [Serializable]
    public class RecipeLevelRecord
    {
        public string id;
        public int level;
    }

    [Serializable]
    public class UpgradeSaveState
    {
        public List<RecipeLevelRecord> recipes = new List<RecipeLevelRecord>();
        public List<RecipeLevelRecord> equipment = new List<RecipeLevelRecord>();
    }

    /// <summary>
    /// Quản lý nâng cấp Thực Đơn (1–5 cho đồ uống/bánh ngọt 5 chi nhánh)
    /// và 3 Thiết Bị Quầy Pha Chế (Máy Espresso, Quầy Bánh, Máy Làm Mát).
    /// </summary>
    public class RecipeUpgradeManager : MonoBehaviour
    {
        public static RecipeUpgradeManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Instance = null;

        public static int MaxStarLevel => CatCafe.Data.GameBalanceConfig.Data.maxUpgradeStarLevel;

        public List<RecipeUpgradeDef> recipes = new List<RecipeUpgradeDef>();
        public List<BarEquipmentDef> equipmentList = new List<BarEquipmentDef>();

        public event Action OnUpgradesChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureDefaults();
        }

        public void EnsureDefaults()
        {
            if (recipes.Count >= 10 && equipmentList.Count >= 3) return;

            TextAsset jsonAsset = Resources.Load<TextAsset>(CatCafe.Data.GameConstants.ResourcesPaths.Recipes);
            if (jsonAsset != null && !string.IsNullOrWhiteSpace(jsonAsset.text))
            {
                var parsed = JsonUtility.FromJson<RecipeCatalogJson>(jsonAsset.text);
                if (parsed != null)
                {
                    if (recipes.Count < 10 && parsed.recipes != null)
                    {
                        recipes.Clear();
                        recipes.AddRange(parsed.recipes);
                    }
                    if (equipmentList.Count < 3 && parsed.equipment != null)
                    {
                        equipmentList.Clear();
                        equipmentList.AddRange(parsed.equipment);
                    }
                }
            }
        }

        public float GetRecipeUpgradeCost(RecipeUpgradeDef def)
        {
            if (def == null || def.starLevel >= MaxStarLevel) return 0f;
            return Mathf.Round(def.baseUpgradeCost * Mathf.Pow(CatCafe.Data.GameBalanceConfig.Data.recipeCostGrowth, def.starLevel - 1));
        }

        public float GetEquipmentUpgradeCost(BarEquipmentDef eq)
        {
            if (eq == null || eq.level >= MaxStarLevel) return 0f;
            return Mathf.Round(eq.baseUpgradeCost * Mathf.Pow(CatCafe.Data.GameBalanceConfig.Data.equipmentCostGrowth, eq.level - 1));
        }

        public float GetEffectiveRecipePrice(RecipeUpgradeDef def)
        {
            if (def == null) return 15f;
            var cfg = CatCafe.Data.GameBalanceConfig.Data;
            float starMult = 1f + (def.starLevel - 1) * cfg.recipePriceStepPercent;
            float pastryBonus = 1f + (GetEquipmentLevel(CatCafe.Data.GameConstants.Equipment.PastryCounter) - 1) * cfg.equipmentPastryStepPercent;
            return Mathf.Round(def.basePrice * starMult * pastryBonus);
        }

        public float GetBranchPriceMultiplier(string branchId)
        {
            EnsureDefaults();
            var cfg = CatCafe.Data.GameBalanceConfig.Data;
            float sum = 0f;
            int count = 0;
            for (int i = 0; i < recipes.Count; i++)
            {
                if (string.IsNullOrEmpty(branchId) || recipes[i].branchId == branchId)
                {
                    sum += 1f + (recipes[i].starLevel - 1) * cfg.recipePriceStepPercent;
                    count++;
                }
            }
            float avgRecipeMult = count > 0 ? sum / count : 1f;
            float pastryBonus = 1f + (GetEquipmentLevel(CatCafe.Data.GameConstants.Equipment.PastryCounter) - 1) * cfg.equipmentPastryStepPercent;
            return avgRecipeMult * pastryBonus;
        }

        public float GetWorkSpeedMultiplier()
        {
            return 1f + (GetEquipmentLevel(CatCafe.Data.GameConstants.Equipment.EspressoMachine) - 1) * CatCafe.Data.GameBalanceConfig.Data.equipmentSpeedStepPercent;
        }

        public float GetVipSpawnBonusChance()
        {
            EnsureDefaults();
            var cfg = CatCafe.Data.GameBalanceConfig.Data;
            int extraStars = 0;
            for (int i = 0; i < recipes.Count; i++) extraStars += Mathf.Max(0, recipes[i].starLevel - 1);
            float recipeBonus = Mathf.Min(0.18f, extraStars * 0.008f);
            float pastryBonus = (GetEquipmentLevel(CatCafe.Data.GameConstants.Equipment.PastryCounter) - 1) * cfg.equipmentVipStepPercent;
            return Mathf.Clamp(recipeBonus + pastryBonus, 0f, cfg.maxVipBonusChance);
        }

        public float GetCoolingProtectionBonus()
        {
            return (GetEquipmentLevel(CatCafe.Data.GameConstants.Equipment.CoolingUnit) - 1) * CatCafe.Data.GameBalanceConfig.Data.equipmentCoolingStepPercent;
        }

        public int GetEquipmentLevel(string equipmentId)
        {
            EnsureDefaults();
            var eq = equipmentList.Find(e => e.equipmentId == equipmentId);
            return eq != null ? eq.level : 1;
        }

        public bool UpgradeRecipe(string recipeId)
        {
            EnsureDefaults();
            var def = recipes.Find(r => r.recipeId == recipeId);
            if (def == null || def.starLevel >= MaxStarLevel) return false;

            float cost = GetRecipeUpgradeCost(def);
            if (MoneyManager.Instance != null && !MoneyManager.Instance.SpendMoney(cost))
            {
                ToastManager.Instance?.ShowToast($"Cần ${cost:0} để nâng {def.displayName} lên {def.starLevel + 1}!", "");
                return false;
            }

            def.starLevel++;
            CatCafe.Audio.AudioManager.Instance?.PlayUpgrade();
            ToastManager.Instance?.ShowToast($"Nâng cấp {def.displayName} lên {def.starLevel} sao! Giá bán: ${GetEffectiveRecipePrice(def):0}", "[UP]", CatCafe.UI.UIDesignTokens.TextGold);
            OnUpgradesChanged?.Invoke();
            SaveManager.Instance?.SaveGame();
            return true;
        }

        public bool UpgradeEquipment(string equipmentId)
        {
            EnsureDefaults();
            var eq = equipmentList.Find(e => e.equipmentId == equipmentId);
            if (eq == null || eq.level >= MaxStarLevel) return false;

            float cost = GetEquipmentUpgradeCost(eq);
            if (MoneyManager.Instance != null && !MoneyManager.Instance.SpendMoney(cost))
            {
                ToastManager.Instance?.ShowToast($"Cần ${cost:0} để nâng cấp {eq.displayName}!", "");
                return false;
            }

            eq.level++;
            CatCafe.Audio.AudioManager.Instance?.PlayUpgrade();
            ToastManager.Instance?.ShowToast($"Đã nâng {eq.displayName} lên Cấp {eq.level}!", "[UP]", CatCafe.UI.UIDesignTokens.Success);
            OnUpgradesChanged?.Invoke();
            SaveManager.Instance?.SaveGame();
            return true;
        }

        public bool HasAnyAffordableUpgrade(float currentMoney)
        {
            EnsureDefaults();
            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i].starLevel < MaxStarLevel && currentMoney >= GetRecipeUpgradeCost(recipes[i]))
                    return true;
            }
            for (int i = 0; i < equipmentList.Count; i++)
            {
                if (equipmentList[i].level < MaxStarLevel && currentMoney >= GetEquipmentUpgradeCost(equipmentList[i]))
                    return true;
            }
            return false;
        }

        public UpgradeSaveState ExportState()
        {
            EnsureDefaults();
            var state = new UpgradeSaveState();
            foreach (var r in recipes) state.recipes.Add(new RecipeLevelRecord { id = r.recipeId, level = r.starLevel });
            foreach (var e in equipmentList) state.equipment.Add(new RecipeLevelRecord { id = e.equipmentId, level = e.level });
            return state;
        }

        public void ImportState(UpgradeSaveState state)
        {
            EnsureDefaults();
            if (state == null) return;
            if (state.recipes != null)
            {
                foreach (var rec in state.recipes)
                {
                    var target = recipes.Find(r => r.recipeId == rec.id);
                    if (target != null) target.starLevel = Mathf.Clamp(rec.level, 1, MaxStarLevel);
                }
            }
            if (state.equipment != null)
            {
                foreach (var rec in state.equipment)
                {
                    var target = equipmentList.Find(e => e.equipmentId == rec.id);
                    if (target != null) target.level = Mathf.Clamp(rec.level, 1, MaxStarLevel);
                }
            }
            OnUpgradesChanged?.Invoke();
        }
    }
}
