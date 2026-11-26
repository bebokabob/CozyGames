using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("HUD")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI coinsText;
    public TextMeshProUGUI waveText;
    public TextMeshProUGUI statsText;
    public Image[] hpHearts;
    public GameObject shieldIcon;

    [Header("Boss HUD")]
    public GameObject bossPanel;
    public Slider bossHpSlider;
    public TextMeshProUGUI bossHpText;

    [Header("Buff Notification")]
    public GameObject buffNotifPanel;
    public TextMeshProUGUI buffNotifText;
    public Slider buffTimerSlider;

    [Header("Wave Banner")]
    public GameObject waveBanner;
    public TextMeshProUGUI waveBannerText;

    [Header("Pause Menu")]
    public GameObject pausePanel;
    public TextMeshProUGUI muteButtonText;

    [Header("Game Over Screen")]
    public GameObject gameOverPanel;
    public TextMeshProUGUI finalScoreText;
    public TextMeshProUGUI bestScoreText;

    [Header("Victory Screen (Wave 50)")]
    public GameObject victoryPanel;
    public TextMeshProUGUI victoryScoreText;
    public TextMeshProUGUI victoryBestText;
    public TextMeshProUGUI victoryCoinsText;

    private Coroutine _buffNotifRoutine;
    private Coroutine _bannerRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        RefreshMuteLabel();
    }

    public void UpdateScore(int score)
    {
        if (scoreText) scoreText.text = $"ОЧКИ: {score}";
    }

    public void UpdateCoins(int coins)
    {
        if (coinsText) coinsText.text = $"МОНЕТЫ: {coins}";
    }

    public void UpdateWave(int wave, bool endless = false)
    {
        if (waveText)
            waveText.text = endless ? $"ВОЛНА {wave} ∞" : $"ВОЛНА {wave}";
    }

    private string _bossLabel = "БОСС";

    public void UpdateWeaponStats(float damage, float fireRate, int squadSize, string weaponName = "АВТОМАТ")
    {
        if (statsText)
            statsText.text = $"{weaponName} | УРОН: {Mathf.RoundToInt(damage)} | {fireRate:0.0}/с | ОТРЯД: {squadSize}";
    }

    public void UpdateHP(int current, int max)
    {
        if (hpHearts == null) return;
        for (int i = 0; i < hpHearts.Length; i++)
        {
            if (hpHearts[i] != null)
                hpHearts[i].enabled = i < current;
        }
    }

    public void ShowShieldActive()
    {
        if (shieldIcon) shieldIcon.SetActive(true);
    }

    public void ShowShieldBroken()
    {
        if (shieldIcon) shieldIcon.SetActive(false);
        ShowBuffNotification("ЩИТ ПОГЛОТИЛ УДАР!", 0f);
    }

    public void ShowBossBar(EnemyBase boss, string label = "БОСС")
    {
        _bossLabel = label;
        if (bossPanel) bossPanel.SetActive(true);
        UpdateBossBar(1f, label);
    }

    public void UpdateBossBar(float normalized, string label = null)
    {
        if (!string.IsNullOrEmpty(label)) _bossLabel = label;
        if (bossHpSlider) bossHpSlider.value = normalized;
        if (bossHpText) bossHpText.text = $"{_bossLabel}  {Mathf.CeilToInt(normalized * 100f)}%";
    }

    public void HideBossBar()
    {
        if (bossPanel) bossPanel.SetActive(false);
    }

    public void ShowBuffNotification(string text, float duration)
    {
        if (_buffNotifRoutine != null) StopCoroutine(_buffNotifRoutine);
        _buffNotifRoutine = StartCoroutine(BuffNotifRoutine(text, duration));
    }

    private IEnumerator BuffNotifRoutine(string text, float duration)
    {
        if (buffNotifPanel) buffNotifPanel.SetActive(true);
        if (buffNotifText) buffNotifText.text = text;

        if (duration > 0 && buffTimerSlider)
        {
            buffTimerSlider.gameObject.SetActive(true);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                buffTimerSlider.value = 1f - (elapsed / duration);
                elapsed += Time.deltaTime;
                yield return null;
            }
            buffTimerSlider.gameObject.SetActive(false);
        }
        else
        {
            if (buffTimerSlider) buffTimerSlider.gameObject.SetActive(false);
            yield return new WaitForSeconds(1.8f);
        }

        if (buffNotifPanel) buffNotifPanel.SetActive(false);
    }

    public void ShowWaveBanner(string message)
    {
        if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
        _bannerRoutine = StartCoroutine(ShowWaveBannerRoutine(message));
    }

    public void HideWaveBanner()
    {
        if (_bannerRoutine != null)
        {
            StopCoroutine(_bannerRoutine);
            _bannerRoutine = null;
        }
        if (waveBanner) waveBanner.SetActive(false);
    }

    public void ShowWaveClear(int wave) => ShowWaveBanner($"ВОЛНА {wave} ПРОЙДЕНА!");

    private IEnumerator ShowWaveBannerRoutine(string message)
    {
        if (waveBanner) waveBanner.SetActive(true);
        if (waveBannerText) waveBannerText.text = message;
        yield return new WaitForSecondsRealtime(1.6f);
        if (waveBanner) waveBanner.SetActive(false);
    }

    public void ShowPausePanel(bool show)
    {
        if (pausePanel) pausePanel.SetActive(show);
        RefreshMuteLabel();
    }

    public void ShowGameOver(int score, int best)
    {
        if (gameOverPanel) gameOverPanel.SetActive(true);
        if (finalScoreText) finalScoreText.text = $"ОЧКИ: {score}";
        if (bestScoreText) bestScoreText.text = $"РЕКОРД: {best}";
    }

    public void HideGameOver()
    {
        if (gameOverPanel) gameOverPanel.SetActive(false);
    }

    public void ShowVictory(int score, int best, int coins)
    {
        if (victoryPanel)
        {
            victoryPanel.SetActive(true);
            victoryPanel.transform.SetAsLastSibling();
        }
        if (victoryScoreText) victoryScoreText.text = $"ОЧКИ: {score}";
        if (victoryBestText) victoryBestText.text = $"РЕКОРД: {best}";
        if (victoryCoinsText) victoryCoinsText.text = $"МОНЕТЫ: {coins}";
    }

    public void HideVictory()
    {
        if (victoryPanel) victoryPanel.SetActive(false);
    }

    public void OnPauseButton() => GameManager.Instance?.TogglePause();
    public void OnResumeButton() => GameManager.Instance?.Resume();
    public void OnRestartButton() => GameManager.Instance?.RestartGame();
    public void OnEndlessModeButton() => GameManager.Instance?.ContinueEndless();

    public void OnToggleMuteButton()
    {
        AudioManager.Instance?.ToggleMute();
        RefreshMuteLabel();
    }

    private void RefreshMuteLabel()
    {
        if (muteButtonText == null) return;
        bool muted = AudioManager.Instance != null && AudioManager.Instance.IsMuted;
        muteButtonText.text = muted ? "ЗВУК: ВЫКЛ" : "ЗВУК: ВКЛ";
    }

    public void OnWatchAdForRevive()
    {
        YandexSDK.Instance?.ShowRewardedAd(OnRewardGranted);
    }

    // Оставляем для обратной совместимости со старыми кнопками
    public void OnWatchAdForBuff() => OnWatchAdForRevive();

    private void OnRewardGranted()
    {
        GameManager.Instance?.RevivePlayer();
        ShowBuffNotification("ВОСКРЕШЕНИЕ + ЩИТ!", 0f);
    }
}
