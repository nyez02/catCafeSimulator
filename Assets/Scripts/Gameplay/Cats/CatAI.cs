using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public enum CatState
{
    Idle,
    Wander,
    Sleeping,
    Eating,
    Greeting
}

[RequireComponent(typeof(NavMeshAgent))]
public partial class CatAI : MonoBehaviour
{
    private NavMeshAgent agent;
    private Animator animator;

    [Header("Cat Identity")]
    public string catName = "Miu Miu";
    public CatData catData;
    public CatCafe.Gacha.CatRarity rarity = CatCafe.Gacha.CatRarity.Common;

    [Header("Wander Settings")]
    public float walkRadius = 8f;
    public float waitTime = 3f;
    private float stateTimer;
    private float baseSpeed = 2f;
    private bool isHurryingToFood = false;

    [Header("Needs & Stats")]
    [Range(0, 100)] public float hunger = 100f;
    [Range(0, 100)] public float happiness = 80f;
    [Range(0, 100)] public float stamina = 100f;
    public int starLevel = 1;
    public float starExp = 0f;
    public float hungerDecayRate = 0.8f;
    public float happinessDecayRate = 0.3f;
    public float staminaDrainRate = 0.25f;

    [Header("Current State")]
    public CatState currentState = CatState.Idle;

    // Animation state hashes in LittleCat.controller
    private static readonly int HASH_IDLE = Animator.StringToHash("02_Idle_Cat_Copy");
    private static readonly int HASH_WALK = Animator.StringToHash("03_Walk_Cat_Copy");
    private static readonly int HASH_RUN = Animator.StringToHash("04_Run_Cat_Copy");
    private static readonly int HASH_EAT = Animator.StringToHash("07_Eat_Cat_Copy");
    private static readonly int HASH_SLEEP01 = Animator.StringToHash("08_Sleep01_Cat_Copy");
    private static readonly int HASH_SLEEP03 = Animator.StringToHash("10_Sleep03_Cat_Copy");
    private static readonly int HASH_GREET = Animator.StringToHash("06_Greeting_Cat_Copy");

    private FoodBowl targetBowl;
    private Coroutine activeBehaviorRoutine;
    private float needsCheckTimer = 0f;
    private float lastPetFeedbackTime = -10f;

    // Trạng thái nội suy khi chạy vai trò Remote Client trong phòng Co-op
    private bool hasNetworkSnapshot = false;
    private Vector3 netTargetPosition;
    private float netTargetRotY;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        CacheAnimatorCapabilities();
    }

    private void Start()
    {
        baseSpeed = catData != null ? catData.baseMovementSpeed : 2f;
        if (catData != null && rarity == CatCafe.Gacha.CatRarity.Common && catData.rarity != CatCafe.Gacha.CatRarity.Common)
        {
            rarity = catData.rarity;
        }
        agent.speed = baseSpeed;
        stateTimer = waitTime;
        PlayAnimation(HASH_IDLE);

        if (CatManager.Instance != null)
        {
            CatManager.Instance.RegisterCat(this);
        }

        EnsureEmotionBubble();
        ApplyCozyCatVisualPolish();
    }

    public void ApplyNetworkSnapshot(CatCafe.Multiplayer.CatNetSnapshot snap)
    {
        netTargetPosition = snap.Position;
        netTargetRotY = snap.RotY;
        happiness = snap.Happiness;
        hunger = snap.Hunger;
        stamina = snap.Stamina;

        CatState syncedState = (CatState)Mathf.Clamp(snap.State, 0, (int)CatState.Greeting);
        if (!hasNetworkSnapshot || syncedState != currentState)
        {
            currentState = syncedState;
            switch (currentState)
            {
                case CatState.Wander: PlayAnimation(HASH_WALK); break;
                case CatState.Eating: PlayAnimation(HASH_EAT); break;
                case CatState.Sleeping: PlayAnimation(HASH_SLEEP01); break;
                case CatState.Greeting: PlayAnimation(HASH_GREET); break;
                default: PlayAnimation(HASH_IDLE); break;
            }
        }
        hasNetworkSnapshot = true;
    }

    private void OnDestroy()
    {
        StopBehaviorRoutine();
        if (CatManager.Instance != null)
        {
            CatManager.Instance.UnregisterCat(this);
        }
    }

    private void Update()
    {
        if (CatCafe.Multiplayer.CafeNetworkState.IsConnectedRemoteClient)
        {
            if (agent != null && agent.enabled) agent.enabled = false;
            if (hasNetworkSnapshot)
            {
                float netSpeed = currentState == CatState.Wander
                    ? Mathf.Clamp((netTargetPosition - transform.position).magnitude * 10f, 0.4f, baseSpeed * 1.5f)
                    : 0f;
                UpdateLocomotionParams(currentState == CatState.Wander, netSpeed);
                transform.position = Vector3.Lerp(transform.position, netTargetPosition, Time.deltaTime * 10f);
                Quaternion targetRot = Quaternion.Euler(0f, netTargetRotY, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 10f);
            }
            return;
        }
        else if (agent != null && !agent.enabled)
        {
            agent.enabled = true;
            hasNetworkSnapshot = false;
        }

        UpdateNeeds();

        float localSpeed = (agent != null && agent.enabled && agent.isOnNavMesh) ? agent.velocity.magnitude : 0f;
        UpdateLocomotionParams(currentState == CatState.Wander && localSpeed > 0.05f, localSpeed);

        switch (currentState)
        {
            case CatState.Idle:
                HandleIdle();
                break;
            case CatState.Wander:
                HandleWander();
                break;
            case CatState.Eating:
            case CatState.Sleeping:
            case CatState.Greeting:
                break;
        }
    }

    private void UpdateNeeds()
    {
        float happyMult = CatCafe.Wardrobe.CatWardrobeManager.Instance != null
            ? CatCafe.Wardrobe.CatWardrobeManager.Instance.GetHappinessDecayMultiplier(catName)
            : 1f;
        hunger = Mathf.Max(0, hunger - hungerDecayRate * Time.deltaTime);
        happiness = Mathf.Max(0, happiness - happinessDecayRate * happyMult * Time.deltaTime);

        if (currentState == CatState.Sleeping)
        {
            stamina = Mathf.Min(100f, stamina + 4.5f * Time.deltaTime);
        }
        else
        {
            stamina = Mathf.Max(0f, stamina - staminaDrainRate * Time.deltaTime);
        }

        needsCheckTimer += Time.deltaTime;
        if (needsCheckTimer >= 0.3f)
        {
            needsCheckTimer = 0f;

            if (hunger < 30f && (currentState == CatState.Idle || currentState == CatState.Wander) && targetBowl == null)
            {
                FoodBowl bowl = FoodBowl.GetNearestAvailableBowl(transform.position);
                if (bowl != null && TrySetSafeDestination(bowl.transform.position))
                {
                    targetBowl = bowl;
                    isHurryingToFood = true;
                    agent.speed = baseSpeed * 1.45f;
                    currentState = CatState.Wander;
                    PlayLocomotionAnimation(HasState(HASH_RUN) ? HASH_RUN : HASH_WALK);
                }
            }
            else if (stamina < 25f && (currentState == CatState.Idle || currentState == CatState.Wander) && targetBowl == null && CatPlaygroundRoom.Instance != null)
            {
                Vector3 restPos = CatPlaygroundRoom.Instance.GetPlaygroundStationPosition(PlaygroundStationType.SpaBathtub);
                if (Vector3.Distance(transform.position, restPos) > 1.8f && TrySetSafeDestination(restPos))
                {
                    ResetSpeedToWalk();
                    currentState = CatState.Wander;
                    PlayLocomotionAnimation(HASH_WALK);
                }
                else if (Vector3.Distance(transform.position, restPos) <= 2.2f)
                {
                    CatPlaygroundRoom.Instance.UseStation(PlaygroundStationType.SpaBathtub, this, null, false);
                }
            }
        }
    }

    private void HandleIdle()
    {
        stateTimer += Time.deltaTime;
        if (stateTimer >= waitTime)
        {
            DecideNextAction();
        }
    }

    private void HandleWander()
    {
        if (agent == null || !agent.isOnNavMesh) return;

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            ResetSpeedToWalk();

            if (targetBowl != null && Vector3.Distance(transform.position, targetBowl.transform.position) < 1.5f)
            {
                StartBehaviorRoutine(EatRoutine());
                return;
            }

            currentState = CatState.Idle;
            PlayLocomotionAnimation(HASH_IDLE);
            stateTimer = 0f;
            waitTime = Random.Range(2f, 5f);
        }
    }

    private void ResetSpeedToWalk()
    {
        isHurryingToFood = false;
        if (agent != null) agent.speed = baseSpeed;
    }

    private void DecideNextAction()
    {
        stateTimer = 0f;
        float roll = Random.value;

        if (roll < 0.20f)
        {
            StartBehaviorRoutine(SleepRoutine(Random.Range(6f, 12f)));
        }
        else if (roll < 0.50f)
        {
            TableSeat availableTable = TableManager.Instance != null ? TableManager.Instance.GetAvailableTable() : null;
            if (availableTable != null && TrySetSafeDestination(availableTable.transform.position))
            {
                ResetSpeedToWalk();
                currentState = CatState.Wander;
                PlayLocomotionAnimation(HASH_WALK);
            }
            else
            {
                WalkToRandomPoint();
            }
        }
        else
        {
            WalkToRandomPoint();
        }
    }

    private bool TrySetSafeDestination(Vector3 targetPos)
    {
        if (agent == null || !agent.enabled) return false;
        if (!agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit selfHit, 6f, NavMesh.AllAreas))
                agent.Warp(selfHit.position);
            else
                return false;
        }
        if (NavMesh.SamplePosition(targetPos, out NavMeshHit destHit, 3.5f, NavMesh.AllAreas))
        {
            return agent.SetDestination(destHit.position);
        }
        return false;
    }

    private void WalkToRandomPoint()
    {
        if (agent == null || !agent.isOnNavMesh) return;

        Vector3 randomDirection = Random.insideUnitSphere * walkRadius;
        randomDirection += transform.position;

        if (NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, walkRadius, NavMesh.AllAreas))
        {
            ResetSpeedToWalk();
            agent.SetDestination(hit.position);
            currentState = CatState.Wander;
            PlayLocomotionAnimation(HASH_WALK);
        }
        else
        {
            currentState = CatState.Idle;
            PlayLocomotionAnimation(HASH_IDLE);
        }
    }

    private void StartBehaviorRoutine(IEnumerator routine)
    {
        StopBehaviorRoutine();
        activeBehaviorRoutine = StartCoroutine(routine);
    }

    private void StopBehaviorRoutine()
    {
        if (activeBehaviorRoutine != null)
        {
            StopCoroutine(activeBehaviorRoutine);
            activeBehaviorRoutine = null;
        }
    }

    private IEnumerator EatRoutine()
    {
        currentState = CatState.Eating;
        UpdateLocomotionParams(false, 0f);
        PlayAnimation(HASH_EAT);

        float eatDuration = Mathf.Max(1f, eatClipDuration) * 3f;
        yield return new WaitForSeconds(eatDuration);

        if (targetBowl != null)
        {
            float eaten = targetBowl.Eat(40f);
            hunger = Mathf.Min(100f, hunger + eaten * 2f);
            targetBowl = null;
        }

        currentState = CatState.Idle;
        PlayAnimation(HASH_IDLE);
        stateTimer = 0f;
        activeBehaviorRoutine = null;
    }

    private IEnumerator SleepRoutine(float duration)
    {
        currentState = CatState.Sleeping;
        int sleepHash = (Random.value < 0.5f || !HasState(HASH_SLEEP03)) ? HASH_SLEEP01 : HASH_SLEEP03;
        PlayAnimation(sleepHash);

        yield return new WaitForSeconds(duration);

        currentState = CatState.Idle;
        PlayAnimation(HASH_IDLE);
        stateTimer = 0f;
        activeBehaviorRoutine = null;
    }

    /// <summary>
    /// Người chơi bấm vuốt ve mèo
    /// </summary>
    public void Pet()
    {
        if (Time.time - lastPetFeedbackTime < 0.35f) return;
        lastPetFeedbackTime = Time.time;

        float bonus = DecorationManager.Instance != null ? DecorationManager.Instance.GetCatHappinessBonus() : 0f;
        float mythicMult = CatCafe.Gacha.CatGachaManager.Instance != null
            ? CatCafe.Gacha.CatGachaManager.Instance.GetMythicRevenueAndHappinessMultiplier()
            : 1f;
        float gain = (25f + bonus) * mythicMult;
        happiness = Mathf.Min(100f, happiness + gain);
        StartBehaviorRoutine(PetRoutine());
        if (PlayerMove.Instance != null && Vector3.Distance(PlayerMove.Instance.transform.position, transform.position) <= 8f)
        {
            PlayerMove.Instance.PlayActionFeedback(CatCafe.Animation.PlayerActionKind.Pet);
        }

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayCatMeow();
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowFloatingText($"+{gain:0}", transform.position + Vector3.up * 1.2f, Color.magenta);
        }

        DailyQuestManager.Instance?.AddQuestProgress("quest_pet", 1);
        AchievementManager.Instance?.AddProgress("pet_10", 1);
        AchievementManager.Instance?.AddProgress("pet_50", 1);

        if (CatVFXManager.Instance != null)
        {
            CatVFXManager.Instance.SpawnHeartBurst(transform.position + Vector3.up * 0.8f);
        }

        CafeCameraController.Instance?.EnterFocusMode(transform.position + Vector3.up * 0.4f, 8.5f, 1.5f);
        CafeCameraController.Instance?.TriggerShake(0.08f, 0.14f);

        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.OnCatPetted();
        }

        AddStarExp(8f);

        if (CatCafe.Branches.AdoptionEventManager.Instance != null && CatCafe.Branches.AdoptionEventManager.Instance.HasActiveRequest)
        {
            CatCafe.Branches.AdoptionEventManager.Instance.TryMatchCatWithCurrentRequest(this, false);
        }
    }

    public void RestoreStamina(float amount)
    {
        stamina = Mathf.Clamp(stamina + amount, 0f, 100f);
    }

    public void AddStarExp(float expAmount)
    {
        if (expAmount <= 0f || starLevel >= 5) return;
        starExp += expAmount;
        while (starExp >= 100f && starLevel < 5)
        {
            starExp -= 100f;
            starLevel++;
            CatVFXManager.Instance?.SpawnConfettiCelebration(transform.position + Vector3.up * 1f);
            UIManager.Instance?.ShowFloatingText($"{catName} lên {starLevel} Sao!", transform.position + Vector3.up * 1.6f, Color.yellow);
            ToastManager.Instance?.ShowToast($"{catName} đã thăng hạng {starLevel} Sao!", "[*]", new Color(0.95f, 0.72f, 0.2f, 0.95f));
        }
        if (starLevel >= 5) starExp = 100f;
    }

    public string GetBreedDisplayName()
    {
        if (catData != null && !string.IsNullOrEmpty(catData.breed)) return catData.breed;
        return catName;
    }

    public bool MatchesBreedKeyword(string keyword)
    {
        if (string.IsNullOrEmpty(keyword)) return true;
        string lowerKey = keyword.ToLowerInvariant().Replace("mèo ", "").Trim();
        string breed = (catData != null && !string.IsNullOrEmpty(catData.breed) ? catData.breed : "").ToLowerInvariant();
        string cname = (catName ?? "").ToLowerInvariant();
        string dname = (catData != null && !string.IsNullOrEmpty(catData.catName) ? catData.catName : "").ToLowerInvariant();
        return breed.Contains(lowerKey) || cname.Contains(lowerKey) || dname.Contains(lowerKey);
    }

    private IEnumerator PetRoutine()
    {
        currentState = CatState.Greeting;
        UpdateLocomotionParams(false, 0f);
        ResetSpeedToWalk();
        targetBowl = null;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.ResetPath();
        }

        PlayAnimation(HASH_GREET);

        float greetDuration = Mathf.Max(1f, greetClipDuration) * 2f;
        yield return new WaitForSeconds(greetDuration);

        currentState = CatState.Idle;
        PlayAnimation(HASH_IDLE);
        stateTimer = 0f;
        activeBehaviorRoutine = null;
    }

    private void OnMouseDown()
    {
        Pet();
    }
}
