using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using CatCafe.Audio;
using CatCafe.Localization;
using CatCafe.Multiplayer;
using CatCafe.VFX;

namespace CatCafe.OpenWorld
{
    /// <summary>
    /// Điểm thu thập nguyên liệu đặc sản ngoài Phố Mèo Thế Giới Mở (Cozy 2026: Khám phá -> Thu thập -> Pha chế).
    /// Hỗ trợ đồng bộ Server-Authoritative qua bitmask 7-bit của CafeNetworkState khi chơi Online.
    /// </summary>
    public class OpenWorldForageNode : MonoBehaviour
    {
        public static readonly List<OpenWorldForageNode> AllNodes = new List<OpenWorldForageNode>(8);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticNodes()
        {
            AllNodes.Clear();
        }

        [Header("Forage Settings")]
        public int nodeIndex = -1;
        public string ingredientName = "Lá Trà Lục Trà";
        public float rewardCoins = 35f;
        public float collectRadius = 2.4f;
        public float respawnSeconds = 25f;

        private bool _isAvailable = true;
        private float _respawnTimer;
        private float _nextRemoteRequestTime;
        private Renderer[] _renderers;
        private Vector3 _basePos;

        public bool IsAvailable => _isAvailable;

        public static OpenWorldForageNode FindByIndex(int index)
        {
            for (int i = 0; i < AllNodes.Count; i++)
            {
                OpenWorldForageNode n = AllNodes[i];
                if (n != null && n.nodeIndex == index)
                {
                    return n;
                }
            }
            return null;
        }

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _basePos = transform.position;

            if (!AllNodes.Contains(this))
            {
                AllNodes.Add(this);
            }

            if (nodeIndex < 0)
            {
                nodeIndex = AllNodes.IndexOf(this);
            }
        }

        private void OnDestroy()
        {
            AllNodes.Remove(this);
        }

        private void Update()
        {
            bool isOnlineSession = CafeNetworkState.Instance != null && CafeNetworkState.Instance.IsSpawned;

            if (isOnlineSession)
            {
                bool netAvail = CafeNetworkState.Instance.IsForageNodeAvailable(nodeIndex);
                if (netAvail != _isAvailable)
                {
                    SetAvailable(netAvail);
                }
            }
            else if (!_isAvailable)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    SetAvailable(true);
                }
                return;
            }

            if (!_isAvailable) return;

            transform.position = _basePos + new Vector3(0f, Mathf.Sin(Time.time * 2.4f + _basePos.x) * 0.10f, 0f);
            transform.Rotate(0f, 38f * Time.deltaTime, 0f, Space.World);

            PlayerMove player = PlayerMove.Instance;
            if (player == null) return;

            Vector3 d = player.transform.position - _basePos;
            d.y = 0f;
            if (d.sqrMagnitude <= collectRadius * collectRadius)
            {
                Collect();
            }
        }

        public void Collect()
        {
            if (!_isAvailable) return;
            PlayerMove.Instance?.PlayActionFeedback(CatCafe.Animation.PlayerActionKind.Forage);

            if (CafeNetworkState.Instance != null && CafeNetworkState.Instance.IsSpawned)
            {
                if (Time.unscaledTime < _nextRemoteRequestTime) return;
                _nextRemoteRequestTime = Time.unscaledTime + 1.5f;

                string actor = FirebaseManager.Instance != null && !string.IsNullOrWhiteSpace(FirebaseManager.Instance.playerName)
                    ? FirebaseManager.Instance.playerName
                    : LocalizationManager.Tr("default_owner_name", "Chủ Quán");
                if (actor.Length > 28) actor = actor.Substring(0, 28);

                CafeNetworkState.Instance.RequestHarvestForageNodeRpc(nodeIndex, new FixedString64Bytes(actor));
                return;
            }

            SetAvailable(false);
            _respawnTimer = respawnSeconds;

            if (MoneyManager.Instance != null)
            {
                MoneyManager.Instance.AddMoney(rewardCoins);
            }

            if (AudioManager.Instance != null) AudioManager.Instance.PlayCoin();
            if (CatVFXManager.Instance != null) CatVFXManager.Instance.PlayConfetti(_basePos + Vector3.up * 0.8f);
            if (FloatingFeedbackPool.Instance != null)
            {
                FloatingFeedbackPool.Instance.SpawnText(
                    _basePos + Vector3.up * 1.4f,
                    $"+{ingredientName} (+{rewardCoins:0} {LocalizationManager.Tr("currency_gold", "Kim Xu")})",
                    new Color(1f, 0.88f, 0.42f));
            }
        }

        public void ApplyNetworkAvailability(bool available)
        {
            SetAvailable(available);
        }

        private void SetAvailable(bool available)
        {
            _isAvailable = available;
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null) _renderers[i].enabled = available;
            }
        }
    }
}
