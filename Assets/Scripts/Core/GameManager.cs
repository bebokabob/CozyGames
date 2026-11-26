using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum GameState { Playing, Paused, GameOver, Victory }
    public GameState CurrentState { get; private set; }

    public int Score { get; private set; }
    public int BestScore { get; private set; }
    public int Coins { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BestScore = PlayerPrefs.GetInt("BestScore", 0);
        Coins = PlayerPrefs.GetInt("Coins", 0);
    }

    private void Start()
    {
        StartGame();
    }

    public void StartGame()
    {
        Score = 0;
        CurrentState = GameState.Playing;
        Time.timeScale = 1f;
        UIManager.Instance?.UpdateScore(Score);
        UIManager.Instance?.UpdateCoins(Coins);
    }

    public void AddScore(int amount)
    {
        Score += amount;
        if (Score > BestScore)
        {
            BestScore = Score;
            PlayerPrefs.SetInt("BestScore", BestScore);
        }
        UIManager.Instance?.UpdateScore(Score);
    }

    public void AddCoins(int amount)
    {
        Coins = Mathf.Max(0, Coins + amount);
        PlayerPrefs.SetInt("Coins", Coins);
        UIManager.Instance?.UpdateCoins(Coins);
    }

    public bool SpendCoins(int amount)
    {
        if (Coins < amount) return false;
        AddCoins(-amount);
        return true;
    }

    public void GameOver()
    {
        if (CurrentState == GameState.GameOver) return;
        CurrentState = GameState.GameOver;
        Time.timeScale = 0f;
        CameraShake.Instance?.StopShake();
        AudioManager.Instance?.PlayGameOver();
        YandexSDK.Instance?.SubmitScore(BestScore);
        UIManager.Instance?.ShowGameOver(Score, BestScore);
        YandexSDK.Instance?.ShowInterstitial();
    }

    public void RevivePlayer()
    {
        // Отбрасываем ближайших врагов чтобы игрок не умер сразу
        foreach (var e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
        {
            if (e != null && !e.IsDead && e.transform.position.z < 4f)
                e.transform.position += Vector3.forward * 12f;
        }

        var player = GameObject.FindGameObjectWithTag("Player");
        var ph = player?.GetComponent<PlayerHealth>();
        ph?.Revive();

        CurrentState = GameState.Playing;
        Time.timeScale = 1f;
        UIManager.Instance?.HideGameOver();
    }

    public void Victory()
    {
        if (CurrentState == GameState.Victory) return;
        CurrentState = GameState.Victory;
        Time.timeScale = 0f;
        CameraShake.Instance?.StopShake();
        DebugPanel.Instance?.HidePanel();
        UIManager.Instance?.HideBossBar();
        UIManager.Instance?.HideWaveBanner();
        UIManager.Instance?.HideGameOver();
        UIManager.Instance?.ShowPausePanel(false);
        AudioManager.Instance?.PlayVictory();
        YandexSDK.Instance?.SubmitScore(BestScore);
        UIManager.Instance?.ShowVictory(Score, BestScore, Coins);
    }

    public void ContinueEndless()
    {
        CurrentState = GameState.Playing;
        Time.timeScale = 1f;
        DebugPanel.Instance?.HidePanel();
        UIManager.Instance?.HideVictory();
        UIManager.Instance?.HideGameOver();
        UIManager.Instance?.HideBossBar();
        WaveManager.Instance?.ActivateEndlessMode();
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void TogglePause()
    {
        if (CurrentState == GameState.Playing) Pause();
        else if (CurrentState == GameState.Paused) Resume();
    }

    public void Pause()
    {
        if (CurrentState != GameState.Playing) return;
        CurrentState = GameState.Paused;
        Time.timeScale = 0f;
        CameraShake.Instance?.StopShake();
        UIManager.Instance?.ShowPausePanel(true);
    }

    public void Resume()
    {
        if (CurrentState != GameState.Paused) return;
        CurrentState = GameState.Playing;
        Time.timeScale = 1f;
        UIManager.Instance?.ShowPausePanel(false);
    }
}
