using CatCafe.Core;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CatVFXManager : PersistentSingleton<CatVFXManager>
{

    private readonly Queue<ParticleSystem> heartPool = new Queue<ParticleSystem>();
    private readonly Queue<ParticleSystem> coinPool = new Queue<ParticleSystem>();
    private readonly Queue<ParticleSystem> confettiPool = new Queue<ParticleSystem>();
    private readonly Queue<ParticleSystem> steamPool = new Queue<ParticleSystem>();
    private readonly Queue<ParticleSystem> starPool = new Queue<ParticleSystem>();
    private readonly Queue<ParticleSystem> mistPool = new Queue<ParticleSystem>();
    private readonly Queue<ParticleSystem> summonPool = new Queue<ParticleSystem>();

    private Material sharedParticleMat;

    protected override void OnSingletonAwake()
    {

        PrewarmPools();
    }

    private Material GetSharedParticleMaterialForName(string objName)
    {
        if (objName.Contains("Heart"))
            return CatCafe.VFX.VFXProceduralAssets.GetParticleMaterial(CatCafe.VFX.VFXProceduralAssets.HeartTexture, false);
        if (objName.Contains("Coin") || objName.Contains("Star") || objName.Contains("Summon"))
            return CatCafe.VFX.VFXProceduralAssets.GetParticleMaterial(CatCafe.VFX.VFXProceduralAssets.StarSparkleTexture, true);
        if (objName.Contains("Steam") || objName.Contains("Mist"))
            return CatCafe.VFX.VFXProceduralAssets.GetParticleMaterial(CatCafe.VFX.VFXProceduralAssets.SoftPuffTexture, false);
        if (objName.Contains("Confetti"))
            return CatCafe.VFX.VFXProceduralAssets.GetParticleMaterial(CatCafe.VFX.VFXProceduralAssets.ConfettiQuadTexture, false);
        return CatCafe.VFX.VFXProceduralAssets.GetParticleMaterial(CatCafe.VFX.VFXProceduralAssets.SoftGlowTexture, true);
    }

    private Material GetSharedParticleMaterial()
    {
        if (sharedParticleMat != null) return sharedParticleMat;
        sharedParticleMat = CatCafe.VFX.VFXProceduralAssets.GetParticleMaterial(CatCafe.VFX.VFXProceduralAssets.SoftGlowTexture, false);
        return sharedParticleMat;
    }

    private void PrewarmPools()
    {
        for (int i = 0; i < 6; i++)
        {
            EnqueuePrewarmed(CreateHeartParticleInstance(), heartPool);
            EnqueuePrewarmed(CreateCoinParticleInstance(), coinPool);
            EnqueuePrewarmed(CreateConfettiParticleInstance(), confettiPool);
            EnqueuePrewarmed(CreateSteamParticleInstance(), steamPool);
            EnqueuePrewarmed(CreateStarParticleInstance(), starPool);
            EnqueuePrewarmed(CreateMistParticleInstance(), mistPool);
            EnqueuePrewarmed(CreateSummonBurstInstance(), summonPool);
        }
    }

    private static void EnqueuePrewarmed(ParticleSystem ps, Queue<ParticleSystem> target)
    {
        if (ps == null) return;
        ps.gameObject.SetActive(false);
        target.Enqueue(ps);
    }

    private ParticleSystem CreateStoppedParticleInstance(string objName, Color startColor, float startSize, float startSpeed, float startLifetime, float duration, float gravityModifier, int burstCount)
    {
        GameObject vfxObj = new GameObject(objName);
        vfxObj.transform.SetParent(transform);
        vfxObj.SetActive(false);

        ParticleSystem ps = vfxObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = duration;
        main.startColor = startColor;
        main.startSize = startSize;
        main.startSpeed = startSpeed;
        main.startLifetime = startLifetime;
        main.gravityModifier = gravityModifier;

        var emission = ps.emission;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0.0f, (short)burstCount) });

        var psr = vfxObj.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            psr.sharedMaterial = GetSharedParticleMaterialForName(objName);
        }

        return ps;
    }

    private ParticleSystem CreateHeartParticleInstance()
    {
        ParticleSystem ps = CreateStoppedParticleInstance(
            "PooledHeartBurstVFX", new Color(1f, 0.4f, 0.7f, 1f), 0.35f, 1.8f, 1.2f, 0.8f, -0.2f, 12);

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 25f;
        shape.radius = 0.2f;

        return ps;
    }

    private ParticleSystem CreateCoinParticleInstance()
    {
        return CreateStoppedParticleInstance(
            "PooledCoinSparkleVFX", new Color(1f, 0.85f, 0.1f, 1f), 0.25f, 2.5f, 0.8f, 0.5f, 0.4f, 16);
    }

    private ParticleSystem CreateConfettiParticleInstance()
    {
        ParticleSystem ps = CreateStoppedParticleInstance(
            "PooledConfettiVFX", new Color(1f, 0.45f, 0.55f, 1f), 0.2f, 3.5f, 1.5f, 0.8f, 0.6f, 30);

        var main = ps.main;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.3f, 0.3f),
            new Color(0.3f, 0.8f, 1f)
        );

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.4f;

        return ps;
    }

    private ParticleSystem CreateSteamParticleInstance()
    {
        return CreateStoppedParticleInstance(
            "PooledSteamVFX", new Color(1f, 1f, 1f, 0.35f), 0.2f, 0.5f, 1.2f, 0.6f, -0.1f, 8);
    }

    private ParticleSystem CreateStarParticleInstance()
    {
        ParticleSystem ps = CreateStoppedParticleInstance(
            "PooledStarSparkleVFX", new Color(1f, 0.92f, 0.35f, 1f), 0.30f, 2.2f, 1.1f, 0.6f, -0.15f, 18);
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.35f;
        return ps;
    }

    private ParticleSystem CreateMistParticleInstance()
    {
        ParticleSystem ps = CreateStoppedParticleInstance(
            "PooledCoolingMistVFX", new Color(0.55f, 0.92f, 1f, 0.55f), 0.38f, 1.1f, 1.3f, 0.8f, 0.05f, 16);
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 38f;
        shape.radius = 0.3f;
        return ps;
    }

    private ParticleSystem CreateSummonBurstInstance()
    {
        ParticleSystem ps = CreateStoppedParticleInstance(
            "PooledGachaSummonVFX", new Color(1f, 0.85f, 0.35f, 1f), 0.34f, 3.2f, 1.35f, 0.9f, -0.1f, 28);
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.45f;
        return ps;
    }

    public void SpawnHeartBurst(Vector3 position)
    {
        SpawnFromPool(heartPool, CreateHeartParticleInstance, position, 1.4f);
    }
    public void PlayHeartBurst(Vector3 position) => SpawnHeartBurst(position);

    public void SpawnCoinSparkle(Vector3 position)
    {
        SpawnFromPool(coinPool, CreateCoinParticleInstance, position, 1.0f);
    }
    public void PlayCoinSparkle(Vector3 position) => SpawnCoinSparkle(position);

    public void SpawnConfettiCelebration(Vector3 position)
    {
        SpawnFromPool(confettiPool, CreateConfettiParticleInstance, position, 1.8f);
    }
    public void PlayConfetti(Vector3 position) => SpawnConfettiCelebration(position);

    public void SpawnCoffeeSteam(Vector3 position)
    {
        SpawnFromPool(steamPool, CreateSteamParticleInstance, position, 1.3f);
    }
    public void PlayCoffeeSteam(Vector3 position) => SpawnCoffeeSteam(position);

    public void SpawnStarSparkleBurst(Vector3 position)
    {
        SpawnFromPool(starPool, CreateStarParticleInstance, position, 1.3f);
    }

    public void SpawnMistCooling(Vector3 position)
    {
        SpawnFromPool(mistPool, CreateMistParticleInstance, position, 1.5f);
    }

    public void SpawnFlashBurst(Vector3 position)
    {
        SpawnFromPool(starPool, CreateStarParticleInstance, position, 1.2f);
    }

    /// <summary>
    /// Hiệu ứng mở quẻ Miêu Duyên đổi màu theo Phẩm Chất (Xanh -> Tím -> Vàng Kim).
    /// </summary>
    public void SpawnRaritySummonBurst(Vector3 position, Color rarityColor, bool isMythic)
    {
        if (SettingsManager.Instance != null && !SettingsManager.Instance.VfxParticlesEnabled) return;

        ParticleSystem ps = null;
        while (summonPool.Count > 0 && ps == null)
        {
            ps = summonPool.Dequeue();
        }
        if (ps == null)
        {
            ps = CreateSummonBurstInstance();
        }

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.startColor = new ParticleSystem.MinMaxGradient(rarityColor, Color.Lerp(rarityColor, Color.white, 0.45f));
        main.startSpeed = isMythic ? 4.4f : 3.0f;
        main.startSize = isMythic ? 0.44f : 0.32f;

        var emission = ps.emission;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0.0f, (short)(isMythic ? 48 : 26)) });

        ps.transform.position = position;
        ps.gameObject.SetActive(true);
        ps.Play();
        StartCoroutine(ReturnToPoolRoutine(ps, summonPool, isMythic ? 1.9f : 1.4f));

        if (isMythic)
        {
            SpawnStarSparkleBurst(position + Vector3.up * 0.35f);
        }
    }

    private void SpawnFromPool(Queue<ParticleSystem> pool, System.Func<ParticleSystem> createFunc, Vector3 position, float delay)
    {
        if (SettingsManager.Instance != null && !SettingsManager.Instance.VfxParticlesEnabled) return;

        ParticleSystem ps = null;
        while (pool.Count > 0 && ps == null)
        {
            ps = pool.Dequeue();
        }

        if (ps == null)
        {
            ps = createFunc();
        }

        ps.transform.position = position;
        ps.gameObject.SetActive(true);
        ps.Play();
        StartCoroutine(ReturnToPoolRoutine(ps, pool, delay));
    }

    private IEnumerator ReturnToPoolRoutine(ParticleSystem ps, Queue<ParticleSystem> targetPool, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (ps != null)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.gameObject.SetActive(false);
            ps.transform.SetParent(transform);
            targetPool.Enqueue(ps);
        }
    }
}
