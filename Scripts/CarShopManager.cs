using UnityEngine;

public static class CarShopManager
{
    // ── Purchase result codes ────────────────────────────────────────────────
    public enum PurchaseResult
    {
        Success,
        AlreadyOwned,
        NotEnoughCurrency,
        LevelTooLow
    }

    // ── Try to buy a car ─────────────────────────────────────────────────────
    /// <summary>
    /// Attempts to purchase the given car.
    /// Deducts the correct currency (Cash or DriftCoin) and saves ownership.
    /// Returns a PurchaseResult so the UI can react accordingly.
    /// </summary>
    public static PurchaseResult TryBuyCar(CarEntry car)
    {
        if (car.IsOwned)
            return PurchaseResult.AlreadyOwned;

        if (PlayerProgress.Level < car.requiredLevel)
            return PurchaseResult.LevelTooLow;

        bool success = false;

        if (car.currencyType == CarCurrency.Cash)
            success = PlayerProgress.SpendCash(car.price);
        else
            success = PlayerProgress.SpendDriftCoin(car.price);

        if (!success)
            return PurchaseResult.NotEnoughCurrency;

        // Save ownership
        PlayerPrefs.SetInt("CAR_" + car.carID, 1);
        PlayerPrefs.Save();

        return PurchaseResult.Success;
    }

    // ── Convenience: check affordability without buying ──────────────────────
    public static bool CanAfford(CarEntry car)
    {
        if (car.currencyType == CarCurrency.Cash)
            return PlayerProgress.Cash >= car.price;
        else
            return PlayerProgress.DriftCoin >= car.price;
    }
}
