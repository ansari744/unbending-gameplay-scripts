using UnityEngine;
using System;
public static class PlayerProgress
{
    // ===== KEYS =====
    const string CASH = "CASH";
    const string DRIFTCOIN = "DRIFTCOIN";
    const string XP = "XP";
    const string LEVEL = "LEVEL";
    const string TROPHIES = "TROPHIES";
    const string FUEL = "FUEL_GALLONS";
    const string FUEL_TIMESTAMP = "FUEL_LAST_TIMESTAMP";
    const string DAILY_STREAK_DAY = "DAILY_STREAK_DAY";
    const string LAST_DAILY_CLAIM_DATE = "LAST_DAILY_CLAIM_DATE"; // stored as "yyyy-MM-dd"
    const string UNLIMITED_FUEL_EXPIRY = "UNLIMITED_FUEL_EXPIRY"; // DateTime ticks, UTC
    const string NO_ADS = "NO_ADS";
    const string BEST_DRIFT_SCORE = "BEST_DRIFT_SCORE";
    const string PLAYER_NAME = "PLAYER_NAME";
    const string AVATAR_INDEX = "AVATAR_INDEX";
    const string FLAG_INDEX = "FLAG_INDEX";
    const string PROFILE_CREATED = "PROFILE_CREATED";
    // ===== GETTERS =====
    public static int Cash => PlayerPrefs.GetInt(CASH, 0);
    public static int DriftCoin => PlayerPrefs.GetInt(DRIFTCOIN, 0);
    public static int Xp => PlayerPrefs.GetInt(XP, 0);
    public static int Level => PlayerPrefs.GetInt(LEVEL, 1);
    public static bool NoAds => PlayerPrefs.GetInt(NO_ADS, 0) == 1;
    public static int Trophies => PlayerPrefs.GetInt(TROPHIES, 0);
    public static int Fuel => PlayerPrefs.GetInt(FUEL, 0);
    public static int BestDriftScore => PlayerPrefs.GetInt(BEST_DRIFT_SCORE, 0);
    public const int MaxFuelGallons = 5;
    public const int FuelRegenHours = 1;
    public const int DailyRewardCycleLength = 7;
    public static string PlayerName => PlayerPrefs.GetString(PLAYER_NAME, "Racer");
    public static int AvatarIndex => PlayerPrefs.GetInt(AVATAR_INDEX, 0);
    public static int FlagIndex => PlayerPrefs.GetInt(FLAG_INDEX, 0);
    public static bool HasProfile => PlayerPrefs.GetInt(PROFILE_CREATED, 0) == 1;
    // ===== XP LOGIC =====
    public static int XPForNextLevel(int level)
    {
        return level * 100;
    }
    // daily rewards
    public static int DailyStreakDay
    {
        get
        {
            EvaluateDailyStreak();
            return PlayerPrefs.GetInt(DAILY_STREAK_DAY, 1);
        }
    }
    /// <summary>True if today's reward has already been claimed.</summary>
    public static bool IsDailyRewardClaimedToday
    {
        get
        {
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            string last = PlayerPrefs.GetString(LAST_DAILY_CLAIM_DATE, "");
            return today == last;
        }
    }

    public static void EvaluateDailyStreak()
    {
        string lastStr = PlayerPrefs.GetString(LAST_DAILY_CLAIM_DATE, "");

        if (string.IsNullOrEmpty(lastStr))
            return;

        DateTime lastClaim = DateTime.ParseExact(lastStr, "yyyy-MM-dd", null);
        DateTime today = DateTime.UtcNow.Date;

        int daysSinceClaim = (today - lastClaim).Days;

        if (daysSinceClaim > 1)
        {
            PlayerPrefs.SetInt(DAILY_STREAK_DAY, 1);
            PlayerPrefs.Save();
        }
    }

    public static bool TryClaimDailyReward(int day)
    {
        EvaluateDailyStreak();

        if (IsDailyRewardClaimedToday)
            return false;

        if (day != DailyStreakDay)
            return false;

        PlayerPrefs.SetString(LAST_DAILY_CLAIM_DATE, DateTime.UtcNow.ToString("yyyy-MM-dd"));

        int nextDay = day + 1;
        if (nextDay > DailyRewardCycleLength)
            nextDay = 1;

        PlayerPrefs.SetInt(DAILY_STREAK_DAY, nextDay);
        PlayerPrefs.Save();

        return true;
    }

    public static bool IsUnlimitedFuelActive
    {
        get
        {
            long ticks = long.Parse(PlayerPrefs.GetString(UNLIMITED_FUEL_EXPIRY, "0"));

            if (ticks == DateTime.MaxValue.Ticks)
                return true;

            DateTime expiry = new DateTime(ticks, DateTimeKind.Utc);
            return DateTime.UtcNow < expiry;
        }
    }

    public static void AddUnlimitedFuelTime(TimeSpan duration)
    {
        long ticks = long.Parse(PlayerPrefs.GetString(UNLIMITED_FUEL_EXPIRY, "0"));

        if (ticks == DateTime.MaxValue.Ticks)
            return;

        DateTime currentExpiry = new DateTime(ticks, DateTimeKind.Utc);
        DateTime baseTime = DateTime.UtcNow > currentExpiry ? DateTime.UtcNow : currentExpiry;
        DateTime newExpiry = baseTime + duration;

        PlayerPrefs.SetString(UNLIMITED_FUEL_EXPIRY, newExpiry.Ticks.ToString());
        PlayerPrefs.Save();
    }

    public static void GrantPermanentUnlimitedFuel()
    {
        PlayerPrefs.SetString(UNLIMITED_FUEL_EXPIRY, DateTime.MaxValue.Ticks.ToString());
        PlayerPrefs.Save();
    }

    // ===== CASH =====
    public static void AddCash(int amount)
    {
        PlayerPrefs.SetInt(CASH, Cash + amount);
        PlayerPrefs.Save();
    }

    public static bool SpendCash(int amount)
    {
        if (Cash < amount) return false;
        PlayerPrefs.SetInt(CASH, Cash - amount);
        PlayerPrefs.Save();
        return true;
    }

    // ===== DRIFTCOIN =====
    public static void AddDriftCoin(int amount)
    {
        PlayerPrefs.SetInt(DRIFTCOIN, DriftCoin + amount);
        PlayerPrefs.Save();
    }

    public static bool SpendDriftCoin(int amount)
    {
        if (DriftCoin < amount) return false;
        PlayerPrefs.SetInt(DRIFTCOIN, DriftCoin - amount);
        PlayerPrefs.Save();
        return true;
    }

    // ===== BEST DRIFT SCORE =====
    /// <summary>Saves the score as the new best if it beats the current one. Returns true if it was a new best.</summary>
    public static bool TrySetBestDriftScore(int score)
    {
        if (score <= BestDriftScore) return false;
        PlayerPrefs.SetInt(BEST_DRIFT_SCORE, score);
        PlayerPrefs.Save();
        return true;
    }

    // ===== XP =====
    public static void AddXP(int amount)
    {
        int newXP = Xp + amount;
        int level = Level;

        while (newXP >= XPForNextLevel(level))
        {
            newXP -= XPForNextLevel(level);
            level++;
        }

        PlayerPrefs.SetInt(XP, newXP);
        PlayerPrefs.SetInt(LEVEL, level);
        PlayerPrefs.Save();
    }

    // ===== TROPHIES =====
    public static void AddTrophy()
    {
        PlayerPrefs.SetInt(TROPHIES, Trophies + 1);
        PlayerPrefs.Save();
    }

    public static void AddFuel(int amount)
    {
        RegenFuel();

        int newAmount = Mathf.Min(Fuel + amount, MaxFuelGallons);
        PlayerPrefs.SetInt(FUEL, newAmount);

        if (newAmount >= MaxFuelGallons)
            SetFuelTimestamp(DateTime.UtcNow);

        PlayerPrefs.Save();
    }

    public static bool SpendFuel(int amount)
    {
        RegenFuel();

        if (Fuel < amount)
            return false;

        bool wasFull = Fuel >= MaxFuelGallons;

        PlayerPrefs.SetInt(FUEL, Fuel - amount);

        if (wasFull)
            SetFuelTimestamp(DateTime.UtcNow);

        PlayerPrefs.Save();
        return true;
    }

    public static void RegenFuel()
    {
        int fuel = Fuel;

        if (fuel >= MaxFuelGallons)
        {
            SetFuelTimestamp(DateTime.UtcNow);
            return;
        }

        DateTime last = GetFuelTimestamp();
        DateTime now = DateTime.UtcNow;

        double elapsedHours = (now - last).TotalHours;
        int intervalsElapsed = (int)(elapsedHours / FuelRegenHours);

        if (intervalsElapsed <= 0)
            return;

        int newFuel = Mathf.Min(fuel + intervalsElapsed, MaxFuelGallons);
        PlayerPrefs.SetInt(FUEL, newFuel);

        if (newFuel >= MaxFuelGallons)
        {
            SetFuelTimestamp(now);
        }
        else
        {
            SetFuelTimestamp(last.AddHours(intervalsElapsed * FuelRegenHours));
        }

        PlayerPrefs.Save();
    }

    public static bool CanAddFuel(int amount)
    {
        return Fuel + amount <= MaxFuelGallons;
    }

    public static TimeSpan TimeUntilNextFuel()
    {
        RegenFuel();

        if (Fuel >= MaxFuelGallons)
            return TimeSpan.Zero;

        DateTime nextTick = GetFuelTimestamp().AddHours(FuelRegenHours);
        TimeSpan remaining = nextTick - DateTime.UtcNow;

        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    static DateTime GetFuelTimestamp()
    {
        string raw = PlayerPrefs.GetString(FUEL_TIMESTAMP, "0");
        long ticks = long.Parse(raw);
        return new DateTime(ticks, DateTimeKind.Utc);
    }

    public static void GrantNoAds()
    {
        PlayerPrefs.SetInt(NO_ADS, 1);
        PlayerPrefs.Save();
    }

    static void SetFuelTimestamp(DateTime time)
    {
        PlayerPrefs.SetString(FUEL_TIMESTAMP, time.Ticks.ToString());
    }
    // ===== PROFILE =====
    public static void SetProfile(string name, int avatarIndex, int flagIndex)
    {
        PlayerPrefs.SetString(PLAYER_NAME, name);
        PlayerPrefs.SetInt(AVATAR_INDEX, avatarIndex);
        PlayerPrefs.SetInt(FLAG_INDEX, flagIndex);
        PlayerPrefs.SetInt(PROFILE_CREATED, 1);
        PlayerPrefs.Save();
    }
}