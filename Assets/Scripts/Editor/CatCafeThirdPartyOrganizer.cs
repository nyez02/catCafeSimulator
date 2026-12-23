#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace CatCafe.EditorTools
{
    /// <summary>
    /// Gom các asset pack bên ngoài từ gốc Assets/ vào Assets/ThirdParty/ bằng AssetDatabase.MoveAsset
    /// để giữ nguyên 100% GUID và liên kết Prefab/Material/Scene.
    /// </summary>
    public static class CatCafeThirdPartyOrganizer
    {
        private static readonly (string src, string dst)[] Packs =
        {
            ("Assets/FREE", "Assets/ThirdParty/FREE"),
            ("Assets/Cookii Studio", "Assets/ThirdParty/Cookii Studio"),
            ("Assets/Interior Asset", "Assets/ThirdParty/Interior Asset"),
            ("Assets/LittleFriends-CartoonAnimals-Lite", "Assets/ThirdParty/LittleFriends-CartoonAnimals-Lite"),
            ("Assets/Mnostva Art", "Assets/ThirdParty/Mnostva Art")
        };

        public static void EnsureOrganized()
        {
            if (!AssetDatabase.IsValidFolder("Assets/ThirdParty"))
            {
                AssetDatabase.CreateFolder("Assets", "ThirdParty");
            }

            bool movedAny = false;
            for (int i = 0; i < Packs.Length; i++)
            {
                string src = Packs[i].src;
                string dst = Packs[i].dst;
                if (!AssetDatabase.IsValidFolder(src) || AssetDatabase.IsValidFolder(dst)) continue;
                string err = AssetDatabase.MoveAsset(src, dst);
                if (!string.IsNullOrEmpty(err))
                {
                    Debug.LogWarning($"[ThirdPartyOrganizer] Không thể chuyển {src} -> {dst}: {err}");
                }
                else
                {
                    movedAny = true;
                    Debug.Log($"[ThirdPartyOrganizer] Đã gom {src} -> {dst} (giữ nguyên GUID).");
                }
            }

            if (movedAny)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
        }
    }
}
#endif
