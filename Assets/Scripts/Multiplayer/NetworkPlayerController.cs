using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using TMPro;

namespace CatCafe.Multiplayer
{
    /// <summary>
    /// Đại diện mạng cho mỗi người chơi trong phiên Co-op 2-4 người.
    /// - Owner bám theo PlayerMove cục bộ (giữ nguyên điều khiển WASD/Joystick mượt mà).
    /// - Remote Client hiển thị mô hình nhân vật Chibi Co-op + bảng tên nổi và hoạt ảnh di chuyển.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    [RequireComponent(typeof(NetworkTransform))]
    public class NetworkPlayerController : NetworkBehaviour
    {
        public NetworkVariable<FixedString64Bytes> PlayerDisplayName = new NetworkVariable<FixedString64Bytes>(
            "Chủ Quán", NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public NetworkVariable<bool> IsMovingNet = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        private PlayerMove localPlayerMove;
        private float nextLocalPlayerLookupTime;
        private GameObject remoteVisualRoot;
        private TextMeshPro nameplateText;
        private Vector3 remoteVisualBasePos;
        private float walkAnimTimer;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            PlayerDisplayName.OnValueChanged += (_, next) => UpdateNameplate(next.ToString());

            if (IsOwner)
            {
                localPlayerMove = FindFirstObjectByType<PlayerMove>();
                string myName = FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : $"Chủ Quán #{OwnerClientId}";
                if (string.IsNullOrWhiteSpace(myName)) myName = $"Chủ Quán #{OwnerClientId}";
                PlayerDisplayName.Value = new FixedString64Bytes(myName);

                if (localPlayerMove != null)
                {
                    transform.SetPositionAndRotation(localPlayerMove.transform.position, localPlayerMove.transform.rotation);
                }
            }
            else
            {
                BuildRemoteVisualIfNeeded();
                UpdateNameplate(PlayerDisplayName.Value.ToString());
            }
        }

        private void Update()
        {
            if (!IsSpawned) return;

            if (IsOwner)
            {
                if (localPlayerMove == null && Time.unscaledTime >= nextLocalPlayerLookupTime)
                {
                    nextLocalPlayerLookupTime = Time.unscaledTime + 0.5f;
                    localPlayerMove = FindFirstObjectByType<PlayerMove>();
                }

                if (localPlayerMove != null)
                {
                    Vector3 prevPos = transform.position;
                    transform.SetPositionAndRotation(localPlayerMove.transform.position, localPlayerMove.transform.rotation);
                    bool moving = (transform.position - prevPos).sqrMagnitude > 0.0002f;
                    if (IsMovingNet.Value != moving)
                    {
                        IsMovingNet.Value = moving;
                    }
                }
            }
            else
            {
                UpdateRemoteMotion();
                FaceNameplateToCamera();
            }
        }

        private void BuildRemoteVisualIfNeeded()
        {
            if (remoteVisualRoot != null) return;

            remoteVisualRoot = new GameObject("CoopPartner_Avatar");
            remoteVisualRoot.transform.SetParent(transform, false);
            remoteVisualBasePos = Vector3.zero;

            // Dựng hình đại diện Chibi Co-op gọn nhẹ
            CreateBodyPart("Body", remoteVisualRoot.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.55f, 0.72f, 0.42f), new Color(0.28f, 0.68f, 0.95f), PrimitiveType.Capsule);
            CreateBodyPart("Head", remoteVisualRoot.transform, new Vector3(0f, 1.42f, 0f), new Vector3(0.52f, 0.52f, 0.52f), new Color(1f, 0.88f, 0.78f), PrimitiveType.Sphere);
            CreateBodyPart("Apron", remoteVisualRoot.transform, new Vector3(0f, 0.68f, 0.14f), new Vector3(0.46f, 0.52f, 0.18f), Color.white, PrimitiveType.Cube);

            // Bảng tên trên đầu
            GameObject npObj = new GameObject("Coop_Nameplate");
            npObj.transform.SetParent(transform, false);
            npObj.transform.localPosition = new Vector3(0f, 2.05f, 0f);
            nameplateText = npObj.AddComponent<TextMeshPro>();
            nameplateText.fontSize = 3.2f;
            nameplateText.alignment = TextAlignmentOptions.Center;
            nameplateText.color = new Color(0.55f, 0.95f, 1f);
            nameplateText.outlineWidth = 0.2f;
            nameplateText.outlineColor = Color.black;
        }

        private static void CreateBodyPart(string partName, Transform parent, Vector3 localPos, Vector3 scale, Color color, PrimitiveType type)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = partName;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = scale;

            Collider col = part.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Renderer r = part.GetComponent<Renderer>();
            if (r != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material m = new Material(sh);
                m.color = color;
                r.sharedMaterial = m;
            }
        }

        private void UpdateNameplate(string playerName)
        {
            if (nameplateText != null)
            {
                nameplateText.text = $"{playerName}";
            }
        }

        private void UpdateRemoteMotion()
        {
            if (remoteVisualRoot == null) return;
            if (IsMovingNet.Value)
            {
                walkAnimTimer += Time.deltaTime * 11f;
                float bob = Mathf.Abs(Mathf.Sin(walkAnimTimer)) * 0.08f;
                float sway = Mathf.Sin(walkAnimTimer) * 5f;
                remoteVisualRoot.transform.localPosition = remoteVisualBasePos + new Vector3(0f, bob, 0f);
                remoteVisualRoot.transform.localRotation = Quaternion.Euler(0f, 0f, sway);
            }
            else
            {
                float breathe = Mathf.Sin(Time.time * 2.2f) * 0.02f;
                remoteVisualRoot.transform.localPosition = Vector3.Lerp(
                    remoteVisualRoot.transform.localPosition,
                    remoteVisualBasePos + new Vector3(0f, breathe, 0f),
                    Time.deltaTime * 8f);
                remoteVisualRoot.transform.localRotation = Quaternion.Slerp(
                    remoteVisualRoot.transform.localRotation,
                    Quaternion.identity,
                    Time.deltaTime * 10f);
            }
        }

        private void FaceNameplateToCamera()
        {
            if (nameplateText != null && Camera.main != null)
            {
                nameplateText.transform.rotation = Quaternion.LookRotation(nameplateText.transform.position - Camera.main.transform.position);
            }
        }
    }
}
