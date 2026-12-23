using System.Collections;
using CatCafe.Animation;
using UnityEngine;
using UnityEngine.AI;

public partial class CustomerAI
{
    private void PlayWalkAnimation()
    {
        currentAnimState = CustomerAnimState.Walking;
        if (!hasAnimatorController || animator == null) return;

        if (hasIdleTrigger) animator.ResetTrigger(HASH_IDLE_TRIGGER);
        if (hasFeelTrigger) animator.ResetTrigger(HASH_FEEL_TRIGGER);
        if (hasIsSittingBool) animator.SetBool(AnimatorHashContract.IsSitting, false);
        if (hasIsMovingBool) animator.SetBool(HASH_IS_MOVING, true);
        if (hasRunTrigger) animator.SetTrigger(HASH_RUN_TRIGGER);
    }

    private void PlayIdleAnimation()
    {
        currentAnimState = CustomerAnimState.Idle;
        if (!hasAnimatorController || animator == null) return;

        if (hasRunTrigger) animator.ResetTrigger(HASH_RUN_TRIGGER);
        if (hasIsSittingBool) animator.SetBool(AnimatorHashContract.IsSitting, false);
        if (hasIsMovingBool) animator.SetBool(HASH_IS_MOVING, false);
        if (hasSpeedFloat) animator.SetFloat(HASH_SPEED, 0f);
        if (hasIdleTrigger) animator.SetTrigger(HASH_IDLE_TRIGGER);
    }

    private void PlaySitAnimation()
    {
        currentAnimState = CustomerAnimState.Sitting;
        if (!hasAnimatorController || animator == null) return;

        if (hasRunTrigger) animator.ResetTrigger(HASH_RUN_TRIGGER);
        if (hasIsMovingBool) animator.SetBool(HASH_IS_MOVING, false);
        if (hasSpeedFloat) animator.SetFloat(HASH_SPEED, 0f);
        if (hasIsSittingBool) animator.SetBool(AnimatorHashContract.IsSitting, true);
    }

    private void PlayEatingAnimation()
    {
        currentAnimState = CustomerAnimState.Eating;
        if (!hasAnimatorController || animator == null) return;

        if (hasIsMovingBool) animator.SetBool(HASH_IS_MOVING, false);
        if (hasIsSittingBool) animator.SetBool(AnimatorHashContract.IsSitting, true);
    }

    private void PlayCelebrateAnimation(float duration = 1.9f)
    {
        currentAnimState = CustomerAnimState.Celebrating;
        celebrateUntilTime = Time.time + duration;

        if (!hasAnimatorController || animator == null) return;

        if (hasRunTrigger) animator.ResetTrigger(HASH_RUN_TRIGGER);
        if (hasIdleTrigger) animator.ResetTrigger(HASH_IDLE_TRIGGER);
        if (hasBlendFeelingFloat) animator.SetFloat(HASH_BLEND_FEELING, 0f); // 0.0 = Win/Happy trong char_AC (1.0 = Lose)
        if (hasFeelTrigger) animator.SetTrigger(HASH_FEEL_TRIGGER);
    }

    private void UpdateProceduralCustomerMotion(bool isMoving, bool isCelebrating)
    {
        if (hasAnimatorController || visualModel == null || visualModel == transform) return;

        if (isCelebrating)
        {
            float hop = Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.14f;
            float cheerTilt = Mathf.Sin(Time.time * 12f) * 6f;
            visualModel.localPosition = initialVisualLocalPos + new Vector3(0f, hop, 0f);
            visualModel.localRotation = initialVisualLocalRot * Quaternion.Euler(0f, 0f, cheerTilt);
        }
        else if (isMoving)
        {
            procWalkTimer += Time.deltaTime * 11f;
            float bob = Mathf.Abs(Mathf.Sin(procWalkTimer)) * 0.06f;
            float sway = Mathf.Sin(procWalkTimer) * 4f;
            visualModel.localPosition = initialVisualLocalPos + new Vector3(0f, bob, 0f);
            visualModel.localRotation = initialVisualLocalRot * Quaternion.Euler(4f, 0f, sway);
        }
        else if (currentAnimState == CustomerAnimState.Eating)
        {
            // Ngồi thưởng thức trà bánh: hạ thấp người ngồi ghế, gật đầu nhấp trà định kỳ
            float sipCycle = Mathf.Max(0f, Mathf.Sin(Time.time * 2.8f));
            float nodPitch = sipCycle * 11f;
            float gentleBob = Mathf.Sin(Time.time * 4.5f) * 0.012f;
            Vector3 sitTarget = initialVisualLocalPos + new Vector3(0f, -0.18f + gentleBob, 0f);
            Quaternion sitRot = initialVisualLocalRot * Quaternion.Euler(nodPitch, 0f, Mathf.Sin(Time.time * 1.8f) * 2.5f);
            visualModel.localPosition = Vector3.Lerp(visualModel.localPosition, sitTarget, Time.deltaTime * 8f);
            visualModel.localRotation = Quaternion.Slerp(visualModel.localRotation, sitRot, Time.deltaTime * 8f);
        }
        else if (currentAnimState == CustomerAnimState.Sitting)
        {
            // Ngồi chờ gọi món: hạ thấp người ngồi ghế, nghiêng nhẹ thư giãn
            float relaxSway = Mathf.Sin(Time.time * 1.6f) * 2f;
            Vector3 sitTarget = initialVisualLocalPos + new Vector3(0f, -0.18f, 0f);
            Quaternion sitRot = initialVisualLocalRot * Quaternion.Euler(0f, 0f, relaxSway);
            visualModel.localPosition = Vector3.Lerp(visualModel.localPosition, sitTarget, Time.deltaTime * 8f);
            visualModel.localRotation = Quaternion.Slerp(visualModel.localRotation, sitRot, Time.deltaTime * 8f);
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
                    UIManager.Instance.ShowFloatingText("Hết bàn rồi! Chờ chút nhé.", transform.position + Vector3.up * 2f, Color.red);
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

        PlaySitAnimation();

        // 3. Gọi món từ thực đơn Chi Nhánh & Chờ phục vụ
        float menuPrice = basePayment;
        orderedDrinkName = "Cà Phê Mèo";
        string drinkIcon = "";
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
        string vipTag = isRoyalCritic ? " ": (isVIP ? " ": "");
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
        float celebrateDuration = hasAnimatorController ? celebrateClipDuration : 1.4f;
        PlayCelebrateAnimation(celebrateDuration);
        EnsureStatusBubble().SetOrderState($"{vipTag} Ngon tuyệt!", 1f, false);
        yield return new WaitForSeconds(celebrateDuration);
        PlayEatingAnimation();

        // 4. Thưởng thức cafe & chơi với mèo (Chịu ảnh hưởng Nắng nóng ở Chi Nhánh 3 nếu thiếu vật phẩm làm mát)
        float heatStayFactor = CatCafe.Branches.BranchProgressionManager.Instance != null
            ? CatCafe.Branches.BranchProgressionManager.Instance.GetHeatwaveStayTimeMultiplier()
            : 1f;
        if (CatCafe.Branches.BranchProgressionManager.Instance != null && CatCafe.Branches.BranchProgressionManager.Instance.IsHeatwavePenaltyActive())
        {
            UIManager.Instance?.ShowFloatingText("Nóng quá! Thiếu Quạt/Ô làm mát!", transform.position + Vector3.up * 2.1f, new Color(1f, 0.45f, 0.2f));
        }

        float effectiveStay = Mathf.Max(1f, (cafeStayTime * heatStayFactor) - celebrateDuration);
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
        if (CatCafe.Multiplayer.CoopSynergyManager.Instance != null)
        {
            tipMultiplier *= CatCafe.Multiplayer.CoopSynergyManager.Instance.GetTipBonusMultiplier();
        }
        if (CatCafe.Gacha.CatGachaManager.Instance != null)
        {
            tipMultiplier *= CatCafe.Gacha.CatGachaManager.Instance.GetRareTipBonusMultiplier();
        }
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
        LevelManager.Instance?.AddShiftRevenue(totalEarned);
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
            bool isNightGala = CatCafe.Branches.BranchProgressionManager.Instance != null
                && CatCafe.Branches.BranchProgressionManager.Instance.isNightGalaActive;
            string galaTag = isNightGala ? " [x3 DẠ TIỆC!]" : "";
            string msg = isVIP
                ? $"+{totalEarned:0} Kim Xu! (+{30 * vipStarMultiplier} Tu Vi){galaTag}"
                : (effectiveTip > 0 ? $"+{totalEarned:0} Kim Xu (+{effectiveTip:0} Lộc Thưởng!){galaTag}" : $"+{totalEarned:0} Kim Xu!{galaTag}");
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

    public void ForceLeaveTable()
    {
        if (currentTable != null)
        {
            currentTable.ReleaseSeat();
            currentTable = null;
        }
        StopAllCoroutines();
        if (gameObject.activeInHierarchy)
        {
            StartCoroutine(LeaveCafe());
        }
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
