using UnityEngine;

/// <summary>
/// Standalone controller (NOT part of RCC) that handles:
/// - Per-car part unlock state (PlayerPrefs)
/// - Currency spending via PlayerProgress
/// - Try / Apply / Save / Cancel flow on top of RCC_Customizer's public API
///
/// RCC scripts are never modified. This script only CALLS RCC's existing
/// public methods (UpdateWheel, Upgrade, Paint, SetXXX, Save, Load, Initialize).
///
/// IMPORTANT: Set "autoSave" to FALSE on the RCC_Customizer component
/// (inspector checkbox) for every car. This makes every RCC apply-method
/// act as a "try" (applies visually + updates in-memory loadout, but does
/// NOT write to PlayerPrefs). We control persistence manually via
/// SaveLoadout() / CancelLoadout().
/// </summary>
public class CustomizationShopController : MonoBehaviour
{
    public enum PartCategory
    {
        Wheel,
        Spoiler
        // Paint and customization sliders are free -> no unlock needed,
        // handled directly via TryPaint / customization setters below.
    }

    public enum CurrencyType
    {
        Cash,
        DriftCoin
    }

    // ── Current target ──────────────────────────────────────────────────
    private RCC_Customizer customizer;
    private string carID;

    /// <summary>
    /// Call this whenever the displayed car changes (e.g. when entering
    /// the Customization Panel, or when switching cars in the garage).
    /// </summary>
    public void SetTarget(RCC_Customizer targetCustomizer, string targetCarID)
    {
        customizer = targetCustomizer;
        carID = targetCarID;
    }

    public bool HasTarget => customizer != null;

    // ── PlayerPrefs key helpers ─────────────────────────────────────────

    private string UnlockKey(PartCategory category, int index)
    {
        return $"Unlock_{carID}_{category}_{index}";
    }

    /// <summary>
    /// Index -1 (None / default / stock part) is always considered unlocked.
    /// </summary>
    public bool IsUnlocked(PartCategory category, int index)
    {
        if (index == -1)
            return true;

        return PlayerPrefs.GetInt(UnlockKey(category, index), 0) == 1;
    }

    private void SetUnlocked(PartCategory category, int index)
    {
        PlayerPrefs.SetInt(UnlockKey(category, index), 1);
        PlayerPrefs.Save();
    }

    // ── Buying ───────────────────────────────────────────────────────────

    /// <summary>
    /// Attempts to spend currency and unlock the given part.
    /// Returns true on success (and marks it unlocked).
    /// Does NOT apply/equip the part - call Try/Apply afterwards if desired.
    /// </summary>
    public bool TryBuy(PartCategory category, int index, int price, CurrencyType currency)
    {
        if (IsUnlocked(category, index))
            return true; // already owned

        bool success = currency == CurrencyType.Cash
            ? PlayerProgress.SpendCash(price)
            : PlayerProgress.SpendDriftCoin(price);

        if (success)
            SetUnlocked(category, index);

        return success;
    }

    // ── Try / Apply (preview) ───────────────────────────────────────────
    // Because autoSave is OFF on RCC_Customizer, these RCC methods apply
    // visually + update the in-memory loadout WITHOUT touching PlayerPrefs.
    // So "Try" and "Apply" use the exact same call - persistence is only
    // decided by whether SaveLoadout() is called afterwards.

    public void TryWheel(int index)
    {
        if (customizer == null || customizer.WheelManager == null)
            return;

        customizer.WheelManager.UpdateWheel(index);
    }

    public void TrySpoiler(int index)
    {
        if (customizer == null || customizer.SpoilerManager == null)
            return;

        customizer.SpoilerManager.Upgrade(index);
    }

    public void TryPaint(Color color)
    {
        if (customizer == null || customizer.PaintManager == null)
            return;

        customizer.PaintManager.Paint(color);
    }

    // ── Customization sliders (camber / suspension / lights / smoke) ───
    // All free, all routed straight through RCC_Customizer_CustomizationManager.
    // Safe to call live (no save) because autoSave is off.

    public RCC_Customizer_CustomizationManager CustomizationManager =>
        customizer != null ? customizer.CustomizationManager : null;

    // ── Save / Cancel (global) ──────────────────────────────────────────

    /// <summary>
    /// Persists whatever is currently applied (in-memory loadout) to
    /// PlayerPrefs. Call this from the panel's "Save" button.
    ///
    /// Before saving, validates that the selected wheel/spoiler are
    /// actually unlocked (bought). If the player previewed a part they
    /// never bought, that field is reverted to the LAST SAVED value
    /// (visually re-applied too) instead of being persisted.
    /// </summary>
    public void SaveLoadout()
    {
        if (customizer == null)
            return;

        // Read the last-saved loadout (what's currently on disk) so we
        // know what to fall back to for any un-bought selection.
        int previousWheel = -1;
        int previousSpoiler = -1;

        if (PlayerPrefs.HasKey(customizer.saveFileName))
        {
            RCC_Customizer_Loadout savedLoadout =
                (RCC_Customizer_Loadout)JsonUtility.FromJson(
                    PlayerPrefs.GetString(customizer.saveFileName),
                    typeof(RCC_Customizer_Loadout));

            previousWheel = savedLoadout.wheel;
            previousSpoiler = savedLoadout.spoiler;
        }

        // Validate wheel.
        if (customizer.loadout.wheel != -1 && !IsUnlocked(PartCategory.Wheel, customizer.loadout.wheel))
        {
            TryWheel(previousWheel);
        }

        // Validate spoiler.
        if (customizer.loadout.spoiler != -1 && !IsUnlocked(PartCategory.Spoiler, customizer.loadout.spoiler))
        {
            TrySpoiler(previousSpoiler);
        }

        customizer.Save();
    }

    /// <summary>
    /// Reverts everything back to the last SAVED state by reloading the
    /// loadout from PlayerPrefs and re-initializing all managers.
    /// Call this from the panel's "Back" / "Cancel" button.
    /// </summary>
    public void CancelLoadout()
    {
        if (customizer == null)
            return;

        customizer.Load();
        customizer.Initialize();
    }
}