using System;
using CatCafe.Core;
using UnityEngine;

/// <summary>
/// Manages the cafe's primary currency balance and notifies listeners on balance changes.
/// </summary>
public class MoneyManager : MonoSingleton<MoneyManager>
{
    public float CurrentMoney { get; private set; }

    public event Action<float> OnMoneyChanged;

    public void AddMoney(float amount)
    {
        if (amount <= 0f) return;
        CurrentMoney += amount;
        OnMoneyChanged?.Invoke(CurrentMoney);
    }

    public bool SpendMoney(float amount)
    {
        if (amount <= 0f) return true;
        if (CurrentMoney >= amount)
        {
            CurrentMoney -= amount;
            OnMoneyChanged?.Invoke(CurrentMoney);
            return true;
        }

        return false;
    }

    public void LoadMoney(float savedMoney)
    {
        CurrentMoney = Mathf.Max(0f, savedMoney);
        OnMoneyChanged?.Invoke(CurrentMoney);
    }
}
