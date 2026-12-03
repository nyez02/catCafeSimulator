using CatCafe.Core;
using CatCafe.Data.Configs;
using CatCafe.Managers;
using UnityEngine;

/// <summary>
/// Handles purchasing cats, unlocking tables, and buying premium cat food with Co-op RPC support.
/// </summary>
public class ShopManager : MonoSingleton<ShopManager>
{
    [Header("Upgrade Costs")]
    public float tableUnlockCost = 100f;
    public float premiumFoodCost = 30f;

    public System.Action OnShopPurchased;

    protected override void OnSingletonAwake()
    {
        EconomyBalanceConfig cfg = EconomyBalanceConfig.Default;
        if (cfg != null)
        {
            tableUnlockCost = cfg.initialTableUnlockCost;
            premiumFoodCost = cfg.premiumFoodCost;
        }
    }

    /// <summary>
    /// Mua một chú mèo mới
    /// </summary>
    public bool BuyCat(CatData data)
    {
        if (data == null) return false;

        if (CatCafe.Multiplayer.CafeNetworkState.IsConnectedRemoteClient && CatManager.Instance != null)
        {
            int idx = CatManager.Instance.availableBreeds.IndexOf(data);
            if (idx >= 0)
            {
                string actor = FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : "Partner";
                CatCafe.Multiplayer.CafeNetworkState.Instance.RequestCoopBuyCatRpc(idx, new Unity.Collections.FixedString64Bytes(actor));
                return true;
            }
        }

        if (EconomyTransactionHelper.TrySpendMoney(data.purchaseCost, showInsufficientFeedback: true))
        {
            if (CatManager.Instance != null)
            {
                CatManager.Instance.SpawnCat(data);
            }

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayCatMeow();
            }

            UIManager.Instance?.ShowFloatingTextAtCamera($"Đã nhận mèo {data.catName}!", Color.cyan, 3f);

            TutorialManager.Instance?.OnShopPurchasedExpansion();
            OnShopPurchased?.Invoke();
            SaveManager.Instance?.SaveGame();
            return true;
        }

        return false;
    }

    /// <summary>
    /// Mở khóa thêm bàn cafe mới
    /// </summary>
    public bool BuyTableUnlock()
    {
        if (CatCafe.Multiplayer.CafeNetworkState.IsConnectedRemoteClient)
        {
            string actor = FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : "Partner";
            CatCafe.Multiplayer.CafeNetworkState.Instance.RequestCoopUnlockTableRpc(new Unity.Collections.FixedString64Bytes(actor));
            return true;
        }

        if (TableManager.Instance == null || TableManager.Instance.GetUnlockedTableCount() >= TableManager.Instance.GetTotalTableCount())
        {
            UIManager.Instance?.ShowFloatingTextAtCamera("Đã mở khóa toàn bộ bàn của chi nhánh!", Color.yellow, 3f);
            return false;
        }

        if (EconomyTransactionHelper.TrySpendMoney(tableUnlockCost, showInsufficientFeedback: true, playCoinSound: true))
        {
            if (TableManager.Instance.UnlockNextTable())
            {
                UIManager.Instance?.ShowFloatingTextAtCamera("Mở thêm bàn mới thành công!", Color.green, 3f);

                float costMult = EconomyBalanceConfig.Default != null
                    ? EconomyBalanceConfig.Default.tableUnlockCostMultiplier
                    : CatCafe.Data.GameBalanceConfig.Data.tableUnlockCostMultiplier;
                tableUnlockCost = Mathf.Round(tableUnlockCost * costMult);
                if (CatCafe.Branches.BranchProgressionManager.Instance != null)
                {
                    CatCafe.Branches.BranchProgressionManager.Instance.SyncCurrentBranchTableCount(TableManager.Instance.GetUnlockedTableCount());
                }
                TutorialManager.Instance?.OnShopPurchasedExpansion();
                OnShopPurchased?.Invoke();
                SaveManager.Instance?.SaveGame();
                return true;
            }
            else
            {
                // Safety refund if table state changed between check and unlock
                MoneyManager.Instance?.AddMoney(tableUnlockCost);
            }
        }

        return false;
    }

    /// <summary>
    /// Mua gói thức ăn cao cấp làm no và tăng tối đa hạnh phúc cho toàn bộ mèo
    /// </summary>
    public bool BuyPremiumCatFood()
    {
        if (EconomyTransactionHelper.TrySpendMoney(premiumFoodCost, showInsufficientFeedback: true))
        {
            if (CatManager.Instance != null)
            {
                CatManager.Instance.FeedAllCats();
                foreach (var cat in CatManager.Instance.GetAllCats())
                {
                    if (cat != null)
                    {
                        cat.happiness = 100f;
                    }
                }
            }

            UIManager.Instance?.ShowFloatingTextAtCamera("Tất cả mèo đã được no nê & vui vẻ!", Color.yellow, 3f);

            OnShopPurchased?.Invoke();
            SaveManager.Instance?.SaveGame();
            return true;
        }

        return false;
    }
}
