using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Purchasing;

/// <summary>
/// Single manager handling the entire IAP catalog for the main menu shop.
/// Written against Unity IAP v5's event-based API (StoreController /
/// UnityIAPServices) - NOT the old IStoreListener/ConfigurationBuilder API.
///
/// Standalone script - only calls PlayerProgress / CarDatabase, doesn't
/// touch RCC or other game scripts directly.
///
/// Usage from UI buttons:
///   iapManager.Purchase("driftcoin_500");
///   iapManager.Purchase("mega_bundle");
///   etc. - pass the SHORT product id (without your package prefix).
/// </summary>
public class IAPManager : MonoBehaviour
{
    // ── Product IDs (short names - must match the suffix of your real
    //    product IDs in Play Console, after the package prefix) ─────────

    public const string DriftCoin500 = "com.unbendingstudios.unbendingcarracing3d2026.driftcoin_500";
    public const string DriftCoin1000 = "com.unbendingstudios.unbendingcarracing3d2026.driftcoin_1000";
    public const string Cash100000 = "com.unbendingstudios.unbendingcarracing3d2026.cash_100000";
    public const string Cash200000 = "com.unbendingstudios.unbendingcarracing3d2026.cash_200000";
    public const string CashDtcBundle = "com.unbendingstudios.unbendingcarracing3d2026.cash_100k_dtc_200_bundle";
    public const string FuelBoost24h = "com.unbendingstudios.unbendingcarracing3d2026.fuel_boost_24h";
    public const string FuelBoost7d = "com.unbendingstudios.unbendingcarracing3d2026.fuel_boost_7d";
    public const string MegaBundle = "com.unbendingstudios.unbendingcarracing3d2026.mega_bundle";

    [System.Serializable]
    public class PriceTextBinding
    {
        public string productId;
        public TextMeshProUGUI priceText;
    }

    [Tooltip("Optional - assign a price TextMeshProUGUI per product so it auto-fills with the real store price once IAP initializes.")]
    public List<PriceTextBinding> priceTextBindings = new List<PriceTextBinding>();

    [Tooltip("Reference to your CarDatabase asset - needed for the Mega Bundle's 'unlock all cars' grant.")]
    public CarDatabase carDatabase;

    private StoreController storeController;
    private bool isConnected;
    private bool productsFetched;

    private readonly List<ProductDefinition> catalog = new List<ProductDefinition>
    {
        new ProductDefinition(DriftCoin500, ProductType.Consumable),
        new ProductDefinition(DriftCoin1000, ProductType.Consumable),
        new ProductDefinition(Cash100000, ProductType.Consumable),
        new ProductDefinition(Cash200000, ProductType.Consumable),
        new ProductDefinition(CashDtcBundle, ProductType.Consumable),
        new ProductDefinition(FuelBoost24h, ProductType.Consumable),
        new ProductDefinition(FuelBoost7d, ProductType.Consumable),
        new ProductDefinition(MegaBundle, ProductType.NonConsumable),
    };

    // ── Setup ────────────────────────────────────────────────────────────
    public MainMenuManager mainMenuManager;
    async void Start()
    {
        await InitializePurchasing();
    }

    async System.Threading.Tasks.Task InitializePurchasing()
    {
        storeController = UnityIAPServices.StoreController();

        // Subscribe to every event BEFORE connecting, per Unity's
        // recommendation (it warns if handlers are attached late).
        storeController.OnPurchasePending += OnPurchasePending;
        storeController.OnPurchaseFailed += OnPurchaseFailed;
        storeController.OnStoreDisconnected += OnStoreDisconnected;
        storeController.OnProductsFetched += OnProductsFetched;
        storeController.OnProductsFetchFailed += OnProductsFetchFailed;
        storeController.OnPurchasesFetched += OnPurchasesFetched;
        storeController.OnPurchasesFetchFailed += OnPurchasesFetchFailed;

        await storeController.Connect();

        // Connect() completing successfully means we're talking to the
        // store - now request our catalog. (If Connect() failed,
        // OnStoreDisconnected already fired and isConnected is false,
        // but FetchProducts will simply fail safely via OnProductsFetchFailed.)
        isConnected = true;
        storeController.FetchProducts(catalog);
    }

    void OnStoreDisconnected(StoreConnectionFailureDescription failureDescription)
    {
        isConnected = false;
        Debug.LogError("[IAPManager] Store disconnected: " + failureDescription.message);
    }

    void OnProductsFetched(List<Product> products)
    {
        productsFetched = true;
        Debug.Log("[IAPManager] Products fetched: " + products.Count);

        RefreshAllPriceTexts();

        // Fetch any already-owned purchases (e.g. the Mega Bundle on a
        // returning player / reinstall) so entitlements are accounted for.
        storeController.FetchPurchases();
    }

    void OnProductsFetchFailed(ProductFetchFailed failure)
    {
        Debug.LogError("[IAPManager] Product fetch FAILED: " + failure.FailureReason);
    }

    void OnPurchasesFetched(Orders orders)
    {
        // Orders has no single "all orders" list - it exposes three
        // separate collections. For restoring entitlements, ONLY
        // non-consumables (mega_bundle) should ever be re-granted here.
        //
        // Consumables (DriftCoin/Cash/Fuel boosts) must NEVER be granted
        // from this fetch - they were already granted exactly once at
        // the moment OnPurchasePending fired for the original purchase.
        // Granting them again here causes a DOUBLE-CREDIT bug on real
        // devices: FetchPurchases() can still list a consumable under
        // ConfirmedOrders for a brief window after purchase (even after
        // ConfirmPurchase was called), and granting again from that list
        // duplicates the reward. This is exactly what caused testers to
        // receive double Cash/DriftCoin while the Editor's Fake Store
        // never reproduced the issue, since it doesn't replicate Google
        // Play's real confirm/consume timing.
        foreach (var confirmed in orders.ConfirmedOrders)
        {
            foreach (var item in confirmed.CartOrdered.Items())
            {
                string productId = item.Product.definition.id;

                if (IsNonConsumable(productId))
                    GrantProduct(productId);
                // else: consumable - already granted at original
                // purchase time, intentionally skipped here.
            }
        }

        // Any PendingOrders returned here are purchases that were paid
        // for but never confirmed in a previous session (e.g. app was
        // killed mid-purchase) - these genuinely haven't been granted
        // yet, so granting + confirming them now is correct regardless
        // of consumable/non-consumable.
        foreach (var pending in orders.PendingOrders)
            HandleOrder(pending);

        // DeferredOrders (e.g. parental-approval-pending purchases) are
        // intentionally not granted yet - nothing to do until they
        // resolve into a confirmed or pending order in a future fetch.
    }

    /// <summary>
    /// True only for products that should be safely re-grantable on
    /// restore (i.e. permanent entitlements). Everything else is a
    /// consumable and must only ever be granted once, at original
    /// purchase time via OnPurchasePending.
    ///
    /// EDITOR EXCEPTION: Unity's Fake Store (used automatically in the
    /// Editor) does not reliably fire OnPurchasePending the way real
    /// Google Play does - test purchases there often only ever appear
    /// via OnPurchasesFetched/ConfirmedOrders. So in Editor ONLY, every
    /// product is treated as "safe to grant from ConfirmedOrders" so
    /// Editor testing keeps working. This exception never compiles into
    /// a real device build (wrapped in UNITY_EDITOR), so the double-grant
    /// fix remains fully intact on Android/iOS.
    /// </summary>
    bool IsNonConsumable(string productId)
    {
#if UNITY_EDITOR
        return true;
#else
        return productId == MegaBundle;
#endif
    }

    void OnPurchasesFetchFailed(PurchasesFetchFailureDescription failure)
    {
        Debug.LogError("[IAPManager] Purchases fetch FAILED: " + failure.Message);
    }

    // ── Purchasing ───────────────────────────────────────────────────────

    /// <summary>
    /// Call this from any shop button, passing the short product id
    /// (e.g. IAPManager.DriftCoin500, or the raw string "driftcoin_500").
    /// </summary>
    public void Purchase(string productId)
    {
        if (!isConnected || !productsFetched)
        {
            Debug.LogError("[IAPManager] Store not ready yet - cannot purchase " + productId);
            return;
        }

        storeController.PurchaseProduct(productId);
    }

    private readonly HashSet<string> grantedTransactionIds = new HashSet<string>();

    void OnPurchasePending(PendingOrder order)
    {
        HandleOrder(order);
    }

    void HandleOrder(PendingOrder order)
    {
        foreach (var item in order.CartOrdered.Items())
        {
            string productId = item.Product.definition.id;

            // Dedup guard: if this exact transaction was already granted
            // in this session (e.g. OnPurchasePending firing twice for
            // the same order, which has happened with some store
            // implementations), skip granting it again.
            string transactionId = item.Product.transactionID;

            if (!string.IsNullOrEmpty(transactionId) && grantedTransactionIds.Contains(transactionId))
            {
                Debug.LogWarning("[IAPManager] Skipped duplicate grant for already-processed transaction: " + transactionId);
                continue;
            }

            GrantProduct(productId);

            if (!string.IsNullOrEmpty(transactionId))
                grantedTransactionIds.Add(transactionId);

            Debug.Log("[IAPManager] Purchase complete and granted: " + productId);
        }

        // Confirm so the store marks this order as fulfilled - required,
        // otherwise the same pending order can be re-delivered later.
        storeController.ConfirmPurchase(order);
    }

    void OnPurchaseFailed(FailedOrder order)
    {
        Debug.LogWarning("[IAPManager] Purchase FAILED: " + order.FailureReason + " - " + order.Details);
    }

    // ── Price display ───────────────────────────────────────────────────

    void RefreshAllPriceTexts()
    {
        var products = storeController.GetProducts();

        foreach (var binding in priceTextBindings)
        {
            if (binding.priceText == null || string.IsNullOrEmpty(binding.productId))
                continue;

            Product product = null;
            foreach (var p in products)
            {
                if (p.definition.id == binding.productId)
                {
                    product = p;
                    break;
                }
            }

            if (product != null && product.availableToPurchase)
                binding.priceText.text = product.metadata.localizedPriceString;
            else
                binding.priceText.text = "--";
        }
    }

    // ── Grant mapping (the actual reward logic per product) ────────────

    void GrantProduct(string productId)
    {
        switch (productId)
        {
            case DriftCoin500:
                PlayerProgress.AddDriftCoin(500);
                break;

            case DriftCoin1000:
                PlayerProgress.AddDriftCoin(1000);
                break;

            case Cash100000:
                PlayerProgress.AddCash(100000);
                break;

            case Cash200000:
                PlayerProgress.AddCash(200000);
                break;

            case CashDtcBundle:
                PlayerProgress.AddCash(100000);
                PlayerProgress.AddDriftCoin(200);
                break;

            case FuelBoost24h:
                PlayerProgress.AddUnlimitedFuelTime(TimeSpan.FromHours(24));
                break;

            case FuelBoost7d:
                PlayerProgress.AddUnlimitedFuelTime(TimeSpan.FromDays(7));
                break;

            case MegaBundle:
                GrantMegaBundle();
                break;

            default:
                Debug.LogError("[IAPManager] Unknown product id, nothing granted: " + productId);
                break;
        }
        mainMenuManager.RefreshUI();
    }

    void GrantMegaBundle()
    {
        PlayerProgress.GrantNoAds();
        PlayerProgress.GrantPermanentUnlimitedFuel();
        PlayerPrefs.SetInt("MegaDeal", 1);
        mainMenuManager.megaDealButton.SetActive(false);
        mainMenuManager.megaDealPanel.SetActive(false);
        mainMenuManager.homePanel.SetActive(true);
        mainMenuManager.cashBg.gameObject.SetActive(true);
        if (carDatabase != null)
        {
            foreach (var entry in carDatabase.cars)
            {
                if (!entry.IsOwned)
                {
                    PlayerPrefs.SetInt("CAR_" + entry.carID, 1);
                    mainMenuManager.ownedCars.Add(entry);
                    mainMenuManager.shopCars.Remove(entry);
                }
            }
            PlayerPrefs.Save();
        }
        else
        {
            Debug.LogError("[IAPManager] carDatabase reference not set - Mega Bundle could NOT unlock cars!");
        }

    }

}