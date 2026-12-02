using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class CatStaffAI : MonoBehaviour
{
    public string staffId = "";
    public StaffRole role = StaffRole.Waiter;
    public string staffName = "Mèo Phục Vụ";

    [Header("Movement & Stamina")]
    public float moveSpeed = 2.5f;
    public float waitAtTableTime = 2.0f;
    [Range(0f, 100f)] public float stamina = 100f;
    public float maxStamina = 100f;
    public float staminaDrainPerWork = 6f;
    public int starLevel = 1;
    public bool isRestingAtSpa = false;

    public bool IsTired => stamina <= 15f;

    private NavMeshAgent agent;
    private Animator animator;
    private Transform visualModel;
    private Vector3 initialVisualLocalPos;

    private bool hasController;
    private bool hasIsMovingParam;

    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int HASH_IDLE = Animator.StringToHash("02_Idle_Cat_Copy");
    private static readonly int HASH_WALK = Animator.StringToHash("03_Walk_Cat_Copy");
    private static readonly int HASH_GREET = Animator.StringToHash("06_Greeting_Cat_Copy");

    private Vector3 initialPosition;
    private Coroutine staffRoutine;
    private bool isMovingFlag = false;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            agent = gameObject.AddComponent<NavMeshAgent>();
        }
        agent.speed = moveSpeed;
        agent.stoppingDistance = 0.5f;

        animator = GetComponentInChildren<Animator>();
        visualModel = animator != null ? animator.transform : transform;
        initialVisualLocalPos = visualModel.localPosition;
        initialPosition = transform.position;

        CacheAnimator();
    }

    private void CacheAnimator()
    {
        hasController = animator != null && animator.runtimeAnimatorController != null;
        hasIsMovingParam = false;
        if (!hasController) return;

        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.nameHash == IsMovingHash && param.type == AnimatorControllerParameterType.Bool)
            {
                hasIsMovingParam = true;
                break;
            }
        }
    }

    private void Start()
    {
        PlayIdleAnimation();
        staffRoutine = StartCoroutine(StaffRoutine());
    }

    private void Update()
    {
        if (!hasController && visualModel != null && visualModel != transform)
        {
            float amp = isMovingFlag ? 0.06f : 0.015f;
            float freq = isMovingFlag ? 10f : 2.5f;
            visualModel.localPosition = initialVisualLocalPos + new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * freq)) * amp, 0f);
        }
    }

    private void OnDestroy()
    {
        if (staffRoutine != null) StopCoroutine(staffRoutine);
    }

    private IEnumerator StaffRoutine()
    {
        while (true)
        {
            if (IsTired || isRestingAtSpa)
            {
                isRestingAtSpa = true;
                Vector3 spaPos = CatPlaygroundRoom.Instance != null
                    ? CatPlaygroundRoom.Instance.GetPlaygroundStationPosition(PlaygroundStationType.SpaBathtub)
                    : initialPosition;

                if (TrySetSafeDestination(spaPos) && Vector3.Distance(transform.position, spaPos) > 1.2f)
                {
                    SetMoving(true);
                    float timeout = 0f;
                    while ((agent.pathPending || agent.remainingDistance > agent.stoppingDistance) && timeout < 12f)
                    {
                        timeout += 0.15f;
                        yield return new WaitForSeconds(0.15f);
                    }
                    SetMoving(false);
                }

                PlayIdleAnimation();
                UIManager.Instance?.ShowFloatingText($"🛁 {staffName} đang nghỉ Spa...", transform.position + Vector3.up * 1.4f, new Color(0.6f, 0.9f, 1f));

                while (stamina < 85f)
                {
                    RestoreStamina(12f);
                    yield return new WaitForSeconds(1f);
                }
                isRestingAtSpa = false;
                UIManager.Instance?.ShowFloatingText($"⚡ {staffName} đã tràn đầy năng lượng!", transform.position + Vector3.up * 1.4f, Color.green);
                continue;
            }

            Vector3 targetPos = GetNextTargetPosition();

            if (TrySetSafeDestination(targetPos))
            {
                SetMoving(true);
                float timeout = 0f;
                while ((agent.pathPending || agent.remainingDistance > agent.stoppingDistance) && timeout < 12f)
                {
                    timeout += 0.15f;
                    yield return new WaitForSeconds(0.15f);
                }

                SetMoving(false);
            }

            // Làm việc tại bàn / quầy kèm hoạt ảnh chào mừng vui vẻ
            PlayWorkAnimation();
            PerformWorkEffect();
            stamina = Mathf.Max(0f, stamina - staminaDrainPerWork);
            yield return new WaitForSeconds(waitAtTableTime);
            PlayIdleAnimation();
        }
    }

    public void RestoreStamina(float amount)
    {
        stamina = Mathf.Clamp(stamina + amount, 0f, maxStamina);
    }

    public void UpgradeStar()
    {
        if (starLevel < 5) starLevel++;
    }

    private void SetMoving(bool moving)
    {
        isMovingFlag = moving;
        if (!hasController || animator == null) return;

        if (hasIsMovingParam)
        {
            animator.SetBool(IsMovingHash, moving);
        }

        int targetState = moving ? HASH_WALK : HASH_IDLE;
        if (animator.HasState(0, targetState))
        {
            animator.CrossFade(targetState, 0.2f);
        }
    }

    private void PlayWorkAnimation()
    {
        if (hasController && animator != null && animator.HasState(0, HASH_GREET))
        {
            animator.CrossFade(HASH_GREET, 0.2f);
        }
        else
        {
            UIAnimationHelper.PunchScale(this, visualModel != null ? visualModel : transform, 1.12f, 0.28f, false);
        }
    }

    private void PlayIdleAnimation()
    {
        isMovingFlag = false;
        if (!hasController || animator == null) return;

        if (hasIsMovingParam) animator.SetBool(IsMovingHash, false);
        if (animator.HasState(0, HASH_IDLE))
        {
            animator.CrossFade(HASH_IDLE, 0.2f);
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
        if (NavMesh.SamplePosition(targetPos, out NavMeshHit destHit, 4f, NavMesh.AllAreas))
        {
            return agent.SetDestination(destHit.position);
        }
        return false;
    }

    private Vector3 GetNextTargetPosition()
    {
        if (TableManager.Instance != null)
        {
            TableSeat table = TableManager.Instance.GetAvailableTable();
            if (table != null)
            {
                return table.transform.position;
            }
        }

        Vector2 randomCircle = Random.insideUnitCircle * 4f;
        return initialPosition + new Vector3(randomCircle.x, 0f, randomCircle.y);
    }

    private void PerformWorkEffect()
    {
        if (CatVFXManager.Instance != null)
        {
            CatVFXManager.Instance.PlayCoinSparkle(transform.position + Vector3.up * 0.8f);
        }

        string actionIcon = role switch
        {
            StaffRole.Waiter => "☕ Đã dọn bàn!",
            StaffRole.Barista => "✨ Đã chuẩn bị cafe!",
            StaffRole.Cleaner => "🧹 Quán sáng bóng!",
            _ => "🐾 Chăm chỉ!"
        };

        if (UIManager.Instance != null && Random.value < 0.35f)
        {
            UIManager.Instance.ShowFloatingText(actionIcon, transform.position + Vector3.up * 1.5f, Color.cyan);
        }
    }
}
