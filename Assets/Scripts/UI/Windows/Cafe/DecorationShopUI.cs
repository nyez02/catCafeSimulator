using CatCafe.Localization;
using CatCafe.Core;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DecorationShopUI : MonoSingleton<DecorationShopUI>
{

    [Header("UI Panels")]
    public GameObject decorPanel;
    public Transform itemsContainer;
    public GameObject itemCardTemplate;
    public UnityEngine.UI.Button closeButton;

    private readonly List<GameObject> spawnedCards = new List<GameObject>();

    protected override void OnSingletonAwake()
    {

        if (itemCardTemplate != null)
        {
            itemCardTemplate.SetActive(false);
        }

        BuildUIHierarchyIfNeeded();

        if (decorPanel != null)
        {
            decorPanel.SetActive(false);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseShop);
            closeButton.onClick.AddListener(CloseShop);
        }
    }

    private void BuildUIHierarchyIfNeeded()
    {
        if (decorPanel != null && itemsContainer != null) return;

        Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
        var refs = UIModalBuilder.CreateScrollModal(
            canvas.transform,
            "DecorationShop_WindowRoot",
            LocalizationManager.Tr("decor_shop_title", "THƯƠNG XÁ BÀI TRÍ & PHÚC LỢI"),
            new Vector2(680f, 520f),
            out _);

        decorPanel = refs.root;
        itemsContainer = refs.content;
        closeButton = refs.closeButton;
    }

    public void OpenShop()
    {
        BuildUIHierarchyIfNeeded();
        if (decorPanel != null)
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(CloseShop);
                closeButton.onClick.AddListener(CloseShop);
            }
            UIAnimationHelper.ShowModal(this, decorPanel);
            UIAnimationHelper.AttachButtonMotion(decorPanel);
        }

        RefreshItems();
    }

    public void CloseShop()
    {
        if (decorPanel != null)
        {
            UIAnimationHelper.HideModal(this, decorPanel);
        }
    }

    public void RefreshItems()
    {
        ClearCards();

        if (DecorationManager.Instance == null || itemsContainer == null) return;

        foreach (var decor in DecorationManager.Instance.allDecorations)
        {
            CreateItemCard(decor);
        }
    }

    private void ClearCards()
    {
        foreach (var obj in spawnedCards)
        {
            if (obj != null) Destroy(obj);
        }
        spawnedCards.Clear();
    }

    private void CreateItemCard(DecorationItem decor)
    {
        if (decor == null) return;

        bool isUnlocked = DecorationManager.Instance.IsUnlocked(decor.id);
        string costStr = decor.costGems > 0
            ? $"${decor.costMoney:0} & {decor.costGems}"
            : $"${decor.costMoney:0}";

        GameObject card;
        if (itemCardTemplate != null)
        {
            card = Instantiate(itemCardTemplate, itemsContainer);
            card.SetActive(true);
            var tmPro = card.GetComponentInChildren<TextMeshProUGUI>();
            if (tmPro != null)
            {
                string statusStr = isUnlocked ? "<color=green> ĐÃ SỞ HỮU</color>": $"<color=yellow>{costStr}</color>";
                tmPro.text = $"<b>{decor.itemName}</b>\n{decor.description}\nTrạng thái: {statusStr}";
            }
        }
        else
        {
            card = new GameObject($"DecorCard_{decor.id}");
            card.transform.SetParent(itemsContainer, false);
            RectTransform rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(580f, 88f);

            UnityEngine.UI.Image bg = card.AddComponent<UnityEngine.UI.Image>();
            bg.color = isUnlocked ? CatCafe.UI.UIDesignTokens.SurfaceElevated : CatCafe.UI.UIDesignTokens.SurfaceElevated;

            HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 10, 10);
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            TextMeshProUGUI infoTxt = UIModalBuilder.CreateTMPText(
                card.transform,
                "Info",
                $"<b>{decor.itemName}</b>\n<color=#CFD8DC>{decor.description}</color>",
                15f,
                Color.white);
            infoTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 68f);

            UIModalBuilder.CreateButton(
                card.transform,
                "BuyBtn",
                isUnlocked ? "Đã có": costStr,
                isUnlocked ? CatCafe.UI.UIDesignTokens.Neutral : CatCafe.UI.UIDesignTokens.AccentPurple,
                new Vector2(140f, 46f),
                15f);
        }

        var btn = card.GetComponentInChildren<UnityEngine.UI.Button>();
        if (btn != null)
        {
            if (btn.GetComponent<UIButtonMotion>() == null) btn.gameObject.AddComponent<UIButtonMotion>();
            btn.interactable = !isUnlocked;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                if (DecorationManager.Instance.BuyDecoration(decor.id))
                {
                    RefreshItems();
                }
            });
        }

        spawnedCards.Add(card);
    }
}
