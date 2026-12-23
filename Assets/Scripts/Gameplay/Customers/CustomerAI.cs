using System.Collections;
using CatCafe.Animation;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public partial class CustomerAI : MonoBehaviour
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
    private bool hasIsSittingBool;
    private float celebrateClipDuration = 1.9f;

    private enum CustomerAnimState
    {
        Idle,
        Walking,
        Sitting,
        Eating,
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
        hasIsSittingBool = false;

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
            else if (param.nameHash == AnimatorHashContract.IsSitting && param.type == AnimatorControllerParameterType.Bool)
                hasIsSittingBool = true;
        }

        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] != null && clips[i].name.Contains("Win") && clips[i].length > 0.1f)
            {
                celebrateClipDuration = clips[i].length;
                break;
            }
        }
    }

    private void EnsureCozyUrpMaterials()
    {
        Shader urpLit = Shader.Find("CatCafe/CozyCatRimLit") ?? Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) return;

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || r is ParticleSystemRenderer) continue;
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int m = 0; m < mats.Length; m++)
            {
                Material mat = mats[m];
                if (mat == null) continue;
                string shName = mat.shader != null ? mat.shader.name : string.Empty;
                if (shName == "Standard" || shName.Contains("Hidden/InternalError"))
                {
                    Material upgraded = new Material(urpLit) { name = mat.name + "_URP" };
                    if (mat.HasProperty("_MainTex") && upgraded.HasProperty("_BaseMap"))
                        upgraded.SetTexture("_BaseMap", mat.GetTexture("_MainTex"));
                    if (mat.HasProperty("_Color") && upgraded.HasProperty("_BaseColor"))
                        upgraded.SetColor("_BaseColor", mat.GetColor("_Color"));
                    mats[m] = upgraded;
                    changed = true;
                }
            }
            if (changed) r.sharedMaterials = mats;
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
        EnsureCozyUrpMaterials();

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
        EnsureCozyUrpMaterials();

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
            adoptionBubbleText.text = $"Tìm: {req.requestedBreed}\n >= {req.minHappiness:0}% (Chạm!)";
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
        if (hasIsSittingBool) animator.SetBool(AnimatorHashContract.IsSitting, false);
        if (hasSpeedFloat) animator.SetFloat(HASH_SPEED, 0f);
        if (hasIdleTrigger) animator.SetTrigger(HASH_IDLE_TRIGGER);
    }

        }
