using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using CatCafe.Localization;
using CatCafe.OpenWorld;
using CatCafe.VFX;

namespace CatCafe.Multiplayer
{
    /// <summary>
    /// Phần mở rộng của CafeNetworkState đồng bộ Thế Giới Mở (Ngày/Đêm, Thời Tiết, 7 điểm thu hoạch nguyên liệu),
    /// Vòng Biểu Cảm 6 trạng thái, Chụp Ảnh Lưu Niệm Đôi và Thanh Hòa Hợp (Đồng Tâm Hiệp Lực).
    /// Tuân thủ Zero-GC trong Update (1Hz cho đồng hồ/thời tiết, 1 byte bitmask cho 7 điểm nguyên liệu).
    /// </summary>
    public partial class CafeNetworkState
    {
        public const int MAX_FORAGE_NODES = 7;

        public NetworkVariable<float> SyncedWorldHour = new NetworkVariable<float>(
            9.5f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<byte> SyncedWorldWeather = new NetworkVariable<byte>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<byte> ForageAvailabilityMask = new NetworkVariable<byte>(
            0x7F, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<float> CoopSynergyProgress = new NetworkVariable<float>(
            0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<bool> CoopSynergyBlessingActive = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public event Action<ulong, byte, string> OnPlayerEmoteReceived;
        public event Action<byte> OnForageMaskChanged;

        private float _nextWorldTimeSyncTime;
        private readonly float[] _serverForageRespawnAt = new float[MAX_FORAGE_NODES];
        private bool _hasPendingForageRespawn;

        private void InitializeOpenWorldSync()
        {
            ForageAvailabilityMask.OnValueChanged += HandleForageMaskSynced;
            CoopSynergyProgress.OnValueChanged += HandleSynergyChanged;
            CoopSynergyBlessingActive.OnValueChanged += HandleSynergyBlessingChanged;

            if (IsServer)
            {
                ForageAvailabilityMask.Value = 0x7F;
                for (int i = 0; i < MAX_FORAGE_NODES; i++)
                {
                    _serverForageRespawnAt[i] = 0f;
                }
                _hasPendingForageRespawn = false;
                PullWorldTimeWeatherToNetwork();
            }
            else
            {
                ApplyForageMaskToSceneNodes(ForageAvailabilityMask.Value);
            }
        }

        private void CleanupOpenWorldSync()
        {
            ForageAvailabilityMask.OnValueChanged -= HandleForageMaskSynced;
            CoopSynergyProgress.OnValueChanged -= HandleSynergyChanged;
            CoopSynergyBlessingActive.OnValueChanged -= HandleSynergyBlessingChanged;
        }

        private void TickOpenWorldSync()
        {
            if (Time.unscaledTime >= _nextWorldTimeSyncTime)
            {
                _nextWorldTimeSyncTime = Time.unscaledTime + 1.0f;
                PullWorldTimeWeatherToNetwork();
            }

            if (_hasPendingForageRespawn)
            {
                TickServerForageRespawns();
            }
        }

        private void PullWorldTimeWeatherToNetwork()
        {
            WorldTimeWeatherManager wtw = WorldTimeWeatherManager.Instance;
            if (wtw == null) return;

            if (Mathf.Abs(SyncedWorldHour.Value - wtw.currentHour) > 0.02f)
            {
                SyncedWorldHour.Value = wtw.currentHour;
            }

            byte weatherByte = (byte)wtw.CurrentWeather;
            if (SyncedWorldWeather.Value != weatherByte)
            {
                SyncedWorldWeather.Value = weatherByte;
            }
        }

        private void TickServerForageRespawns()
        {
            float now = Time.unscaledTime;
            byte mask = ForageAvailabilityMask.Value;
            bool changed = false;
            bool stillPending = false;

            for (int i = 0; i < MAX_FORAGE_NODES; i++)
            {
                if (_serverForageRespawnAt[i] <= 0f) continue;

                if (now >= _serverForageRespawnAt[i])
                {
                    _serverForageRespawnAt[i] = 0f;
                    mask |= (byte)(1 << i);
                    changed = true;
                }
                else
                {
                    stillPending = true;
                }
            }

            _hasPendingForageRespawn = stillPending;
            if (changed)
            {
                ForageAvailabilityMask.Value = mask;
            }
        }

        public bool IsForageNodeAvailable(int nodeIndex)
        {
            if (nodeIndex < 0 || nodeIndex >= MAX_FORAGE_NODES) return true;
            return (ForageAvailabilityMask.Value & (1 << nodeIndex)) != 0;
        }

        private void HandleForageMaskSynced(byte prev, byte next)
        {
            ApplyForageMaskToSceneNodes(next);
            OnForageMaskChanged?.Invoke(next);
        }

        private static void ApplyForageMaskToSceneNodes(byte mask)
        {
            var nodes = OpenWorldForageNode.AllNodes;
            for (int i = 0; i < nodes.Count; i++)
            {
                OpenWorldForageNode node = nodes[i];
                if (node == null || node.nodeIndex < 0 || node.nodeIndex >= MAX_FORAGE_NODES) continue;
                bool available = (mask & (1 << node.nodeIndex)) != 0;
                node.ApplyNetworkAvailability(available);
            }
        }

        private void HandleSynergyChanged(float prev, float next)
        {
            OnSharedStateUpdated?.Invoke();
        }

        private void HandleSynergyBlessingChanged(bool prev, bool next)
        {
            OnSharedStateUpdated?.Invoke();
        }

        // ============================================================
        // OPEN-WORLD FORAGE, EMOTE & CO-OP PHOTO RPCS
        // ============================================================

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestHarvestForageNodeRpc(int nodeIndex, FixedString64Bytes harvesterName, RpcParams rpcParams = default)
        {
            if (nodeIndex < 0 || nodeIndex >= MAX_FORAGE_NODES) return;
            byte bit = (byte)(1 << nodeIndex);
            if ((ForageAvailabilityMask.Value & bit) == 0) return;

            OpenWorldForageNode targetNode = OpenWorldForageNode.FindByIndex(nodeIndex);
            float baseReward = targetNode != null ? targetNode.rewardCoins : 45f;
            float respawnSec = targetNode != null ? targetNode.respawnSeconds : 25f;
            string ingredient = targetNode != null ? targetNode.ingredientName : LocalizationManager.Tr("forage_default_item", "Đặc Sản Phố Mèo");
            Vector3 pos = targetNode != null ? targetNode.transform.position : Vector3.zero;

            ForageAvailabilityMask.Value = (byte)(ForageAvailabilityMask.Value & ~bit);
            _serverForageRespawnAt[nodeIndex] = Time.unscaledTime + Mathf.Max(5f, respawnSec);
            _hasPendingForageRespawn = true;

            // Người hái thưởng 100%, đồng đội nhận cổ vũ +50% vào quỹ chung nếu phòng >= 2 người
            int playerCount = NetworkManager != null ? NetworkManager.ConnectedClientsIds.Count : 1;
            float totalTeamReward = playerCount > 1 ? baseReward * 1.5f : baseReward;
            MoneyManager.Instance?.AddMoney(totalTeamReward);

            ulong senderId = rpcParams.Receive.SenderClientId;
            CoopSynergyManager.Instance?.RecordAction(senderId, harvesterName.ToString(), CoopActionKind.Forage);

            NotifyForageHarvestedClientRpc(
                nodeIndex,
                harvesterName,
                new FixedString64Bytes(ingredient.Length > 28 ? ingredient.Substring(0, 28) : ingredient),
                totalTeamReward,
                pos);
        }

        [Rpc(SendTo.Everyone)]
        private void NotifyForageHarvestedClientRpc(
            int nodeIndex,
            FixedString64Bytes harvesterName,
            FixedString64Bytes ingredientName,
            float rewardCoins,
            Vector3 worldPos)
        {
            OpenWorldForageNode node = OpenWorldForageNode.FindByIndex(nodeIndex);
            if (node != null)
            {
                node.ApplyNetworkAvailability(false);
            }

            CatCafe.Audio.AudioManager.Instance?.PlayCoin();
            CatVFXManager.Instance?.PlayConfetti(worldPos + Vector3.up * 0.8f);

            string actor = harvesterName.ToString();
            string item = ingredientName.ToString();
            string msg = string.Format(
                LocalizationManager.Tr("forage_team_reward_toast", "{0} vừa hái {1}! Cả quán nhận thưởng +{2} Kim Xu"),
                actor,
                item,
                Mathf.RoundToInt(rewardCoins));

            FloatingFeedbackPool.Instance?.SpawnText(worldPos + Vector3.up * 1.4f, $"+{item}", new Color(1f, 0.88f, 0.42f));
            ToastManager.Instance?.ShowToast(msg, "", new Color(0.96f, 0.78f, 0.34f, 0.96f));
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void BroadcastPlayerEmoteRpc(ulong senderClientId, byte emoteId, FixedString64Bytes senderName, RpcParams rpcParams = default)
        {
            ulong verifiedSender = rpcParams.Receive.SenderClientId;
            byte safeEmoteId = (byte)Mathf.Clamp(emoteId, 0, 5);
            DeliverPlayerEmoteClientRpc(verifiedSender, safeEmoteId, senderName);
        }

        [Rpc(SendTo.Everyone)]
        private void DeliverPlayerEmoteClientRpc(ulong senderClientId, byte emoteId, FixedString64Bytes senderName)
        {
            string label = GetEmoteLocalizedLabel(emoteId);
            Color tint = GetEmoteAccentColor(emoteId);

            NetworkPlayerController ctrl = NetworkPlayerController.FindByClientId(senderClientId);
            Vector3 fxPos = Vector3.zero;
            if (ctrl != null)
            {
                ctrl.ShowEmote(label, tint);
                fxPos = ctrl.CurrentWorldPosition;
            }
            else if (PlayerMove.Instance != null)
            {
                Anime2DBillboardCharacter bb = PlayerMove.Instance.GetComponent<Anime2DBillboardCharacter>();
                if (bb != null) bb.ShowEmoteOverhead(label, tint);
                else UIManager.Instance?.ShowFloatingText(label, PlayerMove.Instance.transform.position + Vector3.up * 2.1f, tint);
                fxPos = PlayerMove.Instance.transform.position;
            }

            if (emoteId == 1 || emoteId == 5)
            {
                CatVFXManager.Instance?.SpawnHeartBurst(fxPos + Vector3.up * 1.4f);
            }
            else
            {
                CatVFXManager.Instance?.SpawnCoinSparkle(fxPos + Vector3.up * 1.4f);
            }

            OnPlayerEmoteReceived?.Invoke(senderClientId, emoteId, senderName.ToString());
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestCoopPhotoCheckInBonusRpc(FixedString64Bytes actorName, Vector3 spotPos, int participantCount, RpcParams rpcParams = default)
        {
            var bpm = CatCafe.Branches.BranchProgressionManager.Instance;
            int baseGems = bpm != null ? bpm.PerformCheckInPhoto() : 3;
            if (baseGems <= 0) return;

            int connectedCount = NetworkManager.Singleton != null ? NetworkManager.Singleton.ConnectedClientsIds.Count : 1;
            bool isDouble = participantCount >= 2 && connectedCount >= 2;
            int finalGems = isDouble ? baseGems * 2 : baseGems;
            if (isDouble)
            {
                GameManager.Instance?.AddGems(baseGems); // Thêm phần nhân đôi Ngọc Trảo
            }

            ulong senderId = rpcParams.Receive.SenderClientId;
            CoopSynergyManager.Instance?.RecordAction(senderId, actorName.ToString(), CoopActionKind.PetOrClean);

            string template = isDouble
                ? LocalizationManager.Tr("checkin_coop_double_toast", "Lưu Niệm Bằng Hữu — Nhân Đôi Ngọc Trảo! +{0}")
                : LocalizationManager.Tr("checkin_solo_toast", "{0} vừa lưu niệm thành công! +{1} Ngọc Trảo");
            string formatted = isDouble
                ? string.Format(template, finalGems)
                : string.Format(template, actorName.ToString(), finalGems);

            BroadcastCoopEffectRpc(new FixedString128Bytes(NetworkPlayerController.TrimForFixed64(formatted)), spotPos, 0);
        }

        public static string GetEmoteLocalizedLabel(byte emoteId)
        {
            switch (emoteId)
            {
                case 0: return LocalizationManager.Tr("emote_wave", "Vẫy Tay Chào");
                case 1: return LocalizationManager.Tr("emote_heart", "Thả Tâm Ý");
                case 2: return LocalizationManager.Tr("emote_cheer", "Hân Hoan Nhảy Mừng");
                case 3: return LocalizationManager.Tr("emote_clap", "Vỗ Tay Tán Thưởng");
                case 4: return LocalizationManager.Tr("emote_sorry", "Tạ Lỗi Nhẹ Nhàng");
                default: return LocalizationManager.Tr("emote_happy_cat", "Miêu Nhi Hoan Hỉ");
            }
        }

        public static Color GetEmoteAccentColor(byte emoteId)
        {
            switch (emoteId)
            {
                case 1: return new Color(1f, 0.56f, 0.72f);
                case 2: return new Color(1f, 0.86f, 0.34f);
                case 3: return new Color(0.62f, 0.94f, 0.70f);
                case 4: return new Color(0.76f, 0.84f, 1f);
                case 5: return new Color(1f, 0.78f, 0.45f);
                default: return new Color(1f, 0.95f, 0.82f);
            }
        }
    }
}
