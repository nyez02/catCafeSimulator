using UnityEngine;

namespace CatCafe.Branches
{
    /// <summary>
    /// Quạt làm mát / Máy phun sương tương tác được tại Quán Cà Phê Bãi Biển (Chi nhánh 3):
    /// - Quay cánh quạt liên tục khi hoạt động.
    /// - Người chơi chạm trực tiếp vào quạt 3D để kích hoạt luồng sương làm mát tạm thời (25s),
    ///   giúp chống cơ chế Nắng nóng & tăng sự hài lòng cho khách.
    /// </summary>
    public class BranchCoolingUnit : MonoBehaviour
    {
        public Transform fanBladesPivot;
        public float boostDurationSeconds = 25f;
        public float cooldownSeconds = 18f;

        private float activeUntil = -10f;
        private float nextUsableAt = -10f;
        private float mistTimer = 0f;

        public bool IsCoolingBoostActive => Time.time < activeUntil;

        private void Update()
        {
            if (fanBladesPivot != null)
            {
                float spinSpeed = IsCoolingBoostActive ? 680f : 220f;
                fanBladesPivot.Rotate(Vector3.forward, spinSpeed * Time.deltaTime, Space.Self);
            }

            if (IsCoolingBoostActive)
            {
                mistTimer += Time.deltaTime;
                if (mistTimer >= 2.2f)
                {
                    mistTimer = 0f;
                    CatVFXManager.Instance?.SpawnMistCooling(transform.position + Vector3.up * 1.4f);
                }
            }
        }

        private void OnMouseDown()
        {
            if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                return;
            ActivateCoolingPulse();
        }

        public void ActivateCoolingPulse()
        {
            if (Time.time < nextUsableAt)
            {
                float remain = Mathf.Max(0f, nextUsableAt - Time.time);
                ToastManager.Instance?.ShowToast($"Máy phun sương đang hồi áp suất ({remain:0}s)!", "");
                return;
            }

            if (CatCafe.Multiplayer.CafeNetworkState.IsConnectedRemoteClient)
            {
                string actor = FirebaseManager.Instance != null ? FirebaseManager.Instance.playerName : "Partner";
                CatCafe.Multiplayer.CafeNetworkState.Instance.RequestCoopActivateCoolingRpc(
                    new Unity.Collections.FixedString64Bytes(CatCafe.Multiplayer.NetworkPlayerController.TrimForFixed64(actor)), transform.position);
                return;
            }

            ApplyLocalCoolingPulse(true);
        }

        public void ApplyLocalCoolingPulse(bool notify)
        {
            activeUntil = Time.time + boostDurationSeconds;
            nextUsableAt = Time.time + cooldownSeconds;

            BranchProgressionManager.Instance?.ActivateTemporaryCoolingBoost(boostDurationSeconds);
            CatVFXManager.Instance?.SpawnMistCooling(transform.position + Vector3.up * 1.4f);
            SoundManager.Instance?.PlayClick();

            if (notify)
            {
                ToastManager.Instance?.ShowToast($"Đã bật Quạt Phun Sương! Mát lạnh trong {boostDurationSeconds:0}s!", "", new Color(0.20f, 0.72f, 0.92f, 0.96f));
                UIManager.Instance?.ShowFloatingText("MÁT RƯỢI!", transform.position + Vector3.up * 2.2f, Color.cyan);
            }
        }
    }
}
