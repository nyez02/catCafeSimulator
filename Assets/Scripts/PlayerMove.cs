using UnityEngine;

/// <summary>
/// Quản lý di chuyển của người chơi (Player Controller)
/// Hỗ trợ cả AnimatorController (nếu prefab có gắn) lẫn Procedural Limbs/Bones cho model Chibi hoặc khối mesh:
/// 1. Động tác chân bước nhịp nhàng (Left/Right Leg cycle)
/// 2. Tay đung đưa nhịp nhàng đối xứng (Left/Right Arm swing)
/// 3. Chạy nước rút (Sprint / Dash) bằng Shift hoặc nút Sprint trên màn hình
/// 4. Smooth settle khi dừng (không đứng khựng đột ngột) & Idle breathing
/// 5. Dust Puff VFX, Sprint Trails & Camera Dynamic FOV
/// </summary>
public class PlayerMove : MonoBehaviour
{
    public static PlayerMove Instance { get; private set; }

    [Header("Movement Settings")]
    public float walkSpeed = 6.0f;
    public float sprintSpeed = 11.5f;
    public float rotationSpeed = 14f;

    [Header("Sprint Settings")]
    public bool isSprinting = false;
    public static bool isMobileSprintHeld = false;
    public float sprintFOVBonus = 6.0f;

    [Header("Movement VFX & Feel")]
    public bool enableMovementVFX = true;
    public float leanAngle = 9f;
    public float bounceHeight = 0.08f;
    public float armSwingAngle = 32f;
    public float sprintArmSwingAngle = 55f;
    public float legSwingAngle = 30f;
    public float sprintLegSwingAngle = 50f;
    public float settleDuration = 0.28f;

    [Header("Procedural Limbs")]
    public Transform leftArmTransform;
    public Transform rightArmTransform;
    public Transform leftLegTransform;
    public Transform rightLegTransform;

    private Animator animator;
    private bool hasAnimatorController;
    private bool hasIsMovingBool;
    private bool hasSpeedFloat;
    private bool hasIsSprintingBool;
    private bool hasMotionSpeedFloat;
    private bool hasGroundedBool;
    private bool hasRunTrigger;
    private bool hasIdleTrigger;
    private bool lastTriggerMovingState;

    private ParticleSystem dustPuffVFX;
    private TrailRenderer sprintTrailLeft;
    private TrailRenderer sprintTrailRight;
    private Transform visualModel;
    private Vector3 initialModelLocalPos;
    private Quaternion initialModelLocalRot;

    private Quaternion initialLeftArmRot = Quaternion.identity;
    private Quaternion initialRightArmRot = Quaternion.identity;
    private Quaternion initialLeftLegRot = Quaternion.identity;
    private Quaternion initialRightLegRot = Quaternion.identity;

    private float stepCycleTimer = 0f;
    private float gaitBlend = 0f;
    private float defaultCameraFOV = 60f;
    private Camera mainCam;

    private static readonly int isMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int speedHash = Animator.StringToHash("Speed");
    private static readonly int isSprintingHash = Animator.StringToHash("IsSprinting");
    private static readonly int motionSpeedHash = Animator.StringToHash("MotionSpeed");
    private static readonly int groundedHash = Animator.StringToHash("Grounded");
    private static readonly int runTriggerHash = Animator.StringToHash("run");
    private static readonly int idleTriggerHash = Animator.StringToHash("idle");

    private CharacterController characterController;
    private const float WORLD_BOUND_X = 64.0f;
    private const float WORLD_BOUND_MIN_Z = -76.0f;
    private const float WORLD_BOUND_MAX_Z = 15.2f;
    private Vector3 smoothMoveVelocity;
    private Vector3 smoothVelocityRef;
    private const float ACCEL_SMOOTH_TIME = 0.09f;
    private const float DECEL_SMOOTH_TIME = 0.12f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState() => Instance = null;

    private void Awake()
    {
        Instance = this;
        gameObject.layer = 9; // Layer Player
        EnsureCharacterController();
    }

    private void EnsureCharacterController()
    {
        characterController = GetComponent<CharacterController>();
        if (characterController == null)
        {
            characterController = gameObject.AddComponent<CharacterController>();
        }
        characterController.radius = 0.4f;
        characterController.height = 1.8f;
        characterController.center = new Vector3(0f, 0.9f, 0f);
        characterController.skinWidth = 0.04f; // >= max(0.01, 10% radius)
        characterController.stepOffset = 0.3f;
        characterController.minMoveDistance = 0f;
    }

    private void Start()
    {
        animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            visualModel = animator.transform;
            CacheAnimatorCapabilities();
        }
        else if (transform.childCount > 0)
        {
            visualModel = transform.GetChild(0);
        }
        else
        {
            visualModel = transform;
        }

        initialModelLocalPos = visualModel.localPosition;
        initialModelLocalRot = visualModel.localRotation;

        mainCam = Camera.main;
        if (mainCam != null)
        {
            defaultCameraFOV = mainCam.fieldOfView;
        }

        if (enableMovementVFX)
        {
            SetupMovementDustVFX();
            SetupSprintTrails();
        }

        if (!hasAnimatorController)
        {
            DetectOrBuildProceduralLimbs();
        }
    }

    private void CacheAnimatorCapabilities()
    {
        hasAnimatorController = animator != null && animator.runtimeAnimatorController != null;
        if (!hasAnimatorController) return;

        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.nameHash == isMovingHash && param.type == AnimatorControllerParameterType.Bool)
                hasIsMovingBool = true;
            else if (param.nameHash == speedHash && param.type == AnimatorControllerParameterType.Float)
                hasSpeedFloat = true;
            else if (param.nameHash == isSprintingHash && param.type == AnimatorControllerParameterType.Bool)
                hasIsSprintingBool = true;
            else if (param.nameHash == motionSpeedHash && param.type == AnimatorControllerParameterType.Float)
                hasMotionSpeedFloat = true;
            else if (param.nameHash == groundedHash && param.type == AnimatorControllerParameterType.Bool)
                hasGroundedBool = true;
            else if (param.nameHash == runTriggerHash && param.type == AnimatorControllerParameterType.Trigger)
                hasRunTrigger = true;
            else if (param.nameHash == idleTriggerHash && param.type == AnimatorControllerParameterType.Trigger)
                hasIdleTrigger = true;
        }
    }

    private void SetupMovementDustVFX()
    {
        GameObject vfxObj = new GameObject("Player_Movement_DustPuff");
        vfxObj.transform.SetParent(transform, false);
        vfxObj.transform.localPosition = new Vector3(0f, 0.05f, -0.2f);

        dustPuffVFX = vfxObj.AddComponent<ParticleSystem>();
        var main = dustPuffVFX.main;
        main.startLifetime = 0.35f;
        main.startSpeed = 0.9f;
        main.startSize = 0.35f;
        main.startColor = new Color(0.95f, 0.92f, 0.85f, 0.65f);
        main.gravityModifier = -0.15f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;

        var emission = dustPuffVFX.emission;
        emission.rateOverTime = 18f;
        emission.enabled = false;

        var shape = dustPuffVFX.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.25f;

        var sizeOverLifetime = dustPuffVFX.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 0.4f);
        curve.AddKey(0.4f, 1f);
        curve.AddKey(1f, 0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var renderer = dustPuffVFX.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader != null) renderer.sharedMaterial = new Material(shader);
    }

    private void SetupSprintTrails()
    {
        GameObject trailObjL = new GameObject("SprintTrail_L");
        trailObjL.transform.SetParent(transform, false);
        trailObjL.transform.localPosition = new Vector3(-0.35f, 0.8f, -0.1f);
        sprintTrailLeft = trailObjL.AddComponent<TrailRenderer>();
        ConfigureTrail(sprintTrailLeft);

        GameObject trailObjR = new GameObject("SprintTrail_R");
        trailObjR.transform.SetParent(transform, false);
        trailObjR.transform.localPosition = new Vector3(0.35f, 0.8f, -0.1f);
        sprintTrailRight = trailObjR.AddComponent<TrailRenderer>();
        ConfigureTrail(sprintTrailRight);
    }

    private void ConfigureTrail(TrailRenderer tr)
    {
        tr.time = 0.22f;
        tr.startWidth = 0.18f;
        tr.endWidth = 0.02f;
        tr.emitting = false;

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader != null) tr.sharedMaterial = new Material(shader);

        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.85f, 0.4f), 0f), new GradientColorKey(new Color(0.4f, 0.8f, 1f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        tr.colorGradient = grad;
    }

    private void DetectOrBuildProceduralLimbs()
    {
        if (visualModel != null)
        {
            if (leftArmTransform == null) leftArmTransform = FindLimbRecursive(visualModel, true, "upperarm", "shoulder", "arm");
            if (rightArmTransform == null) rightArmTransform = FindLimbRecursive(visualModel, false, "upperarm", "shoulder", "arm");
            if (leftLegTransform == null) leftLegTransform = FindLimbRecursive(visualModel, true, "upperleg", "thigh", "leg");
            if (rightLegTransform == null) rightLegTransform = FindLimbRecursive(visualModel, false, "upperleg", "thigh", "leg");
        }

        if (leftArmTransform == null)
            CreateProceduralArm(out leftArmTransform, "Procedural_LeftArm", new Vector3(-0.48f, 0.95f, 0.05f));
        if (rightArmTransform == null)
            CreateProceduralArm(out rightArmTransform, "Procedural_RightArm", new Vector3(0.48f, 0.95f, 0.05f));
        if (leftLegTransform == null)
            CreateProceduralLeg(out leftLegTransform, "Procedural_LeftLeg", new Vector3(-0.24f, 0.48f, 0f));
        if (rightLegTransform == null)
            CreateProceduralLeg(out rightLegTransform, "Procedural_RightLeg", new Vector3(0.24f, 0.48f, 0f));

        if (leftArmTransform != null) initialLeftArmRot = leftArmTransform.localRotation;
        if (rightArmTransform != null) initialRightArmRot = rightArmTransform.localRotation;
        if (leftLegTransform != null) initialLeftLegRot = leftLegTransform.localRotation;
        if (rightLegTransform != null) initialRightLegRot = rightLegTransform.localRotation;
    }

    private Transform FindLimbRecursive(Transform parent, bool isLeft, params string[] limbKeywords)
    {
        Transform[] children = parent.GetComponentsInChildren<Transform>(true);
        foreach (string kw in limbKeywords)
        {
            foreach (Transform child in children)
            {
                if (child == parent) continue;
                string n = child.name.ToLowerInvariant();
                if (!n.Contains(kw)) continue;
                if (MatchesSide(n, isLeft)) return child;
            }
        }
        return null;
    }

    private static bool MatchesSide(string lowerName, bool isLeft)
    {
        if (isLeft)
        {
            return lowerName.Contains("left")
                || lowerName.EndsWith("_l")
                || lowerName.EndsWith(".l")
                || lowerName.Contains("_l_")
                || lowerName.Contains(".l.");
        }

        return lowerName.Contains("right")
            || lowerName.EndsWith("_r")
            || lowerName.EndsWith(".r")
            || lowerName.Contains("_r_")
            || lowerName.Contains(".r.");
    }

    private void CreateProceduralArm(out Transform armTrans, string name, Vector3 localPos)
    {
        GameObject armPivot = new GameObject(name);
        armPivot.transform.SetParent(visualModel != null ? visualModel : transform, false);
        armPivot.transform.localPosition = localPos;

        GameObject armMesh = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        armMesh.name = "ArmMesh";
        armMesh.transform.SetParent(armPivot.transform, false);
        armMesh.transform.localPosition = new Vector3(0f, -0.22f, 0f);
        armMesh.transform.localScale = new Vector3(0.18f, 0.24f, 0.18f);

        Collider col = armMesh.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer r = armMesh.GetComponent<Renderer>();
        if (r != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader != null) r.material = new Material(shader);
            r.material.color = new Color(0.92f, 0.52f, 0.38f);
        }

        armTrans = armPivot.transform;
    }

    private void CreateProceduralLeg(out Transform legTrans, string name, Vector3 localPos)
    {
        GameObject legPivot = new GameObject(name);
        legPivot.transform.SetParent(visualModel != null ? visualModel : transform, false);
        legPivot.transform.localPosition = localPos;

        GameObject legMesh = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        legMesh.name = "LegMesh";
        legMesh.transform.SetParent(legPivot.transform, false);
        legMesh.transform.localPosition = new Vector3(0f, -0.24f, 0f);
        legMesh.transform.localScale = new Vector3(0.20f, 0.26f, 0.20f);

        Collider col = legMesh.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer r = legMesh.GetComponent<Renderer>();
        if (r != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader != null) r.material = new Material(shader);
            r.material.color = new Color(0.18f, 0.22f, 0.30f);
        }

        legTrans = legPivot.transform;
    }

    private void Update()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector2 keyInput = new Vector2(h, v);

        Vector2 touchInput = Vector2.zero;
        if (VirtualJoystick.Instance != null && VirtualJoystick.Instance.Direction.sqrMagnitude > 0.0025f)
        {
            touchInput = VirtualJoystick.Instance.Direction;
        }

        Vector2 finalInput = (touchInput.sqrMagnitude > keyInput.sqrMagnitude) ? touchInput : keyInput;
        float inputStrength = Mathf.Clamp01(finalInput.magnitude);
        bool isMoving = inputStrength > 0.05f;

        // Di chuyển theo hướng Camera hiện tại (mềm mại & trực quan hơn khi xoay camera Q/E)
        Vector3 moveDirection = Vector3.zero;
        if (isMoving)
        {
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam != null)
            {
                Vector3 camFwd = mainCam.transform.forward;
                camFwd.y = 0f;
                camFwd.Normalize();
                Vector3 camRight = mainCam.transform.right;
                camRight.y = 0f;
                camRight.Normalize();
                moveDirection = (camFwd * finalInput.y + camRight * finalInput.x).normalized;
            }
            else
            {
                moveDirection = new Vector3(finalInput.x, 0f, finalInput.y).normalized;
            }
        }

        bool sprintKeyHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || isMobileSprintHeld;
        isSprinting = isMoving && sprintKeyHeld;

        float targetSpeed = isSprinting ? sprintSpeed : walkSpeed;
        Vector3 targetVelocity = isMoving ? moveDirection * (targetSpeed * inputStrength) : Vector3.zero;
        float smoothTime = isMoving ? ACCEL_SMOOTH_TIME : DECEL_SMOOTH_TIME;
        smoothMoveVelocity = Vector3.SmoothDamp(smoothMoveVelocity, targetVelocity, ref smoothVelocityRef, smoothTime);
        float currentSpeed = smoothMoveVelocity.magnitude;

        if (currentSpeed > 0.04f)
        {
            Vector3 displacement = smoothMoveVelocity * Time.deltaTime;
            if (characterController != null && characterController.enabled)
            {
                characterController.Move(displacement);
            }
            else
            {
                transform.Translate(displacement, Space.World);
            }

            // Clamp an toàn trong biên Phố Mèo Thế Giới Mở (bước thẳng từ trong quán ra 5 khu phố)
            Vector3 clamped = transform.position;
            clamped.x = Mathf.Clamp(clamped.x, -WORLD_BOUND_X, WORLD_BOUND_X);
            clamped.y = 0f;
            clamped.z = Mathf.Clamp(clamped.z, WORLD_BOUND_MIN_Z, WORLD_BOUND_MAX_Z);
            if ((clamped - transform.position).sqrMagnitude > 0.0001f)
            {
                if (characterController != null && characterController.enabled)
                {
                    characterController.enabled = false;
                    transform.position = clamped;
                    characterController.enabled = true;
                }
                else
                {
                    transform.position = clamped;
                }
            }

            Vector3 flatVel = new Vector3(smoothMoveVelocity.x, 0f, smoothMoveVelocity.z);
            if (flatVel.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(flatVel.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
        }

        float targetBlend = isMoving ? inputStrength : 0f;
        float blendRate = Time.deltaTime / Mathf.Max(0.05f, settleDuration);
        gaitBlend = Mathf.MoveTowards(gaitBlend, targetBlend, isMoving ? blendRate * 2f : blendRate);

        if (hasAnimatorController)
        {
            UpdateAnimator(isMoving, currentSpeed);
        }
        else
        {
            UpdateProceduralMotion(isMoving, moveDirection, inputStrength);
        }

        UpdateMovementVFX(isMoving);
        UpdateCameraFOV();
    }

    private void UpdateAnimator(bool isMoving, float currentSpeed)
    {
        if (animator == null) return;

        if (hasIsMovingBool) animator.SetBool(isMovingHash, isMoving);
        if (hasSpeedFloat) animator.SetFloat(speedHash, currentSpeed);
        if (hasIsSprintingBool) animator.SetBool(isSprintingHash, isSprinting);
        if (hasMotionSpeedFloat) animator.SetFloat(motionSpeedHash, isMoving ? 1f : 0f);
        if (hasGroundedBool) animator.SetBool(groundedHash, true);

        if (isMoving != lastTriggerMovingState)
        {
            lastTriggerMovingState = isMoving;
            if (isMoving && hasRunTrigger)
            {
                if (hasIdleTrigger) animator.ResetTrigger(idleTriggerHash);
                animator.SetTrigger(runTriggerHash);
            }
            else if (!isMoving && hasIdleTrigger)
            {
                if (hasRunTrigger) animator.ResetTrigger(runTriggerHash);
                animator.SetTrigger(idleTriggerHash);
            }
        }
    }

    private void UpdateProceduralMotion(bool isMoving, Vector3 moveDirection, float inputStrength)
    {
        if (gaitBlend > 0.001f)
        {
            float stepSpeed = isSprinting ? 22f : 13f;
            stepCycleTimer += Time.deltaTime * stepSpeed;

            float curArmSwing = (isSprinting ? sprintArmSwingAngle : armSwingAngle) * gaitBlend;
            float curLegSwing = (isSprinting ? sprintLegSwingAngle : legSwingAngle) * gaitBlend;
            float swing = Mathf.Sin(stepCycleTimer);

            ApplyLimbSwing(leftArmTransform, initialLeftArmRot, swing * curArmSwing);
            ApplyLimbSwing(rightArmTransform, initialRightArmRot, -swing * curArmSwing);
            ApplyLimbSwing(leftLegTransform, initialLeftLegRot, -swing * curLegSwing);
            ApplyLimbSwing(rightLegTransform, initialRightLegRot, swing * curLegSwing);

            if (visualModel != null)
            {
                float idleBreathing = Mathf.Sin(Time.time * 2.5f) * 0.015f * (1f - gaitBlend);
                float bounceY = Mathf.Abs(swing) * (isSprinting ? bounceHeight * 1.45f : bounceHeight) * gaitBlend;
                visualModel.localPosition = initialModelLocalPos + new Vector3(0f, bounceY + idleBreathing, 0f);

                float currentLean = 0f;
                if (isMoving && moveDirection.sqrMagnitude > 0.001f)
                {
                    float turnAngle = Vector3.SignedAngle(transform.forward, moveDirection.normalized, Vector3.up);
                    currentLean = Mathf.Clamp(turnAngle / 90f, -1f, 1f) * (isSprinting ? leanAngle * 1.4f : leanAngle);
                }

                float forwardPitch = (isSprinting ? 8f : 2.5f) * gaitBlend;
                float rollSway = Mathf.Sin(stepCycleTimer * 0.5f) * 2f * gaitBlend;
                Quaternion targetRot = initialModelLocalRot * Quaternion.Euler(forwardPitch, 0f, -currentLean + rollSway);
                visualModel.localRotation = Quaternion.Slerp(visualModel.localRotation, targetRot, Time.deltaTime * 12f);
            }
        }
        else
        {
            stepCycleTimer = 0f;

            if (leftArmTransform != null)
                leftArmTransform.localRotation = Quaternion.Slerp(leftArmTransform.localRotation, initialLeftArmRot, Time.deltaTime * 10f);
            if (rightArmTransform != null)
                rightArmTransform.localRotation = Quaternion.Slerp(rightArmTransform.localRotation, initialRightArmRot, Time.deltaTime * 10f);
            if (leftLegTransform != null)
                leftLegTransform.localRotation = Quaternion.Slerp(leftLegTransform.localRotation, initialLeftLegRot, Time.deltaTime * 10f);
            if (rightLegTransform != null)
                rightLegTransform.localRotation = Quaternion.Slerp(rightLegTransform.localRotation, initialRightLegRot, Time.deltaTime * 10f);

            if (visualModel != null)
            {
                float idleBreathing = Mathf.Sin(Time.time * 2.5f) * 0.015f;
                visualModel.localPosition = Vector3.Lerp(
                    visualModel.localPosition,
                    initialModelLocalPos + new Vector3(0f, idleBreathing, 0f),
                    Time.deltaTime * 8f);
                visualModel.localRotation = Quaternion.Slerp(visualModel.localRotation, initialModelLocalRot, Time.deltaTime * 10f);
            }
        }
    }

    private void ApplyLimbSwing(Transform limb, Quaternion restLocalRot, float angleDeg)
    {
        if (limb == null) return;
        limb.localRotation = restLocalRot;
        Vector3 swingAxis = visualModel != null ? visualModel.right : transform.right;
        limb.Rotate(swingAxis, angleDeg, Space.World);
    }

    private void UpdateMovementVFX(bool isMoving)
    {
        if (dustPuffVFX != null)
        {
            var em = dustPuffVFX.emission;
            if (isMoving && enableMovementVFX)
            {
                em.rateOverTime = isSprinting ? 35f : 16f;
                if (!em.enabled) em.enabled = true;
                if (!dustPuffVFX.isPlaying) dustPuffVFX.Play();
            }
            else if (em.enabled)
            {
                em.enabled = false;
            }
        }

        bool emitTrail = isMoving && isSprinting && enableMovementVFX;
        if (sprintTrailLeft != null) sprintTrailLeft.emitting = emitTrail;
        if (sprintTrailRight != null) sprintTrailRight.emitting = emitTrail;
    }

    private void UpdateCameraFOV()
    {
        if (mainCam == null)
        {
            mainCam = Camera.main;
            if (mainCam != null) defaultCameraFOV = mainCam.fieldOfView;
        }

        if (mainCam != null)
        {
            float targetFOV = isSprinting ? defaultCameraFOV + sprintFOVBonus : defaultCameraFOV;
            mainCam.fieldOfView = Mathf.Lerp(mainCam.fieldOfView, targetFOV, Time.deltaTime * 6f);
        }
    }
}
