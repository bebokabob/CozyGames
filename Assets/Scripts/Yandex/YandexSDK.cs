using System;
using UnityEngine;

/// <summary>
/// Обёртка над Яндекс SDK (WebGL).
/// В Editor и локальном WebGL без контейнера Яндекса работает без ошибок.
/// </summary>
public class YandexSDK : MonoBehaviour
{
    public static YandexSDK Instance { get; private set; }

    private bool _sdkReady = false;
    private Action _pendingRewardCallback;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
#if !UNITY_EDITOR && UNITY_WEBGL
        YandexSDKInit();
#else
        Debug.Log("[YandexSDK] Editor/Desktop mode — SDK calls will be mocked.");
        _sdkReady = true;
#endif
    }

    public void ShowInterstitial()
    {
#if !UNITY_EDITOR && UNITY_WEBGL
        if (_sdkReady) ShowInterstitialAd();
#else
        Debug.Log("[YandexSDK] ShowInterstitial (mocked)");
#endif
    }

    public void ShowRewardedAd(Action onRewarded)
    {
        _pendingRewardCallback = onRewarded;
#if !UNITY_EDITOR && UNITY_WEBGL
        if (_sdkReady)
        {
            ShowRewardedAdJS();
        }
        else
        {
            Debug.Log("[YandexSDK] Local WebGL preview — granting reward directly.");
            OnRewardedAdCompleted();
        }
#else
        Debug.Log("[YandexSDK] ShowRewardedAd (mocked) — granting reward immediately");
        OnRewardedAdCompleted();
#endif
    }

    public void OnRewardedAdCompleted()
    {
        _pendingRewardCallback?.Invoke();
        _pendingRewardCallback = null;
    }

    // Обязательно для модерации Яндекс Игр: глушим звук на время показа рекламы
    public void OnAdOpened()
    {
        AudioListener.pause = true;
    }

    public void OnAdClosed()
    {
        AudioListener.pause = false;
    }

    public void SubmitScore(int score)
    {
#if !UNITY_EDITOR && UNITY_WEBGL
        if (_sdkReady) SubmitLeaderboardScore(score);
#else
        Debug.Log($"[YandexSDK] SubmitScore({score}) (mocked)");
#endif
    }

    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void YandexSDKInit();

    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void ShowInterstitialAd();

    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void ShowRewardedAdJS();

    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void SubmitLeaderboardScore(int score);

    public void OnSDKReady()
    {
        _sdkReady = true;
        Debug.Log("[YandexSDK] SDK Ready!");
    }
}
