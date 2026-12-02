using UnityEngine;

public class ShopManager : MonoBehaviour
{
    public static ShopManager Instance { get; private set; }

    [Header("Upgrade Costs")]
    public float tableUnlockCost = 100f;
    public float premiumFoodCost = 30f;

    public System.Action OnShopPurchased;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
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

        if (MoneyManager.Instance != null && MoneyManager.Instance.SpendMoney(data.purchaseCost))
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

        UIManager.Instance?.ShowFloatingTextAtCamera("Không đủ tiền!", Color.red, 3f);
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

        if (MoneyManager.Instance != null && MoneyManager.Instance.SpendMoney(tableUnlockCost))
        {
            if (TableManager.Instance != null && TableManager.Instance.UnlockNextTable())
            {
                if (SoundManager.Instance != null)
                {
                    SoundManager.Instance.PlayCoin();
                }

                UIManager.Instance?.ShowFloatingTextAtCamera("Mở thêm bàn mới thành công!", Color.green, 3f);

                tableUnlockCost = Mathf.Round(tableUnlockCost * CatCafe.Data.GameBalanceConfig.Data.tableUnlockCostMultiplier);
                if (CatCafe.Branches.BranchProgressionManager.Instance != null && TableManager.Instance != null)
                {
                    CatCafe.Branches.BranchProgressionManager.Instance.SyncCurrentBranchTableCount(TableManager.Instance.GetUnlockedTableCount());
                }
                TutorialManager.Instance?.OnShopPurchasedExpansion();
                OnShopPurchased?.Invoke();
                SaveManager.Instance?.SaveGame();
                return true;
            }
        }

        UIManager.Instance?.ShowFloatingTextAtCamera("Không đủ tiền hoặc đã hết bàn!", Color.red, 3f);
        return false;
    }

    /// <summary>
    /// Mua gói thức ăn cao cấp làm no và tăng tối đa hạnh phúc cho toàn bộ mèo
    /// </summary>
    public bool BuyPremiumCatFood()
    {
        if (MoneyManager.Instance != null && MoneyManager.Instance.SpendMoney(premiumFoodCost))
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

        UIManager.Instance?.ShowFloatingTextAtCamera("Không đủ tiền mua thức ăn!", Color.red, 3f);
        return false;
    }
}
