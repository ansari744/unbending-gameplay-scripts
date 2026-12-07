using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Handles all car rental logic — daily rotation, expiry, save/load.
/// Pure static class, no MonoBehaviour needed.
/// </summary>
public static class RentalManager
{
    // ── PlayerPrefs keys ─────────────────────────────────────────────────────
    const string KEY_ROTATION_DATE  = "RENTAL_ROTATION_DATE";   // "yyyy-MM-dd"
    const string KEY_ROTATION_COUNT = "RENTAL_ROTATION_COUNT";  // how many cars in today's rotation
    const string KEY_ROTATION_CAR   = "RENTAL_ROTATION_CAR_";   // + index → carID
    const string KEY_EXPIRY         = "RENTAL_EXPIRY_";          // + carID → Unix timestamp (long)
    const string KEY_USED_TODAY     = "RENTAL_USED_TODAY_";      // + carID → 1 if rented today

    // ── Today's rotation (populated on first call per session) ───────────────
    static List<string> _todayRotation;   // carIDs selected for today
    static bool _rotationLoaded;

    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Call on app start. Validates active rentals and refreshes daily rotation.
    /// Returns list of carIDs whose rental just expired (so caller can fall back).
    /// </summary>
    public static List<string> ValidateOnStartup(CarDatabase db, int maxRentableCars)
    {
        var expired = new List<string>();

        // Check all cars for expired rentals
        foreach (var entry in db.cars)
        {
            if (IsRentalActive(entry.carID))
            {
                if (GetExpiryTime(entry.carID) <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                {
                    ClearRental(entry.carID);
                    expired.Add(entry.carID);
                }
            }
        }

        // Refresh rotation if needed
        RefreshRotationIfNewDay(db, maxRentableCars);

        return expired;
    }

    /// <summary>
    /// Returns today's rentable cars split into:
    /// - availableToday: not yet rented by player, rental not active
    /// - comingTomorrow: cars in the rentable pool NOT in today's rotation
    /// </summary>
    public static void GetRentShopData(
        CarDatabase db,
        int maxRentableCars,
        out List<CarEntry> availableToday,
        out List<CarEntry> comingTomorrow)
    {
        RefreshRotationIfNewDay(db, maxRentableCars);

        availableToday   = new List<CarEntry>();
        comingTomorrow   = new List<CarEntry>();

        foreach (var entry in db.cars)
        {
            if (!entry.isRentable) continue;
            if (entry.IsOwned)    continue;   // owned cars never appear in rent shop

            if (_todayRotation.Contains(entry.carID))
            {
                // Only show as available if not already rented today
                if (!WasRentedToday(entry.carID))
                    availableToday.Add(entry);
            }
            else
            {
                comingTomorrow.Add(entry);
            }
        }
    }

    /// <summary>
    /// Grants a rental for the given car. Call this after the rewarded ad succeeds.
    /// durationMinutes is the rent duration set in MainMenuManager inspector.
    /// </summary>
    public static void GrantRental(string carID, float durationMinutes)
    {
        long expiryTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                               + (long)(durationMinutes * 60f);

        PlayerPrefs.SetString(KEY_EXPIRY + carID, expiryTimestamp.ToString());
        PlayerPrefs.SetInt(KEY_USED_TODAY + carID, 1);
        PlayerPrefs.Save();
    }

    /// <summary>Returns true if a rental is currently active (not expired).</summary>
    public static bool IsRentalActive(string carID)
    {
        string raw = PlayerPrefs.GetString(KEY_EXPIRY + carID, "");
        if (string.IsNullOrEmpty(raw)) return false;

        long expiry = long.Parse(raw);
        return expiry > DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    /// <summary>Returns seconds remaining on a rental. 0 if not active.</summary>
    public static long GetSecondsRemaining(string carID)
    {
        string raw = PlayerPrefs.GetString(KEY_EXPIRY + carID, "");
        if (string.IsNullOrEmpty(raw)) return 0;

        long expiry = long.Parse(raw);
        long remaining = expiry - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return Mathf.Max(0, (int)remaining);
    }

    /// <summary>Returns seconds until the next daily rotation (midnight UTC).</summary>
    public static long GetSecondsUntilNextRotation()
    {
        DateTimeOffset now      = DateTimeOffset.UtcNow;
        DateTimeOffset midnight = new DateTimeOffset(
            now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero).AddDays(1);
        return (long)(midnight - now).TotalSeconds;
    }

    /// <summary>True if the player already rented this car today.</summary>
    public static bool WasRentedToday(string carID)
        => PlayerPrefs.GetInt(KEY_USED_TODAY + carID, 0) == 1;

    /// <summary>Clears rental data for a car (called on expiry).</summary>
    public static void ClearRental(string carID)
    {
        PlayerPrefs.DeleteKey(KEY_EXPIRY + carID);
        PlayerPrefs.Save();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Internal helpers
    // ─────────────────────────────────────────────────────────────────────────

    static long GetExpiryTime(string carID)
    {
        string raw = PlayerPrefs.GetString(KEY_EXPIRY + carID, "0");
        return long.Parse(raw);
    }

    static void RefreshRotationIfNewDay(CarDatabase db, int maxRentableCars)
    {
        if (_rotationLoaded) return;

        string today    = DateTime.UtcNow.ToString("yyyy-MM-dd");
        string savedDay = PlayerPrefs.GetString(KEY_ROTATION_DATE, "");

        if (savedDay == today)
        {
            // Load existing rotation from PlayerPrefs
            LoadRotationFromPrefs();
        }
        else
        {
            // New day — pick a fresh rotation and clear used-today flags
            GenerateNewRotation(db, maxRentableCars, today);
        }

        _rotationLoaded = true;
    }

    static void LoadRotationFromPrefs()
    {
        _todayRotation = new List<string>();
        int count = PlayerPrefs.GetInt(KEY_ROTATION_COUNT, 0);
        for (int i = 0; i < count; i++)
            _todayRotation.Add(PlayerPrefs.GetString(KEY_ROTATION_CAR + i, ""));
    }

    static void GenerateNewRotation(CarDatabase db, int maxRentableCars, string today)
    {
        // Clear used-today flags from yesterday
        foreach (var entry in db.cars)
            PlayerPrefs.DeleteKey(KEY_USED_TODAY + entry.carID);

        // Build pool of eligible cars (rentable and not owned)
        var pool = new List<CarEntry>();
        foreach (var entry in db.cars)
            if (entry.isRentable && !entry.IsOwned)
                pool.Add(entry);

        // Shuffle pool (Fisher-Yates)
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            var tmp = pool[i]; pool[i] = pool[j]; pool[j] = tmp;
        }

        // Pick up to maxRentableCars
        _todayRotation = new List<string>();
        int picks = Mathf.Min(maxRentableCars, pool.Count);
        for (int i = 0; i < picks; i++)
            _todayRotation.Add(pool[i].carID);

        // Save rotation
        PlayerPrefs.SetString(KEY_ROTATION_DATE, today);
        PlayerPrefs.SetInt(KEY_ROTATION_COUNT, _todayRotation.Count);
        for (int i = 0; i < _todayRotation.Count; i++)
            PlayerPrefs.SetString(KEY_ROTATION_CAR + i, _todayRotation[i]);

        PlayerPrefs.Save();
    }
}
