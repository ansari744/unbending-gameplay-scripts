using UnityEngine;
using Firebase;
using Firebase.Analytics;

public class FirebaseInitializer : MonoBehaviour
{
    void Start()
    {
        // Check if the required Google Play Services are available on the Android device
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task =>
        {
            DependencyStatus dependencyStatus = task.Result;

            if (dependencyStatus == DependencyStatus.Available)
            {
                // Initialize Firebase App instance
                FirebaseApp app = FirebaseApp.DefaultInstance;

                // Opt-in the user to Analytics collection explicitly 
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);

                Debug.Log("Firebase Analytics successfully active!");

                // Fire a test event to confirm it works
                FirebaseAnalytics.LogEvent(FirebaseAnalytics.EventLogin);
            }
            else
            {
                Debug.LogError($"Could not resolve all Firebase dependencies: {dependencyStatus}");
            }
        });
    }
    // A simple public method to log basic events
    public static void LogEvent(string eventName)
    {
        FirebaseAnalytics.LogEvent(eventName);
        Debug.Log($"[Analytics] Logged Event: {eventName}");
    }

    // A powerful method to log events with extra details (parameters)
    public static void LogAdEvent(string eventType, string adPlacement, string format)
    {
        Parameter[] adParams = new Parameter[] {
            new Parameter("ad_placement", adPlacement), // e.g., "main_menu", "level_fail"
            new Parameter("ad_format", format)         // e.g., "Interstitial", "Rewarded"
        };

        FirebaseAnalytics.LogEvent(eventType, adParams);
        Debug.Log($"[Analytics] Logged Ad Event: {eventType} | {adPlacement}");
    }
    // Call this when the player hits the "Go" or "Start" button
    public static void LogLevelStart(string levelName)
    {
        FirebaseAnalytics.LogEvent(FirebaseAnalytics.EventLevelStart, new Parameter[] {
        new Parameter(FirebaseAnalytics.ParameterLevelName, levelName)
    });
    }

    // Call this when they cross the finish line / win
    public static void LogLevelUp(int newLevelSystem)
    {
        FirebaseAnalytics.LogEvent(FirebaseAnalytics.EventLevelUp, new Parameter[] {
        new Parameter(FirebaseAnalytics.ParameterLevel, newLevelSystem)
    });
    }
    // Call this when they spend coins to unlock a new vehicle
    public static void LogVehicleUnlocked(string vehicleName, int cost)
    {
        FirebaseAnalytics.LogEvent("spend_virtual_currency", new Parameter[] {
        new Parameter("item_name", vehicleName),
        new Parameter("value", cost),
        new Parameter("virtual_currency_name", "Coins")
    });
    }
}