using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CatCafe.Multiplayer
{
    /// <summary>
    /// Trạng thái đồng bộ chung của quán trong phiên Online Co-op (2-4 người).
    /// Tuân thủ One Writer Per Value: chỉ Server/Host được ghi các NetworkVariable;
    /// Client gửi yêu cầu qua ServerRpc để Host kiểm tra và phát hiệu ứng đồng bộ.
    /// </summary>
    public partial class CafeNetworkState : NetworkBehaviour
    {
        public static CafeNetworkState Instance { get; private set; }

        public NetworkVariable<float> SharedMoney = new NetworkVariable<float>(
            50f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<int> SharedGems = new NetworkVariable<int>(
            20, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<FixedString64Bytes> ActiveBranchId = new NetworkVariable<FixedString64Bytes>(
            "branch_1_vintage", NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<bool> NightGalaActive = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<int> ConnectedPlayerCount = new NetworkVariable<int>(
            1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<int> SharedCafeLevel = new NetworkVariable<int>(
            1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public NetworkVariable<int> UnlockedTableCount = new NetworkVariable<int>(
            2, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public static bool IsConnectedRemoteClient =>
            NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsConnectedClient &&
            !NetworkManager.Singleton.IsHost &&
            Instance != null &&
            Instance.IsSpawned;

        public event Action OnSharedStateUpdated;

        private bool applyingFromNetwork = false;
        private float lastPetRpcServerTime = -10f;
        private float lastServeRpcServerTime = -10f;
        private float nextActorSnapshotTime = 0f;
        private CatNetSnapshot[] reusableCatSnapshots = new CatNetSnapshot[0];
        private CustomerNetSnapshot[] reusableCustomerSnapshots = new CustomerNetSnapshot[0];

        private void Update()
        {
            if (!IsSpawned || !IsServer || NetworkManager == null) return;
            TickOpenWorldSync();
            if (NetworkManager.ConnectedClientsIds.Count <= 1) return;
            if (Time.unscaledTime < nextActorSnapshotTime) return;
            nextActorSnapshotTime = Time.unscaledTime + CatCafe.Data.GameBalanceConfig.Data.NetworkSnapshotIntervalSec;

            BroadcastLiveCatsAndCustomers();
        }

        private void BroadcastLiveCatsAndCustomers()
        {
            var cfg = CatCafe.Data.GameBalanceConfig.Data;
            if (CatManager.Instance != null)
            {
                var cats = CatManager.Instance.GetAllCats();
                int count = Mathf.Min(cats.Count, cfg.maxSyncedCats);
                if (count > 0)
                {
                    if (reusableCatSnapshots.Length != count) reusableCatSnapshots = new CatNetSnapshot[count];
                    for (int i = 0; i < count; i++)
                    {
                        CatAI c = cats[i];
                        if (c == null) continue;
                        reusableCatSnapshots[i] = new CatNetSnapshot
                        {
                            Position = c.transform.position,
                            RotY = c.transform.eulerAngles.y,
                            State = (byte)Mathf.Clamp((int)c.currentState, 0, 255),
                            Happiness = (byte)Mathf.Clamp(Mathf.RoundToInt(c.happiness), 0, 100),
                            Hunger = (byte)Mathf.Clamp(Mathf.RoundToInt(c.hunger), 0, 100),
                            Stamina = (byte)Mathf.Clamp(Mathf.RoundToInt(c.stamina), 0, 100)
                        };
                    }
                    SyncCatSnapshotsClientRpc(reusableCatSnapshots);
                }
            }

            int custCount = Mathf.Min(CustomerAI.ActiveCustomers.Count, cfg.maxSyncedCustomers);
            if (custCount > 0)
            {
                if (reusableCustomerSnapshots.Length != custCount) reusableCustomerSnapshots = new CustomerNetSnapshot[custCount];
                for (int i = 0; i < custCount; i++)
                {
                    CustomerAI cust = CustomerAI.ActiveCustomers[i];
                    if (cust == null) continue;
                    reusableCustomerSnapshots[i] = new CustomerNetSnapshot
                    {
                        Position = cust.transform.position,
                        RotY = cust.transform.eulerAngles.y,
                        IsMoving = (byte)(cust.IsMovingForNetwork() ? 1 : 0),
                        IsVIP = (byte)(cust.isVIP ? 1 : 0)
                    };
                }
                SyncCustomerSnapshotsClientRpc(reusableCustomerSnapshots);
            }
        }

        [Rpc(SendTo.NotServer)]
        private void SyncCatSnapshotsClientRpc(CatNetSnapshot[] snapshots)
        {
            if (snapshots == null || CatManager.Instance == null) return;
            var cats = CatManager.Instance.GetAllCats();
            int n = Mathf.Min(snapshots.Length, cats.Count);
            for (int i = 0; i < n; i++)
            {
                if (cats[i] != null) cats[i].ApplyNetworkSnapshot(snapshots[i]);
            }
        }

        [Rpc(SendTo.NotServer)]
        private void SyncCustomerSnapshotsClientRpc(CustomerNetSnapshot[] snapshots)
        {
            if (snapshots == null) return;
            if (CustomerManager.Instance != null)
            {
                CustomerManager.Instance.EnsureClientCustomerCount(snapshots.Length);
            }
            int n = Mathf.Min(snapshots.Length, CustomerAI.ActiveCustomers.Count);
            for (int i = 0; i < n; i++)
            {
                if (CustomerAI.ActiveCustomers[i] != null)
                {
                    CustomerAI.ActiveCustomers[i].ApplyNetworkSnapshot(snapshots[i]);
                }
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            Instance = this;

            SharedMoney.OnValueChanged += HandleMoneySynced;
            SharedGems.OnValueChanged += HandleGemsSynced;
            ActiveBranchId.OnValueChanged += HandleBranchSynced;
            NightGalaActive.OnValueChanged += HandleGalaSynced;
            ConnectedPlayerCount.OnValueChanged += HandleCountSynced;
            SharedCafeLevel.OnValueChanged += HandleLevelSynced;
            UnlockedTableCount.OnValueChanged += HandleTableSynced;

            if (IsServer)
            {
                PullLocalEconomyToNetwork();
                if (NetworkManager != null)
                {
                    ConnectedPlayerCount.Value = NetworkManager.ConnectedClientsIds.Count;
                }
                HookLocalManagers(true);
            }
            else
            {
                ApplyNetworkToLocalManagers();
            }

            InitializeOpenWorldSync();
            OnSharedStateUpdated?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            CleanupOpenWorldSync();
            SharedMoney.OnValueChanged -= HandleMoneySynced;
            SharedGems.OnValueChanged -= HandleGemsSynced;
            ActiveBranchId.OnValueChanged -= HandleBranchSynced;
            NightGalaActive.OnValueChanged -= HandleGalaSynced;
            ConnectedPlayerCount.OnValueChanged -= HandleCountSynced;
            SharedCafeLevel.OnValueChanged -= HandleLevelSynced;
            UnlockedTableCount.OnValueChanged -= HandleTableSynced;
            HookLocalManagers(false);
            base.OnNetworkDespawn();
        }

        private void HookLocalManagers(bool bind)
        {
            if (MoneyManager.Instance != null)
            {
                MoneyManager.Instance.OnMoneyChanged -= OnHostMoneyChanged;
                if (bind) MoneyManager.Instance.OnMoneyChanged += OnHostMoneyChanged;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGemsChanged -= OnHostGemsChanged;
                if (bind) GameManager.Instance.OnGemsChanged += OnHostGemsChanged;
            }

            if (CatCafe.Branches.BranchProgressionManager.Instance != null)
            {
                CatCafe.Branches.BranchProgressionManager.Instance.OnBranchChanged -= OnHostBranchChanged;
                CatCafe.Branches.BranchProgressionManager.Instance.OnNightGalaChanged -= OnHostGalaChanged;
                if (bind)
                {
                    CatCafe.Branches.BranchProgressionManager.Instance.OnBranchChanged += OnHostBranchChanged;
                    CatCafe.Branches.BranchProgressionManager.Instance.OnNightGalaChanged += OnHostGalaChanged;
                }
            }

            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.OnLevelChanged -= OnHostLevelChanged;
                if (bind) LevelManager.Instance.OnLevelChanged += OnHostLevelChanged;
            }

            if (TableManager.Instance != null)
            {
                TableManager.Instance.OnTableUpdated -= OnHostTableUpdated;
                if (bind) TableManager.Instance.OnTableUpdated += OnHostTableUpdated;
            }
        }

        private void PullLocalEconomyToNetwork()
        {
            if (!IsServer) return;
            if (MoneyManager.Instance != null) SharedMoney.Value = MoneyManager.Instance.CurrentMoney;
            if (GameManager.Instance != null) SharedGems.Value = GameManager.Instance.pawGems;
            if (LevelManager.Instance != null) SharedCafeLevel.Value = LevelManager.Instance.cafeLevel;
            if (TableManager.Instance != null) UnlockedTableCount.Value = TableManager.Instance.GetUnlockedTableCount();
            if (CatCafe.Branches.BranchProgressionManager.Instance != null)
            {
                var br = CatCafe.Branches.BranchProgressionManager.Instance.GetCurrentBranch();
                if (br != null) ActiveBranchId.Value = new FixedString64Bytes(br.branchId);
                NightGalaActive.Value = CatCafe.Branches.BranchProgressionManager.Instance.isNightGalaActive;
            }
        }

        private void OnHostMoneyChanged(float amount)
        {
            if (IsServer && !applyingFromNetwork) SharedMoney.Value = amount;
        }

        private void OnHostGemsChanged(int gems)
        {
            if (IsServer && !applyingFromNetwork) SharedGems.Value = gems;
        }

        private void OnHostLevelChanged(int lvl)
        {
            if (IsServer && !applyingFromNetwork) SharedCafeLevel.Value = lvl;
        }

        private void OnHostTableUpdated()
        {
            if (IsServer && !applyingFromNetwork && TableManager.Instance != null)
            {
                UnlockedTableCount.Value = TableManager.Instance.GetUnlockedTableCount();
            }
        }

        private void OnHostBranchChanged(CatCafe.Branches.BranchDefinition branch)
        {
            if (IsServer && branch != null)
            {
                ActiveBranchId.Value = new FixedString64Bytes(branch.branchId);
            }
        }

        private void OnHostGalaChanged(bool active)
        {
            if (IsServer) NightGalaActive.Value = active;
        }

        private void ApplyNetworkToLocalManagers()
        {
            if (IsServer) return;
            applyingFromNetwork = true;
            try
            {
                MoneyManager.Instance?.LoadMoney(SharedMoney.Value);
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.pawGems = SharedGems.Value;
                    GameManager.Instance.AddGems(0);
                }

                string branchStr = ActiveBranchId.Value.ToString();
                if (!string.IsNullOrEmpty(branchStr) && CatCafe.Branches.BranchProgressionManager.Instance != null)
                {
                    var bpm = CatCafe.Branches.BranchProgressionManager.Instance;
                    if (bpm.currentBranchId != branchStr)
                    {
                        var rec = bpm.GetProgress(branchStr);
                        if (rec != null) rec.isUnlocked = true;
                        bpm.SwitchBranch(branchStr, false);
                    }
                    bpm.isNightGalaActive = NightGalaActive.Value;
                }
            }
            finally
            {
                applyingFromNetwork = false;
            }
        }

        private void HandleMoneySynced(float prev, float next)
        {
            if (!IsServer && MoneyManager.Instance != null)
            {
                applyingFromNetwork = true;
                MoneyManager.Instance.LoadMoney(next);
                applyingFromNetwork = false;
            }
            OnSharedStateUpdated?.Invoke();
        }

        private void HandleGemsSynced(int prev, int next)
        {
            if (!IsServer && GameManager.Instance != null)
            {
                applyingFromNetwork = true;
                GameManager.Instance.pawGems = next;
                GameManager.Instance.AddGems(0);
                applyingFromNetwork = false;
            }
            OnSharedStateUpdated?.Invoke();
        }

        private void HandleBranchSynced(FixedString64Bytes prev, FixedString64Bytes next)
        {
            if (!IsServer) ApplyNetworkToLocalManagers();
            OnSharedStateUpdated?.Invoke();
        }

        private void HandleGalaSynced(bool prev, bool next)
        {
            if (!IsServer && CatCafe.Branches.BranchProgressionManager.Instance != null)
            {
                CatCafe.Branches.BranchProgressionManager.Instance.isNightGalaActive = next;
                CatCafe.Maps.CafeMapThemeManager.Instance?.SetNightGalaVisualState(next);
            }
            OnSharedStateUpdated?.Invoke();
        }

        private void HandleCountSynced(int prev, int next)
        {
            OnSharedStateUpdated?.Invoke();
        }

        private void HandleLevelSynced(int prev, int next)
        {
            if (!IsServer && LevelManager.Instance != null)
            {
                applyingFromNetwork = true;
                LevelManager.Instance.cafeLevel = next;
                UIManager.Instance?.UpdateLevelUI();
                applyingFromNetwork = false;
            }
            OnSharedStateUpdated?.Invoke();
        }

        private void HandleTableSynced(int prev, int next)
        {
            if (!IsServer && TableManager.Instance != null)
            {
                applyingFromNetwork = true;
                TableManager.Instance.SetUnlockedTables(next);
                applyingFromNetwork = false;
            }
            OnSharedStateUpdated?.Invoke();
        }

    }
}
