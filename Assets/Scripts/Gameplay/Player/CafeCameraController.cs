using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using CatCafe.Branches;
using CatCafe.Core;
using CatCafe.UI;

/// <summary>
/// Bộ điều khiển Camera Cinemachine 6.6.0 cho Tiệm Cà Phê Mèo:
/// - Tự gắn CinemachineBrain lên MainCamera + CinemachineCamera (CM_CafeFollowCam).
/// - Zoom mượt bằng con lăn chuột hoặc chụm 2 ngón tay (Mobile).
/// - Xoay góc nhìn quán mượt bằng chuột phải hoặc phím Q/E.
/// - Focus Mode: tự động phóng nhẹ vào quầy pha chế khi chơi BaristaMinigameUI, khi vuốt mèo hoặc Check-in Vườn Anh Đào.
/// - Screen Shake nhẹ qua CinemachineCameraOffset (tắt/bật theo SettingsManager).
/// </summary>
public class CafeCameraController : MonoSingleton<CafeCameraController>
{

    public static bool IsDrivingCinemachine =>
        Instance != null &&
        Instance.virtualCamera != null &&
        Instance.virtualCamera.isActiveAndEnabled &&
        Instance.brain != null &&
        Instance.brain.enabled;

    [Header("Targets")]
    public Transform followTarget;

    [Header("Orbit & Zoom Settings")]
    public float orbitYaw = 0f;
    public float orbitPitch = 34f;
    public float currentDistance = 12.5f;
    public float minDistance = 6.5f;
    public float maxDistance = 28f;
    public float orbitSensitivity = 1f;
    public float zoomSpeedMultiplier = 1f;
    public float smoothSpeed = 10f;
    public bool enableScreenShake = true;
    public Vector3 fallbackOffset = new Vector3(0f, 7.0f, -10.4f);

    [Header("Cinemachine Components")]
    public CinemachineBrain brain;
    public CinemachineCamera virtualCamera;
    public CinemachineFollow cmFollow;
    public CinemachineRotationComposer cmAim;
    public CinemachineCameraOffset cmOffset;

    private float targetDistance = 12.5f;
    private float targetYaw = 0f;
    private float targetPitch = 34f;

    private bool isFocusMode = false;
    private Transform focusAnchorTransform;
    private float focusRestoreDistance = 12.5f;
    private float focusAutoExitAt = -1f;
    private float savedFollowDistance = 12.5f;

    private float shakeTimer = 0f;
    private float shakeDuration = 0f;
    private float shakeAmplitude = 0f;
    private float prevPinchDist = 0f;

    protected override void OnSingletonAwake()
    {
        EnsureCinemachineHierarchy();
    }

    private void Start()
    {
        EnsureCinemachineHierarchy();
        ResolvePlayerTarget();
        if (SettingsManager.Instance != null)
        {
            orbitSensitivity = SettingsManager.Instance.CameraSensitivity;
            zoomSpeedMultiplier = SettingsManager.Instance.CameraZoomSpeed;
            enableScreenShake = SettingsManager.Instance.ScreenShakeEnabled;
        }
    }

    public void EnsureCinemachineHierarchy()
    {
        Camera cam = GetComponent<Camera>() ?? Camera.main;
        if (cam == null) return;

        brain = cam.GetComponent<CinemachineBrain>();
        if (brain == null)
        {
            brain = cam.gameObject.AddComponent<CinemachineBrain>();
        }
        brain.IgnoreTimeScale = true;
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.35f);

        GameObject vcamObj = GameObject.Find("CM_CafeFollowCam");
        if (vcamObj == null)
        {
            vcamObj = new GameObject("CM_CafeFollowCam");
            vcamObj.transform.position = cam.transform.position;
            vcamObj.transform.rotation = cam.transform.rotation;
        }

        virtualCamera = vcamObj.GetComponent<CinemachineCamera>();
        if (virtualCamera == null) virtualCamera = vcamObj.AddComponent<CinemachineCamera>();
        virtualCamera.Lens.FieldOfView = cam.fieldOfView > 20f ? cam.fieldOfView : 52f;
        virtualCamera.Priority = 10;

        cmFollow = vcamObj.GetComponent<CinemachineFollow>();
        if (cmFollow == null) cmFollow = vcamObj.AddComponent<CinemachineFollow>();
        cmFollow.TrackerSettings.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
        cmFollow.TrackerSettings.PositionDamping = new Vector3(0.45f, 0.45f, 0.45f);

        cmAim = vcamObj.GetComponent<CinemachineRotationComposer>();
        if (cmAim == null) cmAim = vcamObj.AddComponent<CinemachineRotationComposer>();
        cmAim.TargetOffset = new Vector3(0f, 1.1f, 0f);
        cmAim.Damping = new Vector2(0.35f, 0.35f);

        cmOffset = vcamObj.GetComponent<CinemachineCameraOffset>();
        if (cmOffset == null) cmOffset = vcamObj.AddComponent<CinemachineCameraOffset>();

        if (focusAnchorTransform == null)
        {
            GameObject anchorObj = GameObject.Find("CM_FocusAnchor");
            if (anchorObj == null)
            {
                anchorObj = new GameObject("CM_FocusAnchor");
            }
            focusAnchorTransform = anchorObj.transform;
        }

        ResolvePlayerTarget();
        ApplyFollowOffsetImmediate();
    }

    public void ResolvePlayerTarget()
    {
        if (followTarget == null && PlayerMove.Instance != null)
        {
            followTarget = PlayerMove.Instance.transform;
        }

        if (virtualCamera != null && !isFocusMode && followTarget != null)
        {
            virtualCamera.Follow = followTarget;
            virtualCamera.LookAt = followTarget;
        }
    }

    private void Update()
    {
        ResolvePlayerTarget();
        if (virtualCamera == null) return;

        if (!isFocusMode && BaristaMinigameUI.Instance != null && BaristaMinigameUI.Instance.IsPlaying)
        {
            EnterBaristaFocus();
        }
        else if (isFocusMode && focusAutoExitAt > 0f && Time.unscaledTime >= focusAutoExitAt)
        {
            bool baristaStillPlaying = BaristaMinigameUI.Instance != null && BaristaMinigameUI.Instance.IsPlaying;
            if (!baristaStillPlaying)
            {
                ExitFocusMode();
            }
        }

        HandleZoomInput();
        HandleOrbitInput();

        currentDistance = Mathf.Lerp(currentDistance, targetDistance, Time.unscaledDeltaTime * smoothSpeed);
        orbitYaw = Mathf.LerpAngle(orbitYaw, targetYaw, Time.unscaledDeltaTime * smoothSpeed);
        orbitPitch = Mathf.Lerp(orbitPitch, targetPitch, Time.unscaledDeltaTime * smoothSpeed);

        ApplyFollowOffsetImmediate();
        UpdateScreenShake();
    }

    private void LateUpdate()
    {
        if (IsDrivingCinemachine || followTarget == null) return;

        Vector3 desiredPosition = followTarget.position + fallbackOffset;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        transform.LookAt(followTarget);
    }

    private void HandleZoomInput()
    {
        bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        // 1. Mouse scroll wheel
        if (!pointerOverUi && Mouse.current != null)
        {
            float scrollY = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                float step = (scrollY / 120f) * 2.0f * zoomSpeedMultiplier;
                targetDistance = Mathf.Clamp(targetDistance - step, minDistance, maxDistance);
            }
        }

        // 2. Touch 2-finger pinch (Mobile)
        if (Touchscreen.current != null && Touchscreen.current.touches.Count >= 2)
        {
            var t0 = Touchscreen.current.touches[0];
            var t1 = Touchscreen.current.touches[1];
            if (t0.press.isPressed && t1.press.isPressed)
            {
                Vector2 p0 = t0.position.ReadValue();
                Vector2 p1 = t1.position.ReadValue();
                float dist = Vector2.Distance(p0, p1);
                if (prevPinchDist > 1f)
                {
                    float delta = (dist - prevPinchDist) * 0.025f * zoomSpeedMultiplier;
                    targetDistance = Mathf.Clamp(targetDistance - delta, minDistance, maxDistance);
                }
                prevPinchDist = dist;
                return;
            }
        }
        prevPinchDist = 0f;
    }

    private void HandleOrbitInput()
    {
        bool typingInInput = EventSystem.current != null &&
                             EventSystem.current.currentSelectedGameObject != null &&
                             EventSystem.current.currentSelectedGameObject.GetComponent<TMPro.TMP_InputField>() != null;
        if (typingInInput) return;

        // Right mouse drag orbit
        if (Mouse.current != null && Mouse.current.rightButton.isPressed)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            targetYaw += delta.x * 0.22f * orbitSensitivity;
            targetPitch = Mathf.Clamp(targetPitch - delta.y * 0.14f * orbitSensitivity, 24f, 68f);
        }

        // Keyboard Q/E gentle orbit
        if (Keyboard.current != null)
        {
            if (Keyboard.current.qKey.isPressed)
                targetYaw -= 65f * orbitSensitivity * Time.unscaledDeltaTime;
            if (Keyboard.current.eKey.isPressed)
                targetYaw += 65f * orbitSensitivity * Time.unscaledDeltaTime;
        }
    }

    private void ApplyFollowOffsetImmediate()
    {
        if (cmFollow == null) return;
        float radPitch = orbitPitch * Mathf.Deg2Rad;
        float radYaw = orbitYaw * Mathf.Deg2Rad;
        float horizDist = currentDistance * Mathf.Cos(radPitch);
        float height = currentDistance * Mathf.Sin(radPitch);
        cmFollow.FollowOffset = new Vector3(
            -Mathf.Sin(radYaw) * horizDist,
            Mathf.Max(3.2f, height),
            -Mathf.Cos(radYaw) * horizDist);
    }

    private void EnterBaristaFocus()
    {
        GameObject bar = GameObject.Find("Grand_Bar_Kitchen");
        Vector3 barPos = bar != null ? bar.transform.position + new Vector3(-13f, 0.8f, 11f) : new Vector3(-13f, 0.8f, 11f);
        if (bar != null && bar.transform.childCount > 0)
        {
            barPos = bar.transform.GetChild(0).position;
        }
        EnterFocusMode(barPos, 8.2f, 16f);
    }

    private float baseCameraFov = -1f;
    private float sprintFovBoost;

    public void SetSprintFovBoost(float boostDegrees)
    {
        sprintFovBoost = Mathf.Max(0f, boostDegrees);
        if (virtualCamera != null)
        {
            var lens = virtualCamera.Lens;
            if (baseCameraFov <= 0f) baseCameraFov = lens.FieldOfView;
            lens.FieldOfView = Mathf.Clamp(baseCameraFov + sprintFovBoost, 35f, 80f);
            virtualCamera.Lens = lens;
        }
    }

    public bool IsBaristaFocusActive => isFocusMode && BaristaMinigameUI.Instance != null && BaristaMinigameUI.Instance.IsPlaying;

    public void EnterFocusMode(Vector3 worldPos, float zoomDistance = 7.5f, float autoExitSeconds = 2.4f)
    {
        if (virtualCamera == null || focusAnchorTransform == null) return;
        // Không để thao tác vuốt ve mèo cắt ngang góc quay tập trung của mini-game pha chế Barista
        if (IsBaristaFocusActive && autoExitSeconds > 0f && autoExitSeconds < 5f) return;
        if (!isFocusMode)
        {
            savedFollowDistance = targetDistance;
        }

        isFocusMode = true;
        focusAnchorTransform.position = worldPos;
        virtualCamera.Follow = focusAnchorTransform;
        virtualCamera.LookAt = focusAnchorTransform;
        focusRestoreDistance = savedFollowDistance;
        targetDistance = Mathf.Clamp(zoomDistance, minDistance, maxDistance);
        focusAutoExitAt = autoExitSeconds > 0f ? Time.unscaledTime + autoExitSeconds : -1f;
    }

    public void ExitFocusMode()
    {
        if (!isFocusMode) return;
        isFocusMode = false;
        focusAutoExitAt = -1f;
        targetDistance = Mathf.Clamp(focusRestoreDistance, minDistance, maxDistance);
        if (virtualCamera != null && followTarget != null)
        {
            virtualCamera.Follow = followTarget;
            virtualCamera.LookAt = followTarget;
        }
    }

    public void TriggerShake(float intensity = 0.25f, float duration = 0.22f)
    {
        if (!enableScreenShake) return;
        shakeAmplitude = Mathf.Max(shakeAmplitude, intensity);
        shakeDuration = Mathf.Max(0.05f, duration);
        shakeTimer = shakeDuration;
    }

    private void UpdateScreenShake()
    {
        if (cmOffset == null) return;

        if (!enableScreenShake || shakeTimer <= 0f)
        {
            cmOffset.Offset = Vector3.zero;
            shakeAmplitude = 0f;
            return;
        }

        shakeTimer -= Time.unscaledDeltaTime;
        float strength = Mathf.Clamp01(shakeTimer / Mathf.Max(0.01f, shakeDuration)) * shakeAmplitude;
        float t = Time.unscaledTime * 38f;
        float nx = (Mathf.PerlinNoise(t, 0.37f) - 0.5f) * 2f;
        float ny = (Mathf.PerlinNoise(0.71f, t) - 0.5f) * 2f;
        cmOffset.Offset = new Vector3(nx * strength, ny * strength * 0.7f, 0f);
    }

    public void ResetView()
    {
        targetYaw = 0f;
        targetPitch = 34f;
        targetDistance = 12.5f;
        ExitFocusMode();
    }
}
