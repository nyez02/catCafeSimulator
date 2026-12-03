using UnityEngine;
using CatCafe.Audio;
using CatCafe.VFX;

namespace CatCafe.OpenWorld
{
    /// <summary>
    /// Điểm thu thập nguyên liệu đặc sản ngoài Phố Mèo Thế Giới Mở (Cozy 2026: Khám phá -> Thu thập -> Pha chế).
    /// Tự động phát sáng khi lại gần, thu thập bằng [E] hoặc bước sát vào, tự hồi lại sau cooldown.
    /// </summary>
    public class OpenWorldForageNode : MonoBehaviour
    {
        public string ingredientName = "Lá Trà Matcha";
        public float rewardCoins = 35f;
        public float collectRadius = 2.4f;
        public float respawnSeconds = 25f;

        private bool _isAvailable = true;
        private float _respawnTimer;
        private Renderer[] _renderers;
        private Vector3 _basePos;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _basePos = transform.position;
        }

        private void Update()
        {
            if (!_isAvailable)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    SetAvailable(true);
                }
                return;
            }

            // Bobbing nhẹ để nổi bật như vật phẩm Cozy 3D
            transform.position = _basePos + new Vector3(0f, Mathf.Sin(Time.time * 2.4f + _basePos.x) * 0.10f, 0f);
            transform.Rotate(0f, 38f * Time.deltaTime, 0f, Space.World);

            if (PlayerMove.Instance == null) return;
            Vector3 d = PlayerMove.Instance.transform.position - _basePos;
            d.y = 0f;
            if (d.sqrMagnitude <= collectRadius * collectRadius)
            {
                Collect();
            }
        }

        public void Collect()
        {
            if (!_isAvailable) return;
            SetAvailable(false);
            _respawnTimer = respawnSeconds;

            if (MoneyManager.Instance != null)
            {
                MoneyManager.Instance.AddMoney(rewardCoins);
            }

            AudioManager.Instance?.PlayCoin();
            CatVFXManager.Instance?.PlayConfetti(_basePos + Vector3.up * 0.8f);
            FloatingFeedbackPool.Instance?.SpawnText(
                _basePos + Vector3.up * 1.4f,
                $"+{ingredientName} (+${rewardCoins:0})",
                new Color(1f, 0.88f, 0.42f));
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
