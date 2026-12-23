using CatCafe.Animation;
using CatCafe.OpenWorld;
using UnityEngine;

public partial class PlayerMove
{
    public void PlayActionFeedback(PlayerActionKind action)
    {
        if (action == PlayerActionKind.None) return;

        Anime2DBillboardCharacter billboard = GetComponent<Anime2DBillboardCharacter>();
        if (billboard != null)
        {
            billboard.TriggerAction(action);
        }

        if (hasAnimatorController && animator != null)
        {
            int triggerHash = action switch
            {
                PlayerActionKind.Serve when hasServeTrigger => AnimatorHashContract.Serve,
                PlayerActionKind.Pet when hasPetTrigger => AnimatorHashContract.Pet,
                PlayerActionKind.Forage when hasForageTrigger => AnimatorHashContract.Forage,
                PlayerActionKind.Emote when hasEmoteTrigger => AnimatorHashContract.Emote,
                _ => 0
            };
            if (triggerHash != 0) animator.SetTrigger(triggerHash);
        }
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

    private float currentFovBoost;

    private void UpdateCameraFOV()
    {
        float targetBoost = isSprinting ? sprintFOVBonus : 0f;
        currentFovBoost = Mathf.Lerp(currentFovBoost, targetBoost, Time.deltaTime * 6f);

        if (CafeCameraController.Instance != null)
        {
            CafeCameraController.Instance.SetSprintFovBoost(currentFovBoost);
            return;
        }

        if (mainCam == null)
        {
            mainCam = Camera.main;
            if (mainCam != null) defaultCameraFOV = mainCam.fieldOfView;
        }

        if (mainCam != null)
        {
            mainCam.fieldOfView = defaultCameraFOV + currentFovBoost;
        }
    }
}
