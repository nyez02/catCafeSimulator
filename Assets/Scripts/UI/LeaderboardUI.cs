using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LeaderboardUI : MonoBehaviour
{
    public static LeaderboardUI Instance { get; private set; }

    [Header("Panels & Containers")]
    public GameObject leaderboardPanel;
    public Transform entriesContainer;
    public GameObject entryTemplate;

    [Header("Player Info Controls")]
    public TMP_InputField nameInputField;
    public UnityEngine.UI.Button updateNameButton;

    [Header("Status & Actions")]
    public TextMeshProUGUI statusText;
    public UnityEngine.UI.Button refreshButton;
    public UnityEngine.UI.Button closeButton;

    private readonly List<GameObject> spawnedEntries = new List<GameObject>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (entryTemplate != null)
        {
            entryTemplate.SetActive(false);
        }

        BuildUIHierarchyIfNeeded();

        if (leaderboardPanel != null)
        {
            leaderboardPanel.SetActive(false);
        }

        BindButtonListeners();
    }

    private void Start()
    {
        if (nameInputField != null && FirebaseManager.Instance != null)
        {
            nameInputField.text = FirebaseManager.Instance.playerName;
        }
    }

    private void BindButtonListeners()
    {
        if (updateNameButton != null)
        {
            updateNameButton.onClick.RemoveListener(OnUpdateNameClicked);
            updateNameButton.onClick.AddListener(OnUpdateNameClicked);
        }

        if (refreshButton != null)
        {
            refreshButton.onClick.RemoveListener(RefreshLeaderboard);
            refreshButton.onClick.AddListener(RefreshLeaderboard);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseLeaderboard);
            closeButton.onClick.AddListener(CloseLeaderboard);
        }
    }

    private void BuildUIHierarchyIfNeeded()
    {
        if (leaderboardPanel != null && entriesContainer != null) return;

        Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
        var refs = UIModalBuilder.CreateScrollModal(
            canvas.transform,
            "Leaderboard_WindowRoot",
            "🏆 BẢNG XẾP HẠNG CHỦ QUÁN MÈO",
            new Vector2(680f, 540f),
            out ScrollRect scrollRect);

        leaderboardPanel = refs.root;
        entriesContainer = refs.content;
        closeButton = refs.closeButton;

        // Điều chỉnh ScrollArea chừa chỗ cho thanh đổi tên ở trên và status ở dưới
        if (scrollRect != null)
        {
            RectTransform sRt = scrollRect.GetComponent<RectTransform>();
            sRt.offsetMin = new Vector2(22f, 52f);
            sRt.offsetMax = new Vector2(-22f, -124f);
        }

        // Header đổi tên & làm mới
        GameObject topBar = new GameObject("NameBar");
        topBar.transform.SetParent(refs.dialog.transform, false);
        RectTransform topRt = topBar.AddComponent<RectTransform>();
        topRt.anchorMin = new Vector2(0f, 1f);
        topRt.anchorMax = new Vector2(1f, 1f);
        topRt.pivot = new Vector2(0.5f, 1f);
        topRt.anchoredPosition = new Vector2(0f, -66f);
        topRt.sizeDelta = new Vector2(-44f, 44f);

        HorizontalLayoutGroup hlg = topBar.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8f;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;

        // InputField
        GameObject inputObj = new GameObject("NameInput");
        inputObj.transform.SetParent(topBar.transform, false);
        inputObj.AddComponent<RectTransform>().sizeDelta = new Vector2(360f, 42f);
        inputObj.AddComponent<UnityEngine.UI.Image>().color = new Color(0.18f, 0.22f, 0.32f, 0.95f);

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(inputObj.transform, false);
        RectTransform txtRt = txtObj.AddComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(10f, 4f);
        txtRt.offsetMax = new Vector2(-10f, -4f);
        TextMeshProUGUI inputTxt = txtObj.AddComponent<TextMeshProUGUI>();
        inputTxt.fontSize = 16f;
        inputTxt.color = Color.white;
        inputTxt.alignment = TextAlignmentOptions.MidlineLeft;

        nameInputField = inputObj.AddComponent<TMP_InputField>();
        nameInputField.textComponent = inputTxt;

        updateNameButton = UIModalBuilder.CreateButton(topBar.transform, "UpdateNameBtn", "✏️ Lưu Tên", new Color(0.24f, 0.62f, 0.88f), new Vector2(120f, 42f), 14f);
        refreshButton = UIModalBuilder.CreateButton(topBar.transform, "RefreshBtn", "🔄 Tải Lại", new Color(0.92f, 0.58f, 0.20f), new Vector2(115f, 42f), 14f);

        // Status text ở dưới
        statusText = UIModalBuilder.CreateTMPText(refs.dialog.transform, "StatusText", "", 15f, new Color(0.85f, 0.88f, 0.95f), TextAlignmentOptions.Center);
        RectTransform stRt = statusText.GetComponent<RectTransform>();
        stRt.anchorMin = new Vector2(0f, 0f);
        stRt.anchorMax = new Vector2(1f, 0f);
        stRt.pivot = new Vector2(0.5f, 0f);
        stRt.anchoredPosition = new Vector2(0f, 12f);
        stRt.sizeDelta = new Vector2(-40f, 32f);
    }

    public void OpenLeaderboard()
    {
        BuildUIHierarchyIfNeeded();
        BindButtonListeners();

        if (leaderboardPanel != null)
        {
            UIAnimationHelper.ShowModal(this, leaderboardPanel);
            UIAnimationHelper.AttachButtonMotion(leaderboardPanel);
        }

        if (nameInputField != null && FirebaseManager.Instance != null)
        {
            nameInputField.text = FirebaseManager.Instance.playerName;
        }

        RefreshLeaderboard();
    }

    public void CloseLeaderboard()
    {
        if (leaderboardPanel != null)
        {
            UIAnimationHelper.HideModal(this, leaderboardPanel);
        }
    }

    public void OnUpdateNameClicked()
    {
        if (nameInputField != null && !string.IsNullOrWhiteSpace(nameInputField.text))
        {
            string newName = nameInputField.text.Trim();
            if (FirebaseManager.Instance != null)
            {
                FirebaseManager.Instance.SetPlayerName(newName);
                if (LevelManager.Instance != null && MoneyManager.Instance != null && CatManager.Instance != null)
                {
                    FirebaseManager.Instance.SubmitScoreToLeaderboard(
                        LevelManager.Instance.cafeLevel,
                        MoneyManager.Instance.CurrentMoney,
                        CatManager.Instance.GetCatCount()
                    );
                }
            }

            UIManager.Instance?.ShowFloatingTextAtCamera($"Đã đổi tên: {newName}!", Color.cyan, 2f);
            RefreshLeaderboard();
        }
    }

    public void RefreshLeaderboard()
    {
        ClearEntries();

        if (statusText != null)
        {
            statusText.text = "Đang tải bảng xếp hạng từ đám mây...";
        }

        if (FirebaseManager.Instance == null || !FirebaseManager.Instance.isInitialized)
        {
            if (statusText != null)
            {
                statusText.text = "Chế độ Ngoại tuyến: Hiển thị thành tích quán của bạn.";
            }

            // Fallback hiển thị entry local của chính người chơi để UI không trống
            LeaderboardEntry localEntry = new LeaderboardEntry
            {
                playerName = FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : "Chủ Quán Mèo",
                cafeLevel = LevelManager.Instance != null ? LevelManager.Instance.cafeLevel : 1,
                totalMoney = MoneyManager.Instance != null ? MoneyManager.Instance.CurrentMoney : 0f,
                catCount = CatManager.Instance != null ? CatManager.Instance.GetCatCount() : 0
            };
            CreateEntryRow(1, localEntry);
            return;
        }

        FirebaseManager.Instance.FetchLeaderboard(20, entries =>
        {
            if (statusText != null)
            {
                statusText.text = (entries == null || entries.Count == 0) ? "Chưa có dữ liệu bảng xếp hạng." : "";
            }

            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    CreateEntryRow(i + 1, entries[i]);
                }
            }
        });
    }

    private void ClearEntries()
    {
        foreach (var obj in spawnedEntries)
        {
            if (obj != null) Destroy(obj);
        }
        spawnedEntries.Clear();
    }

    private void CreateEntryRow(int rank, LeaderboardEntry entry)
    {
        if (entriesContainer == null) return;

        GameObject row;
        if (entryTemplate != null)
        {
            row = Instantiate(entryTemplate, entriesContainer);
            row.SetActive(true);
        }
        else
        {
            row = new GameObject($"Rank_{rank}");
            row.transform.SetParent(entriesContainer, false);
            row.AddComponent<RectTransform>().sizeDelta = new Vector2(580f, 48f);
            row.AddComponent<UnityEngine.UI.Image>().color = new Color(0.15f, 0.19f, 0.28f, 0.85f);

            var text = UIModalBuilder.CreateTMPText(row.transform, "RowText", "", 17f, Color.white, TextAlignmentOptions.MidlineLeft);
            RectTransform trt = text.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(14f, 4f);
            trt.offsetMax = new Vector2(-14f, -4f);
            text.color = rank switch
            {
                1 => new Color(1f, 0.85f, 0.2f),
                2 => new Color(0.85f, 0.85f, 0.9f),
                3 => new Color(0.8f, 0.5f, 0.2f),
                _ => Color.white
            };
        }

        var tmPro = row.GetComponentInChildren<TextMeshProUGUI>();
        if (tmPro != null)
        {
            string medal = rank switch
            {
                1 => "🥇",
                2 => "🥈",
                3 => "🥉",
                _ => $"#{rank}"
            };

            tmPro.text = $"{medal} {entry.playerName} | Cấp: Lv.{entry.cafeLevel} | Tài sản: ${entry.totalMoney:0} | Mèo: {entry.catCount} 🐾";
        }

        spawnedEntries.Add(row);
    }
}
