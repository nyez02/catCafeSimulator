using CatCafe.Core;
using System.Collections.Generic;
using UnityEngine;

namespace CatCafe.VFX
{
    public enum FeedbackBurstType
    {
        Heart,
        StarUp,
        Confetti
    }

    /// <summary>
    /// Pool tái sử dụng toàn bộ Floating Text (tiền, tip, x2 VIP, x3 Night Gala)
    /// và hiệu ứng hạt URP (trái tim, nâng sao mèo, pháo giấy 3 sao) — 0 Instantiate/Destroy trong Rush Hour.
    /// </summary>
    public class FloatingFeedbackPool : PersistentSingleton<FloatingFeedbackPool>
    {

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Instance = null;

        [Header("Pool Settings")]
        public int prewarmPerBurstType = 4;

        private readonly Dictionary<FeedbackBurstType, Queue<ParticleSystem>> burstPools =
            new Dictionary<FeedbackBurstType, Queue<ParticleSystem>>();

        private readonly List<(FeedbackBurstType type, ParticleSystem ps, float returnAt)> activeBursts =
            new List<(FeedbackBurstType, ParticleSystem, float)>();

        private Material sharedParticleMat;

        protected override void OnSingletonAwake()
        {

            PrewarmBurstPools();
        }

        private void Update()
        {
            if (activeBursts.Count == 0) return;
            float now = Time.unscaledTime;
            for (int i = activeBursts.Count - 1; i >= 0; i--)
            {
                var item = activeBursts[i];
                if (item.ps == null)
                {
                    activeBursts.RemoveAt(i);
                    continue;
                }
                if (now >= item.returnAt)
                {
                    item.ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    item.ps.gameObject.SetActive(false);
                    burstPools[item.type].Enqueue(item.ps);
                    activeBursts.RemoveAt(i);
                }
            }
        }

        private void PrewarmBurstPools()
        {
            foreach (FeedbackBurstType type in System.Enum.GetValues(typeof(FeedbackBurstType)))
            {
                if (!burstPools.ContainsKey(type))
                {
                    burstPools[type] = new Queue<ParticleSystem>();
                }
                for (int i = 0; i < prewarmPerBurstType; i++)
                {
                    ParticleSystem ps = CreateBurstParticle(type);
                    ps.gameObject.SetActive(false);
                    burstPools[type].Enqueue(ps);
                }
            }
        }

        public void SpawnMoney(Vector3 worldPos, float amount)
        {
            SpawnText(worldPos, $"+${Mathf.RoundToInt(amount)}", new Color(0.35f, 1f, 0.55f));
        }

        public void SpawnTip(Vector3 worldPos, float tipAmount)
        {
            SpawnText(worldPos, $"+${Mathf.RoundToInt(tipAmount)} Lộc Thưởng!", new Color(1f, 0.88f, 0.25f));
            SpawnBurst(FeedbackBurstType.Heart, worldPos);
        }

        public void SpawnVipMultiplier(Vector3 worldPos)
        {
            SpawnText(worldPos + Vector3.up * 0.4f, "x2 Thượng Hạng!", new Color(1f, 0.65f, 0.92f));
            SpawnBurst(FeedbackBurstType.StarUp, worldPos);
        }

        public void SpawnNightGalaBonus(Vector3 worldPos)
        {
            SpawnText(worldPos + Vector3.up * 0.5f, "x3 DẠ TIỆC TINH TÚ!", new Color(0.55f, 0.85f, 1f));
            SpawnBurst(FeedbackBurstType.Confetti, worldPos);
        }

        public void SpawnThreeStarCelebration(Vector3 worldPos)
        {
            SpawnText(worldPos + Vector3.up * 0.6f, "HOÀN HẢO!", new Color(1f, 0.92f, 0.28f));
            SpawnBurst(FeedbackBurstType.Confetti, worldPos);
            SpawnBurst(FeedbackBurstType.StarUp, worldPos);
        }

        public void SpawnText(Vector3 worldPos, string text, Color color)
        {
            if (ObjectPoolManager.Instance != null)
            {
                ObjectPoolManager.Instance.GetFloatingText(text, worldPos, color);
            }
            else if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowFloatingText(text, worldPos, color);
            }
        }

        public void SpawnBurst(FeedbackBurstType type, Vector3 worldPos)
        {
            if (SettingsManager.Instance != null && !SettingsManager.Instance.VfxParticlesEnabled)
            {
                return;
            }

            if (!burstPools.TryGetValue(type, out Queue<ParticleSystem> queue))
            {
                queue = new Queue<ParticleSystem>();
                burstPools[type] = queue;
            }

            ParticleSystem ps = null;
            while (queue.Count > 0 && ps == null) ps = queue.Dequeue();
            if (ps == null) ps = CreateBurstParticle(type);

            ps.transform.position = worldPos;
            ps.gameObject.SetActive(true);
            ps.Clear(true);
            ps.Play(true);
            activeBursts.Add((type, ps, Time.unscaledTime + 1.4f));
        }

        private ParticleSystem CreateBurstParticle(FeedbackBurstType type)
        {
            GameObject go = new GameObject("PooledVFX_"+ type);
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.7f;
            main.startLifetime = 0.85f;
            main.startSpeed = type == FeedbackBurstType.Confetti ? 4.2f : 2.6f;
            main.startSize = type == FeedbackBurstType.Confetti ? 0.16f : 0.22f;
            main.gravityModifier = type == FeedbackBurstType.Confetti ? 0.65f : -0.15f;
            main.maxParticles = 24;
            main.startColor = type switch
            {
                FeedbackBurstType.Heart => new Color(1f, 0.35f, 0.58f),
                FeedbackBurstType.StarUp => new Color(1f, 0.88f, 0.25f),
                _ => new Color(0.45f, 0.85f, 1f)
            };

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, type == FeedbackBurstType.Confetti ? (short)20 : (short)12) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                Texture2D tex = type switch
                {
                    FeedbackBurstType.Heart => CatCafe.VFX.VFXProceduralAssets.HeartTexture,
                    FeedbackBurstType.StarUp => CatCafe.VFX.VFXProceduralAssets.StarSparkleTexture,
                    _ => CatCafe.VFX.VFXProceduralAssets.ConfettiQuadTexture
                };
                bool additive = type == FeedbackBurstType.StarUp;
                renderer.sharedMaterial = CatCafe.VFX.VFXProceduralAssets.GetParticleMaterial(tex, additive);
            }
            return ps;
        }
    }
}
