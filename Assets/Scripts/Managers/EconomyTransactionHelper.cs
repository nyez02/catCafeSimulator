using CatCafe.Core;
using UnityEngine;

namespace CatCafe.Managers
{
    /// <summary>
    /// Shared service for currency checks, deductions, and standardized feedback across Managers.
    /// Centralizes repeated SpendMoney / SpendGems boilerplate and sound/toast notifications.
    /// </summary>
    public static class EconomyTransactionHelper
    {
        public static bool CanAffordMoney(float cost)
        {
            if (cost <= 0f) return true;
            return MoneyManager.Instance != null && MoneyManager.Instance.CurrentMoney >= cost;
        }

        public static bool TrySpendMoney(float cost, bool showInsufficientFeedback = true, bool playCoinSound = false)
        {
            if (cost <= 0f) return true;

            if (MoneyManager.Instance == null)
            {
                return false;
            }

            if (MoneyManager.Instance.SpendMoney(cost))
            {
                if (playCoinSound && SoundManager.Instance != null)
                {
                    SoundManager.Instance.PlayCoin();
                }
                return true;
            }

            if (showInsufficientFeedback)
            {
                UIManager.Instance?.ShowFloatingTextAtCamera(
                    $"Khong du tien! Can {GameFormatHelper.FormatMoney(cost)}",
                    GameConstants.Colors.ParseHex(GameConstants.Colors.DangerHex, Color.red),
                    2.5f);
            }
            return false;
        }

        public static bool TrySpendGems(int cost, bool showInsufficientFeedback = true)
        {
            if (cost <= 0) return true;

            if (GameManager.Instance == null)
            {
                return false;
            }

            if (GameManager.Instance.SpendGems(cost))
            {
                return true;
            }

            if (showInsufficientFeedback)
            {
                UIManager.Instance?.ShowFloatingTextAtCamera(
                    $"Khong du Kim Cuong Meo! Can {GameFormatHelper.FormatGems(cost)}",
                    GameConstants.Colors.ParseHex(GameConstants.Colors.DangerHex, Color.red),
                    2.5f);
            }
            return false;
        }
    }
}
