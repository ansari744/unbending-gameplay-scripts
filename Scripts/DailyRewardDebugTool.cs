using UnityEngine;

/// <summary>
/// TEMPORARY debug-only tool for testing the 7-day daily reward cycle.
/// Attach to any GameObject in the main menu scene (e.g. the same object
/// as MainMenuManager) while testing, then DELETE this component (or at
/// least disable it) before shipping a real build.
///
/// Usage: press the configured keys in Play Mode to manipulate the
/// stored daily-reward date, then open the Daily Rewards panel normally
/// to see the result.
/// </summary>
public class DailyRewardDebugTool : MonoBehaviour
{
    const string LAST_DAILY_CLAIM_DATE = "LAST_DAILY_CLAIM_DATE";
    const string DAILY_STREAK_DAY = "DAILY_STREAK_DAY";

    [Header("Press these keys in Play Mode")]
    public KeyCode advanceOneDayKey = KeyCode.RightBracket;   // ]
    public KeyCode skipTwoDaysKey = KeyCode.LeftBracket;      // [ - simulates a MISSED day (streak should reset)
    public KeyCode resetAllKey = KeyCode.Backslash;           // \ - wipes everything back to Day 1, never claimed

    void Update()
    {
        if (Input.GetKeyDown(advanceOneDayKey))
            AdvanceClaimDateBy(1);

        if (Input.GetKeyDown(skipTwoDaysKey))
            AdvanceClaimDateBy(2);

        if (Input.GetKeyDown(resetAllKey))
            ResetEverything();
    }

    /// <summary>
    /// Rewrites the stored "last claimed" date to be N days in the past,
    /// so the next claim attempt behaves as if that much time passed.
    /// </summary>
    void AdvanceClaimDateBy(int days)
    {
        string current = PlayerPrefs.GetString(LAST_DAILY_CLAIM_DATE, "");

        System.DateTime baseDate = string.IsNullOrEmpty(current)
            ? System.DateTime.UtcNow.Date
            : System.DateTime.ParseExact(current, "yyyy-MM-dd", null);

        System.DateTime fakeDate = baseDate.AddDays(-days);
        PlayerPrefs.SetString(LAST_DAILY_CLAIM_DATE, fakeDate.ToString("yyyy-MM-dd"));
        PlayerPrefs.Save();

        Debug.Log($"[DailyRewardDebugTool] Set last-claim date to {fakeDate:yyyy-MM-dd} " +
                  $"({days} day(s) ago). Current streak day in storage: {PlayerPrefs.GetInt(DAILY_STREAK_DAY, 1)}. " +
                  "Open the Daily Rewards panel now to see the result.");
    }

    /// <summary>Wipes the daily reward state completely - back to brand new player.</summary>
    void ResetEverything()
    {
        PlayerPrefs.DeleteKey(LAST_DAILY_CLAIM_DATE);
        PlayerPrefs.DeleteKey(DAILY_STREAK_DAY);
        PlayerPrefs.Save();

        Debug.Log("[DailyRewardDebugTool] Daily reward state fully reset. Streak day = 1, never claimed.");
    }
}
