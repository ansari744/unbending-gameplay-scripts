using DG.Tweening;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadingSceneManager : MonoBehaviour
{
    [Header("UI Elements")]
    public TextMeshProUGUI loadingText;

    private Tween loadingTween;

    private void Start()
    {
        AnimateLoading();
        StartCoroutine(startLoading());
        PlayerPrefs.SetInt("GameRunning", 0);
    }

    void AnimateLoading()
    {
        int dots = 0;
        loadingTween = DOTween.To(() => dots, x =>
        {
            dots = x;
            string dotString = new string('.', dots);
            loadingText.text = "Loading" + dotString;
        }, 3, 1f)
        .SetEase(Ease.Linear)
        .SetLoops(-1, LoopType.Restart)
        .OnStepComplete(() => { dots = 0; });
    }

    void OnDestroy()
    {
        loadingTween?.Kill();

        //// TARGETED CHANGE: Safely toggle the visibility off. No destruction, leaving the ad layout cached!
        if (AdManager.Instance != null)
        {
            AdManager.Instance.HideAllBanners();
        }
    }

    IEnumerator startLoading()
    {
        yield return new WaitForEndOfFrame();

        // TARGETED CHANGE: Pull back the hidden overlay curtain instantly!
        if (AdManager.Instance != null)
        {
            AdManager.Instance.ShowLoadingScreenBanner();
        }

        AsyncOperation op = SceneManager.LoadSceneAsync(1);
        op.allowSceneActivation = false;

        float maxWaitTime = 5f;
        float elapsed = 0f;

        while (op.progress < 0.9f || elapsed < maxWaitTime)
        {
            if (AreAdsCached())
            {
                Debug.Log($"[LoadingManager] Ads ready after {elapsed:F2}s. Activating menu scene.");
                break;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        Debug.Log("[LoadingManager] Proceeding to Main Menu.");
        op.allowSceneActivation = true;
    }

    private bool AreAdsCached()
    {
        if (AdManager.Instance == null) return false;
        return AdManager.Instance.IsAnyInterstitialReady() && AdManager.Instance.IsAnyRewardedReady();
    }
}