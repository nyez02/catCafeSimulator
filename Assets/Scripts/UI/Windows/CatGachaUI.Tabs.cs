using CatCafe.Gacha;
using CatCafe.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCafe.UI
{
    public partial class CatGachaUI
    {
        private void BuildBreakthroughSection(CatGachaManager mgr)
        {
            TextMeshProUGUI intro = UIModalBuilder.CreateTMPText(
                contentRoot, "BreakthroughIntro",
                LocalizationManager.Tr("gacha.breakthrough.intro", "Dùng Linh Hồn Sao thu được khi trùng mèo để đột phá phẩm cấp từ 1 đến 5 Sao."),
                14f, UIDesignTokens.TextSecondary, TextAlignmentOptions.Left);
            AddLayoutHeight(intro.gameObject, 28f);

            if (mgr.starShards == null || mgr.starShards.Count == 0)
            {
                GameObject emptyCard = CreateCard(contentRoot, "EmptyShards", 84f, UIDesignTokens.SurfaceCard);
                TextMeshProUGUI emptyTxt = UIModalBuilder.CreateTMPText(
                    emptyCard.transform, "EmptyTxt",
                    LocalizationManager.Tr("gacha.breakthrough.empty", "Chưa có Linh Miêu hoặc Linh Hồn Sao. Hãy gieo quẻ Miêu Duyên để kết duyên linh miêu!"),
                    15f, UIDesignTokens.TextSecondary, TextAlignmentOptions.Center);
                RectTransform eRt = emptyTxt.GetComponent<RectTransform>();
                eRt.anchorMin = Vector2.zero;
                eRt.anchorMax = Vector2.one;
                eRt.offsetMin = new Vector2(16f, 8f);
                eRt.offsetMax = new Vector2(-16f, -8f);
                return;
            }

            for (int i = 0; i < mgr.starShards.Count; i++)
            {
                CatStarShardRecord rec = mgr.starShards[i];
                if (rec == null) continue;

                GameObject card = CreateCard(contentRoot, $"ShardRow_{rec.catKey}", 74f, UIDesignTokens.SurfaceCard);
                Color rarityCol = CatRarityHelper.GetRarityColor(rec.rarity);
                UIDesignTokens.ApplyBorder(card, rarityCol, 1.5f);

                int cost = CatRarityHelper.GetBreakthroughShardCost(rec.starLevel);
                string statusText = rec.starLevel >= 5
                    ? LocalizationManager.Tr("gacha.breakthrough.max", "Đã Đạt Đỉnh Cao 5 Sao")
                    : string.Format(
                        LocalizationManager.Tr("gacha.breakthrough.progress", "Cấp hiện tại: {0} Sao  •  Linh Hồn Sao: {1}/{2}"),
                        rec.starLevel, rec.shardCount, cost);

                TextMeshProUGUI label = UIModalBuilder.CreateTMPText(
                    card.transform, "Label",
                    $"[{CatRarityHelper.GetLocalizedName(rec.rarity)}] <b>{rec.displayName}</b>\n<size=13>{statusText}</size>",
                    15f, UIDesignTokens.TextPrimary, TextAlignmentOptions.MidlineLeft);
                RectTransform lRt = label.GetComponent<RectTransform>();
                lRt.anchorMin = new Vector2(0f, 0f);
                lRt.anchorMax = new Vector2(0.70f, 1f);
                lRt.offsetMin = new Vector2(14f, 6f);
                lRt.offsetMax = new Vector2(-8f, -6f);

                bool canUpgrade = rec.starLevel < 5 && cost > 0 && rec.shardCount >= cost;
                string btnLabel = rec.starLevel >= 5
                    ? LocalizationManager.Tr("gacha.breakthrough.btn_max", "Tối Đa 5 Sao")
                    : LocalizationManager.Tr("gacha.breakthrough.btn", "Đột Phá");

                Button upBtn = UIModalBuilder.CreateButton(
                    card.transform, "BreakthroughBtn", btnLabel,
                    canUpgrade ? UIDesignTokens.Success : UIDesignTokens.Neutral,
                    new Vector2(160f, 44f), 14f);
                upBtn.interactable = canUpgrade;
                RectTransform bRt = upBtn.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(1f, 0.5f);
                bRt.anchorMax = new Vector2(1f, 0.5f);
                bRt.pivot = new Vector2(1f, 0.5f);
                bRt.anchoredPosition = new Vector2(-14f, 0f);

                string capturedKey = rec.catKey;
                upBtn.onClick.AddListener(() =>
                {
                    if (mgr.TryBreakthroughCat(capturedKey))
                    {
                        RefreshView();
                    }
                });
            }
        }

        private static GameObject CreateCard(Transform parent, string name, float height, Color bgColor)
        {
            GameObject card = new GameObject(name);
            card.transform.SetParent(parent, false);
            Image img = card.AddComponent<Image>();
            img.color = bgColor;
            UIRoundedSpriteHelper.ApplyRounded(img, 16);
            AddLayoutHeight(card, height);
            return card;
        }

        private static void AddLayoutHeight(GameObject target, float height)
        {
            LayoutElement le = target.GetComponent<LayoutElement>();
            if (le == null) le = target.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--) Destroy(parent.GetChild(i).gameObject);
        }
    }
}
