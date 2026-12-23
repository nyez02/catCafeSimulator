using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CatCafe.Multiplayer
{
    public partial class CafeNetworkState
    {
        private readonly System.Collections.Generic.Dictionary<ulong, float> _lastPetByClient = new System.Collections.Generic.Dictionary<ulong, float>();
        private readonly System.Collections.Generic.Dictionary<ulong, float> _lastServeByClient = new System.Collections.Generic.Dictionary<ulong, float>();

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestCoopPetCatRpc(FixedString64Bytes actorName, Vector3 worldPos, RpcParams rpcParams = default)
        {
            ulong senderId = rpcParams.Receive.SenderClientId;
            if (_lastPetByClient.TryGetValue(senderId, out float lastT) && Time.time - lastT < 0.6f) return;
            _lastPetByClient[senderId] = Time.time;

            float mult = CoopSynergyManager.Instance != null ? CoopSynergyManager.Instance.GetCoinBonusMultiplier() : 1f;
            float bonus = 8f * mult;
            MoneyManager.Instance?.AddMoney(bonus);
            GameManager.Instance?.AddGems(1);
            DailyQuestManager.Instance?.AddQuestProgress("quest_coop_pet", 1);
            AchievementManager.Instance?.AddProgress("coop_serve_5", 1);
            CoopSynergyManager.Instance?.RecordAction(senderId, actorName.ToString(), CoopActionKind.PetOrClean);

            if (CatManager.Instance != null)
            {
                foreach (var c in CatManager.Instance.GetAllCats())
                {
                    if (c != null) c.happiness = Mathf.Min(100f, c.happiness + 12f);
                }
            }

            BroadcastCoopEffectRpc($"{actorName} vuốt mèo Bằng Hữu! +{bonus:0} Kim Xu +1 Ngọc Trảo", worldPos, 0);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestCoopServeCoffeeRpc(FixedString64Bytes actorName, Vector3 worldPos, RpcParams rpcParams = default)
        {
            ulong senderId = rpcParams.Receive.SenderClientId;
            if (_lastServeByClient.TryGetValue(senderId, out float lastT) && Time.time - lastT < 0.8f) return;
            _lastServeByClient[senderId] = Time.time;

            float mult = CoopSynergyManager.Instance != null ? CoopSynergyManager.Instance.GetCoinBonusMultiplier() : 1f;
            float bonus = 15f * mult;
            MoneyManager.Instance?.AddMoney(bonus);
            CatCafe.Branches.BranchProgressionManager.Instance?.AddRevenueProgress(bonus);
            AchievementManager.Instance?.AddProgress("coop_serve_5", 1);
            CoopSynergyManager.Instance?.RecordAction(senderId, actorName.ToString(), CoopActionKind.BrewOrServe);
            BroadcastCoopEffectRpc($"{actorName} phụ pha trà quán! +{bonus:0} Kim Xu", worldPos, 1);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void SendCoopChatRpc(FixedString64Bytes senderName, FixedString128Bytes message)
        {
            string msgStr = message.ToString().Trim();
            if (string.IsNullOrEmpty(msgStr)) return;
            BroadcastCoopChatRpc(senderName, new FixedString128Bytes(msgStr));
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestCoopRefillBowlRpc(int bowlIndex, FixedString64Bytes actorName)
        {
            if (bowlIndex < 0 || bowlIndex >= FoodBowl.AllBowls.Count) return;
            FoodBowl bowl = FoodBowl.AllBowls[bowlIndex];
            if (bowl == null) return;
            bowl.ServerForceFillFood();
            BroadcastCoopEffectRpc($"{actorName} đổ đầy bát thức ăn #{bowlIndex + 1}!", bowl.transform.position, 1);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestCoopUnlockTableRpc(FixedString64Bytes actorName)
        {
            if (ShopManager.Instance == null) return;
            if (ShopManager.Instance.BuyTableUnlock())
            {
                BroadcastCoopEffectRpc($"{actorName} mở thêm bàn Bằng Hữu!", Vector3.zero, 1);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestCoopBuyCatRpc(int breedIndex, FixedString64Bytes actorName)
        {
            if (CatManager.Instance == null || ShopManager.Instance == null) return;
            if (breedIndex < 0 || breedIndex >= CatManager.Instance.availableBreeds.Count) return;
            CatData data = CatManager.Instance.availableBreeds[breedIndex];
            if (data != null && ShopManager.Instance.BuyCat(data))
            {
                BroadcastCoopEffectRpc($"{actorName} đón bé {data.catName} về quán!", Vector3.zero, 0);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestCoopSwitchBranchRpc(FixedString64Bytes branchId, FixedString64Bytes actorName)
        {
            if (CatCafe.Branches.BranchProgressionManager.Instance == null) return;
            if (CatCafe.Branches.BranchProgressionManager.Instance.SwitchBranch(branchId.ToString(), true))
            {
                BroadcastCoopEffectRpc($"{actorName} chuyển chi nhánh quán!", Vector3.zero, 1);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestCoopEquipAccessoryRpc(FixedString64Bytes catName, FixedString64Bytes accessoryId)
        {
            BroadcastCatAccessoryRpc(catName, accessoryId);
        }

        [Rpc(SendTo.Everyone)]
        private void BroadcastCatAccessoryRpc(FixedString64Bytes catName, FixedString64Bytes accessoryId)
        {
            if (CatCafe.Wardrobe.CatWardrobeManager.Instance != null)
            {
                CatCafe.Wardrobe.CatWardrobeManager.Instance.ApplyAccessoryVisualToNamedCat(catName.ToString(), accessoryId.ToString());
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestCoopCheckInPhotoRpc(FixedString64Bytes actorName, Vector3 spotPos)
        {
            if (CatCafe.Branches.BranchProgressionManager.Instance == null) return;
            int gems = CatCafe.Branches.BranchProgressionManager.Instance.PerformCheckInPhoto();
            if (gems > 0)
            {
                BroadcastCoopEffectRpc($"{actorName} Ghi Dấu Lưu Niệm Anh Đào! +{gems}", spotPos, 0);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestCoopActivateCoolingRpc(FixedString64Bytes actorName, Vector3 unitPos)
        {
            CatCafe.Branches.BranchProgressionManager.Instance?.ActivateTemporaryCoolingBoost(25f);
            BroadcastCoopCoolingRpc(actorName, unitPos);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestCoopTriggerNightGalaRpc(FixedString64Bytes actorName)
        {
            var bpm = CatCafe.Branches.BranchProgressionManager.Instance;
            if (bpm != null && bpm.CanTriggerManualNightGala())
            {
                bpm.StartNightGala(25f);
                BroadcastCoopEffectRpc($"{actorName} khai màn Dạ Tiệc Tinh Tú x3!", Vector3.zero, 1);
            }
        }

        [Rpc(SendTo.Everyone)]
        private void BroadcastCoopCoolingRpc(FixedString64Bytes actorName, Vector3 unitPos)
        {
            var units = FindObjectsByType<CatCafe.Branches.BranchCoolingUnit>(FindObjectsSortMode.None);
            for (int i = 0; i < units.Length; i++)
            {
                if (units[i] != null) units[i].ApplyLocalCoolingPulse(false);
            }
            CatVFXManager.Instance?.SpawnMistCooling(unitPos + Vector3.up * 1.4f);
            SoundManager.Instance?.PlayClick();
            ToastManager.Instance?.ShowToast($"{actorName} bật Quạt Phun Sương Bãi Biển! ", "", Color.cyan);
        }

        [Rpc(SendTo.Everyone)]
        private void BroadcastCoopEffectRpc(FixedString128Bytes toastText, Vector3 worldPos, int effectType)
        {
            string msg = toastText.ToString();
            Vector3 targetPos = worldPos == Vector3.zero
                ? (Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2.5f : Vector3.zero)
                : worldPos;

            if (effectType == 0)
            {
                CatVFXManager.Instance?.SpawnHeartBurst(targetPos + Vector3.up * 0.6f);
                SoundManager.Instance?.PlayCatMeow();
            }
            else
            {
                CatVFXManager.Instance?.SpawnCoinSparkle(targetPos + Vector3.up * 0.6f);
                SoundManager.Instance?.PlayCoin();
            }

            UIManager.Instance?.ShowFloatingText(msg, targetPos + Vector3.up * 1.5f, effectType == 0 ? Color.magenta : Color.yellow);
            ToastManager.Instance?.ShowToast(msg, effectType == 0 ? "" : "");
        }

        [Rpc(SendTo.Everyone)]
        private void BroadcastCoopChatRpc(FixedString64Bytes senderName, FixedString128Bytes message)
        {
            string s = senderName.ToString();
            string m = message.ToString();
            if (CatCafe.Social.ChatManager.Instance != null)
            {
                CatCafe.Social.ChatManager.Instance.AddLocalMessage($"[Bằng Hữu] {s}", m, "coop");
            }

            NetworkPlayerController senderCtrl = NetworkPlayerController.FindByDisplayName(s);
            if (senderCtrl != null)
            {
                senderCtrl.ShowChatBubble(m);
            }
            else if (PlayerMove.Instance != null)
            {
                CatCafe.Social.ChatBubble.ShowBubble(PlayerMove.Instance.transform, m);
            }

            ToastManager.Instance?.ShowToast($"{s}: {m}", "", new Color(0.22f, 0.65f, 0.88f, 0.96f));
        }
    }
}
