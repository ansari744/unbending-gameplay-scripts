using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Attach to each individual part thumbnail (wheel/spoiler icon) inside the
/// Customization Panel. Holds ONLY data + the thumbnail click.
///
/// The shared Buy/Apply button + price text live ONCE in MainMenuManager
/// and get updated based on whichever PartButton was last clicked.
/// </summary>
public class PartButton : MonoBehaviour
{
    [Header("Part Identity")]
    public CustomizationShopController.PartCategory category;

    [Tooltip("Index into RCC's wheel/spoiler array. Use -1 for 'None / Stock'.")]
    public int index = -1;

    [Header("Price (ignored for index = -1, always free/unlocked)")]
    public int price;
    public CustomizationShopController.CurrencyType currency = CustomizationShopController.CurrencyType.Cash;

    [Header("UI Reference")]
    [Tooltip("The thumbnail/icon button - clicking it previews this part and selects it as the active part for the shared Buy/Apply button.")]
    public Button thumbnailButton;

    // Set by MainMenuManager.
    private MainMenuManager menuManager;

    public void Init(MainMenuManager manager)
    {
        menuManager = manager;
        Debug.Log("partButton init function");
        if (thumbnailButton != null)
            thumbnailButton.onClick.AddListener(OnThumbnailClicked);
    }

    private void OnThumbnailClicked()
    {
        Debug.Log("partButton OnThumbnailClicked() function");

        if (menuManager != null)
            menuManager.OnPartButtonClicked(this);
    }
}