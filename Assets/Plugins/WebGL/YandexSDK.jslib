mergeInto(LibraryManager.library, {

  // Инициализация Яндекс SDK (с безопасной проверкой для локального теста)
  YandexSDKInit: function () {
    if (window.ysdk) {
      if (window.myGameInstance) window.myGameInstance.SendMessage('YandexSDK', 'OnSDKReady');
      return;
    }
    if (typeof YaGames === 'undefined') {
      console.warn('[YandexSDK] YaGames SDK not found (local mode).');
      return;
    }

    YaGames.init().then(function (sdk) {
      window.ysdk = sdk;
      if (sdk.features && sdk.features.LoadingAPI) {
        sdk.features.LoadingAPI.ready();
      }
      if (window.myGameInstance) {
        window.myGameInstance.SendMessage('YandexSDK', 'OnSDKReady');
      }
    }).catch(function (err) {
      console.warn('[YandexSDK] Init failed:', err);
    });
  },

  // Interstitial реклама (обязательно ставим звук на паузу во время показа)
  ShowInterstitialAd: function () {
    if (!window.ysdk || !window.ysdk.adv) return;
    try {
      if (window.myGameInstance) window.myGameInstance.SendMessage('YandexSDK', 'OnAdOpened');
      window.ysdk.adv.showFullscreenAdv({
        callbacks: {
          onClose: function (wasShown) {
            if (window.myGameInstance) window.myGameInstance.SendMessage('YandexSDK', 'OnAdClosed');
          },
          onError: function (error) {
            console.error('Interstitial error:', error);
            if (window.myGameInstance) window.myGameInstance.SendMessage('YandexSDK', 'OnAdClosed');
          }
        }
      });
    } catch (e) {
      if (window.myGameInstance) window.myGameInstance.SendMessage('YandexSDK', 'OnAdClosed');
    }
  },

  // Rewarded реклама
  ShowRewardedAdJS: function () {
    var isLocal = (window.location.hostname === '127.0.0.1' || window.location.hostname === 'localhost');
    if (!window.ysdk || !window.ysdk.adv) {
      if (window.myGameInstance) window.myGameInstance.SendMessage('YandexSDK', 'OnRewardedAdCompleted');
      return;
    }
    try {
      if (window.myGameInstance) window.myGameInstance.SendMessage('YandexSDK', 'OnAdOpened');
      window.ysdk.adv.showRewardedVideo({
        callbacks: {
          onRewarded: function () {
            if (window.myGameInstance) window.myGameInstance.SendMessage('YandexSDK', 'OnRewardedAdCompleted');
          },
          onClose: function () {
            if (window.myGameInstance) window.myGameInstance.SendMessage('YandexSDK', 'OnAdClosed');
          },
          onError: function (error) {
            console.error('Rewarded error:', error);
            if (window.myGameInstance) {
              window.myGameInstance.SendMessage('YandexSDK', 'OnAdClosed');
              if (isLocal) window.myGameInstance.SendMessage('YandexSDK', 'OnRewardedAdCompleted');
            }
          }
        }
      });
    } catch (e) {
      if (window.myGameInstance) {
        window.myGameInstance.SendMessage('YandexSDK', 'OnAdClosed');
        if (isLocal) window.myGameInstance.SendMessage('YandexSDK', 'OnRewardedAdCompleted');
      }
    }
  },

  // Отправка очков в лидерборд
  SubmitLeaderboardScore: function (score) {
    if (!window.ysdk) return;
    try {
      if (window.ysdk.leaderboards && typeof window.ysdk.leaderboards.setScore === 'function') {
        window.ysdk.leaderboards.setScore('main', score).catch(function () {});
      } else if (typeof window.ysdk.getLeaderboards === 'function') {
        window.ysdk.getLeaderboards().then(function (lb) {
          lb.setLeaderboardScore('main', score);
        }).catch(function () {});
      }
    } catch (e) {}
  }

});
