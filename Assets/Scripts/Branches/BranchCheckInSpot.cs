using UnityEngine;

namespace CatCafe.Branches
{
    /// <summary>
    /// Khu vực Góc Check-in tại Vườn Trà Anh Đào (Chi nhánh 2):
    /// Cho phép người chơi nhấp chuột / chạm trực tiếp vào cổng Check-in trong không gian 3D
    /// để chụp ảnh cùng mèo và nhận pawGems + VFX + Focus Camera.
    /// </summary>
    public class BranchCheckInSpot : MonoBehaviour
    {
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
            TriggerCheckIn();
        }

        public void TriggerCheckIn()
        {
            if (BranchProgressionManager.Instance == null) return;

            if (CatCafe.Multiplayer.CafeNetworkState.IsConnectedRemoteClient)
            {
                string actor = FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : "Partner";
                CatCafe.Multiplayer.CafeNetworkState.Instance.RequestCoopCheckInPhotoRpc(
                    new Unity.Collections.FixedString64Bytes(actor), transform.position);
                return;
            }

            int earned = BranchProgressionManager.Instance.PerformCheckInPhoto();
            if (earned > 0)
            {
                CafeCameraController.Instance?.EnterFocusMode(transform.position + Vector3.up * 1.3f, 8.5f, 2.2f);
                CatVFXManager.Instance?.SpawnFlashBurst(transform.position + Vector3.up * 1.8f);
            }
        }
    }
}
