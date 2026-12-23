using Unity.Collections;
using UnityEngine;
using CatCafe.Localization;
using CatCafe.Multiplayer;

namespace CatCafe.Branches
{
    /// <summary>
    /// Đài Lưu Ảnh Lưu Niệm tại Vườn Trà Anh Đào và Quảng Trường Mèo Vàng:
    /// - Cho phép chạm/nhấp chụp ảnh lưu niệm cùng mèo và nhận Ngọc Trảo + Focus Camera.
    /// - Hỗ trợ Chụp Ảnh Lưu Niệm Đôi (Co-op Photo Check-in): khi có >= 2 người chơi đứng trong bán kính 4.5m,
    ///   tự động thưởng Nhân Đôi Ngọc Trảo (x2) kèm hiệu ứng lóe sáng & thông báo bằng hữu.
    /// </summary>
    public class BranchCheckInSpot : MonoBehaviour
    {
        public const float COOP_PHOTO_RADIUS = 4.5f;

        public ParticleSystem petalGlowParticles;
        private Light spotLight;

        private void Awake()
        {
            spotLight = GetComponentInChildren<Light>();
        }

        private void Update()
        {
            if (spotLight != null && BranchProgressionManager.Instance != null)
            {
                bool ready = BranchProgressionManager.Instance.CanPerformCheckInPhoto();
                spotLight.intensity = ready ? (2.2f + Mathf.Sin(Time.time * 3f) * 0.4f) : 0.8f;
            }
        }

        private void OnMouseDown()
        {
            if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                return;
            TriggerCheckIn();
        }

        public int CountNearbyPlayers()
        {
            int count = 0;
            float radiusSqr = COOP_PHOTO_RADIUS * COOP_PHOTO_RADIUS;

            if (NetworkPlayerController.ActivePlayers.Count > 0)
            {
                for (int i = 0; i < NetworkPlayerController.ActivePlayers.Count; i++)
                {
                    NetworkPlayerController npc = NetworkPlayerController.ActivePlayers[i];
                    if (npc == null) continue;
                    Vector3 d = npc.CurrentWorldPosition - transform.position;
                    d.y = 0f;
                    if (d.sqrMagnitude <= radiusSqr) count++;
                }
                return Mathf.Max(1, count);
            }

            if (PlayerMove.Instance != null)
            {
                Vector3 d = PlayerMove.Instance.transform.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude <= radiusSqr) count = 1;
            }
            return count;
        }

        public void TriggerCheckIn()
        {
            if (BranchProgressionManager.Instance == null) return;

            int participants = CountNearbyPlayers();
            string actor = FirebaseManager.Instance != null && !string.IsNullOrWhiteSpace(FirebaseManager.Instance.playerName)
                ? FirebaseManager.Instance.playerName
                : LocalizationManager.Tr("coop_partner_default", "Bằng Hữu");
            if (actor.Length > 28) actor = actor.Substring(0, 28);

            if (CafeNetworkState.Instance != null && CafeNetworkState.Instance.IsSpawned)
            {
                CafeNetworkState.Instance.RequestCoopPhotoCheckInBonusRpc(
                    new FixedString64Bytes(NetworkPlayerController.TrimForFixed64(actor)),
                    transform.position,
                    participants);
                CafeCameraController.Instance?.EnterFocusMode(transform.position + Vector3.up * 1.3f, 8.5f, 2.2f);
                CatVFXManager.Instance?.SpawnFlashBurst(transform.position + Vector3.up * 1.8f);
                return;
            }

            int earned = BranchProgressionManager.Instance.PerformCheckInPhoto();
            if (earned > 0)
            {
                if (participants >= 2)
                {
                    GameManager.Instance?.AddGems(earned);
                    string doubleMsg = string.Format(
                        LocalizationManager.Tr("checkin_coop_double_toast", "Lưu Niệm Bằng Hữu — Nhân Đôi Ngọc Trảo! +{0}"),
                        earned * 2);
                    ToastManager.Instance?.ShowToast(doubleMsg, "", new Color(1f, 0.80f, 0.35f));
                }

                CafeCameraController.Instance?.EnterFocusMode(transform.position + Vector3.up * 1.3f, 8.5f, 2.2f);
                CatVFXManager.Instance?.SpawnFlashBurst(transform.position + Vector3.up * 1.8f);
            }
        }
    }
}
