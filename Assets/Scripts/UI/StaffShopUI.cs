using CatCafe.Core;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StaffShopUI : MonoSingleton<StaffShopUI>
{

    [Header("UI References")]
    public GameObject panel;
    public Transform itemsContainer;
    public UnityEngine.UI.Button closeButton;

    protected override void OnSingletonAwake()
    {

        BuildUIHierarchyIfNeeded();
        if (panel != null) panel.SetActive(false);
    }

    private void Start()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseShop);
            closeButton.onClick.AddListener(CloseShop);
        }

        if (StaffManager.Instance != null)
        {
            StaffManager.Instance.OnStaffHired += HandleStaffHired;
        }
    }

    protected override void OnSingletonDestroy()
    {
        if (StaffManager.Instance != null)
        {
            StaffManager.Instance.OnStaffHired -= HandleStaffHired;
        }
    }

    private void HandleStaffHired(StaffData data)
    {
        RefreshUI();
    }

    private void BuildUIHierarchyIfNeeded()
    {
        if (panel != null && itemsContainer != null) return;

        Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
        var refs = UIModalBuilder.CreateScrollModal(
            canvas.transform,
            "StaffShop_WindowRoot",
            "TUYỂN DỤNG MÈO NHÂN VIÊN",
            new Vector2(680f, 520f),
            out _);

        panel = refs.root;
        itemsContainer = refs.content;
        closeButton = refs.closeButton;
    }

    public void OpenShop()
    {
        BuildUIHierarchyIfNeeded();
        if (panel != null)
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(CloseShop);
                closeButton.onClick.AddListener(CloseShop);
            }
            UIAnimationHelper.ShowModal(this, panel);
            UIAnimationHelper.AttachButtonMotion(panel);
            RefreshUI();
        }
    }

    public void CloseShop()
    {
        if (panel != null)
        {
            UIAnimationHelper.HideModal(this, panel);
        }
    }

    public void RefreshUI()
    {
        if (itemsContainer == null || StaffManager.Instance == null) return;

        foreach (Transform child in itemsContainer)
        {
            Destroy(child.gameObject);
        }

        foreach (var staff in StaffManager.Instance.allStaff)
        {
            CreateStaffCard(staff);
        }
    }

    private void CreateStaffCard(StaffData staff)
    {
        GameObject card = new GameObject($"StaffCard_{staff.staffId}");
        card.transform.SetParent(itemsContainer, false);

        RectTransform cardRt = card.AddComponent<RectTransform>();
        cardRt.sizeDelta = new Vector2(580f, 138f);

        var bg = card.AddComponent<UnityEngine.UI.Image>();
        bg.color = CatCafe.UI.UIDesignTokens.SurfaceElevated;

        var layout = card.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 10, 10);
        layout.spacing = 6f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        bool isHired = StaffManager.Instance.IsHired(staff.staffId);

        CreateText(card.transform, $"{staff.iconEmoji} {staff.staffName}", 19f, FontStyles.Bold, Color.white, 28f);
        CreateText(card.transform, $"{staff.description} <color=#FFD700>(+${staff.passiveIncomePerSec}/giây)</color>", 14f, FontStyles.Normal, CatCafe.UI.UIDesignTokens.TextPrimary, 40f);

        string btnLabel = isHired ? "Đã Đi Làm ": $"Thuê (${staff.costMoney:0})";
        Color btnColor = isHired ? CatCafe.UI.UIDesignTokens.Neutral : CatCafe.UI.UIDesignTokens.Primary;
        UnityEngine.UI.Button btn = UIModalBuilder.CreateButton(card.transform, "HireButton", btnLabel, btnColor, new Vector2(220f, 38f), 15f);
        btn.interactable = !isHired;
        btn.onClick.AddListener(() =>
        {
            StaffManager.Instance.HireStaff(staff.staffId);
        });
    }

    private TextMeshProUGUI CreateText(Transform parent, string content, float size, FontStyles style, Color color, float height)
    {
        GameObject obj = new GameObject("Text");
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, height);

        var tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }
}
