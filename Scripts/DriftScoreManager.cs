using UnityEngine;
using System;

/// <summary>
/// Tracks drift score for the active session inside a drift zone.
/// Reads RCC_CarControllerV4's own driftingNow / driftAngle (no custom angle math).
/// Start/EndSession are called by your DriftZoneTrigger (OnTriggerEnter/OnTriggerExit).
/// </summary>
public class DriftScoreManager : MonoBehaviour
{
    public static DriftScoreManager Instance { get; private set; }

    [Header("Target Vehicle")]
    public RCC_CarControllerV4 activeCar; // assign from RCC_SceneManager.Instance.activePlayerVehicle when session starts

    [Header("Scoring Tuning")]
    public float basePointsPerSecond = 50f;
    public float minDriftAngle = 5f;      // below this, doesn't count as a scoring drift
    public float referenceAngleForFullFactor = 45f; // angle at which angleFactor caps at 1
    public float minDriftSpeed = 15f;     // km/h floor
    public float referenceSpeedForFullFactor = 80f;  // km/h at which speedFactor caps at 1

    [Header("Combo")]
    public float comboIncreaseInterval = 2f;   // seconds of continuous drift to bump combo
    public float comboIncreasePerStep = 0.5f;
    public float maxComboMultiplier = 5f;
    public float comboGraceTime = 1.25f;       // grace window before combo resets

    [Header("Reward Milestones (sorted ascending by scoreThreshold)")]
    public MilestoneTier[] milestones;

    [Serializable]
    public class MilestoneTier
    {
        public int scoreThreshold;
        public int driftCoinReward;
    }

    // --- Runtime state ---
    public float SessionScore { get; private set; }
    public float CurrentCombo { get; private set; } = 1f;
    public bool SessionActive { get; private set; }

    private float comboTimer;
    private float graceTimer;

    private const string BestScoreKey = "drift_bestScore";

    public event Action<float> OnScoreChanged;      // fires with SessionScore each update while active
    public event Action<float> OnComboChanged;       // fires with CurrentCombo when it changes
    public event Action<DriftSessionResult> OnSessionEnded;

    public struct DriftSessionResult
    {
        public int finalScore;
        public int bestScore;
        public bool newBest;
        public int driftCoinsAwarded;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void StartSession(RCC_CarControllerV4 car)
    {
        activeCar = car;
        SessionScore = 0f;
        CurrentCombo = 1f;
        comboTimer = 0f;
        graceTimer = 0f;
        SessionActive = true;
    }

    public DriftSessionResult EndSession()
    {
        SessionActive = false;

        int finalScore = Mathf.FloorToInt(SessionScore);
        int best = PlayerPrefs.GetInt(BestScoreKey, 0);
        bool newBest = finalScore > best;
        if (newBest)
        {
            best = finalScore;
            PlayerPrefs.SetInt(BestScoreKey, best);
            PlayerPrefs.Save();
        }

        int coinsAwarded = CalculateMilestoneReward(finalScore);

        // TODO: hook this into your currency system, e.g.:
        // CarShopManager.AddCurrency(CarCurrency.DriftCoin, coinsAwarded);
        // Left as a call-site placeholder until you confirm the exact method signature.

        var result = new DriftSessionResult
        {
            finalScore = finalScore,
            bestScore = best,
            newBest = newBest,
            driftCoinsAwarded = coinsAwarded
        };

        OnSessionEnded?.Invoke(result);
        return result;
    }

    private int CalculateMilestoneReward(int score)
    {
        int reward = 0;
        if (milestones == null) return reward;

        foreach (var tier in milestones)
        {
            if (score >= tier.scoreThreshold)
                reward = tier.driftCoinReward; // highest qualifying tier wins
        }
        return reward;
    }

    private void Update()
    {
        if (!SessionActive || activeCar == null) return;

        bool qualifies = activeCar.driftingNow
                          && activeCar.driftAngle >= minDriftAngle
                          && activeCar.speed >= minDriftSpeed;

        if (qualifies)
        {
            graceTimer = 0f;
            comboTimer += Time.deltaTime;

            if (comboTimer >= comboIncreaseInterval)
            {
                comboTimer = 0f;
                float newCombo = Mathf.Min(CurrentCombo + comboIncreasePerStep, maxComboMultiplier);
                if (!Mathf.Approximately(newCombo, CurrentCombo))
                {
                    Debug.Log(newCombo);
                    CurrentCombo = newCombo;
                    OnComboChanged?.Invoke(CurrentCombo);
                }
            }

            float angleFactor = Mathf.Clamp01(activeCar.driftAngle / referenceAngleForFullFactor);
            float speedFactor = Mathf.Clamp01(activeCar.speed / referenceSpeedForFullFactor);

            float pointsThisFrame = basePointsPerSecond * angleFactor * speedFactor * CurrentCombo * Time.deltaTime;
            SessionScore += pointsThisFrame;

            OnScoreChanged?.Invoke(SessionScore);
        }
        else
        {
            graceTimer += Time.deltaTime;
            if (graceTimer > comboGraceTime && CurrentCombo != 1f)
            {
                CurrentCombo = 1f;
                comboTimer = 0f;
                OnComboChanged?.Invoke(CurrentCombo);
            }
        }
    }

    public int GetBestScore() => PlayerPrefs.GetInt(BestScoreKey, 0);
}
