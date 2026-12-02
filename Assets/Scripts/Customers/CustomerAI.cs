using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class CustomerAI : MonoBehaviour
{
    public static readonly System.Collections.Generic.List<CustomerAI> ActiveCustomers = new System.Collections.Generic.List<CustomerAI>();

    private NavMeshAgent agent;
    private Animator animator;
    private Transform visualModel;
    private Vector3 initialVisualLocalPos;
    private Quaternion initialVisualLocalRot;

    private bool hasAnimatorController;
    private bool hasIdleTrigger;
    private bool hasRunTrigger;
    private bool hasFeelTrigger;
    private bool hasBlendFeelingFloat;
    private bool hasIsMovingBool;
    private bool hasSpeedFloat;

    private enum CustomerAnimState
    {
        Idle,
        Walking,
        Celebrating
    }

    private CustomerAnimState currentAnimState = CustomerAnimState.Idle;
    private float procWalkTimer = 0f;
    private float celebrateUntilTime = 0f;

    [Header("Settings")]
    public float cafeStayTime = 8f;
    public float basePayment = 15f;
    public bool isVIP = false;
    public bool isAdoptionVisitor = false;
    public string orderedDrinkName = "Cà Phê Mèo";

    private Transform exitPoint;
    private TableSeat currentTable;
    private CatCafe.Branches.AdoptionRequest adoptionRequest;
    private TMPro.TextMeshPro adoptionBubbleText;
    private GameObject adoptionBubbleObj;
    private CatCafe.UI.CustomerStatusBubble statusBubble;
    private bool isRoyalCritic = false;
    private bool adoptionResolved = false;
    private float vipTipMultiplier = 1f;
    private int vipStarMultiplier = 1;
    private bool waitingForBaristaMinigame = false;
    private bool hasNetworkSnapshot = false;
    private Vector3 netTargetPosition;
    private float netTargetRotY;
    private bool netIsMoving = false;

    private void OnEnable()
    {
        if (!ActiveCustomers.Contains(this)) ActiveCustomers.Add(this);
    }

    private void OnDisable()
    {
        ActiveCustomers.Remove(this);
        hasNetworkSnapshot = false;
    }

    public bool IsMovingForNetwork()
    {
        return agent != null && agent.enabled && agent.isOnNavMesh && agent.velocity.sqrMagnitude > 0.05f;
    }

    public void ApplyNetworkSnapshot(CatCafe.Multiplayer.CustomerNetSnapshot snap)
    {
        netTargetPosition = snap.Position;
        netTargetRotY = snap.RotY;
        netIsMoving = snap.IsMoving != 0;
        isVIP = snap.IsVIP != 0;
        hasNetworkSnapshot = true;
    }

    private static readonly int HASH_IDLE_TRIGGER = Animator.StringToHash("idle");
    private static readonly int HASH_RUN_TRIGGER = Animator.StringToHash("run");
    private static readonly int HASH_FEEL_TRIGGER = Animator.StringToHash("feel");
    private static readonly int HASH_BLEND_FEELING = Animator.StringToHash("blend feeling");
    private static readonly int HASH_IS_MOVING = Animator.StringToHash("IsMoving");
    private static readonly int HASH_SPEED = Animator.StringToHash("Speed");

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        CacheVisualAndAnimator();
    }

    private void CacheVisualAndAnimator()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (visualModel == null)
        {
            if (animator != null)
                visualModel = animator.transform;
            else if (transform.childCount > 0)
                visualModel = transform.GetChild(0);
            else
                visualModel = transform;

            initialVisualLocalPos = visualModel.localPosition;
            initialVisualLocalRot = visualModel.localRotation;
        }

        hasAnimatorController = animator != null && animator.runtimeAnimatorController != null;
        if (!hasAnimatorController) return;

        hasIdleTrigger = false;
        hasRunTrigger = false;
        hasFeelTrigger = false;
        hasBlendFeelingFloat = false;
        hasIsMovingBool = false;
        hasSpeedFloat = false;

        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.nameHash == HASH_IDLE_TRIGGER && param.type == AnimatorControllerParameterType.Trigger)
                hasIdleTrigger = true;
            else if (param.nameHash == HASH_RUN_TRIGGER && param.type == AnimatorControllerParameterType.Trigger)
                hasRunTrigger = true;
            else if (param.nameHash == HASH_FEEL_TRIGGER && param.type == AnimatorControllerParameterType.Trigger)
                hasFeelTrigger = true;
            else if (param.nameHash == HASH_BLEND_FEELING && param.type == AnimatorControllerParameterType.Float)
                hasBlendFeelingFloat = true;
            else if (param.nameHash == HASH_IS_MOVING && param.type == AnimatorControllerParameterType.Bool)
                hasIsMovingBool = true;
            else if (param.nameHash == HASH_SPEED && param.type == AnimatorControllerParameterType.Float)
                hasSpeedFloat = true;
        }
    }

    public void Initialize(Transform exit, bool vip = false)
    {
        exitPoint = exit;
        isVIP = vip;
        var curBranch = CatCafe.Branches.BranchProgressionManager.Instance != null
            ? CatCafe.Branches.BranchProgressionManager.Instance.GetCurrentBranch()
            : null;
        isRoyalCritic = isVIP && curBranch != null && curBranch.hasRoyalCriticVIP;
        isAdoptionVisitor = false;
        adoptionRequest = null;
        adoptionResolved = false;
        vipTipMultiplier = 1f;
        vipStarMultiplier = 1;
        waitingForBaristaMinigame = false;
        SetAdoptionBubbleVisible(false);
        EnsureStatusBubble().Hide();

        StopAllCoroutines();
        CacheVisualAndAnimator();

        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (agent != null && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.velocity = Vector3.zero;
        }

        celebrateUntilTime = 0f;
        ResetAndPlayIdleAnimation();
        StartCoroutine(CustomerLifecycleRoutine());
    }

    public void InitializeAsAdoptionVisitor(Transform exit, CatCafe.Branches.AdoptionRequest request)
    {
        exitPoint = exit;
        isVIP = false;
        isAdoptionVisitor = true;
        adoptionRequest = request;
        adoptionResolved = false;
        waitingForBaristaMinigame = false;

        StopAllCoroutines();
        CacheVisualAndAnimator();

        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (agent != null && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.velocity = Vector3.zero;
        }

        celebrateUntilTime = 0f;
        ResetAndPlayIdleAnimation();
        EnsureAdoptionBubble(request);
        StartCoroutine(AdoptionVisitorRoutine());
    }

    private void EnsureAdoptionBubble(CatCafe.Branches.AdoptionRequest req)
    {
        if (adoptionBubbleObj == null)
        {
            adoptionBubbleObj = new GameObject("AdoptionRequestBubble");
            adoptionBubbleObj.transform.SetParent(transform, false);
            adoptionBubbleObj.transform.localPosition = Vector3.up * 2.35f;
            adoptionBubbleText = adoptionBubbleObj.AddComponent<TMPro.TextMeshPro>();
            adoptionBubbleText.fontSize = 3.2f;
            adoptionBubbleText.alignment = TMPro.TextAlignmentOptions.Center;
            adoptionBubbleText.outlineWidth = 0.22f;
            adoptionBubbleText.outlineColor = Color.black;
        }

        SetAdoptionBubbleVisible(true);
        if (adoptionBubbleText != null && req != null)
        {
            adoptionBubbleText.text = $"🏡 Tìm: {req.requestedBreed}\n❤️ >= {req.minHappiness:0}% (Chạm!)";
            adoptionBubbleText.color = new Color(0.55f, 1f, 0.80f);
        }
    }

    private void SetAdoptionBubbleVisible(bool visible)
    {
        if (adoptionBubbleObj != null)
        {
            adoptionBubbleObj.SetActive(visible);
        }
    }

    public void MarkAdoptionMatched()
    {
        adoptionResolved = true;
        SetAdoptionBubbleVisible(false);
        PlayCelebrateAnimation(1.8f);
    }

    public void MarkAdoptionExpired()
    {
        adoptionResolved = true;
        SetAdoptionBubbleVisible(false);
    }

    private void OnMouseDown()
    {
        if (isAdoptionVisitor && CatCafe.Branches.AdoptionEventManager.Instance != null)
        {
            CatCafe.Branches.AdoptionEventManager.Instance.ShowAdoptionPanel();
        }
    }

    private void LateUpdate()
    {
        if (adoptionBubbleObj != null && adoptionBubbleObj.activeSelf && Camera.main != null)
        {
            adoptionBubbleObj.transform.rotation = Quaternion.LookRotation(adoptionBubbleObj.transform.position - Camera.main.transform.position);
        }
    }

    private CatCafe.UI.CustomerStatusBubble EnsureStatusBubble()
    {
        if (statusBubble == null)
        {
            GameObject bObj = new GameObject("CustomerStatusBubble");
            bObj.transform.SetParent(transform, false);
            bObj.transform.localPosition = Vector3.up * 2.45f;
            statusBubble = bObj.AddComponent<CatCafe.UI.CustomerStatusBubble>();
        }
        return statusBubble;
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

    private IEnumerator AdoptionVisitorRoutine()
    {
        Vector3 loungeTarget = new Vector3(9f, 0f, 5f);
        if (TrySetSafeDestination(loungeTarget))
        {
            PlayWalkAnimation();
            float timeout = 0f;
            while (!HasArrived() && timeout < 15f)
            {
                timeout += Time.deltaTime;
                yield return null;
            }
        }
        PlayIdleAnimation();

        float elapsed = 0f;
        float maxWait = adoptionRequest != null ? adoptionRequest.remainingSeconds : 35f;
        while (!adoptionResolved && elapsed < maxWait)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        SetAdoptionBubbleVisible(false);
        yield return LeaveCafe();
    }

    private void Update()
    {
        if (CatCafe.Multiplayer.CafeNetworkState.IsConnectedRemoteClient)
        {
            if (agent != null && agent.enabled) agent.enabled = false;
            if (hasNetworkSnapshot)
            {
                transform.position = Vector3.Lerp(transform.position, netTargetPosition, Time.deltaTime * 10f);
                Quaternion targetRot = Quaternion.Euler(0f, netTargetRotY, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 10f);
                if (netIsMoving)
                {
                    if (currentAnimState != CustomerAnimState.Walking) PlayWalkAnimation();
                    UpdateProceduralCustomerMotion(true, false);
                }
                else
                {
                    if (currentAnimState == CustomerAnimState.Walking) PlayIdleAnimation();
                    UpdateProceduralCustomerMotion(false, false);
                }
            }
            return;
        }
        else if (agent != null && !agent.enabled)
        {
            agent.enabled = true;
            hasNetworkSnapshot = false;
        }

        bool moving = agent != null && agent.enabled && agent.isOnNavMesh && agent.velocity.sqrMagnitude > 0.05f;

        if (Time.time < celebrateUntilTime)
        {
            UpdateProceduralCustomerMotion(false, true);
            return;
        }

        if (moving)
        {
            if (currentAnimState != CustomerAnimState.Walking)
            {
                PlayWalkAnimation();
            }
            if (hasSpeedFloat && animator != null)
            {
                animator.SetFloat(HASH_SPEED, agent.velocity.magnitude);
            }
            UpdateProceduralCustomerMotion(true, false);
        }
        else
        {
            if (currentAnimState == CustomerAnimState.Walking)
            {
                PlayIdleAnimation();
            }
            if (hasSpeedFloat && animator != null)
            {
                animator.SetFloat(HASH_SPEED, 0f);
            }
            UpdateProceduralCustomerMotion(false, false);
        }
    }

    private void ResetAndPlayIdleAnimation()
    {
        currentAnimState = CustomerAnimState.Idle;
        if (visualModel != null && visualModel != transform)
        {
            visualModel.localPosition = initialVisualLocalPos;
            visualModel.localRotation = initialVisualLocalRot;
        }

        if (!hasAnimatorController || animator == null) return;

        if (hasRunTrigger) animator.ResetTrigger(HASH_RUN_TRIGGER);
        if (hasFeelTrigger) animator.ResetTrigger(HASH_FEEL_TRIGGER);
        if (hasIsMovingBool) animator.SetBool(HASH_IS_MOVING, false);
        if (hasSpeedFloat) animator.SetFloat(HASH_SPEED, 0f);
        if (hasIdleTrigger) animator.SetTrigger(HASH_IDLE_TRIGGER);
    }

    private void PlayWalkAnimation()
    {
        currentAnimState = CustomerAnimState.Walking;
        if (!hasAnimatorController || animator == null) return;

        if (hasIdleTrigger) animator.ResetTrigger(HASH_IDLE_TRIGGER);
        if (hasFeelTrigger) animator.ResetTrigger(HASH_FEEL_TRIGGER);
        if (hasIsMovingBool) animator.SetBool(HASH_IS_MOVING, true);
        if (hasRunTrigger) animator.SetTrigger(HASH_RUN_TRIGGER);
    }

    private void PlayIdleAnimation()
    {
        currentAnimState = CustomerAnimState.Idle;
        if (!hasAnimatorController || animator == null) return;

        if (hasRunTrigger) animator.ResetTrigger(HASH_RUN_TRIGGER);
        if (hasIsMovingBool) animator.SetBool(HASH_IS_MOVING, false);
        if (hasSpeedFloat) animator.SetFloat(HASH_SPEED, 0f);
        if (hasIdleTrigger) animator.SetTrigger(HASH_IDLE_TRIGGER);
    }

    private void PlayCelebrateAnimation(float duration = 1.4f)
    {
        currentAnimState = CustomerAnimState.Celebrating;
        celebrateUntilTime = Time.time + duration;

        if (!hasAnimatorController || animator == null) return;

        if (hasRunTrigger) animator.ResetTrigger(HASH_RUN_TRIGGER);
        if (hasIdleTrigger) animator.ResetTrigger(HASH_IDLE_TRIGGER);
        if (hasBlendFeelingFloat) animator.SetFloat(HASH_BLEND_FEELING, 1f); // 1.0 = Win/Happy trong char_AC
        if (hasFeelTrigger) animator.SetTrigger(HASH_FEEL_TRIGGER);
    }

    private void UpdateProceduralCustomerMotion(bool isMoving, bool isCelebrating)
    {
        if (hasAnimatorController || visualModel == null || visualModel == transform) return;

        if (isCelebrating)
        {
            float hop = Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.12f;
            visualModel.localPosition = initialVisualLocalPos + new Vector3(0f, hop, 0f);
            visualModel.localRotation = initialVisualLocalRot;
        }
        else if (isMoving)
        {
            procWalkTimer += Time.deltaTime * 11f;
            float bob = Mathf.Abs(Mathf.Sin(procWalkTimer)) * 0.06f;
            float sway = Mathf.Sin(procWalkTimer) * 4f;
            visualModel.localPosition = initialVisualLocalPos + new Vector3(0f, bob, 0f);
            visualModel.localRotation = initialVisualLocalRot * Quaternion.Euler(0f, 0f, sway);
        }
        else
        {
            float breathe = Mathf.Sin(Time.time * 2.2f) * 0.015f;
            visualModel.localPosition = Vector3.Lerp(visualModel.localPosition, initialVisualLocalPos + new Vector3(0f, breathe, 0f), Time.deltaTime * 8f);
            visualModel.localRotation = Quaternion.Slerp(visualModel.localRotation, initialVisualLocalRot, Time.deltaTime * 10f);
        }
    }

    private IEnumerator CustomerLifecycleRoutine()
    {
        // 1. Tìm bàn trống (ưu tiên bàn VIP nếu là Khách VIP / Nhà Phê Bình)
        TableSeat table = null;
        if (TableManager.Instance != null)
        {
            table = TableManager.Instance.GetAvailableTable(isVIP);
        }

        if (table == null)
        {
            yield return new WaitForSeconds(3f);
            if (TableManager.Instance != null)
            {
                table = TableManager.Instance.GetAvailableTable(isVIP);
            }

            if (table == null)
            {
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowFloatingText("Hết bàn rồi! :(", transform.position + Vector3.up * 2f, Color.red);
                }
                CatCafe.Branches.StageChallengeManager.Instance?.RecordCustomerServed(0f, 0f, true, isVIP, 1);
                yield return LeaveCafe();
                yield break;
            }
        }

        // 2. Chiếm bàn và đi tới chỗ ngồi
        currentTable = table;
        currentTable.Occupy(this);

        Vector3 sitPos = currentTable.sitPoint != null ? currentTable.sitPoint.position : currentTable.transform.position;
        if (TrySetSafeDestination(sitPos))
        {
            PlayWalkAnimation();
            float walkTimeout = 0f;
            while (!HasArrived() && walkTimeout < 16f)
            {
                walkTimeout += Time.deltaTime;
                yield return null;
            }
        }

        PlayIdleAnimation();

        // Xoay nhẹ mượt theo hướng ghế
        if (currentTable.sitPoint != null)
        {
            float rotElapsed = 0f;
            Quaternion startRot = transform.rotation;
            Quaternion targetRot = currentTable.sitPoint.rotation;
            while (rotElapsed < 0.25f)
            {
                rotElapsed += Time.deltaTime;
                transform.rotation = Quaternion.Slerp(startRot, targetRot, rotElapsed / 0.25f);
                yield return null;
            }
            transform.rotation = targetRot;
        }

        // 3. Gọi món từ thực đơn Chi Nhánh & Chờ phục vụ
        float menuPrice = basePayment;
        orderedDrinkName = "Cà Phê Mèo";
        string drinkIcon = "☕";
        if (CatCafe.Branches.BranchProgressionManager.Instance != null)
        {
            var menu = CatCafe.Branches.BranchProgressionManager.Instance.GetRandomMenuItem();
            if (menu != null)
            {
                orderedDrinkName = menu.displayName;
                menuPrice = menu.price;
                drinkIcon = menu.iconEmoji;
            }
        }

        currentTable.OrderPlaced();
        string vipTag = isRoyalCritic ? "🧐 " : (isVIP ? "👑 " : "");
        EnsureStatusBubble().SetOrderState($"{vipTag}{drinkIcon} {orderedDrinkName}", 1f, true);
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowFloatingText($"{vipTag}{drinkIcon} {orderedDrinkName}!", transform.position + Vector3.up * 2f, Color.yellow);
        }

        // Nếu là khách VIP -> có thể kích hoạt Mini-game Pha Chế VIP (15 giây) để x2 tip & sao
        if (isVIP && CatCafe.UI.BaristaMinigameUI.TryStartForVIP(orderedDrinkName, (tipMult, starMult) =>
        {
            vipTipMultiplier = tipMult;
            vipStarMultiplier = starMult;
            waitingForBaristaMinigame = false;
        }))
        {
            waitingForBaristaMinigame = true;
            float guardWait = 0f;
            while (waitingForBaristaMinigame && guardWait < 18f)
            {
                guardWait += Time.deltaTime;
                EnsureStatusBubble().SetOrderState($"{vipTag}{drinkIcon} {orderedDrinkName}", 1f - (guardWait / 18f), true);
                yield return null;
            }
            waitingForBaristaMinigame = false;
        }
        else
        {
            float orderWait = 2.5f;
            float elapsedWait = 0f;
            while (elapsedWait < orderWait)
            {
                elapsedWait += Time.deltaTime;
                EnsureStatusBubble().SetOrderState($"{vipTag}{drinkIcon} {orderedDrinkName}", 1f - (elapsedWait / orderWait) * 0.25f, true);
                yield return null;
            }
        }

        // Đồ ăn/cafe được dọn lên bàn -> khách vui mừng
        currentTable.ServeFood();
        SoundManager.Instance?.PlayCoffeeMachine();
        TutorialManager.Instance?.OnCoffeeServed();
        PlayCelebrateAnimation(1.2f);
        EnsureStatusBubble().SetOrderState($"{vipTag}😋 Ngon tuyệt!", 1f, false);
        yield return new WaitForSeconds(1.2f);
        PlayIdleAnimation();

        // 4. Thưởng thức cafe & chơi với mèo (Chịu ảnh hưởng Nắng nóng ở Chi Nhánh 3 nếu thiếu vật phẩm làm mát)
        float heatStayFactor = CatCafe.Branches.BranchProgressionManager.Instance != null
            ? CatCafe.Branches.BranchProgressionManager.Instance.GetHeatwaveStayTimeMultiplier()
            : 1f;
        if (CatCafe.Branches.BranchProgressionManager.Instance != null && CatCafe.Branches.BranchProgressionManager.Instance.IsHeatwavePenaltyActive())
        {
            UIManager.Instance?.ShowFloatingText("🥵 Nóng quá! Thiếu Quạt/Ô làm mát!", transform.position + Vector3.up * 2.1f, new Color(1f, 0.45f, 0.2f));
        }

        float effectiveStay = Mathf.Max(1f, (cafeStayTime * heatStayFactor) - 1.2f);
        float enjoyElapsed = 0f;
        while (enjoyElapsed < effectiveStay)
        {
            enjoyElapsed += Time.deltaTime;
            float remainRatio = 1f - Mathf.Clamp01(enjoyElapsed / effectiveStay);
            EnsureStatusBubble().SetOrderState($"{vipTag}{drinkIcon} Thưởng thức", remainRatio, true);
            yield return null;
        }

        // 5. Tính tiền, Tiền tip mèo, Critic VIP Hoàng Gia & Night Gala
        int nearbyCats = currentTable.GetNearbyCatCount();
        float tipMultiplier = DecorationManager.Instance != null ? DecorationManager.Instance.GetTipBonusMultiplier() : 1f;
        float heatTipFactor = CatCafe.Branches.BranchProgressionManager.Instance != null
            ? CatCafe.Branches.BranchProgressionManager.Instance.GetHeatwaveTipMultiplier()
            : 1f;
        float galaFactor = CatCafe.Branches.BranchProgressionManager.Instance != null
            ? CatCafe.Branches.BranchProgressionManager.Instance.GetRevenueMultiplier()
            : 1f;

        float tip = (nearbyCats * 10f) * tipMultiplier * heatTipFactor * vipTipMultiplier;

        // Chi nhánh 4 (Tiệm Bánh Hoàng Gia): Khách VIP / Nhà Phê Bình kiểm tra Mèo Ba Tư / Xiêm độ vui vẻ cao
        float criticBonusFactor = 1f;
        if (isVIP && CatCafe.Branches.BranchProgressionManager.Instance != null)
        {
            var currentBranch = CatCafe.Branches.BranchProgressionManager.Instance.GetCurrentBranch();
            if (currentBranch != null && currentBranch.hasRoyalCriticVIP)
            {
                bool criticHappy = CatCafe.Branches.BranchProgressionManager.Instance.HasSatisfiedRareCatForCritic(out string criticMsg);
                UIManager.Instance?.ShowFloatingText(criticMsg, transform.position + Vector3.up * 2.4f, criticHappy ? Color.yellow : new Color(1f, 0.55f, 0.35f));
                criticBonusFactor = criticHappy ? 1.5f : 0.85f;
            }
        }

        float totalEarned = (menuPrice + tip) * criticBonusFactor;
        if (isVIP)
        {
            totalEarned *= 3f;
            LevelManager.Instance?.AddExp(30 * vipStarMultiplier);
        }

        totalEarned *= galaFactor;
        float effectiveTip = tip * (isVIP ? 2f : 1f) * galaFactor;

        if (MoneyManager.Instance != null)
        {
            MoneyManager.Instance.AddMoney(totalEarned);
        }

        CatCafe.Branches.BranchProgressionManager.Instance?.AddRevenueProgress(totalEarned);
        CatCafe.Branches.StageChallengeManager.Instance?.RecordCustomerServed(totalEarned, effectiveTip, false, isVIP, vipStarMultiplier);

        DailyQuestManager.Instance?.AddQuestProgress("quest_serve", 1);
        AchievementManager.Instance?.AddProgress("serve_10", 1);
        AchievementManager.Instance?.AddProgress("serve_50", 1);

        if (LuckyPiggyBank.Instance != null && effectiveTip > 0)
        {
            LuckyPiggyBank.Instance.AddTipToHui(effectiveTip);
        }

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayCoin();
        }

        if (UIManager.Instance != null)
        {
            string galaTag = galaFactor > 1f ? " [x3 GALA!]" : "";
            string msg = isVIP
                ? $"👑 +{totalEarned:0} Coin! (+{30 * vipStarMultiplier} EXP){galaTag}"
                : (effectiveTip > 0 ? $"+{totalEarned:0} Coin (+${effectiveTip:0} Tip!){galaTag}" : $"+{totalEarned:0} Coin!{galaTag}");
            Color textColor = isVIP ? Color.yellow : Color.green;
            UIManager.Instance.ShowFloatingText(msg, transform.position + Vector3.up * 2f, textColor);
        }

        if (CatVFXManager.Instance != null)
        {
            CatVFXManager.Instance.SpawnCoinSparkle(transform.position + Vector3.up * 1f);
        }

        // 6. Rời bàn và về cửa
        EnsureStatusBubble().Hide();
        currentTable.ReleaseSeat();
        currentTable = null;

        yield return LeaveCafe();
    }

    private IEnumerator LeaveCafe()
    {
        EnsureStatusBubble().Hide();
        if (exitPoint != null && TrySetSafeDestination(exitPoint.position))
        {
            PlayWalkAnimation();
            float leaveTimeout = 0f;
            while (!HasArrived() && leaveTimeout < 16f)
            {
                leaveTimeout += Time.deltaTime;
                yield return null;
            }
        }

        PlayIdleAnimation();

        if (CustomerManager.Instance != null)
        {
            CustomerManager.Instance.OnCustomerLeft();
        }

        if (ObjectPoolManager.Instance != null)
        {
            ObjectPoolManager.Instance.ReturnCustomer(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private bool HasArrived()
    {
        if (agent == null || !agent.isOnNavMesh) return true;
        return !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance;
    }

    private void OnDestroy()
    {
        if (currentTable != null)
        {
            currentTable.ReleaseSeat();
        }
    }
}
