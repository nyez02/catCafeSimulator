using CatCafe.Core;
using UnityEngine;
using UnityEngine.UI;

public partial class UIManager
{
    // --- Offline Idle Earnings Popup ---

    public void ShowOfflineEarningsPopup(float earnedAmount, string timeElapsedStr)
    {
        cachedOfflineMoney = earnedAmount;

        if (offlineEarningsPanel != null)
        {
            UIAnimationHelper.ShowModal(this, offlineEarningsPanel);

            if (offlineEarningsText != null)
            {
                offlineEarningsText.text = $"+${earnedAmount:0.00}";
            }

            if (offlineTimeText != null)
            {
                offlineTimeText.text = $"Trong {timeElapsedStr} bạn vắng nhà, các bé mèo đã phục vụ khách chăm chỉ!";
            }
        }
    }

    public void OnClaimOfflineEarningsButtonClicked()
    {
        if (cachedOfflineMoney > 0)
        {
            if (MoneyManager.Instance != null)
            {
                MoneyManager.Instance.AddMoney(cachedOfflineMoney);
            }

            if (LuckyPiggyBank.Instance != null)
            {
                LuckyPiggyBank.Instance.AddTipToHui(cachedOfflineMoney * 0.15f);
            }

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayCoin();
            }

            Vector3 promptPos = Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2f : Vector3.zero;
            ShowFloatingText($"Đã nhận +${cachedOfflineMoney:0.00}!", promptPos, Color.green);
            cachedOfflineMoney = 0f;
        }

        if (offlineEarningsPanel != null)
        {
            UIAnimationHelper.HideModal(this, offlineEarningsPanel);
        }
    }

    public void OnClaimDoubleOfflineEarningsWithAdClicked()
    {
        if (cachedOfflineMoney <= 0)
        {
            if (offlineEarningsPanel != null) UIAnimationHelper.HideModal(this, offlineEarningsPanel);
            return;
        }

        if (AdsManager.Instance != null)
        {
            AdsManager.Instance.ShowRewardedVideo("x2_offline_earnings", () =>
            {
                float doubleAmount = cachedOfflineMoney * 2f;
                if (MoneyManager.Instance != null)
                {
                    MoneyManager.Instance.AddMoney(doubleAmount);
                }

                if (LuckyPiggyBank.Instance != null)
                {
                    LuckyPiggyBank.Instance.AddTipToHui(doubleAmount * 0.20f);
                }

                ShowFloatingText($"X2 THƯỞNG: +${doubleAmount:0.00}!", Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2f : Vector3.zero, Color.yellow);
                cachedOfflineMoney = 0f;

                if (offlineEarningsPanel != null)
                {
                    UIAnimationHelper.HideModal(this, offlineEarningsPanel);
                }
            });
        }
        else
        {
            OnClaimOfflineEarningsButtonClicked();
        }
    }

    public void OnWatchAdForHuiBoostClicked()
    {
        if (LuckyPiggyBank.Instance == null) return;

        if (AdsManager.Instance != null)
        {
            AdsManager.Instance.ShowRewardedVideo("hui_boost", () =>
            {
                float boostAmount = Mathf.Round(LuckyPiggyBank.Instance.EffectiveMaxCapacity * 0.5f);
                LuckyPiggyBank.Instance.AddDirectBonus(boostAmount);
                ShowFloatingText($"Đã nạp +${boostAmount:0} vào Hũ Tụ Bảo!", Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2f : Vector3.zero, Color.cyan);
            });
        }
    }

    public void OnWatchAdForFreeCatFeastClicked()
    {
        if (CatManager.Instance == null) return;

        if (AdsManager.Instance != null)
        {
            AdsManager.Instance.ShowRewardedVideo("free_cat_feast", () =>
            {
                CatManager.Instance.FeedAllCats();
                foreach (var cat in CatManager.Instance.GetAllCats())
                {
                    if (cat != null)
                    {
                        cat.hunger = 100f;
                        cat.happiness = 100f;
                    }
                }
                ShowFloatingText("Bữa Tiệc Mèo Hoàng Gia: Mèo no nê & Hạnh phúc 100%!", Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2f : Vector3.zero, Color.yellow);
            });
        }
    }

    // --- Tutorial UI ---

    public void UpdateTutorialUI(TutorialStep step, string message)
    {
        if (tutorialBox != null)
        {
            bool shouldShow = step != TutorialStep.Completed && step != TutorialStep.NotStarted;
            if (shouldShow)
            {
                if (!tutorialBox.activeSelf)
                    UIAnimationHelper.ShowModal(this, tutorialBox, tutorialBox.transform, 0.2f, 0.9f);
                else
                    UIAnimationHelper.PunchScale(this, tutorialBox.transform, 1.04f, 0.18f, true);
            }
            else
            {
                UIAnimationHelper.HideModal(this, tutorialBox, tutorialBox.transform);
            }
        }

        if (tutorialInstructionText != null)
        {
            tutorialInstructionText.text = message;
        }
    }

    public void CloseTutorialUI()
    {
        if (tutorialBox != null)
        {
            UIAnimationHelper.HideModal(this, tutorialBox, tutorialBox.transform);
        }
    }

    // --- HUD Updaters ---

    public void UpdateMoneyUI(float currentMoney)
    {
        if (moneyText != null)
        {
            moneyText.text = $"${currentMoney:0.00}";
            if (lastMoneyValue >= 0f && currentMoney > lastMoneyValue + 0.01f)
            {
                Transform target = moneyText.transform.parent != null && moneyText.transform.parent.name == "MoneyPill"
                    ? moneyText.transform.parent
                    : moneyText.transform;
                UIAnimationHelper.PunchScale(this, target, 1.12f, 0.2f, true);
            }
            lastMoneyValue = currentMoney;
        }
    }

    public void UpdateGemsUI(int gems)
    {
        if (gemsText != null)
        {
            gemsText.text = $"{gems}";
            if (lastGemsValue >= 0 && gems > lastGemsValue)
            {
                Transform target = gemsText.transform.parent != null && gemsText.transform.parent.name == "GemsPill"
                    ? gemsText.transform.parent
                    : gemsText.transform;
                UIAnimationHelper.PunchScale(this, target, 1.14f, 0.22f, true);
            }
            lastGemsValue = gems;
        }
    }

    public void UpdateCatCountUI()
    {
        if (catCountText != null && CatManager.Instance != null)
        {
            catCountText.text = $"Mèo: {CatManager.Instance.GetCatCount()}";
        }
    }

    public void UpdateTableCountUI()
    {
        if (tableCountText != null && TableManager.Instance != null)
        {
            tableCountText.text = $"Bàn: {TableManager.Instance.GetUnlockedTableCount()}/{TableManager.Instance.GetTotalTableCount()}";
        }
    }

    public void UpdateLevelUI()
    {
        if (LevelManager.Instance == null) return;
        if (levelText != null)
        {
            levelText.text = $"Cấp {LevelManager.Instance.cafeLevel} ({LevelManager.Instance.currentExp}/{LevelManager.Instance.expToNextLevel})";
        }
        if (expFillImage != null && LevelManager.Instance.expToNextLevel > 0)
        {
            float ratio = Mathf.Clamp01((float)LevelManager.Instance.currentExp / LevelManager.Instance.expToNextLevel);
            expFillImage.fillAmount = ratio;
        }
    }

    public void UpdateHuiUI(float balance, float capacity)
    {
        if (huiBalanceText != null)
        {
            huiBalanceText.text = $"Hũ: ${balance:0}/${capacity:0}";
        }

        if (huiFillImage != null && capacity > 0)
        {
            UIAnimationHelper.TweenFill(this, huiFillImage, Mathf.Clamp01(balance / capacity), 0.28f);
        }

        bool isFull = capacity > 0 && balance >= capacity;
        if (isFull && breakHuiButton != null && huiFullPulseRoutine == null && gameObject.activeInHierarchy)
        {
            huiFullPulseRoutine = StartCoroutine(PulseTargetRoutine(breakHuiButton.transform, 1.06f, 3.5f, () =>
                LuckyPiggyBank.Instance != null && LuckyPiggyBank.Instance.IsFull()));
        }
    }

    public void UpdateShiftTimerUI(float current, float total)
    {
        if (shiftTimerText != null)
        {
            float remaining = Mathf.Max(0, total - current);
            int minutes = Mathf.FloorToInt(remaining / 60F);
            int seconds = Mathf.FloorToInt(remaining % 60F);
            shiftTimerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        }
    }

    public void SetRushHourBanner(bool active)
    {
        if (rushHourBanner == null) return;

        if (active)
        {
            UIAnimationHelper.ShowModal(this, rushHourBanner, rushHourBanner.transform, 0.22f, 0.85f);
            if (rushHourPulseRoutine != null) StopCoroutine(rushHourPulseRoutine);
            if (gameObject.activeInHierarchy)
            {
                rushHourPulseRoutine = StartCoroutine(PulseTargetRoutine(rushHourBanner.transform, 1.05f, 4f, () =>
                    rushHourBanner != null && rushHourBanner.activeSelf));
            }
        }
        else
        {
            if (rushHourPulseRoutine != null)
            {
                StopCoroutine(rushHourPulseRoutine);
                rushHourPulseRoutine = null;
            }
            UIAnimationHelper.HideModal(this, rushHourBanner, rushHourBanner.transform);
        }
    }

    private System.Collections.IEnumerator PulseTargetRoutine(Transform target, float maxScale, float speed, System.Func<bool> keepRunning)
    {
        if (target == null) yield break;
        Vector3 baseScale = target.localScale;
        if (baseScale.sqrMagnitude < 0.0001f) baseScale = Vector3.one;

        while (target != null && keepRunning != null && keepRunning())
        {
            float t = (Mathf.Sin(Time.unscaledTime * speed) + 1f) * 0.5f;
            target.localScale = Vector3.Lerp(baseScale, baseScale * maxScale, t);
            yield return null;
        }

        if (target != null) target.localScale = baseScale;
        if (target == rushHourBanner?.transform) rushHourPulseRoutine = null;
        if (target == breakHuiButton?.transform) huiFullPulseRoutine = null;
    }
}
