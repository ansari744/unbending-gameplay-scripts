using MTAssets.EasyMinimapSystem;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tracks drift score for the active session inside a drift zone.
/// Reads RCC_CarControllerV4's own driftingNow / driftAngle (no custom angle math).
/// Start/EndSession are called by your DriftZoneTrigger (OnTriggerEnter/OnTriggerExit).
/// </summary>
public class DriftManager : MonoBehaviour
{
    public Transform firstSpawnPoint;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI comboText;
    public static DriftManager Instance { get; private set; }

    [Header("Lap Circuit")]
    [Tooltip("Checkpoints for this drift circuit, same Checkpoint component/tag pattern as race checkpoints.")]
    public GameObject[] checkPoints;
    [Tooltip("Set from the laps-selection panel (1/2/3) before StartSession is called.")]
    public int targetLaps = 1;

    [Header("Target Vehicle")]
    public RCC_CarControllerV4 activeCar; // assign from RCC_SceneManager.Instance.activePlayerVehicle when session starts
    private VehicleProgress vehicleProgress; // auto-fetched in StartSession, used for wrong-way gating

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

    public GameObject finishCollider;
    [Serializable]
    public class MilestoneTier
    {
        public int scoreThreshold;
        public int cashReward;       // 0 = no cash at this tier
        public int driftCoinReward;  // 0 = no DriftCoin at this tier
    }

    // --- Runtime state ---
    public float SessionScore { get; private set; }
    public float CurrentCombo { get; private set; } = 1f;
    public bool SessionActive { get; private set; }

    private float comboTimer;
    private float graceTimer;

    public event Action<float> OnScoreChanged;      // fires with SessionScore each update while active
    public event Action<float> OnComboChanged;       // fires with CurrentCombo when it changes
    public event Action<DriftSessionResult> OnSessionEnded;

    public struct DriftSessionResult
    {
        public int finalScore;
        public int bestScore;
        public bool newBest;
        public int cashAwarded;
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
        vehicleProgress = car.GetComponent<VehicleProgress>();
        SessionScore = 0f;
        CurrentCombo = 1f;
        comboTimer = 0f;
        graceTimer = 0f;
        SessionActive = true;
    }

    public DriftSessionResult EndSession()
    {
        SessionActive = false;
        finishCollider.SetActive(false);
        showScore(false);
        scoreText.text = string.Empty;
        comboText.text = string.Empty;
        int finalScore = Mathf.FloorToInt(SessionScore);
        bool newBest = PlayerProgress.TrySetBestDriftScore(finalScore);
        int best = PlayerProgress.BestDriftScore;

        (int cash, int driftCoin) = CalculateMilestoneReward(finalScore);

        if (cash > 0) PlayerProgress.AddCash(cash);
        if (driftCoin > 0) PlayerProgress.AddDriftCoin(driftCoin);

        var result = new DriftSessionResult
        {
            finalScore = finalScore,
            bestScore = best,
            newBest = newBest,
            cashAwarded = cash,
            driftCoinsAwarded = driftCoin
        };

        OnSessionEnded?.Invoke(result);
        return result;
    }

    /// <summary>
    /// Walks milestones ascending, returns the cash/driftCoin values of the
    /// highest tier reached. Tiers don't stack - only the best one you hit applies.
    /// </summary>
    private (int cash, int driftCoin) CalculateMilestoneReward(int score)
    {
        int cash = 0;
        int driftCoin = 0;
        if (milestones == null) return (cash, driftCoin);

        foreach (var tier in milestones)
        {
            if (score >= tier.scoreThreshold)
            {
                cash = tier.cashReward;
                driftCoin = tier.driftCoinReward;
            }
        }
        return (cash, driftCoin);
    }
    public GameObject scoreBg;
    void showScore(bool showScore)
    {
        scoreBg.SetActive(showScore);
      
    }
    bool showScoreNow;
    private void Update()
    {
        if(SessionActive)
              showScore(showScoreNow);
        
        if (!SessionActive || activeCar == null) return;

        bool wrongWay = vehicleProgress != null && vehicleProgress.isWrongWay;

        if (wrongWay)
        {
            // Wrong way voids the chain immediately - no grace period, no points.
            if (CurrentCombo != 1f)
            {
                CurrentCombo = 1f;
                comboTimer = 0f;
                graceTimer = 0f;
                OnComboChanged?.Invoke(CurrentCombo);
            }
            return;
        }

        bool qualifies = activeCar.driftingNow
                          && activeCar.speed >= minDriftSpeed;
        
        //Debug.Log(qualifies);
        // showScore(showScoreNow);
        if (qualifies)
        {
            showScoreNow = true;
            graceTimer = 0f;
            comboTimer += Time.deltaTime;

            if (comboTimer >= comboIncreaseInterval)
            {
                comboTimer = 0f;
                float newCombo = Mathf.Min(CurrentCombo + comboIncreasePerStep, maxComboMultiplier);
                if (!Mathf.Approximately(newCombo, CurrentCombo))
                {
                    CurrentCombo = newCombo;
                    OnComboChanged?.Invoke(CurrentCombo);
                }
            }

            float angleFactor = Mathf.Clamp01(activeCar.driftAngle / referenceAngleForFullFactor);
            float speedFactor = Mathf.Clamp01(activeCar.speed / referenceSpeedForFullFactor);

            float pointsThisFrame = basePointsPerSecond *  speedFactor * CurrentCombo * Time.deltaTime;
            SessionScore += pointsThisFrame;

            OnScoreChanged?.Invoke(SessionScore);
            scoreText.text = ($"{SessionScore:F0}");
            comboText.text = " X " + CurrentCombo.ToString();
        }
        else
        {
            graceTimer += Time.deltaTime;
            if (graceTimer > comboGraceTime && CurrentCombo != 1f)
            {
                showScoreNow = false;
                CurrentCombo = 1f;
                comboTimer = 0f;
                OnComboChanged?.Invoke(CurrentCombo);
                comboText.text = " X " + CurrentCombo.ToString();
            }
        }
    }

    public int GetBestScore() => PlayerProgress.BestDriftScore;
}