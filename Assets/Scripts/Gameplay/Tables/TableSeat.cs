using UnityEngine;

public enum TableState
{
    Empty,
    Occupied,
    WaitingFood,
    Eating,
    NeedsCleaning
}

public class TableSeat : MonoBehaviour
{
    [Header("Table Settings")]
    public int tableId = 1;
    public bool isUnlocked = true;
    public bool isVipTable = false;
    public Transform sitPoint;
    public Transform foodPoint;
    public GameObject foodVisual; // Model bánh/cafe hiển thị trên bàn

    [Header("Cat Affinity")]
    public float catDetectionRadius = 3.5f;

    public TableState CurrentState { get; private set; } = TableState.Empty;
    public CustomerAI CurrentCustomer { get; private set; }
    private Vector3 initialFoodScale = Vector3.one;
    private Coroutine foodPopRoutine;

    private void Awake()
    {
        if (sitPoint == null)
        {
            sitPoint = transform;
        }

        if (foodVisual != null)
        {
            initialFoodScale = foodVisual.transform.localScale;
            foodVisual.SetActive(false);
        }

        // Tự động đăng ký với TableManager nếu có
        if (TableManager.Instance != null)
        {
            TableManager.Instance.RegisterTable(this);
        }
    }

    private void Start()
    {
        // Đảm bảo được đăng ký sau khi TableManager đã khởi tạo
        if (TableManager.Instance != null)
        {
            TableManager.Instance.RegisterTable(this);
        }
    }

    private void OnDestroy()
    {
        if (TableManager.Instance != null)
        {
            TableManager.Instance.UnregisterTable(this);
        }
    }

    public bool IsAvailable()
    {
        return isUnlocked && CurrentState == TableState.Empty;
    }

    public void Occupy(CustomerAI customer)
    {
        CurrentCustomer = customer;
        CurrentState = TableState.Occupied;
    }

    public void OrderPlaced()
    {
        CurrentState = TableState.WaitingFood;
    }

    public void ServeFood()
    {
        CurrentState = TableState.Eating;
        if (foodVisual != null)
        {
            foodVisual.SetActive(true);
            if (foodPopRoutine != null) StopCoroutine(foodPopRoutine);
            foodPopRoutine = StartCoroutine(PopFoodRoutine());
        }
    }

    private System.Collections.IEnumerator PopFoodRoutine()
    {
        if (foodVisual == null) yield break;
        Transform t = foodVisual.transform;
        float elapsed = 0f;
        const float duration = 0.25f;
        Vector3 startScale = initialFoodScale * 0.2f;

        while (elapsed < duration)
        {
            if (foodVisual == null) yield break;
            elapsed += Time.deltaTime;
            float progress = UIAnimationHelper.EaseOutBack(elapsed / duration);
            t.localScale = Vector3.LerpUnclamped(startScale, initialFoodScale, progress);
            yield return null;
        }

        if (foodVisual != null) t.localScale = initialFoodScale;
        foodPopRoutine = null;
    }

    public void ReleaseSeat()
    {
        CurrentCustomer = null;
        CurrentState = TableState.Empty;
        if (foodPopRoutine != null)
        {
            StopCoroutine(foodPopRoutine);
            foodPopRoutine = null;
        }
        if (foodVisual != null)
        {
            foodVisual.transform.localScale = initialFoodScale;
            foodVisual.SetActive(false);
        }
    }

    public void SetUnlocked(bool unlocked)
    {
        if (!unlocked && CurrentCustomer != null)
        {
            CurrentCustomer.ForceLeaveTable();
            CurrentCustomer = null;
            CurrentState = TableState.Empty;
        }
        isUnlocked = unlocked;
        gameObject.SetActive(unlocked);
    }

    private static readonly Collider[] catHitsBuffer = new Collider[16];

    /// <summary>
    /// Kiểm tra xem hiện có bao nhiêu chú mèo đang ở gần bàn này (Tối ưu Non-allocating, 0 rác bộ nhớ)
    /// </summary>
    public int GetNearbyCatCount()
    {
        int count = 0;
        int hitCount = Physics.OverlapSphereNonAlloc(transform.position, catDetectionRadius, catHitsBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            Collider col = catHitsBuffer[i];
            if (col != null && (col.GetComponent<CatAI>() != null || col.GetComponentInParent<CatAI>() != null))
            {
                count++;
            }
        }
        return count;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, catDetectionRadius);
        if (sitPoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(sitPoint.position, 0.25f);
        }
    }
}
