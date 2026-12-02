using System.Collections.Generic;
using UnityEngine;

public class TableManager : MonoBehaviour
{
    public static TableManager Instance { get; private set; }

    [Header("Tables in Cafe")]
    [SerializeField] private List<TableSeat> allTables = new List<TableSeat>();
    public int maxAllowedTables = 12;

    public System.Action OnTableUpdated;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Tự động tìm tất cả bàn trong scene nếu danh sách đang trống
        if (allTables.Count == 0)
        {
            allTables.AddRange(FindObjectsByType<TableSeat>(FindObjectsSortMode.None));
        }
        SortTables();
    }

    private void SortTables()
    {
        allTables.RemoveAll(t => t == null);
        allTables.Sort((a, b) => a.tableId.CompareTo(b.tableId));
    }

    public void RegisterTable(TableSeat table)
    {
        if (table != null && !allTables.Contains(table))
        {
            allTables.Add(table);
            SortTables();
            OnTableUpdated?.Invoke();
        }
    }

    public void UnregisterTable(TableSeat table)
    {
        if (allTables.Contains(table))
        {
            allTables.Remove(table);
            OnTableUpdated?.Invoke();
        }
    }

    public TableSeat GetAvailableTable() => GetAvailableTable(false);

    /// <summary>
    /// Tìm một bàn còn trống và đã được mở khóa (ưu tiên bàn VIP nếu khách là VIP/Nhà phê bình).
    /// </summary>
    public TableSeat GetAvailableTable(bool preferVip)
    {
        if (preferVip)
        {
            foreach (var table in allTables)
            {
                if (table != null && table.isVipTable && table.IsAvailable())
                {
                    return table;
                }
            }
        }

        foreach (var table in allTables)
        {
            if (table != null && table.IsAvailable())
            {
                return table;
            }
        }
        return null;
    }

    public List<TableSeat> GetAllTables()
    {
        SortTables();
        return allTables;
    }

    /// <summary>
    /// Số bàn đã mở khóa
    /// </summary>
    public int GetUnlockedTableCount()
    {
        int count = 0;
        foreach (var table in allTables)
        {
            if (table != null && table.isUnlocked)
            {
                count++;
            }
        }
        return count;
    }

    /// <summary>
    /// Giới hạn số bàn tối đa theo Chi Nhánh hiện tại
    /// </summary>
    public void SetMaxAllowedTables(int maxTables)
    {
        maxAllowedTables = Mathf.Max(1, maxTables);
        SortTables();
        for (int i = 0; i < allTables.Count; i++)
        {
            if (allTables[i] != null && i >= maxAllowedTables && allTables[i].isUnlocked)
            {
                allTables[i].SetUnlocked(false);
            }
        }
        OnTableUpdated?.Invoke();
    }

    /// <summary>
    /// Mở khóa số lượng bàn theo dữ liệu Save hoặc Chi Nhánh (không vượt quá maxAllowedTables)
    /// </summary>
    public void SetUnlockedTables(int count)
    {
        SortTables();
        int clamped = Mathf.Clamp(count, 1, Mathf.Max(1, maxAllowedTables));
        for (int i = 0; i < allTables.Count; i++)
        {
            if (allTables[i] != null)
            {
                bool shouldUnlock = (i < clamped) && (i < maxAllowedTables);
                allTables[i].SetUnlocked(shouldUnlock);
            }
        }
        OnTableUpdated?.Invoke();
    }

    /// <summary>
    /// Mở khóa thêm một bàn tiếp theo trong quán (trong giới hạn chi nhánh)
    /// </summary>
    public bool UnlockNextTable()
    {
        SortTables();
        int limit = Mathf.Min(allTables.Count, maxAllowedTables);
        for (int i = 0; i < limit; i++)
        {
            if (allTables[i] != null && !allTables[i].isUnlocked)
            {
                allTables[i].SetUnlocked(true);
                OnTableUpdated?.Invoke();
                return true;
            }
        }
        return false;
    }

    public int GetTotalTableCount() => Mathf.Min(allTables.Count, maxAllowedTables);
    public int GetScenePhysicalTableCount() => allTables.Count;
}
