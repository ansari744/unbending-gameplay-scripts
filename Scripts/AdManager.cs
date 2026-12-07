using DG.Tweening;
using Gley.TrafficSystem;
using GoogleMobileAds.Api;
using System;
using System.Collections.Generic;
using UnityEngine;

public class AdManager : MonoBehaviour
{
    // ========================================================================
    // Ad Unit ID Configurations
    // ========================================================================
#if UNITY_ANDROID
    private string[] _interstitialIds = new string[] { "ca-app-pub-3940256099942544/1033173712" };
    private string[] _rewardedIds = new string[] { "ca-app-pub-3940256099942544/5224354917" };

    // TARGETED CONFIGURATION: Explicitly separate the physical ad slots
    private string _menuBannerUnitId = "ca-app-pub-3940256099942544/6300978111";    // Standard Bottom Test ID
    private string _loadingBannerUnitId = "ca-app-pub-3940256099942544/6300978111"; // Replace with your second live ID later
#else
    private string[] _interstitialIds = new string[] { "unused" };
    private string[] _rewardedIds = new string[] { "unused" };
    private string _menuBannerUnitId = "unused";
    private string _loadingBannerUnitId = "unused";
#endif

    // The independent, reusable twin-container allocations
    private BannerView _reusableMenuBanner;
    private BannerView _reusableLoadingBanner;

    // Runtime Cache Management Arrays
    private InterstitialAd[] _interstitialAds;
    private bool[] _isInterstitialLoading;
    private RewardedAd[] _rewardedAds;
    private bool[] _isRewardedLoading;
    private Action _onInterstitialClosed;

    // TARGETED CHANGE: Hold persistent references to both distinct banner types
    private BannerView _menuAdaptiveBanner;
    private BannerView _loadingMrecBanner;

    public static AdManager Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _interstitialAds = new InterstitialAd[_interstitialIds.Length];
        _isInterstitialLoading = new bool[_interstitialIds.Length];
        _rewardedAds = new RewardedAd[_rewardedIds.Length];
        _isRewardedLoading = new bool[_rewardedIds.Length];
    }

    void Start()
    {
        MobileAds.Initialize((InitializationStatus status) =>
        {
            Debug.Log("AdMob Initialized.");

            // Initialize background full-screen caching loops
            for (int i = 0; i < _interstitialIds.Length; i++) LoadInterstitialSlot(i);
            for (int j = 0; j < _rewardedIds.Length; j++) LoadRewardedSlot(j);

            // TARGETED CHANGE: Preload both banner styles into memory immediately at startup
           
        });
    }



    // ========================================================================
    // Dedicated Reusable Twin-Banner Module
    // ========================================================================

    // Track intended visibility state across scene changes
    private bool _shouldShowMenuBanner = false;
    private bool _shouldShowLoadingBanner = false;

    // ========================================================================
    // TARGETED FIXED ADDITION: Scene Callback Hooks
    // ========================================================================
    private void OnEnable()
    {
        // Subscribe to Unity's global scene management load event hook
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoadedCleanup;
    }

    private void OnDisable()
    {
        // Unsubscribe to prevent memory leaks when the script closes
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoadedCleanup;
    }

    /// <summary>
    /// Automated cleanup and tracking wrapper called by Unity every time a scene swap completes.
    /// </summary>
    private void OnSceneLoadedCleanup(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        Debug.Log($"[AdManager] Scene {scene.name} loaded. Cleaning up dead native window allocations.");

        // Forcefully destroy the invalid native references from the old scene context
        if (_reusableLoadingBanner != null) { _reusableLoadingBanner.Destroy(); _reusableLoadingBanner = null; }
        if (_reusableMenuBanner != null) { _reusableMenuBanner.Destroy(); _reusableMenuBanner = null; }

        // Automatically reconstruct the desired banner shape for the active scene context
        if (_shouldShowLoadingBanner) RebuildLoadingBanner();
        if (_shouldShowMenuBanner) RebuildMenuBanner();
    }

    // ========================================================================
    // Safe Reusable Layout Triggers
    // ========================================================================
    public void ShowLoadingScreenBanner()
    {
        _shouldShowMenuBanner = false;
        _shouldShowLoadingBanner = true;

        if (_reusableMenuBanner != null) _reusableMenuBanner.Hide();

        // If it's already active in this current scene context, simply show it
        if (_reusableLoadingBanner != null)
        {
            _reusableLoadingBanner.Show();
        }
        else
        {
            RebuildLoadingBanner();
        }
    }

    public void ShowMenuBottomBanner()
    {
        _shouldShowLoadingBanner = false;
        _shouldShowMenuBanner = true;

        if (_reusableLoadingBanner != null) _reusableLoadingBanner.Hide();

        // If it's already active in this current scene context, simply show it
        if (_reusableMenuBanner != null)
        {
            _reusableMenuBanner.Show();
        }
        else
        {
            RebuildMenuBanner();
        }
    }

    public void HideAllBanners()
    {
        _shouldShowLoadingBanner = false;
        _shouldShowMenuBanner = false;

        if (_reusableLoadingBanner != null) _reusableLoadingBanner.Hide();
        if (_reusableMenuBanner != null) _reusableMenuBanner.Hide();
    }

    // ========================================================================
    // Actual Native Reconstruction Allocations
    // ========================================================================
    private void RebuildLoadingBanner()
    {
        Debug.Log("[AdManager] Building pristine MREC container for current scene layout.");
        AdSize mrecSize = AdSize.MediumRectangle;
        _reusableLoadingBanner = new BannerView(_loadingBannerUnitId, mrecSize, AdPosition.TopLeft);

        _reusableLoadingBanner.OnBannerAdLoadFailed += (LoadAdError error) => {
            Debug.LogError($"[AdManager] Loading Unit network failure: {error.GetMessage()}");
        };

        AdRequest adRequest = new AdRequest();
        _reusableLoadingBanner.LoadAd(adRequest);
    }

    private void RebuildMenuBanner()
    {
        Debug.Log("[AdManager] Building pristine Adaptive strip for current scene layout.");
        AdSize adaptiveSize = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
        _reusableMenuBanner = new BannerView(_menuBannerUnitId, adaptiveSize, AdPosition.Bottom);

        _reusableMenuBanner.OnBannerAdLoadFailed += (LoadAdError error) => {
            Debug.LogError($"[AdManager] Menu Unit network failure: {error.GetMessage()}");
        };

        AdRequest adRequest = new AdRequest();
        _reusableMenuBanner.LoadAd(adRequest);
    }
    // ========================================================================
    // Multi-Slot Interstitial & Rewarded Logic (With Visibility Toggles)
    // ========================================================================
    public void LoadInterstitialSlot(int slotIndex)
    {
        if (_isInterstitialLoading[slotIndex]) return;
        if (_interstitialAds[slotIndex] != null) { _interstitialAds[slotIndex].Destroy(); _interstitialAds[slotIndex] = null; }
        _isInterstitialLoading[slotIndex] = true;

        InterstitialAd.Load(_interstitialIds[slotIndex], new AdRequest(),
            (InterstitialAd ad, LoadAdError error) =>
            {
                _isInterstitialLoading[slotIndex] = false;
                if (error != null || ad == null) return;
                _interstitialAds[slotIndex] = ad;
                _interstitialAds[slotIndex].OnAdFullScreenContentClosed += () =>
                {
                    _onInterstitialClosed?.Invoke();
                    _onInterstitialClosed = null;
                    LoadInterstitialSlot(slotIndex);
                };
            });
    }

    public void ShowInterstitialAd(string placementName, Action onAdComplete)
    {
        // TARGETED CHANGE: Pause background banners before showing full-screen content
        HideAllBanners();

        for (int i = 0; i < _interstitialAds.Length; i++)
        {
            if (_interstitialAds[i] != null && _interstitialAds[i].CanShowAd())
            {
                _onInterstitialClosed = onAdComplete;
                FirebaseInitializer.LogAdEvent("ad_displayed", $"{placementName}_slot_{i}", "Interstitial");
                _interstitialAds[i].Show();
                return;
            }
        }
        FirebaseInitializer.LogAdEvent("ad_skipped_not_ready", placementName, "Interstitial");
        onAdComplete?.Invoke();
    }

    public void LoadRewardedSlot(int slotIndex)
    {
        if (_isRewardedLoading[slotIndex]) return;
        if (_rewardedAds[slotIndex] != null) { _rewardedAds[slotIndex].Destroy(); _rewardedAds[slotIndex] = null; }
        _isRewardedLoading[slotIndex] = true;

        RewardedAd.Load(_rewardedIds[slotIndex], new AdRequest(),
            (RewardedAd ad, LoadAdError error) =>
            {
                _isRewardedLoading[slotIndex] = false;
                if (error != null || ad == null) return;
                _rewardedAds[slotIndex] = ad;

                // TARGETED CHANGE: Global restoration callback triggers when user dismisses the video container
                _rewardedAds[slotIndex].OnAdFullScreenContentClosed += () =>
                {
                    // Restores the menu banner implicitly if they are still sitting on menu panels
                   
                    LoadRewardedSlot(slotIndex);
                };
            });
    }

    public void ShowRewardedAd(string placementName, Action onRewardEarned)
    {
        // TARGETED CHANGE: Ensure banners turn off visibility while video plays
        HideAllBanners();

        for (int i = 0; i < _rewardedAds.Length; i++)
        {
            if (_rewardedAds[i] != null && _rewardedAds[i].CanShowAd())
            {
                FirebaseInitializer.LogAdEvent("ad_impression_start", $"{placementName}_slot_{i}", "Rewarded");
                _rewardedAds[i].Show((Reward reward) =>
                {
                    FirebaseInitializer.LogAdEvent("ad_reward_earned", $"{placementName}_slot_{i}", "Rewarded");
                    onRewardEarned?.Invoke();
                });
                return;
            }
        }
        onRewardEarned?.Invoke();
    }

    // ========================================================================
    // Enforced Ad Coroutines (With Safe Memory State Toggles)
    // ========================================================================
    public void ShowInterstitialAdEnforced(string placementName, Action onAdComplete, GameObject loadingPanel = null, RectTransform loadingIcon = null, float maxWaitTime = 5f)
    {
        if (IsAnyInterstitialReady()) { ShowInterstitialAd(placementName, onAdComplete); return; }
        StartCoroutine(EnforceInterstitialRoutine(placementName, onAdComplete, loadingPanel, loadingIcon, maxWaitTime));
    }

    private System.Collections.IEnumerator EnforceInterstitialRoutine(string placementName, Action onAdComplete, GameObject loadingPanel, RectTransform loadingIcon, float maxWaitTime)
    {
        if (loadingPanel != null) loadingPanel.SetActive(true);
        if (loadingIcon != null) StartSpinner(loadingIcon);

        // TARGETED CHANGE: Make our cached, preloaded loading screen banner visible instantly!
        ShowLoadingScreenBanner();

        bool isAnySlotLoading = false;
        for (int i = 0; i < _isInterstitialLoading.Length; i++) { if (_isInterstitialLoading[i]) { isAnySlotLoading = true; break; } }
        if (!isAnySlotLoading) LoadInterstitialSlot(0);

        float elapsed = 0f;
        while (elapsed < maxWaitTime)
        {
            if (IsAnyInterstitialReady())
            {
                // TARGETED CHANGE: Toggle visibility off right before going full-screen
                HideAllBanners();
                if (loadingPanel != null) loadingPanel.SetActive(false);
                if (loadingIcon != null) StopSpinner(loadingIcon);
                ShowInterstitialAd(placementName, onAdComplete);
                yield break;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Timeout Fallback Check
        HideAllBanners();
        onAdComplete?.Invoke();
        if (loadingPanel != null) loadingPanel.SetActive(false);
        if (loadingIcon != null) StopSpinner(loadingIcon);
    }

    public void ShowRewardedAdEnforced(string placementName, Action onRewardEarned, GameObject loadingPanel = null, GameObject noAdPanel = null, RectTransform loadingIcon = null, float maxWaitTime = 8f)
    {
        if (IsAnyRewardedReady()) { ShowRewardedAd(placementName, onRewardEarned); return; }
        StartCoroutine(EnforceRewardedRoutine(placementName, onRewardEarned, loadingPanel, noAdPanel, loadingIcon, maxWaitTime));
    }

    private System.Collections.IEnumerator EnforceRewardedRoutine(string placementName, Action onRewardEarned, GameObject loadingPanel, GameObject noAdPanel, RectTransform loadingIcon, float maxWaitTime)
    {
        if (loadingPanel != null) loadingPanel.SetActive(true);
        if (loadingIcon != null) StartSpinner(loadingIcon);

        // TARGETED CHANGE: Turn on preloaded MREC visibility instantly
        ShowLoadingScreenBanner();
        bool isAnySlotLoading = false;
        for (int i = 0; i < _isRewardedLoading.Length; i++) { if (_isRewardedLoading[i]) { isAnySlotLoading = true; break; } }
        if (!isAnySlotLoading) LoadRewardedSlot(0);

        float elapsed = 0f;
        while (elapsed < maxWaitTime)
        {
            if (IsAnyRewardedReady())
            {
                HideAllBanners();
                yield return new WaitForEndOfFrame();
                if (loadingPanel != null) loadingPanel.SetActive(false);
                if (loadingIcon != null) StopSpinner(loadingIcon);
                ShowRewardedAd(placementName, onRewardEarned);
                yield break;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        HideAllBanners();
        if (loadingPanel != null) loadingPanel.SetActive(false);
        if (noAdPanel != null) noAdPanel.SetActive(true);
        if (loadingIcon != null) StopSpinner(loadingIcon);
    }

    // Helpers
    public void StartSpinner(RectTransform target) { if (target != null) target.DORotate(new Vector3(0f, 0f, -360f), 1f, RotateMode.FastBeyond360).SetLoops(-1, LoopType.Restart).SetEase(Ease.Linear); }
    public void StopSpinner(RectTransform target) { if (target != null) { target.DOKill(); target.localRotation = Quaternion.identity; } }
    public bool IsAnyInterstitialReady() { if (_interstitialAds == null) return false; for (int i = 0; i < _interstitialAds.Length; i++) { if (_interstitialAds[i] != null && _interstitialAds[i].CanShowAd()) return true; } return false; }
    public bool IsAnyRewardedReady() { if (_rewardedAds == null) return false; for (int i = 0; i < _rewardedAds.Length; i++) { if (_rewardedAds[i] != null && _rewardedAds[i].CanShowAd()) return true; } return false; }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (_loadingMrecBanner != null) _loadingMrecBanner.Destroy();
        if (_menuAdaptiveBanner != null) _menuAdaptiveBanner.Destroy();
    }
}