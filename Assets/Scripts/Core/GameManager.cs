using CatCafe.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;

public enum GameState
{
    MainMenu,
    Playing,
    Paused,
    ShiftSummary
}

public class GameManager : PersistentSingleton<GameManager>
{

    [Header("Currencies & Economy")]
    public int pawGems = 20; // Khởi đầu 20 Kim Cương Mèo

    [Header("Current State")]
    public GameState currentState = GameState.Playing;

    public event Action<int> OnGemsChanged;
    public event Action<GameState> OnGameStateChanged;

    protected override void OnSingletonAwake()
    {
    }

    private void Start()
    {
        OnGemsChanged?.Invoke(pawGems);
    }

    public void AddGems(int amount)
    {
        if (amount <= 0) return;
        pawGems += amount;
        OnGemsChanged?.Invoke(pawGems);
    }

    public bool SpendGems(int amount)
    {
        if (amount <= 0) return false;
        if (pawGems >= amount)
        {
            pawGems -= amount;
            OnGemsChanged?.Invoke(pawGems);
            return true;
        }
        return false;
    }

    public void SetGameState(GameState newState)
    {
        currentState = newState;
        if (currentState == GameState.Paused)
        {
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = 1f;
        }
        OnGameStateChanged?.Invoke(currentState);
    }

    public void PauseGame()
    {
        SetGameState(GameState.Paused);
    }

    public void ResumeGame()
    {
        SetGameState(GameState.Playing);
    }

    public void LoadGameScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}
