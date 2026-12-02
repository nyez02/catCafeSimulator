using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AchievementUI : MonoBehaviour
{
    public static AchievementUI Instance { get; private set; }

    [Header("UI References")]
    public GameObject achievementPanel;
    public Transform container;
    public UnityEngine.UI.Button closeButton;

    private readonly List<GameObject> spawnedCards = new List<GameObject>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        BuildUIHierarchyIfNeeded();
        if (achievementPanel != null) achievementPanel.SetActive(false);
    }

    private void Start()
    {
        if (AchievementManager.Instance != null)
        {
            AchievementManager.Instance.OnAchievementsUpdated += RefreshUI;
        }
    }

    private void OnDestroy()
    {
        if (AchievementManager.Instance != null)
        {
            AchievementManager.Instance.OnAchievementsUpdated -= RefreshUI;
        }
    }

    private void BuildUIHierarchyIfNeeded()
    {
        if (achievementPanel != null && container != null) return;

        Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
        var refs = UIModalBuilder.CreateScrollModal(
            canvas.transform,
            "Achievements_WindowRoot",
            "🏅 THÀNH TỰU QUÁN CÀ PHÊ MÈO",
            new Vector2(680f, 520f),
            out _);

        achievementPanel = refs.root;
        container = refs.content;
        closeButton = refs.closeButton;
    }

    public void OpenPanel()
    {
        BuildUIHierarchyIfNeeded();
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(ClosePanel);
            closeButton.onClick.AddListener(ClosePanel);
        }

        if (achievementPanel != null)
        {
            UIAnimationHelper.ShowModal(this, achievementPanel);
            UIAnimationHelper.AttachButtonMotion(achievementPanel);
            RefreshUI();
        }
    }

    public void ClosePanel()
    {
        if (achievementPanel != null)
        {
            UIAnimationHelper.HideModal(this, achievementPanel);
        }
    }

    public void RefreshUI()
    {
        for (int i = 0; i < spawnedCards.Count; i++)
        {
            if (spawnedCards[i] != null) Destroy(spawnedCards[i]);
        }
        spawnedCards.Clear();

        if (container == null || AchievementManager.Instance == null) return;

        foreach (Achievement ach in AchievementManager.Instance.achievements)
        {
            if (ach == null) continue;

            GameObject card = new GameObject($"AchCard_{ach.id}");
            card.transform.SetParent(container, false);
            card.AddComponent<RectTransform>().sizeDelta = new Vector2(580f, 80f);
            card.AddComponent<UnityEngine.UI.Image>().color = ach.isClaimed
                ? new Color(0.14f, 0.16f, 0.22f, 0.72f)
                : new Color(0.16f, 0.20f, 0.30f, 0.92f);

            HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 8, 8);
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            int clamped = Mathf.Min(ach.currentProgress, ach.targetProgress);
            TextMeshProUGUI info = UIModalBuilder.CreateTMPText(
                card.transform,
                "Info",
                $"<b>{ach.title}</b> <color=#81D4FA>({clamped}/{ach.targetProgress})</color>\n<color=#CFD8DC>{ach.description}</color> | <color=#FFD54F>+{ach.rewardGems} 🐾</color>",
                14f,
                Color.white);
            info.GetComponent<RectTransform>().sizeDelta = new Vector2(405f, 62f);

            string btnLabel = ach.isClaimed ? "✓ Đã nhận" : (ach.IsCompleted ? "Nhận 🎁" : "Chưa xong");
            Color btnColor = ach.isClaimed
                ? new Color(0.35f, 0.38f, 0.42f)
                : (ach.IsCompleted ? new Color(0.22f, 0.72f, 0.35f) : new Color(0.30f, 0.36f, 0.48f));

            UnityEngine.UI.Button btn = UIModalBuilder.CreateButton(card.transform, "ClaimBtn", btnLabel, btnColor, new Vector2(130f, 44f), 14f);
            btn.interactable = ach.IsCompleted && !ach.isClaimed;
            string capturedId = ach.id;
            btn.onClick.AddListener(() =>
            {
                AchievementManager.Instance.ClaimReward(capturedId);
            });

            spawnedCards.Add(card);
        }
    }
}
