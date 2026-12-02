using System;
using System.Collections.Generic;
using UnityEngine;

public class DecorationManager : MonoBehaviour
{
    public static DecorationManager Instance { get; private set; }

    [Header("Catalog")]
    public List<DecorationItem> allDecorations = new List<DecorationItem>();

    [Header("Unlocked State")]
    public List<string> unlockedDecorationIds = new List<string>();

    public event Action<DecorationItem> OnDecorationUnlocked;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        EnsureDefaultCatalog();
    }

    private void EnsureDefaultCatalog()
    {
        // Khởi tạo danh mục mặc định nếu chưa gán trong Inspector
        if (allDecorations.Count == 0)
        {
            var item1 = ScriptableObject.CreateInstance<DecorationItem>();
            item1.id = "scratch_post";
            item1.itemName = "Cột Cào Móng Gỗ Mun";
            item1.description = "Mèo thích cào móng vào đây. Tăng +50% hạnh phúc khi vuốt ve mèo.";
            item1.costMoney = 150f;
            item1.buffType = DecorationBuffType.CatHappinessGainBonus;
            item1.buffValue = 50f;
            allDecorations.Add(item1);

            var item2 = ScriptableObject.CreateInstance<DecorationItem>();
            item2.id = "cat_cushion";
            item2.itemName = "Đệm Lười Bông Xù";
            item2.description = "Chỗ ngủ êm ái cho mèo. Tăng +25% thu nhập khi bạn vắng nhà (Offline).";
            item2.costMoney = 250f;
            item2.buffType = DecorationBuffType.OfflineEarningsBonus;
            item2.buffValue = 25f;
            allDecorations.Add(item2);

            var item3 = ScriptableObject.CreateInstance<DecorationItem>();
            item3.id = "cozy_chandelier";
            item3.itemName = "Đèn Chùm Ấm Cúng";
            item3.description = "Không gian quán ấm áp hơn. Khách tip thêm +20% tiền cho mèo.";
            item3.costMoney = 400f;
            item3.buffType = DecorationBuffType.TipBonusPercent;
            item3.buffValue = 20f;
            allDecorations.Add(item3);

            var item4 = ScriptableObject.CreateInstance<DecorationItem>();
            item4.id = "royal_cat_tree";
            item4.itemName = "Tháp Mèo Hoàng Gia";
            item4.description = "Đỉnh cao vui chơi cho mèo. Tăng thêm +$100 sức chứa cho Hũ Hụi Mèo.";
            item4.costMoney = 650f;
            item4.costGems = 10;
            item4.buffType = DecorationBuffType.HuiBankCapacityBonus;
            item4.buffValue = 100f;
            allDecorations.Add(item4);

            var item5 = ScriptableObject.CreateInstance<DecorationItem>();
            item5.id = "coconut_umbrella";
            item5.itemName = "Ô Che Nắng Nhiệt Đới";
            item5.description = "Che mát cho chi nhánh Bãi Biển (+50% chống nắng nóng), giúp khách đỡ mất kiên nhẫn.";
            item5.costMoney = 180f;
            item5.buffType = DecorationBuffType.CoolingProtection;
            item5.buffValue = 50f;
            allDecorations.Add(item5);

            var item6 = ScriptableObject.CreateInstance<DecorationItem>();
            item6.id = "beach_cooling_fan";
            item6.itemName = "Quạt Phun Sương Biển Xanh";
            item6.description = "Làm mát hoàn toàn (+100% chống nắng nóng) cho chi nhánh Quán Cà Phê Bãi Biển!";
            item6.costMoney = 340f;
            item6.costGems = 5;
            item6.buffType = DecorationBuffType.CoolingProtection;
            item6.buffValue = 100f;
            allDecorations.Add(item6);
        }
    }

    public bool IsUnlocked(string decorId)
    {
        return unlockedDecorationIds.Contains(decorId);
    }

    public bool BuyDecoration(string decorId)
    {
        DecorationItem item = allDecorations.Find(d => d.id == decorId);
        if (item == null) return false;

        if (IsUnlocked(decorId))
        {
            UIManager.Instance?.ShowFloatingTextAtCamera("Đã sở hữu vật phẩm này rồi!", Color.yellow, 2f);
            return false;
        }

        // Kiểm tra tiền
        if (MoneyManager.Instance != null && MoneyManager.Instance.CurrentMoney < item.costMoney)
        {
            UIManager.Instance?.ShowFloatingTextAtCamera("Không đủ tiền mua nội thất!", Color.red, 2f);
            return false;
        }

        // Kiểm tra kim cương (nếu có yêu cầu)
        if (item.costGems > 0 && GameManager.Instance != null && GameManager.Instance.pawGems < item.costGems)
        {
            UIManager.Instance?.ShowFloatingTextAtCamera("Không đủ Kim Cương Mèo!", Color.red, 2f);
            return false;
        }

        // Trừ tiền & kim cương
        if (MoneyManager.Instance != null && item.costMoney > 0)
        {
            MoneyManager.Instance.SpendMoney(item.costMoney);
        }

        if (GameManager.Instance != null && item.costGems > 0)
        {
            GameManager.Instance.SpendGems(item.costGems);
        }

        unlockedDecorationIds.Add(decorId);
        OnDecorationUnlocked?.Invoke(item);

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayCoin();
        }

        UIManager.Instance?.ShowFloatingTextAtCamera($"✨ Mở Khóa: {item.itemName}!", Color.green, 2f);

        // Lưu game ngay lập tức
        SaveManager.Instance?.SaveGame();
        return true;
    }

    // --- Buff Calculators ---

    private float SumBuff(DecorationBuffType buffType)
    {
        float total = 0f;
        foreach (var id in unlockedDecorationIds)
        {
            var item = allDecorations.Find(d => d != null && d.id == id);
            if (item != null && item.buffType == buffType)
            {
                total += item.buffValue;
            }
        }
        return total;
    }

    public float GetTipBonusMultiplier() => 1f + (SumBuff(DecorationBuffType.TipBonusPercent) / 100f);

    public float GetOfflineBonusMultiplier() => 1f + (SumBuff(DecorationBuffType.OfflineEarningsBonus) / 100f);

    public float GetCatHappinessBonus() => SumBuff(DecorationBuffType.CatHappinessGainBonus);

    public float GetHuiCapacityBonus() => SumBuff(DecorationBuffType.HuiBankCapacityBonus);

    public float GetCoolingProtectionPercent() => Mathf.Clamp(SumBuff(DecorationBuffType.CoolingProtection), 0f, 100f);

    public bool HasCoolingDecoration() => GetCoolingProtectionPercent() >= 50f;
}
