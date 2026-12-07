using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;

// ── Currency type for car pricing ────────────────────────────────────────────
public enum CarCurrency
{
    Cash,
    DriftCoin
}

// ── Single car record ────────────────────────────────────────────────────────
[System.Serializable]
public class CarEntry
{
    [Header("Identity")]
    public int carNumber;
    public string carID;

    [Header("Progression")]
    public int price;
    public CarCurrency currencyType;   // Cash or DriftCoin
    public int requiredLevel;
    public bool isCarOwned;    // set true in Inspector for the starter car

    [Header("Rental")]
    [Tooltip("Can this car appear in the daily rent shop? Never tick this for the starter car.")]
    public bool isRentable;

    [Header("Prefab  (Addressable — drag prefab here)")]
    public AssetReferenceGameObject prefab;

    // ── Runtime ownership ────────────────────────────────────────────────────
    public bool IsOwned =>
        isCarOwned || PlayerPrefs.GetInt("CAR_" + carID, 0) == 1;
    [Header("Display Specs (authored manually per car, by feel)")]
    public string carName;
    public string carBestFor;

    [Tooltip("km/h. Used for both the card text and the speed bar (bar = topSpeed / 400).")]
    public int topSpeed;

    [Tooltip("Seconds, 0-100. Used for both the card text and the acceleration bar (bar = 1 / accelerationSeconds, so 1s = full bar).")]
    public float accelerationSeconds;

    [Tooltip("1-5 rating, authored by feel.")]
    [Range(1, 5)] public int handlingRating = 3;

    [Tooltip("1-5 rating. Higher = MORE efficient / better mileage (fuller bar = good).")]
    [Range(1, 5)] public int fuelRating = 3;

}

// ── The database asset ───────────────────────────────────────────────────────
// Create via  Assets → Create → Racing → Car Database
[CreateAssetMenu(fileName = "CarDatabase", menuName = "Racing/Car Database")]
public class CarDatabase : ScriptableObject
{
    public List<CarEntry> cars = new List<CarEntry>();

    /// <summary>Find a car by its carNumber. Returns null if not found.</summary>
    public CarEntry GetByNumber(int number)
    {
        foreach (var entry in cars)
            if (entry.carNumber == number)
                return entry;
        return null;
    }

    /// <summary>Find a car by its carID. Returns null if not found.</summary>
    public CarEntry GetByID(string id)
    {
        foreach (var entry in cars)
            if (entry.carID == id)
                return entry;
        return null;
    }
}