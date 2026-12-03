using System.Collections;
using System.Collections.Generic;
using CatCafe.Gacha;
using CatCafe.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCafe.UI
{
    /// <summary>
    /// Phần mở rộng hiệu ứng lật thẻ mở quẻ của CatGachaUI:
    /// - Đổi màu ánh sáng theo phẩm chất (Xanh -> Tím -> Vàng Kim).
    /// - Hiệu ứng lật thẻ + rung nhẹ khi lộ diện Trân Phẩm / Thần Phẩm.
    /// </summary>
    public partial class CatGachaUI
    {
        private GameObject revealOverlayRoot;
        private Image revealGlowBackdrop;
        private TextMeshProUGUI revealHeaderText;
        private Transform revealGridRoot;
        private Coroutine revealAnimRoutine;

        private void BuildRevealOverlayIfNeeded(Transform parent)
        {
            if (revealOverlayRoot != null) return;

            revealOverlayRoot = new GameObject("GachaReveal_Overlay");
            revealOverlayRoot.transform.SetParent(parent, false);
            RectTransform rt = revealOverlayRoot.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            revealGlowBackdrop = revealOverlayRoot.AddComponent<Image>();
            revealGlowBackdrop.color = UIDesignTokens.Backdrop;

            GameObject box = new GameObject("RevealDialog");
            box.transform.SetParent(revealOverlayRoot.transform, false);
            RectTransform bRt = box.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0.5f);
            bRt.anchorMax = new Vector2(0.5f, 0.5f);
            bRt.pivot = new Vector2(0.5f, 0.5f);
            bRt.sizeDelta = new Vector2(860f, 540f);

            Image boxBg = box.AddComponent<Image>();
            boxBg.color = UIDesignTokens.Surface;
            UIRoundedSpriteHelper.ApplyRounded(boxBg, 24);
            UIDesignTokens.ApplyBorder(box, UIDesignTokens.TextGold, 2f);

            revealHeaderText = UIModalBuilder.CreateTMPText(
                box.transform, "RevealHeader",
                LocalizationManager.Tr("gacha.reveal.title", "KHAI QUẺ HỮU DUYÊN"),
                24f, UIDesignTokens.TextGold, TextAlignmentOptions.Center);
            revealHeaderText.fontStyle = FontStyles.Bold;
            RectTransform hRt = revealHeaderText.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -14f);
            hRt.sizeDelta = new Vector2(-32f, 44f);

            GameObject gridObj = new GameObject("RevealGrid");
            gridObj.transform.SetParent(box.transform, false);
            RectTransform gRt = gridObj.AddComponent<RectTransform>();
            gRt.anchorMin = new Vector2(0f, 0f);
            gRt.anchorMax = new Vector2(1f, 1f);
            gRt.offsetMin = new Vector2(22f, 84f);
            gRt.offsetMax = new Vector2(-22f, -68f);

            GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(152f, 180f);
            grid.spacing = new Vector2(12f, 12f);
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            revealGridRoot = gridObj.transform;

            Button confirmBtn = UIModalBuilder.CreateButton(
                box.transform, "ConfirmRevealBtn",
                LocalizationManager.Tr("gacha.reveal.confirm", "Thu Nhận Duyên Lành"),
                UIDesignTokens.Primary, new Vector2(240f, 48f), 16f);
            RectTransform cRt = confirmBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0f);
            cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(0f, 18f);
            confirmBtn.onClick.AddListener(CloseRevealOverlay);

            revealOverlayRoot.SetActive(false);
        }

        private void ShowRevealOverlay(List<GachaPullResult> results)
        {
            if (revealOverlayRoot == null || revealGridRoot == null || results == null) return;

            ClearChildren(revealGridRoot);

            CatRarity highest = CatRarity.Common;
            List<RectTransform> cards = new List<RectTransform>(results.Count);
            List<CatRarity> rarities = new List<CatRarity>(results.Count);

            for (int i = 0; i < results.Count; i++)
            {
                GachaPullResult res = results[i];
                if (res == null) continue;
                if (res.rolledRarity > highest) highest = res.rolledRarity;

                RectTransform cardRt = BuildRevealCard(res);
                cards.Add(cardRt);
                rarities.Add(res.rolledRarity);
            }

            Color glowCol = CatRarityHelper.GetRarityColor(highest);
            if (revealGlowBackdrop != null)
            {
                revealGlowBackdrop.color = new Color(glowCol.r * 0.20f, glowCol.g * 0.20f, glowCol.b * 0.20f, 0.84f);
            }

            if (revealHeaderText != null)
            {
                revealHeaderText.text = string.Format(
                    LocalizationManager.Tr("gacha.reveal.header_fmt", "KHAI QUẺ HỮU DUYÊN • PHẨM CHẤT CAO NHẤT: {0}"),
                    CatRarityHelper.GetLocalizedName(highest).ToUpperInvariant());
                revealHeaderText.color = glowCol;
            }

            revealOverlayRoot.SetActive(true);
            if (highest >= CatRarity.Epic)
            {
                SoundManager.Instance?.PlayUpgrade();
            }
            else
            {
                SoundManager.Instance?.PlayCoin();
            }

            if (revealAnimRoutine != null) StopCoroutine(revealAnimRoutine);
            revealAnimRoutine = StartCoroutine(AnimateCardRevealRoutine(cards, rarities));
        }

        private RectTransform BuildRevealCard(GachaPullResult res)
        {
            GameObject card = new GameObject($"RevealCard_{res.entry?.entryId}");
            card.transform.SetParent(revealGridRoot, false);
            RectTransform rt = card.AddComponent<RectTransform>();

            Color rarityCol = CatRarityHelper.GetRarityColor(res.rolledRarity);
            Image bg = card.AddComponent<Image>();
            bg.color = Color.Lerp(UIDesignTokens.SurfaceCard, rarityCol, 0.16f);
            UIRoundedSpriteHelper.ApplyRounded(bg, 14);
            UIDesignTokens.ApplyBorder(card, rarityCol, res.rolledRarity >= CatRarity.Epic ? 2.5f : 1.5f);

            string rarityLabel = CatRarityHelper.GetLocalizedName(res.rolledRarity);
            string subInfo;
            if (res.isDuplicate && res.grantedStarShards > 0)
            {
                subInfo = string.Format(
                    LocalizationManager.Tr("gacha.reveal.dup_shards", "Trùng • +{0} Linh Hồn Sao"),
                    res.grantedStarShards);
            }
            else if (res.grantedStarExp > 0f)
            {
                subInfo = string.Format(
                    LocalizationManager.Tr("gacha.reveal.star_exp", "+{0:0} Tu Vi Đàn Mèo"),
                    res.grantedStarExp);
            }
            else if (res.entry != null && res.entry.kind == GachaRewardKind.Accessory)
            {
                subInfo = LocalizationManager.Tr("gacha.reveal.new_accessory", "Phụ Kiện Mới!");
            }
            else
            {
                subInfo = LocalizationManager.Tr("gacha.reveal.new_cat", "Linh Miêu Mới!");
            }

            string pityTag = res.triggeredMythicPity
                ? LocalizationManager.Tr("gacha.reveal.pity_mythic", "\n[Bảo Hiểm 50]")
                : (res.triggeredEpicPity ? LocalizationManager.Tr("gacha.reveal.pity_epic", "\n[Bảo Hiểm 10]") : string.Empty);

            TextMeshProUGUI rarityTxt = UIModalBuilder.CreateTMPText(
                card.transform, "RarityBadge", rarityLabel, 13f, rarityCol, TextAlignmentOptions.Top);
            rarityTxt.fontStyle = FontStyles.Bold;
            RectTransform rRt = rarityTxt.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0f, 0.78f);
            rRt.anchorMax = new Vector2(1f, 0.96f);
            rRt.offsetMin = new Vector2(6f, 0f);
            rRt.offsetMax = new Vector2(-6f, 0f);

            TextMeshProUGUI nameTxt = UIModalBuilder.CreateTMPText(
                card.transform, "NameTxt", $"<b>{res.resolvedDisplayName}</b>", 14f, UIDesignTokens.TextPrimary, TextAlignmentOptions.Center);
            nameTxt.textWrappingMode = TextWrappingModes.Normal;
            RectTransform nRt = nameTxt.GetComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0f, 0.34f);
            nRt.anchorMax = new Vector2(1f, 0.78f);
            nRt.offsetMin = new Vector2(8f, 0f);
            nRt.offsetMax = new Vector2(-8f, 0f);

            TextMeshProUGUI subTxt = UIModalBuilder.CreateTMPText(
                card.transform, "SubTxt", $"{subInfo}{pityTag}", 12f, UIDesignTokens.TextSecondary, TextAlignmentOptions.Bottom);
            subTxt.textWrappingMode = TextWrappingModes.Normal;
            RectTransform sRt = subTxt.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0.06f);
            sRt.anchorMax = new Vector2(1f, 0.34f);
            sRt.offsetMin = new Vector2(6f, 0f);
            sRt.offsetMax = new Vector2(-6f, 0f);

            rt.localScale = new Vector3(0.05f, 0.9f, 1f);
            return rt;
        }

        private IEnumerator AnimateCardRevealRoutine(List<RectTransform> cards, List<CatRarity> rarities)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                RectTransform card = cards[i];
                if (card == null) continue;

                CatRarity rarity = rarities[i];
                float duration = rarity >= CatRarity.Epic ? 0.20f : 0.12f;
                float elapsed = 0f;

                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    float scaleX = Mathf.Lerp(0.05f, 1f, UIAnimationHelper.EaseOutBack(t));
                    float shakeZ = rarity >= CatRarity.Epic ? Mathf.Sin(t * Mathf.PI * 4f) * (1f - t) * 4.5f : 0f;

                    if (card != null)
                    {
                        card.localScale = new Vector3(scaleX, 1f, 1f);
                        card.localRotation = Quaternion.Euler(0f, 0f, shakeZ);
                    }
                    yield return null;
                }

                if (card != null)
                {
                    card.localScale = Vector3.one;
                    card.localRotation = Quaternion.identity;
                }
            }
            revealAnimRoutine = null;
        }

        private void CloseRevealOverlay()
        {
            if (revealAnimRoutine != null)
            {
                StopCoroutine(revealAnimRoutine);
                revealAnimRoutine = null;
            }
            if (revealOverlayRoot != null)
            {
                revealOverlayRoot.SetActive(false);
            }
        }
    }
}
