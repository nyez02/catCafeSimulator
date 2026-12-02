using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class CatAlbumUI : MonoBehaviour
{
    public static CatAlbumUI Instance { get; private set; }

    [Header("UI References")]
    public GameObject albumPanel;
    public Transform catCardsContainer;
    public GameObject catCardPrefab;
    public TextMeshProUGUI totalCatsText;
    public UnityEngine.UI.Button closeButton;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildUIHierarchyIfNeeded();
        if (albumPanel != null) albumPanel.SetActive(false);
    }

    private void Start()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseAlbum);
            closeButton.onClick.AddListener(CloseAlbum);
        }
    }

    private void BuildUIHierarchyIfNeeded()
    {
        if (albumPanel != null && catCardsContainer != null) return;

        Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
        var refs = UIModalBuilder.CreateScrollModal(
            canvas.transform,
            "CatAlbum_WindowRoot",
            "BỘ SƯU TẬP MÈO CƯNG",
            new Vector2(680f, 520f),
            out ScrollRect scrollRect);

        albumPanel = refs.root;
        catCardsContainer = refs.content;
        closeButton = refs.closeButton;

        if (scrollRect != null)
        {
            scrollRect.GetComponent<RectTransform>().offsetMax = new Vector2(-22f, -102f);
        }

        totalCatsText = UIModalBuilder.CreateTMPText(refs.dialog.transform, "TotalCatsText", "Tổng số bé mèo: 0", 16f, new Color(0.98f, 0.85f, 0.48f), TextAlignmentOptions.Center);
        RectTransform tRt = totalCatsText.GetComponent<RectTransform>();
        tRt.anchorMin = new Vector2(0f, 1f);
        tRt.anchorMax = new Vector2(1f, 1f);
        tRt.pivot = new Vector2(0.5f, 1f);
        tRt.anchoredPosition = new Vector2(0f, -64f);
        tRt.sizeDelta = new Vector2(-40f, 30f);
    }

    public void ToggleAlbum()
    {
        BuildUIHierarchyIfNeeded();
        if (albumPanel != null)
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(CloseAlbum);
                closeButton.onClick.AddListener(CloseAlbum);
            }

            bool isOpen = !albumPanel.activeSelf;
            if (isOpen)
            {
                UIAnimationHelper.ShowModal(this, albumPanel);
                UIAnimationHelper.AttachButtonMotion(albumPanel);
                RefreshAlbumView();
            }
            else
            {
                UIAnimationHelper.HideModal(this, albumPanel);
            }
        }
    }

    public void RefreshAlbumView()
    {
        if (CatManager.Instance == null) return;

        List<CatAI> allCats = CatManager.Instance.GetAllCats();
        if (totalCatsText != null)
        {
            totalCatsText.text = $"Tổng số bé mèo trong quán: {allCats.Count}";
        }

        if (catCardsContainer == null) return;

        foreach (Transform child in catCardsContainer)
        {
            Destroy(child.gameObject);
        }

        foreach (var cat in allCats)
        {
            if (cat == null) continue;

            if (catCardPrefab != null)
            {
                GameObject cardObj = Instantiate(catCardPrefab, catCardsContainer);
                TextMeshProUGUI[] texts = cardObj.GetComponentsInChildren<TextMeshProUGUI>();
                if (texts.Length > 0) texts[0].text = cat.catName;
                if (texts.Length > 1) texts[1].text = $"Đói: {cat.hunger:0}% | Vui vẻ: {cat.happiness:0}%";
            }
            else
            {
                GameObject card = new GameObject($"CatCard_{cat.catName}");
                card.transform.SetParent(catCardsContainer, false);
                card.AddComponent<RectTransform>().sizeDelta = new Vector2(580f, 76f);
                card.AddComponent<UnityEngine.UI.Image>().color = new Color(0.16f, 0.20f, 0.28f, 0.92f);

                HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(16, 16, 8, 8);
                hlg.spacing = 12f;
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = false;
                hlg.childControlHeight = true;

                string breedStr = cat.catData != null ? cat.catData.breed : "Mèo Nhà";
                TextMeshProUGUI info = UIModalBuilder.CreateTMPText(
                    card.transform,
                    "Info",
                    $"<b> {cat.catName}</b> <color=#FFD54F>({breedStr})</color>\nĐói: {cat.hunger:0}% | Hạnh phúc: {cat.happiness:0}% | Trạng thái: {cat.currentState}",
                    15f,
                    Color.white);
                info.GetComponent<RectTransform>().sizeDelta = new Vector2(315f, 58f);

                UnityEngine.UI.Button petBtn = UIModalBuilder.CreateButton(card.transform, "PetBtn", "Vuốt", new Color(0.92f, 0.44f, 0.62f), new Vector2(105f, 42f), 14f);
                CatAI capturedCat = cat;
                petBtn.onClick.AddListener(() =>
                {
                    if (capturedCat != null)
                    {
                        capturedCat.Pet();
                        RefreshAlbumView();
                    }
                });

                UnityEngine.UI.Button wardrobeBtn = UIModalBuilder.CreateButton(card.transform, "WardrobeBtn", "Tủ Đồ", new Color(0.55f, 0.42f, 0.86f), new Vector2(105f, 42f), 14f);
                wardrobeBtn.onClick.AddListener(() =>
                {
                    if (capturedCat != null)
                    {
                        CatCafe.UI.CatWardrobeUI.Show(capturedCat.catName);
                    }
                });
            }
        }
    }

    public void CloseAlbum()
    {
        if (albumPanel != null)
        {
            UIAnimationHelper.HideModal(this, albumPanel);
        }
    }
}
