using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Attach to the spec card panel GameObject (the cream-colored card shown
/// in the garage/shop with Top Speed / Acceleration / Handling / Fuel
/// Consumption + Car Name).
///
/// Call SetCarSpecs(entry) whenever a car is instantiated/displayed -
/// MainMenuManager.InstantiateVehicleAsync() is the single place this
/// needs to be wired in, since both garage and shop flow through it.
/// </summary>
public class CarSpecsCard : MonoBehaviour
{
    [Header("Bars (Image, Type = Filled, Fill Method = Horizontal)")]
    public Image topSpeedBar;
    public Image accelerationBar;
    public Image handlingBar;
    public Image fuelBar;

    [Header("Value Texts")]
    public TextMeshProUGUI topSpeedText;
    public TextMeshProUGUI accelerationText;
    public TextMeshProUGUI carNameText;
    public TextMeshProUGUI carBestForText;

    [Header("Scale References")]
    [Tooltip("Speed bar reaches full (1.0) at this km/h value.")]
    public float maxSpeedReference = 400f;

    [Tooltip("Acceleration bar reaches full (1.0) at this 0-100 time (seconds). Faster cars = fuller bar.")]
    public float bestAccelerationReference = 1f;

    [Tooltip("Max value for the 1-5 handling/fuel ratings.")]
    public int maxRating = 5;

    /// <summary>
    /// Populates every text and bar on the card from a single CarEntry.
    /// </summary>
    public void SetCarSpecs(CarEntry entry)
    {
        if (entry == null)
            return;

        // ── Car name ─────────────────────────────────────────────────────
        if (carNameText != null)
            carNameText.text = entry.carName;

        // ── Top speed ────────────────────────────────────────────────────
        if (topSpeedText != null)
            topSpeedText.text = entry.topSpeed + " km/h";

        if (topSpeedBar != null)
            topSpeedBar.fillAmount = Mathf.Clamp01(entry.topSpeed / maxSpeedReference);

        // ── Acceleration (0-100) ─────────────────────────────────────────
        if (accelerationText != null)
            accelerationText.text = entry.accelerationSeconds.ToString("0.0") + "s";

        if (accelerationBar != null)
        {
            float accelFill = entry.accelerationSeconds > 0f
                ? bestAccelerationReference / entry.accelerationSeconds
                : 0f;

            accelerationBar.fillAmount = Mathf.Clamp01(accelFill);
        }

        // ── Handling (1-5 rating) ────────────────────────────────────────
        if (handlingBar != null)
            handlingBar.fillAmount = Mathf.Clamp01((float)entry.handlingRating / maxRating);

        // ── Fuel consumption (1-5 rating, fuller = more efficient) ───────
        if (fuelBar != null)
            fuelBar.fillAmount = Mathf.Clamp01((float)entry.fuelRating / maxRating);

        if (carBestForText != null)
            carBestForText.text = "Best For " + entry.carBestFor;
    }
}
