using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DailyQuestUI : MonoBehaviour
{
    public static DailyQuestUI Instance { get; private set; }

    [Header("UI Panels")]
    public GameObject questPanel;
    public Transform questsContainer;
    public GameObject questCardTemplate;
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

        if (questCardTemplate != null)
        {
            questCardTemplate.SetActive(false);
        }

        BuildUIHierarchyIfNeeded();

        if (questPanel != null)
        {
            questPanel.SetActive(false);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseQuestPanel);
            closeButton.onClick.AddListener(CloseQuestPanel);
        }
    }

    private void Start()
    {
        if (DailyQuestManager.Instance != null)
        {
            DailyQuestManager.Instance.OnQuestsUpdated += RefreshQuestUI;
        }
    }

    private void OnDestroy()
    {
        if (DailyQuestManager.Instance != null)
        {
            DailyQuestManager.Instance.OnQuestsUpdated -= RefreshQuestUI;
        }
    }

    private void BuildUIHierarchyIfNeeded()
    {
        if (questPanel != null && questsContainer != null) return;

        Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
        var refs = UIModalBuilder.CreateScrollModal(
            canvas.transform,
            "DailyQuest_WindowRoot",
            "📜 NHIỆM VỤ HÀNG NGÀY",
            new Vector2(680f, 520f),
            out _);

        questPanel = refs.root;
        questsContainer = refs.content;
        closeButton = refs.closeButton;
    }

    public void OpenQuestPanel()
    {
        BuildUIHierarchyIfNeeded();
        if (questPanel != null)
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(CloseQuestPanel);
                closeButton.onClick.AddListener(CloseQuestPanel);
            }
            UIAnimationHelper.ShowModal(this, questPanel);
            UIAnimationHelper.AttachButtonMotion(questPanel);
        }

        RefreshQuestUI();
    }

    public void CloseQuestPanel()
    {
        if (questPanel != null)
        {
            UIAnimationHelper.HideModal(this, questPanel);
        }
    }

    public void RefreshQuestUI()
    {
        ClearCards();

        if (DailyQuestManager.Instance == null || questsContainer == null) return;

        foreach (var quest in DailyQuestManager.Instance.quests)
        {
            CreateQuestCard(quest);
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

    private void CreateQuestCard(DailyQuest quest)
    {
        if (quest == null) return;

        GameObject card;
        if (questCardTemplate != null)
        {
            card = Instantiate(questCardTemplate, questsContainer);
            card.SetActive(true);
            var tmPro = card.GetComponentInChildren<TextMeshProUGUI>();
            if (tmPro != null)
            {
                string status = quest.isClaimed
                    ? "<color=grey>✓ ĐÃ NHẬN</color>"
                    : (quest.IsCompleted ? "<color=green>NHẬN THƯỞNG</color>" : $"<color=yellow>{quest.currentCount}/{quest.targetCount}</color>");

                tmPro.text = $"<b>{quest.title}</b>\nTiến độ: {status}\nThưởng: +${quest.rewardMoney:0} & +{quest.rewardGems}🐾";
            }
        }
        else
        {
            card = new GameObject($"QuestCard_{quest.id}");
            card.transform.SetParent(questsContainer, false);
            RectTransform rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(580f, 82f);

            UnityEngine.UI.Image bg = card.AddComponent<UnityEngine.UI.Image>();
            bg.color = quest.isClaimed ? new Color(0.14f, 0.16f, 0.22f, 0.7f) : new Color(0.16f, 0.20f, 0.30f, 0.92f);

            HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 8, 8);
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            TextMeshProUGUI infoTxt = UIModalBuilder.CreateTMPText(
                card.transform,
                "Info",
                $"<b>{quest.title}</b>\n<color=#81D4FA>Tiến độ: {quest.currentCount}/{quest.targetCount}</color> | <color=#FFD54F>+${quest.rewardMoney:0} & +{quest.rewardGems}🐾</color>",
                15f,
                Color.white);
            infoTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 64f);

            string btnLabel = quest.isClaimed ? "✓ Đã nhận" : (quest.IsCompleted ? "Nhận 🎁" : "Đang làm");
            Color btnColor = quest.isClaimed
                ? new Color(0.35f, 0.38f, 0.42f)
                : (quest.IsCompleted ? new Color(0.22f, 0.72f, 0.35f) : new Color(0.30f, 0.36f, 0.48f));
            UIModalBuilder.CreateButton(card.transform, "ClaimBtn", btnLabel, btnColor, new Vector2(140f, 44f), 15f);
        }

        var btn = card.GetComponentInChildren<UnityEngine.UI.Button>();
        if (btn != null)
        {
            if (btn.GetComponent<UIButtonMotion>() == null) btn.gameObject.AddComponent<UIButtonMotion>();
            btn.interactable = quest.IsCompleted && !quest.isClaimed;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                DailyQuestManager.Instance.ClaimQuestReward(quest.id);
            });
        }

        spawnedCards.Add(card);
    }
}
