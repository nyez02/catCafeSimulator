using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CatCafe.Upgrades;

namespace CatCafe.UI
{
    /// <summary>
    /// Giao diện Nâng Cấp Thực Đơn (1–5) & 3 Thiết Bị Quầy Bar.
    /// </summary>
    public class MenuUpgradeUI : MonoBehaviour
    {
        public static MenuUpgradeUI Instance { get; private set; }

        private GameObject windowRoot;
        private Transform contentRoot;
        private Button recipesTabBtn;
        private Button equipTabBtn;
        private int activeTab = 0; // 0=Thực đơn, 1=Thiết bị

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public static void Show()
        {
            if (Instance == null)
            {
                Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
                GameObject obj = new GameObject("MenuUpgrade_UI_System");
                obj.transform.SetParent(canvas.transform, false);
                Instance = obj.AddComponent<MenuUpgradeUI>();
            }
            Instance.Open();
        }

        public void Open()
        {
            BuildUIIfNeeded();
            if (windowRoot != null)
            {
                UIAnimationHelper.ShowModal(this, windowRoot, null, 0.22f, 0.90f);
                RefreshView();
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
                "MenuUpgrade_WindowRoot",
                "NÂNG CẤP THỰC ĐƠN & THIẾT BỊ QUẦY BAR",
                new Vector2(820f, 580f),
                out ScrollRect scrollRect);

            windowRoot = refs.root;
            contentRoot = refs.content;
            refs.closeButton.onClick.AddListener(Close);

            if (scrollRect != null)
            {
                scrollRect.GetComponent<RectTransform>().offsetMax = new Vector2(-22f, -116f);
            }

            recipesTabBtn = UIModalBuilder.CreateButton(refs.dialog.transform, "TabRecipesBtn", "Thực Đơn 5 Chi Nhánh (1–5)", new Color(0.92f, 0.52f, 0.24f), new Vector2(360f, 40f), 14f);
            RectTransform rRt = recipesTabBtn.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0f, 1f);
            rRt.anchorMax = new Vector2(0f, 1f);
            rRt.pivot = new Vector2(0f, 1f);
            rRt.anchoredPosition = new Vector2(24f, -66f);
            recipesTabBtn.onClick.AddListener(() => { activeTab = 0; RefreshView(); });

            equipTabBtn = UIModalBuilder.CreateButton(refs.dialog.transform, "TabEquipBtn", "Thiết Bị Quầy Pha Chế (3 Trạm)", new Color(0.22f, 0.30f, 0.44f), new Vector2(360f, 40f), 14f);
            RectTransform eRt = equipTabBtn.GetComponent<RectTransform>();
            eRt.anchorMin = new Vector2(1f, 1f);
            eRt.anchorMax = new Vector2(1f, 1f);
            eRt.pivot = new Vector2(1f, 1f);
            eRt.anchoredPosition = new Vector2(-24f, -66f);
            equipTabBtn.onClick.AddListener(() => { activeTab = 1; RefreshView(); });
        }

        public void RefreshView()
        {
            if (contentRoot == null) return;
            var mgr = RecipeUpgradeManager.Instance;
            if (mgr == null)
            {
                GameObject go = new GameObject("RecipeUpgradeManager_Runtime");
                mgr = go.AddComponent<RecipeUpgradeManager>();
            }
            mgr.EnsureDefaults();

            if (recipesTabBtn != null) recipesTabBtn.GetComponent<UnityEngine.UI.Image>().color = activeTab == 0 ? UIDesignTokens.Accent : UIDesignTokens.Neutral;
            if (equipTabBtn != null) equipTabBtn.GetComponent<UnityEngine.UI.Image>().color = activeTab == 1 ? UIDesignTokens.Accent : UIDesignTokens.Neutral;

            foreach (Transform child in contentRoot) Destroy(child.gameObject);

            if (activeTab == 0)
            {
                foreach (var r in mgr.recipes)
                {
                    bool isMax = r.starLevel >= RecipeUpgradeManager.MaxStarLevel;
                    float cost = mgr.GetRecipeUpgradeCost(r);
                    float effPrice = mgr.GetEffectiveRecipePrice(r);
                    string stars = $"[Cấp {r.starLevel}/{RecipeUpgradeManager.MaxStarLevel}]";

                    CreateUpgradeRow(
                        $"{r.displayName}  <color=#FFD966>{stars}</color>",
                        $"Giá bán: ${effPrice:0}  •  Chi nhánh: {r.branchId}  •  +22% giá & +VIP mỗi cấp",
                        isMax ? "Tối Đa": $"Nâng (${cost:0})",
                        !isMax,
                        () => { mgr.UpgradeRecipe(r.recipeId); RefreshView(); });
                }
            }
            else
            {
                foreach (var eq in mgr.equipmentList)
                {
                    bool isMax = eq.level >= RecipeUpgradeManager.MaxStarLevel;
                    float cost = mgr.GetEquipmentUpgradeCost(eq);
                    CreateUpgradeRow(
                        $"{eq.displayName}  <color=#7CE8B8>Cấp {eq.level}/5</color>",
                        eq.effectDesc,
                        isMax ? "Tối Đa": $"Nâng (${cost:0})",
                        !isMax,
                        () => { mgr.UpgradeEquipment(eq.equipmentId); RefreshView(); });
                }
            }
        }

        private void CreateUpgradeRow(string title, string desc, string btnText, bool interactable, UnityEngine.Events.UnityAction onClick)
        {
            GameObject row = new GameObject("UpgradeRow");
            row.transform.SetParent(contentRoot, false);
            row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 72f);
            row.AddComponent<Image>().color = new Color(0.14f, 0.18f, 0.27f, 0.96f);

            TextMeshProUGUI txt = UIModalBuilder.CreateTMPText(row.transform, "Info",
                $"<b>{title}</b>\n<size=12><color=#C0D8EE>{desc}</color></size>",
                14f, Color.white, TextAlignmentOptions.MidlineLeft);
            RectTransform tRt = txt.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0f);
            tRt.anchorMax = new Vector2(0.74f, 1f);
            tRt.offsetMin = new Vector2(14f, 4f);
            tRt.offsetMax = new Vector2(-8f, -4f);

            Button btn = UIModalBuilder.CreateButton(row.transform, "UpgradeBtn", btnText,
                interactable ? new Color(0.22f, 0.68f, 0.44f) : new Color(0.32f, 0.36f, 0.42f),
                new Vector2(165f, 44f), 14f);
            btn.interactable = interactable;
            RectTransform bRt = btn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(1f, 0.5f);
            bRt.anchorMax = new Vector2(1f, 0.5f);
            bRt.pivot = new Vector2(1f, 0.5f);
            bRt.anchoredPosition = new Vector2(-12f, 0f);
            if (interactable) btn.onClick.AddListener(onClick);
        }
    }
}
