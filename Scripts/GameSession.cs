using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// Holds the selected car prefab in memory across scene loads.
/// Lives as a static class — no MonoBehaviour needed, no DontDestroyOnLoad.
/// </summary>
public static class GameSession
{
    // The loaded prefab — ready to Instantiate in any scene
    public static GameObject SelectedCarPrefab { get; private set; }

    // The entry from CarDatabase for the selected car
    public static CarEntry SelectedCarEntry { get; private set; }

    // Internal handle — keep this alive so the asset stays in RAM
    static AsyncOperationHandle<GameObject> _handle;
    static bool _isLoaded;

    /// <summary>
    /// Call this from MainMenuManager when the player selects a car.
    /// Loads the prefab into memory if not already loaded.
    /// </summary>
    public static async System.Threading.Tasks.Task LoadCarAsync(CarEntry entry)
    {
        // Already loaded — nothing to do
        if (_isLoaded && SelectedCarEntry == entry)
            return;

        // Release previous car if switching
        ReleaseCurrentCar();

        SelectedCarEntry = entry;

        _handle = Addressables.LoadAssetAsync<GameObject>(entry.prefab);
        await _handle.Task;

        if (_handle.Status == AsyncOperationStatus.Succeeded)
        {
            SelectedCarPrefab = _handle.Result;
            _isLoaded = true;
        }
        else
        {
            Debug.LogError($"[GameSession] Failed to load car: {entry.carID}");
        }
    }

    /// <summary>
    /// Release the loaded car asset from memory.
    /// Call this only when you no longer need the prefab at all
    /// (e.g. player is browsing a different car in the shop).
    /// Do NOT call this before entering the gameplay scene.
    /// </summary>
    public static void ReleaseCurrentCar()
    {
        if (_isLoaded && _handle.IsValid())
        {
            Addressables.Release(_handle);
            _isLoaded = false;
            SelectedCarPrefab = null;
            SelectedCarEntry = null;
        }
    }

    public static bool IsLoaded => _isLoaded;
}