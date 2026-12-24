using System.Collections.Generic;
using CatCafe.Animation;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using TMPro;
using CatCafe.Localization;
using CatCafe.OpenWorld;

namespace CatCafe.Multiplayer
{
    /// <summary>
    /// Đại diện mạng 2.5D HD-2D Anime cho mỗi người chơi trong phiên Co-op 2-4 người (Trong Quán & Phố Mèo Thế Giới Mở).
    /// - Đồng bộ ở tần số 10Hz (0.1s/lần) không cấp phát bộ nhớ trong Update để tối ưu WebGL WSS.
    /// - Nội suy vị trí mượt mà, đồng bộ lật trái/phải, đứng yên / đi bộ / chạy nhanh, trang phục/danh hiệu, khu vực và bong bóng chat/biểu cảm.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    [RequireComponent(typeof(NetworkTransform))]
    public class NetworkPlayerController : NetworkBehaviour
    {
        public static readonly List<NetworkPlayerController> ActivePlayers = new List<NetworkPlayerController>(8);

        private const float SYNC_INTERVAL_SEC = 0.1f; // 10Hz cho WebGL WSS
        private const float POSITION_EPSILON_SQR = 0.0025f;
        private const float TELEPORT_SNAP_DISTANCE_SQR = 144f; // > 12m thì dịch chuyển tức thời

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticRegistry()
        {
            ActivePlayers.Clear();
        }

        public NetworkVariable<FixedString64Bytes> PlayerDisplayName = new NetworkVariable<FixedString64Bytes>(
            "Chủ Quán", NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public NetworkVariable<bool> IsMovingNet = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public NetworkVariable<Vector3> NetPosition = new NetworkVariable<Vector3>(
            Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public NetworkVariable<sbyte> NetFacingSign = new NetworkVariable<sbyte>(
            1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public NetworkVariable<byte> NetMoveState = new NetworkVariable<byte>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public NetworkVariable<FixedString64Bytes> NetOutfitAndTitle = new NetworkVariable<FixedString64Bytes>(
            "", NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public NetworkVariable<byte> NetZoneId = new NetworkVariable<byte>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public NetworkVariable<byte> NetActionKind = new NetworkVariable<byte>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public NetworkVariable<byte> NetActionSeq = new NetworkVariable<byte>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        private PlayerMove _localPlayerMove;
        private Anime2DBillboardCharacter _localBillboard;
        private Anime2DBillboardCharacter _remoteBillboard;
        private TextMeshPro _nameplateText;
        private float _nextLocalPlayerLookupTime;
        private float _nextSyncTime;
        private Vector3 _lastOwnerSamplePos;
        private Vector3 _remoteSmoothVel;
        private bool _hasRemotePos;
        private byte _lastOwnerActionSeq;

        public Vector3 CurrentWorldPosition => IsOwner && _localPlayerMove != null
            ? _localPlayerMove.transform.position
            : transform.position;

        public static NetworkPlayerController FindByClientId(ulong clientId)
        {
            for (int i = 0; i < ActivePlayers.Count; i++)
            {
                NetworkPlayerController ctrl = ActivePlayers[i];
                if (ctrl != null && ctrl.OwnerClientId == clientId)
                {
                    return ctrl;
                }
            }
            return null;
        }

        public static NetworkPlayerController FindByDisplayName(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName)) return null;
            for (int i = 0; i < ActivePlayers.Count; i++)
            {
                NetworkPlayerController ctrl = ActivePlayers[i];
                if (ctrl != null && string.Equals(ctrl.PlayerDisplayName.Value.ToString(), displayName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return ctrl;
                }
            }
            return null;
        }

        public static byte EvaluateZoneFromPosition(Vector3 worldPos)
        {
            if (worldPos.z > -16f) return 0; // Trong Quán
            if (worldPos.x <= -22f) return 2; // Bờ Biển Hoàng Hôn
            if (worldPos.x >= 26f && worldPos.z <= -48f) return 3; // Đỉnh Tháp Mây
            return 1; // Phố Mèo
        }

        public static string GetZoneDisplayLabel(byte zoneId)
        {
            switch (zoneId)
            {
                case 0: return LocalizationManager.Tr("zone_in_cafe", "Đang mở quán");
                case 2: return LocalizationManager.Tr("zone_sunset_beach", "Bờ Biển Hoàng Hôn");
                case 3: return LocalizationManager.Tr("zone_skyline_tower", "Đỉnh Tháp Mây");
                default: return LocalizationManager.Tr("zone_cat_town", "Đang dạo phố");
            }
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (TryGetComponent(out NetworkTransform netTransform))
            {
                // Tắt NetworkTransform mặc định để tránh đồng bộ trùng lặp 30Hz và xung đột nội suy với SmoothDamp 10Hz (WebGL WSS).
                netTransform.enabled = false;
            }

            if (!ActivePlayers.Contains(this))
            {
                ActivePlayers.Add(this);
            }

            PlayerDisplayName.OnValueChanged += HandleNameOrTitleChanged;
            NetOutfitAndTitle.OnValueChanged += HandleNameOrTitleChanged;
            NetZoneId.OnValueChanged += HandleZoneChanged;
            NetPosition.OnValueChanged += HandleRemotePositionChanged;
            NetActionSeq.OnValueChanged += HandleRemoteActionSeqChanged;

            if (IsOwner)
            {
                InitializeOwnerState();
            }
            else
            {
                BuildRemote25DVisualIfNeeded();
                transform.position = NetPosition.Value;
                _hasRemotePos = true;
                RefreshRemoteHeader();
            }
        }

        public override void OnNetworkDespawn()
        {
            ActivePlayers.Remove(this);
            PlayerDisplayName.OnValueChanged -= HandleNameOrTitleChanged;
            NetOutfitAndTitle.OnValueChanged -= HandleNameOrTitleChanged;
            NetZoneId.OnValueChanged -= HandleZoneChanged;
            NetPosition.OnValueChanged -= HandleRemotePositionChanged;
            NetActionSeq.OnValueChanged -= HandleRemoteActionSeqChanged;
            base.OnNetworkDespawn();
        }

        private void InitializeOwnerState()
        {
            _localPlayerMove = PlayerMove.Instance;
            string myName = FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : string.Empty;
            if (string.IsNullOrWhiteSpace(myName))
            {
                myName = $"{LocalizationManager.Tr("default_owner_name", "Chủ Quán")} #{OwnerClientId}";
            }

            PlayerDisplayName.Value = new FixedString64Bytes(TrimForFixed64(myName));

            int lvl = LevelManager.Instance != null ? LevelManager.Instance.cafeLevel : 1;
            string title = $"{LocalizationManager.Tr("title_master_rank", "Quán Chủ Cấp")} {lvl}";
            NetOutfitAndTitle.Value = new FixedString64Bytes(TrimForFixed64(title));

            if (_localPlayerMove != null)
            {
                _localBillboard = _localPlayerMove.GetComponent<Anime2DBillboardCharacter>();
                Vector3 pos = _localPlayerMove.transform.position;
                transform.SetPositionAndRotation(pos, _localPlayerMove.transform.rotation);
                _lastOwnerSamplePos = pos;
                NetPosition.Value = pos;
                NetZoneId.Value = EvaluateZoneFromPosition(pos);
            }
        }

        private void Update()
        {
            if (!IsSpawned) return;

            if (IsOwner)
            {
                TickOwnerSync();
            }
            else
            {
                TickRemoteInterpolation();
                FaceNameplateToCamera();
            }
        }

        private void TickOwnerSync()
        {
            if (_localPlayerMove == null && Time.unscaledTime >= _nextLocalPlayerLookupTime)
            {
                _nextLocalPlayerLookupTime = Time.unscaledTime + 0.5f;
                _localPlayerMove = PlayerMove.Instance;
                if (_localPlayerMove != null)
                {
                    _localBillboard = _localPlayerMove.GetComponent<Anime2DBillboardCharacter>();
                }
            }

            if (_localPlayerMove == null) return;

            Vector3 currentPos = _localPlayerMove.transform.position;
            transform.SetPositionAndRotation(currentPos, _localPlayerMove.transform.rotation);

            if (Time.unscaledTime < _nextSyncTime) return;
            _nextSyncTime = Time.unscaledTime + SYNC_INTERVAL_SEC;

            Vector3 delta = currentPos - _lastOwnerSamplePos;
            _lastOwnerSamplePos = currentPos;

            if ((NetPosition.Value - currentPos).sqrMagnitude > POSITION_EPSILON_SQR)
            {
                NetPosition.Value = currentPos;
            }

            float horizSqr = delta.x * delta.x + delta.z * delta.z;
            byte moveState = 0;
            if (horizSqr > 0.002f)
            {
                moveState = _localPlayerMove.isSprinting ? (byte)2 : (byte)1;
            }

            if (NetMoveState.Value != moveState)
            {
                NetMoveState.Value = moveState;
            }

            bool moving = moveState > 0;
            if (IsMovingNet.Value != moving)
            {
                IsMovingNet.Value = moving;
            }

            sbyte facing = NetFacingSign.Value;
            if (_localBillboard != null)
            {
                facing = _localBillboard.CurrentFacingSign >= 0f ? (sbyte)1 : (sbyte)-1;
            }
            else if (delta.sqrMagnitude > 0.0001f)
            {
                Camera mainCam = Camera.main;
                float proj = mainCam != null ? Vector3.Dot(delta, mainCam.transform.right) : delta.x;
                if (Mathf.Abs(proj) > 0.01f) facing = proj >= 0f ? (sbyte)1 : (sbyte)-1;
            }
            if (facing != 0 && NetFacingSign.Value != facing)
            {
                NetFacingSign.Value = facing;
            }

            byte zone = EvaluateZoneFromPosition(currentPos);
            if (NetZoneId.Value != zone)
            {
                NetZoneId.Value = zone;
            }

            if (_localBillboard != null)
            {
                byte localSeq = _localBillboard.ActionSequence;
                if (localSeq != 0 && localSeq != _lastOwnerActionSeq)
                {
                    _lastOwnerActionSeq = localSeq;
                    NetActionKind.Value = (byte)_localBillboard.LastTriggeredAction;
                    NetActionSeq.Value = localSeq;
                }
            }
        }

        private void TickRemoteInterpolation()
        {
            Vector3 target = NetPosition.Value;
            if (!_hasRemotePos || (transform.position - target).sqrMagnitude > TELEPORT_SNAP_DISTANCE_SQR)
            {
                transform.position = target;
                _remoteSmoothVel = Vector3.zero;
                _hasRemotePos = true;
            }
            else
            {
                transform.position = Vector3.SmoothDamp(transform.position, target, ref _remoteSmoothVel, 0.09f, 25f, Time.deltaTime);
            }

            if (_remoteBillboard != null)
            {
                _remoteBillboard.SetRemoteMotionState(NetFacingSign.Value, NetMoveState.Value);
            }
        }

        public void ShowChatBubble(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            if (IsOwner && _localBillboard != null)
            {
                _localBillboard.ShowChatOverhead(message);
                return;
            }

            if (_remoteBillboard != null)
            {
                _remoteBillboard.ShowChatOverhead(message);
            }
            else
            {
                CatCafe.Social.ChatBubble.ShowBubble(transform, message);
            }
        }

        public void ShowEmote(string emoteLabel, Color accentColor)
        {
            if (string.IsNullOrWhiteSpace(emoteLabel)) return;
            if (IsOwner && _localBillboard != null)
            {
                _localBillboard.ShowEmoteOverhead(emoteLabel, accentColor);
                return;
            }

            if (_remoteBillboard != null)
            {
                _remoteBillboard.ShowEmoteOverhead(emoteLabel, accentColor);
            }
            else
            {
                UIManager.Instance?.ShowFloatingText(emoteLabel, transform.position + Vector3.up * 2.1f, accentColor);
            }
        }

        private void BuildRemote25DVisualIfNeeded()
        {
            if (_remoteBillboard != null) return;

            _remoteBillboard = gameObject.GetComponent<Anime2DBillboardCharacter>();
            if (_remoteBillboard == null)
            {
                _remoteBillboard = gameObject.AddComponent<Anime2DBillboardCharacter>();
            }
            _remoteBillboard.isRemoteDriven = true;
            _remoteBillboard.BuildBillboardRig();
            _remoteBillboard.SetOutfitAccent(GetPartnerTintColor(OwnerClientId));
            BuildRemoteContactShadow();

            GameObject npObj = new GameObject("Coop_Nameplate");
            npObj.transform.SetParent(transform, false);
            npObj.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            _nameplateText = npObj.AddComponent<TextMeshPro>();
            _nameplateText.fontSize = 3.0f;
            _nameplateText.alignment = TextAlignmentOptions.Center;
            _nameplateText.color = new Color(1f, 0.96f, 0.88f);
            _nameplateText.outlineWidth = 0.24f;
            _nameplateText.outlineColor = new Color(0.16f, 0.09f, 0.05f, 0.96f);
        }

        private void BuildRemoteContactShadow()
        {
            if (transform.Find("Coop_ContactShadow") != null) return;
            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shadow.name = "Coop_ContactShadow";
            Destroy(shadow.GetComponent<Collider>());
            shadow.transform.SetParent(transform, false);
            shadow.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            shadow.transform.localScale = new Vector3(0.92f, 0.006f, 0.92f);

            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            if (sh != null)
            {
                Material shadowMat = new Material(sh) { name = "Coop_ContactShadow_Mat" };
                Color tint = new Color(0.16f, 0.10f, 0.07f, 0.42f);
                if (shadowMat.HasProperty("_BaseColor")) shadowMat.SetColor("_BaseColor", tint);
                shadowMat.color = tint;
                if (shadowMat.HasProperty("_Surface")) shadowMat.SetFloat("_Surface", 1f);
                shadow.GetComponent<Renderer>().sharedMaterial = shadowMat;
            }
        }

        private static Color GetPartnerTintColor(ulong clientId)
        {
            int slot = (int)(clientId % 4);
            switch (slot)
            {
                case 1: return new Color(1.0f, 0.93f, 0.95f); // Warm sakura cream
                case 2: return new Color(0.93f, 0.97f, 1.0f); // Soft sky cream
                case 3: return new Color(0.95f, 0.99f, 0.92f); // Soft matcha cream
                default: return new Color(1.0f, 0.98f, 0.94f); // Warm ivory cream
            }
        }

        private void HandleNameOrTitleChanged(FixedString64Bytes prev, FixedString64Bytes next)
        {
            if (!IsOwner) RefreshRemoteHeader();
        }

        private void HandleZoneChanged(byte prev, byte next)
        {
            if (!IsOwner) RefreshRemoteHeader();
        }

        private void HandleRemotePositionChanged(Vector3 prev, Vector3 next)
        {
            if (!IsOwner && !_hasRemotePos)
            {
                transform.position = next;
                _hasRemotePos = true;
            }
        }

        private void HandleRemoteActionSeqChanged(byte prev, byte next)
        {
            if (!IsOwner && next != 0 && _remoteBillboard != null)
            {
                _remoteBillboard.SetRemoteActionState((PlayerActionKind)NetActionKind.Value, next);
            }
        }

        private void RefreshRemoteHeader()
        {
            if (_nameplateText != null)
            {
                string displayName = PlayerDisplayName.Value.ToString();
                string title = NetOutfitAndTitle.Value.ToString();
                _nameplateText.text = string.IsNullOrEmpty(title)
                    ? displayName
                    : $"{displayName}\n<size=68%>{title}</size>";
            }

            if (_remoteBillboard != null)
            {
                _remoteBillboard.SetStatusLabel(GetZoneDisplayLabel(NetZoneId.Value));
            }
        }

        private void FaceNameplateToCamera()
        {
            Camera cam = Camera.main;
            if (_nameplateText != null && cam != null)
            {
                _nameplateText.transform.rotation = cam.transform.rotation;
            }
        }

        public static string TrimForFixed64(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Length > 28 ? value.Substring(0, 28) : value;
        }
    }
}
