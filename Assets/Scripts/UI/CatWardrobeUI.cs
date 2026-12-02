using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CatCafe.Wardrobe;
using CatCafe.Localization;

namespace CatCafe.UI
{
    /// <summary>
    /// Giao diện Tủ Đồ Thời Trang Mèo (CatWardrobeUI):
    /// - Chọn bé mèo đang sở hữu, xem chỉ số buff của 16 phụ kiện 3D, mua và mặc trực tiếp.
    /// </summary>
    public class CatWardrobeUI : MonoBehaviour
    {
        public static CatWardrobeUI Instance { get; private set; }

        private GameObject windowRoot;
        private Transform contentRoot;
        private TextMeshProUGUI selectedCatHeader;
        private string selectedCatName = "Miu Miu";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public static void Show(string targetCatName = null)
        {
            if (Instance == null)
            {
                Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
                GameObject obj = new GameObject("CatWardrobe_UI_System");
                obj.transform.SetParent(canvas.transform, false);
                Instance = obj.AddComponent<CatWardrobeUI>();
            }
            Instance.Open(targetCatName);
        }

        public void Open(string targetCatName = null)
        {
            BuildUIIfNeeded();
            if (!string.IsNullOrWhiteSpace(targetCatName))
            {
                selectedCatName = targetCatName;
            }
            else if (CatManager.Instance != null && CatManager.Instance.GetAllCats().Count > 0)
            {
                selectedCatName = CatManager.Instance.GetAllCats()[0].catName;
            }

            if (windowRoot != null)
            {
                UIAnimationHelper.ShowModal(this, windowRoot, null, 0.22f, 0.90f);
                RefreshList();
            }
        }

        public void Close()
        {
            if (windowRoot != null) UIAnimationHelper.HideModal(this, windowRoot, null, 0.16f, 0.92f);
        }

        private void BuildUIIfNeeded()
        {
            if (windowRoot != null) return;

            Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
            var refs = UIModalBuilder.CreateScrollModal(
                canvas.transform,
                "CatWardrobe_WindowRoot",
                "TỦ ĐỒ THỜI TRANG MÈO (16 PHỤ KIỆN 3D)",
                new Vector2(820f, 580f),
                out ScrollRect scrollRect);

            windowRoot = refs.root;
            contentRoot = refs.content;
            refs.closeButton.onClick.AddListener(Close);

            if (scrollRect != null)
            {
                scrollRect.GetComponent<RectTransform>().offsetMax = new Vector2(-22f, -110f);
            }

            selectedCatHeader = UIModalBuilder.CreateTMPText(refs.dialog.transform, "SelectedCatHeader", "Đang chọn bé mèo: Miu Miu", 16f, new Color(1f, 0.88f, 0.45f), TextAlignmentOptions.MidlineLeft);
            RectTransform hRt = selectedCatHeader.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(0.68f, 1f);
            hRt.pivot = new Vector2(0f, 1f);
            hRt.anchoredPosition = new Vector2(24f, -66f);
            hRt.sizeDelta = new Vector2(0f, 36f);

            Button nextCatBtn = UIModalBuilder.CreateButton(refs.dialog.transform, "CycleCatBtn", "Đổi Bé Mèo", new Color(0.28f, 0.58f, 0.88f), new Vector2(180f, 36f), 14f);
            RectTransform bRt = nextCatBtn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(1f, 1f);
            bRt.anchorMax = new Vector2(1f, 1f);
            bRt.pivot = new Vector2(1f, 1f);
            bRt.anchoredPosition = new Vector2(-24f, -66f);
            nextCatBtn.onClick.AddListener(CycleSelectedCat);
        }

        private void CycleSelectedCat()
        {
            if (CatManager.Instance == null) return;
            List<CatAI> cats = CatManager.Instance.GetAllCats();
            if (cats.Count == 0) return;

            int idx = cats.FindIndex(c => c != null && c.catName == selectedCatName);
            idx = (idx + 1) % cats.Count;
            if (cats[idx] != null) selectedCatName = cats[idx].catName;
            RefreshList();
        }

        public void RefreshList()
        {
            if (contentRoot == null) return;
            var mgr = CatWardrobeManager.Instance;
            if (mgr == null)
            {
                GameObject go = new GameObject("CatWardrobeManager_Runtime");
                mgr = go.AddComponent<CatWardrobeManager>();
            }
            mgr.EnsureDefaultCatalog();

            string equippedId = mgr.GetEquippedAccessoryId(selectedCatName);
            if (selectedCatHeader != null)
            {
                var eqDef = mgr.GetAccessory(equippedId);
                string eqName = eqDef != null ? eqDef.displayName : "Chưa mặc phụ kiện";
                selectedCatHeader.text = $"Bé mèo: <b>{selectedCatName}</b>  •  Đang mặc: {eqName}";
            }

            foreach (Transform child in contentRoot) Destroy(child.gameObject);

            foreach (var acc in mgr.catalog)
            {
                bool owned = mgr.IsOwned(acc.id);
                bool isEquipped = equippedId == acc.id;

                GameObject row = new GameObject("Acc_"+ acc.id);
                row.transform.SetParent(contentRoot, false);
                row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 70f);
                row.AddComponent<UnityEngine.UI.Image>().color = isEquipped
                    ? UIDesignTokens.Primary
                    : UIDesignTokens.SurfaceCard;

                string slotLabel = acc.slot == AccessorySlot.Head ? "Đầu": "Cổ";
                string buffDesc = $"+{acc.tipBonusPercent * 100f:0}% Tip • -{acc.happinessDecayReduction * 100f:0}% Tụt vui • +{acc.vipBonusPercent * 100f:0}% VIP • +{acc.adoptionScoreBonus * 100f:0}% Nhận nuôi";
                TextMeshProUGUI info = UIModalBuilder.CreateTMPText(row.transform, "Info",
                    $"<b>{acc.displayName}</b> [{slotLabel}]\n<size=12><color=#B8E6FF>{buffDesc}</color></size>",
                    14f, UIDesignTokens.TextPrimary, TextAlignmentOptions.MidlineLeft);
                RectTransform iRt = info.GetComponent<RectTransform>();
                iRt.anchorMin = new Vector2(0f, 0f);
                iRt.anchorMax = new Vector2(0.75f, 1f);
                iRt.offsetMin = new Vector2(14f, 4f);
                iRt.offsetMax = new Vector2(-8f, -4f);

                string btnLabel = isEquipped
                    ? LocalizationManager.Tr("wardrobe.equipped", "Đang Mặc")
                    : (owned ? LocalizationManager.Tr("wardrobe.equip", "Mặc Ngay") : $"{LocalizationManager.Tr("wardrobe.buy", "Mua")} ${acc.price:0}");
                Color btnColor = isEquipped
                    ? UIDesignTokens.Success
                    : (owned ? UIDesignTokens.Secondary : UIDesignTokens.Accent);

                Button actionBtn = UIModalBuilder.CreateButton(row.transform, "ActionBtn", btnLabel, btnColor, new Vector2(150f, 44f), 14f);
                RectTransform aRt = actionBtn.GetComponent<RectTransform>();
                aRt.anchorMin = new Vector2(1f, 0.5f);
                aRt.anchorMax = new Vector2(1f, 0.5f);
                aRt.pivot = new Vector2(1f, 0.5f);
                aRt.anchoredPosition = new Vector2(-12f, 0f);

                string capturedId = acc.id;
                actionBtn.onClick.AddListener(() =>
                {
                    if (!mgr.IsOwned(capturedId))
                    {
                        if (mgr.BuyAccessory(capturedId)) mgr.EquipAccessory(selectedCatName, capturedId);
                    }
                    else if (isEquipped)
                    {
                        mgr.EquipAccessory(selectedCatName, "");
                    }
                    else
                    {
                        mgr.EquipAccessory(selectedCatName, capturedId);
                    }
                    RefreshList();
                });
            }
        }
    }
}
