using CatCafe.Core;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatCafe.Wardrobe
{
    public enum AccessorySlot
    {
        Head,
        Neck
    }

    [Serializable]
    public class CatAccessoryJsonItem
    {
        public string id;
        public string displayName;
        public int slot;
        public float price;
        public float tipBonusPercent;
        public float happinessDecayReduction;
        public float adoptionScoreBonus;
        public float vipBonusPercent;
        public string primaryHex;
        public string accentHex;
    }

    [Serializable]
    public class CatAccessoryCatalogJson
    {
        public List<CatAccessoryJsonItem> items = new List<CatAccessoryJsonItem>();
    }

    [Serializable]
    public class CatAccessoryDef
    {
        public string id;
        public string displayName;
        public AccessorySlot slot;
        public CatCafe.Gacha.CatRarity rarity = CatCafe.Gacha.CatRarity.Common;
        public float price;
        public float tipBonusPercent;
        public float happinessDecayReduction;
        public float adoptionScoreBonus;
        public float vipBonusPercent;
        public Color primaryColor;
        public Color accentColor;
    }

    [Serializable]
    public class CatEquippedAccessoryRecord
    {
        public string catName;
        public string accessoryId;
    }

    [Serializable]
    public class WardrobeSaveState
    {
        public List<string> ownedAccessoryIds = new List<string>();
        public List<CatEquippedAccessoryRecord> equipped = new List<CatEquippedAccessoryRecord>();
    }

    /// <summary>
    /// Quản lý 16 phụ kiện thời trang 3D gắn trực tiếp lên đầu/cổ CatAI,
    /// tính toán buff thực tế (Tip, Độ vui vẻ, Hội Nhận Nuôi, Khách VIP/Nhà phê bình),
    /// lưu/tải SaveManager & đồng bộ Co-op qua CafeNetworkState.
    /// </summary>
    public class CatWardrobeManager : PersistentSingleton<CatWardrobeManager>
    {

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Instance = null;

        public List<CatAccessoryDef> catalog = new List<CatAccessoryDef>();
        public HashSet<string> ownedAccessoryIds = new HashSet<string>();
        public Dictionary<string, string> equippedByCat = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public event Action OnWardrobeChanged;

        protected override void OnSingletonAwake()
        {
            EnsureDefaultCatalog();
        }

        public void EnsureDefaultCatalog()
        {
            if (catalog.Count >= 15) return;
            catalog.Clear();

            TextAsset jsonAsset = Resources.Load<TextAsset>(CatCafe.Core.GameConstants.ResourcesPaths.Wardrobe);
            if (jsonAsset != null && !string.IsNullOrWhiteSpace(jsonAsset.text))
            {
                var parsed = JsonUtility.FromJson<CatAccessoryCatalogJson>(jsonAsset.text);
                if (parsed != null && parsed.items != null)
                {
                    foreach (var it in parsed.items)
                    {
                        if (it == null || string.IsNullOrEmpty(it.id)) continue;
                        catalog.Add(new CatAccessoryDef
                        {
                            id = it.id,
                            displayName = it.displayName,
                            slot = (AccessorySlot)Mathf.Clamp(it.slot, 0, 1),
                            rarity = CatCafe.Gacha.CatRarityHelper.InferAccessoryRarity(it.price),
                            price = it.price,
                            tipBonusPercent = it.tipBonusPercent,
                            happinessDecayReduction = it.happinessDecayReduction,
                            adoptionScoreBonus = it.adoptionScoreBonus,
                            vipBonusPercent = it.vipBonusPercent,
                            primaryColor = CatCafe.UI.UIDesignTokens.Parse(it.primaryHex, Color.white),
                            accentColor = CatCafe.UI.UIDesignTokens.Parse(it.accentHex, Color.white)
                        });
                    }
                }
            }

            if (catalog.Count > 0)
            {
                ownedAccessoryIds.Add(catalog[0].id);
            }
        }

        public CatAccessoryDef GetAccessory(string id)
        {
            EnsureDefaultCatalog();
            if (string.IsNullOrEmpty(id)) return null;
            return catalog.Find(a => a.id == id);
        }

        public bool IsOwned(string id) => !string.IsNullOrEmpty(id) && ownedAccessoryIds.Contains(id);

        public bool GrantAccessory(string accessoryId)
        {
            CatAccessoryDef def = GetAccessory(accessoryId);
            if (def == null) return false;
            if (!ownedAccessoryIds.Add(def.id)) return false;
            OnWardrobeChanged?.Invoke();
            return true;
        }

        public string GetEquippedAccessoryId(string catName)
        {
            if (string.IsNullOrEmpty(catName)) return string.Empty;
            return equippedByCat.TryGetValue(catName, out string accId) ? accId : string.Empty;
        }

        public bool BuyAccessory(string accessoryId)
        {
            CatAccessoryDef def = GetAccessory(accessoryId);
            if (def == null) return false;
            if (ownedAccessoryIds.Contains(def.id)) return true;

            if (MoneyManager.Instance != null && !MoneyManager.Instance.SpendMoney(def.price))
            {
                ToastManager.Instance?.ShowToast($"Cần ${def.price:0} để mua {def.displayName}!", "");
                return false;
            }

            ownedAccessoryIds.Add(def.id);
            CatCafe.Audio.AudioManager.Instance?.PlayChestOpen();
            ToastManager.Instance?.ShowToast($"Đã mở khóa phụ kiện {def.displayName}!", "[+]", CatCafe.UI.UIDesignTokens.AccentPurple);
            OnWardrobeChanged?.Invoke();
            SaveManager.Instance?.SaveGame();
            return true;
        }

        public bool EquipAccessory(string catName, string accessoryId, bool broadcastNetwork = true)
        {
            if (string.IsNullOrWhiteSpace(catName)) return false;

            if (string.IsNullOrEmpty(accessoryId))
            {
                equippedByCat.Remove(catName);
            }
            else
            {
                if (!ownedAccessoryIds.Contains(accessoryId)) return false;
                equippedByCat[catName] = accessoryId;
            }

            ApplyAccessoryVisualToNamedCat(catName, accessoryId);
            OnWardrobeChanged?.Invoke();
            SaveManager.Instance?.SaveGame();

            if (broadcastNetwork && CatCafe.Multiplayer.CafeNetworkState.Instance != null && CatCafe.Multiplayer.CafeNetworkState.Instance.IsSpawned)
            {
                CatCafe.Multiplayer.CafeNetworkState.Instance.RequestCoopEquipAccessoryRpc(
                    new Unity.Collections.FixedString64Bytes(catName.Length > 28 ? catName.Substring(0, 28) : catName),
                    new Unity.Collections.FixedString64Bytes(accessoryId ?? ""));
            }

            return true;
        }

        public void ApplyAccessoryVisualToNamedCat(string catName, string accessoryId)
        {
            if (CatManager.Instance == null) return;
            foreach (var cat in CatManager.Instance.GetAllCats())
            {
                if (cat != null && string.Equals(cat.catName, catName, StringComparison.OrdinalIgnoreCase))
                {
                    AttachAccessoryVisualToCat(cat, accessoryId);
                }
            }
        }

        public void ReapplyAllEquippedVisuals()
        {
            if (CatManager.Instance == null) return;
            foreach (var cat in CatManager.Instance.GetAllCats())
            {
                if (cat != null && equippedByCat.TryGetValue(cat.catName, out string accId))
                {
                    AttachAccessoryVisualToCat(cat, accId);
                }
            }
        }

        public void AttachAccessoryVisualToCat(CatAI cat, string accessoryId)
        {
            if (cat == null) return;
            Transform existing = cat.transform.Find("CatAccessory_VisualRoot");
            if (existing != null) Destroy(existing.gameObject);

            CatAccessoryDef def = GetAccessory(accessoryId);
            if (def == null) return;

            Transform anchor = FindBestBoneAnchor(cat.transform, def.slot) ?? cat.transform;
            GameObject root = new GameObject("CatAccessory_VisualRoot");
            root.transform.SetParent(anchor, false);
            root.transform.localPosition = anchor == cat.transform
                ? (def.slot == AccessorySlot.Head ? new Vector3(0f, 0.56f, 0.16f) : new Vector3(0f, 0.34f, 0.14f))
                : (def.slot == AccessorySlot.Head ? new Vector3(0f, 0.16f, 0.02f) : new Vector3(0f, -0.02f, 0.06f));

            if (def.slot == AccessorySlot.Head && TryAttachRealHatPrefab(root.transform, def.id))
            {
                return;
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material matPrimary = new Material(urpLit) { color = def.primaryColor };
            Material matAccent = new Material(urpLit) { color = def.accentColor };

            if (def.slot == AccessorySlot.Head)
            {
                // Tạo hình khối mũ / vương miện / vòng hoa / tai thỏ nhẹ bằng primitive
                GameObject baseShape = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                baseShape.name = "AccessoryBase";
                Destroy(baseShape.GetComponent<Collider>());
                baseShape.transform.SetParent(root.transform, false);
                baseShape.transform.localScale = new Vector3(0.22f, 0.05f, 0.22f);
                baseShape.GetComponent<Renderer>().sharedMaterial = matPrimary;

                GameObject topShape = GameObject.CreatePrimitive(def.id == "bunny_ears"? PrimitiveType.Capsule : PrimitiveType.Sphere);
                topShape.name = "AccessoryTop";
                Destroy(topShape.GetComponent<Collider>());
                topShape.transform.SetParent(root.transform, false);
                topShape.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                topShape.transform.localScale = new Vector3(0.14f, 0.12f, 0.14f);
                topShape.GetComponent<Renderer>().sharedMaterial = matAccent;
            }
            else
            {
                // Vòng cổ / nơ / chuông vàng
                GameObject collar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                collar.name = "AccessoryCollar";
                Destroy(collar.GetComponent<Collider>());
                collar.transform.SetParent(root.transform, false);
                collar.transform.localScale = new Vector3(0.24f, 0.03f, 0.24f);
                collar.GetComponent<Renderer>().sharedMaterial = matPrimary;

                GameObject charm = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                charm.name = "AccessoryCharm";
                Destroy(charm.GetComponent<Collider>());
                charm.transform.SetParent(root.transform, false);
                charm.transform.localPosition = new Vector3(0f, -0.02f, 0.12f);
                charm.transform.localScale = new Vector3(0.08f, 0.08f, 0.08f);
                charm.GetComponent<Renderer>().sharedMaterial = matAccent;
            }
        }

        private static bool TryAttachRealHatPrefab(Transform parent, string accessoryId)
        {
            string resourcePath = accessoryId switch
            {
                "chef_hat" => "Prefabs/Hats/chef hat",
                "tiny_fedora" => "Prefabs/Hats/orange fedora",
                "party_cone" => "Prefabs/Hats/party hat",
                _ => null
            };
            if (string.IsNullOrEmpty(resourcePath)) return false;

            GameObject hatPrefab = Resources.Load<GameObject>(resourcePath);
            if (hatPrefab == null) return false;

            GameObject hatInst = Instantiate(hatPrefab, parent);
            hatInst.name = $"HatPrefab_{accessoryId}";
            hatInst.transform.localPosition = Vector3.zero;
            hatInst.transform.localRotation = Quaternion.identity;
            hatInst.transform.localScale = Vector3.one * 0.36f;

            Collider[] cols = hatInst.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) Destroy(cols[i]);
            }
            return true;
        }

        private static Transform FindBestBoneAnchor(Transform root, AccessorySlot slot)
        {
            string keyword = slot == AccessorySlot.Head ? "head": "neck";
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.ToLowerInvariant().Contains(keyword)) return t;
            }
            return null;
        }

        // ============================================================
        // BUFF CALCULATIONS
        // ============================================================

        public float GetTotalTipMultiplierBonus()
        {
            float sum = 0f;
            foreach (var kv in equippedByCat)
            {
                var def = GetAccessory(kv.Value);
                if (def != null) sum += def.tipBonusPercent;
            }
            return Mathf.Clamp(sum, 0f, CatCafe.Data.GameBalanceConfig.Data.maxTipMultiplierBonus);
        }

        public float GetHappinessDecayMultiplier(string catName)
        {
            var def = GetAccessory(GetEquippedAccessoryId(catName));
            if (def == null) return 1f;
            return Mathf.Clamp(1f - def.happinessDecayReduction, CatCafe.Data.GameBalanceConfig.Data.minHappinessDecayMultiplier, 1f);
        }

        public float GetAdoptionScoreBonus(string catName)
        {
            var def = GetAccessory(GetEquippedAccessoryId(catName));
            return def != null ? def.adoptionScoreBonus : 0f;
        }

        public float GetVipCriticsBonus(string catName = null)
        {
            if (!string.IsNullOrEmpty(catName))
            {
                var def = GetAccessory(GetEquippedAccessoryId(catName));
                return def != null ? def.vipBonusPercent : 0f;
            }

            float best = 0f;
            foreach (var kv in equippedByCat)
            {
                var def = GetAccessory(kv.Value);
                if (def != null && def.vipBonusPercent > best) best = def.vipBonusPercent;
            }
            return best;
        }

        public bool HasAnyAffordableAccessory(float currentMoney)
        {
            EnsureDefaultCatalog();
            for (int i = 0; i < catalog.Count; i++)
            {
                if (!ownedAccessoryIds.Contains(catalog[i].id) && currentMoney >= catalog[i].price)
                    return true;
            }
            return false;
        }

        public WardrobeSaveState ExportState()
        {
            var state = new WardrobeSaveState();
            state.ownedAccessoryIds.AddRange(ownedAccessoryIds);
            foreach (var kv in equippedByCat)
            {
                state.equipped.Add(new CatEquippedAccessoryRecord { catName = kv.Key, accessoryId = kv.Value });
            }
            return state;
        }

        public void ImportState(WardrobeSaveState state)
        {
            EnsureDefaultCatalog();
            if (state == null) return;
            if (state.ownedAccessoryIds != null)
            {
                foreach (var id in state.ownedAccessoryIds)
                {
                    if (!string.IsNullOrEmpty(id)) ownedAccessoryIds.Add(id);
                }
            }
            equippedByCat.Clear();
            if (state.equipped != null)
            {
                foreach (var rec in state.equipped)
                {
                    if (rec != null && !string.IsNullOrEmpty(rec.catName) && !string.IsNullOrEmpty(rec.accessoryId))
                    {
                        equippedByCat[rec.catName] = rec.accessoryId;
                    }
                }
            }
            ReapplyAllEquippedVisuals();
            OnWardrobeChanged?.Invoke();
        }
    }
}
