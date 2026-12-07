using DG.Tweening;
using Firebase.Analytics;
using GoogleMobileAds.Common;
using MPUIKIT;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuManager : MonoBehaviour
{
    // ── Database ─────────────────────────────────────────────────────────────
    [Header("Car Database")]
    public CarDatabase carDatabase;          // drag your CarDatabase asset here

    // ── Scene references ─────────────────────────────────────────────────────
    public Transform spawnPoint;
    public GameObject cam;
    public GameObject garageEnvironment;
    public Transform garageTransform;

    [Header("UI Objects")]
    public GameObject welcomePage;
    public RectTransform tapHere;
    public RectTransform adLoadingCircle;
    public RectTransform gameLoadingCircle;
    public GameObject homePanel;
    public MPImage loadingPanel;
    public RectTransform homeLowerPanel,  cashBg;//homeSettingsButton,
    public RectTransform garageUiLower, garageUiUpper, customizatinoUpper;
    public RectTransform shopUiUpper, shopUiLower;
    public RectTransform settingUpperPanel;
    public RectTransform[] settingsLayout;
    public GameObject lockImage;
    public AudioMixer MusicAudioMixer, uiAudioMixer, rcc_audioMixer;
    public Slider musicSlider, sfxSlider, uiSlider;
    public Toggle[] controllerToggles;
    public TextMeshProUGUI loadingText;

    [Header("Garage UI")]
    public Button selectButton, customizeButton;
    public RectTransform customizationButtons, customizationUpper;

    [Header("Car Shop UI")]
    public TextMeshProUGUI carPriceText;
    public Button cashBuyButton;
    public Button driftCoinBuyButton;
    public TextMeshProUGUI requiredLevel;
    public PauseBlur buyButtonBlur;
    public GameObject confirmationBlurImage;
    public GameObject optionsPanel, confirmationPanel, movedToGaragePanel, notEnoughCashPanel, notEnoughDriftCoinPanel, resourcesPanel;

    [Header("Rent Shop")]
    [Tooltip("How many cars are randomly selected for today's rent rotation.")]
    public int maxRentableCars = 2;
    [Tooltip("How long a rented car is available in minutes (real time).")]
    public float rentDurationMinutes = 15f;
    public Button rentButton;
    public GameObject adLoadingPanel;
    public GameObject adNotAvailablePanel;
    public RentalTimerDisplay rentTimer;
    public RectTransform rentShopButton;
    public GameObject rentalExpiredPanel;

    [Header("Player Progress UI")]
    public TextMeshProUGUI cashText;
    public TextMeshProUGUI driftCoinText;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI trophyText;
    public Slider xpSlider;
    [Header("Camera Control on Drag")]
    public Transform target;
    public float rotationSpeed = 0.2f;
    public float zoomSpeed = 0.01f;
    public float minDistance = 2.5f;
    public float maxDistance = 7f;
    public float inertiaDamping = 5f;
    public float verticalSpeed = 0.15f;
    public float minVerticalAngle = -10f;
    public float maxVerticalAngle = 35f;

    [Header("Ads / Rewards")]
    public GameObject rewardPanel;
    public GameObject rewardedAdOption;
    public PauseBlur modificiationBlur;
    public GameObject rewardedAdsPanel;
    public int driftCoinsPerAd = 10, cashPerAd = 500;

    // ── Runtime state ────────────────────────────────────────────────────────
    float rotationVelocity;
    float currentVerticalAngle;
    float currentDistance;
    bool isDragging;
    bool inShop;
    Vector2 dampingDelta;

    // Cached UI
    RectTransform lockImageRect;

    // Car lists — entries only, no prefab loaded yet
    public readonly List<CarEntry> ownedCars = new List<CarEntry>();
    public readonly List<CarEntry> shopCars = new List<CarEntry>();
    readonly List<CarEntry> rentCars = new List<CarEntry>();
    int currentCarIndex;
    bool inRentShop;

    // Currently displayed (instantiated) car in the menu
    GameObject currentVehicle;
    CarEntry currentEntry;

    Tween loadingTween;


    [Header("Customization Shop")]
    public CustomizationShopController customizationShop;

    [Tooltip("All PartButtons inside the Customization Panel (wheels + spoilers).")]
    public PartButton[] customizationPartButtons;

    [Header("Customization Panel - Shared Buy/Apply UI")]
    public GameObject buyButton;
    public GameObject applyButton;
    public TextMeshProUGUI buyPriceText;
    public GameObject customizationCashIcon, customizationDTCIcon;

    [Header("Customization Panel - Save/Back")]
    public Button customizationSaveButton;
    public Button customizationBackButton;

    // Currently selected part (last clicked thumbnail).
    private PartButton selectedPart;

    [Header("Fuel Shop (Cash & Level Panel)")]
    [Tooltip("Shows current fuel as 'X/5'.")]
    public TextMeshProUGUI fuelText;
    public Slider fuelSlider;

    [Tooltip("Optional - shows time until next gallon regenerates (e.g. '2:15:00'). Leave null if not used.")]
    public TextMeshProUGUI fuelTimerText;
    public RawImage fuelBlurImage;
    public GameObject mainResourcesPanel;
    public Button buyFuelCashButton;
    public Button buyFuelDriftCoinButton;
    public Button watchAdForFuelButton;
    public RectTransform buyFuelPanel;
    public GameObject resourcesQuitButton;

    [Header("Fuel Shop Pricing")]
    [Tooltip("Cash cost per gallon (multiplied by the amount passed to BuyFuelWithCash).")]
    public int fuelCashPrice = 200;

    [Tooltip("DriftCoin cost per gallon (multiplied by the amount passed to BuyFuelWithDriftCoin).")]
    public int fuelDriftCoinPrice = 50;

    [Tooltip("Gallons granted per rewarded ad.")]
    public int fuelPerAd = 1;

    [Header("Car Specs Card")]
    public CarSpecsCard carSpecsCard;


    [Header("Daily Rewards Panel")]
    public GameObject dailyRewardsPanel;

    [Tooltip("All 7 day-card root GameObjects, in order Day1...Day7. Used to set claimed/locked/today visual states.")]
    public GameObject[] dailyRewardCards;

    [Tooltip("Optional per-card 'claimed' overlay (checkmark/dim). Same order as dailyRewardCards. Leave empty array if not used.")]
    public GameObject[] dailyRewardClaimedOverlays;

    [Tooltip("Optional per-card 'locked' overlay (future days). Same order as dailyRewardCards. Leave empty array if not used.")]
    public GameObject[] dailyRewardLockedOverlays;
    public GameObject megaDealPanel, megaDealButton;
    [Header("Fuel Boost (DriftCoin)")]
    public int fuelBoost15MinPrice = 20;
    public int fuelBoost60MinPrice = 50;
    public AdManager adsManager;

    [Header("Mod Selection)")]
    public GameObject modSelectionPanel;
    public GameObject openWorldButton, quickSelectionButton;
    public GameObject raceSelectionPanel;
    public RawImage modSelectionBlurImage;
    public Button startRaceButton;
    [Header("Player Profile Setup - Avatar (Carousel)")]
    public GameObject profileSetupPanel;
    public TMP_InputField playerNameInput;

    public Image avatarPreviewImage;
    public Button avatarNextButton, avatarPrevButton;
    

    [Tooltip("How far the icon slides before swapping, in UI units.")]
    public float profileSwipeDistance = 150f;
    [Tooltip("Duration of each slide-out / slide-in half.")]
    public float profileSwipeDuration = 0.15f;

    [Header("Player Profile Setup - Flag (Grid)")]
    public Button[] flagButtons;
    public GameObject[] flagSelectedHighlights; // same order/index as flagButtons
           

    public Button confirmProfileButton;

    [Header("Player Profile Display")]
    public TextMeshProUGUI profileNameText;
    public Image profileAvatarImage;
    public Image profileFlagImage;
    public Sprite[] avatarSprites; // same order/index as avatarButtons
    public Sprite[] flagSprites;   // same order/index as flagButtons

    int selectedAvatarIndex = 0;
    int selectedFlagIndex = 0;
    // Unity lifecycle

    public void loadDriftZone()
    {
        SceneManager.LoadScene("DriftZone");
    }
    // 2) DAILY REWARDS PANEL OPEN/CLOSE - mirrors your existing popup pattern


    public void onDailyRewardsPanel()
    {
        mainResourcesPanel.SetActive(true);
        resourcesQuitButton.SetActive(true);
        buyButtonBlur.blurImage = fuelBlurImage;
        buyButtonBlur.CaptureBlur();
        dailyRewardsPanel.SetActive(true);
        UiPopupAnimations(dailyRewardsPanel.GetComponent<RectTransform>(), 0.5f);
        RefreshDailyRewardPanel();
    }

    // ════════════════════════════════════════════════════════════════════════
    // 3) REFRESH - sets each card's visual state based on current streak day
    // ════════════════════════════════════════════════════════════════════════



    public void RefreshDailyRewardPanel()
    {
        int currentDay = PlayerProgress.DailyStreakDay;
        bool claimedToday = PlayerProgress.IsDailyRewardClaimedToday;

        // currentDay = the day number that's NEXT in line to be claimed.
        // - Every day BEFORE currentDay has already been claimed in this cycle.
        // - currentDay itself is only ACTUALLY claimable if claimedToday is
        //   false. If claimedToday is true, the player already claimed today
        //   (for the PREVIOUS day number, since TryClaimDailyReward increments
        //   immediately on success) and currentDay must stay locked until the
        //   calendar date changes - even though the streak counter already
        //   advanced.
        // - Everything AFTER currentDay is always locked regardless.

        for (int i = 0; i < dailyRewardCards.Length; i++)
        {
            int cardDay = i + 1; // cards are Day1..Day7, index 0..6

            bool isClaimedOverlay = cardDay < currentDay;
            bool isTodayCard = cardDay == currentDay;
            bool isLockedOverlay = cardDay > currentDay || (isTodayCard && claimedToday);

            if (dailyRewardClaimedOverlays != null && i < dailyRewardClaimedOverlays.Length && dailyRewardClaimedOverlays[i] != null)
                dailyRewardClaimedOverlays[i].SetActive(isClaimedOverlay);

            if (dailyRewardLockedOverlays != null && i < dailyRewardLockedOverlays.Length && dailyRewardLockedOverlays[i] != null)
                dailyRewardLockedOverlays[i].SetActive(isLockedOverlay);
        }
    }


    // ════════════════════════════════════════════════════════════════════════
    // 4) CLAIM - single parameterized function, wire all 7 buttons to this
    //    with their day number (1-7) set as the inspector int parameter.
    // ════════════════════════════════════════════════════════════════════════
    void CheckDailyRewardOnLaunch()
    {
        if (!PlayerProgress.IsDailyRewardClaimedToday)
            onDailyRewardsPanel();
    }
    public void ClaimDailyReward(int day)
    {
        if (!PlayerProgress.TryClaimDailyReward(day))
            return; // not today's day, or already claimed today - silently ignore

        // ── Reward table - adjust amounts here if you tweak the design ─────
        switch (day)
        {
            case 1:
                PlayerProgress.AddCash(5000);
                break;
            case 2:
                PlayerProgress.AddCash(10000);
                break;
            case 3:
                PlayerProgress.AddDriftCoin(10);
                break;
            case 4:
                PlayerProgress.AddCash(5000);
                PlayerProgress.AddDriftCoin(10);
                break;
            case 5:
                PlayerProgress.AddUnlimitedFuelTime(System.TimeSpan.FromMinutes(15));
                break;
            case 6:
                PlayerProgress.AddCash(10000);
                PlayerProgress.AddDriftCoin(10);
                break;
            case 7:
                PlayerProgress.AddUnlimitedFuelTime(System.TimeSpan.FromMinutes(30));
                break;
        }

        RefreshUI();
        RefreshDailyRewardPanel();
    }

    public void closeDailyRewardsPanel()
    {
        dailyRewardsPanel.SetActive(false);
    }

    void Start()
    {
        adsManager = AdManager.Instance;
        currentDistance = cam.transform.localPosition.magnitude;
        Time.timeScale = 1f;
        lockImageRect = lockImage.GetComponent<RectTransform>();
        CheckProfileSetup();
        RefreshUI();
        RCC.SetBehavior(2);
        RefreshFuelUI();                                  // ADD
        InvokeRepeating(nameof(RefreshFuelUI), 1f, 1f); // ADD - keeps countdown/cap live
        
        StartSpinner(gameLoadingCircle);
        int gameRunning = PlayerPrefs.GetInt("GameRunning");
        if (gameRunning == 0)
        {
            welcomePage.SetActive(true);
            StartPulse(tapHere, 1f);

        }
        else
        {
            welcomePage.SetActive(false);
            startMainMenu();
        }
    }

    void Update()
    {
        if (!isDragging)
        {
            rotationVelocity = Mathf.Lerp(rotationVelocity, 0f, Time.deltaTime * inertiaDamping);
            target.Rotate(Vector3.up, dampingDelta.x * rotationVelocity, Space.World);
        }
        else if (Input.touchCount == 2)
        {
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);
            float prevMag = ((t0.position - t0.deltaPosition) - (t1.position - t1.deltaPosition)).magnitude;
            float currMag = (t0.position - t1.position).magnitude;
            currentDistance -= (currMag - prevMag) * zoomSpeed;
            currentDistance = Mathf.Clamp(currentDistance, minDistance, maxDistance);
            cam.transform.localPosition = cam.transform.localPosition.normalized * currentDistance;
        }
        cam.transform.LookAt(target.position);

    }

    void OnDestroy()
    {
        loadingTween?.Kill();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Initialisation
    // ─────────────────────────────────────────────────────────────────────────

    public void startMainMenu()
    {
        int gameRunning = PlayerPrefs.GetInt("GameRunning");
        if (gameRunning == 0)
        {
            welcomePage.SetActive(true);
            CheckDailyRewardOnLaunch();

            PlayerPrefs.SetInt("GameRunning", 1);

        }

        if (PlayerPrefs.GetInt("MegaDeal") == 1)
        {
            megaDealPanel.SetActive(false);
            megaDealButton.SetActive(false);
        }

        // Validate expired rentals before building car lists
        var expiredRentals = RentalManager.ValidateOnStartup(carDatabase, maxRentableCars);
        foreach (string expiredID in expiredRentals)
        {
            string selectedID = PlayerPrefs.GetString("SelectedVehicleID", "");
            if (selectedID == expiredID)
            {
                PlayerPrefs.SetInt("SelectedVehicle", 1);
                PlayerPrefs.DeleteKey("SelectedVehicleID");
                PlayerPrefs.Save();
            }
        }

        BuildCarLists();
        setSettings();
        StartCoroutine(SetGarageCoroutine());
      
    }

    IEnumerator InstantiateEnvironment()
    {
        //Instantiate(garageEnvironment, garageTransform);
        yield return null;

        // setGarage is async — wait for it
        yield return StartCoroutine(SetGarageCoroutine());

        yield return null;
        loadingPanel.gameObject.SetActive(false);
        
    }

    void setSettings()
    {
        int controllerType = PlayerPrefs.GetInt("controller");
        controlSettings(controllerType);
        controllerToggles[controllerType].isOn = true;

        float musicVolume = PlayerPrefs.GetFloat("musicVolume");
        MusicAudioMixer.SetFloat("MusicVolume", musicVolume);
        musicSlider.value = musicVolume;

        float sfxVolume = PlayerPrefs.GetFloat("SFXvolume");
        rcc_audioMixer.SetFloat("RCCVolume", sfxVolume);
        sfxSlider.value = sfxVolume;
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Car list building  (replaces setOwnedCars — no prefab loading here)
    // ─────────────────────────────────────────────────────────────────────────
    bool CheckRentalExpiry()
    {

        currentEntry = GameSession.SelectedCarEntry;
       // if (currentEntry == null) return false;
        if (currentEntry.IsOwned) return false;
        if (!RentalManager.IsRentalActive(currentEntry.carID)) // not a rental, skip
        {
            if (RentalManager.GetSecondsRemaining(currentEntry.carID) <= 0)
            {
                RentalManager.ClearRental(currentEntry.carID);
                ownedCars.Remove(currentEntry);
                PlayerPrefs.SetInt("SelectedVehicle", 1);
                PlayerPrefs.DeleteKey("SelectedVehicleID");
                PlayerPrefs.Save();
                inRentShop = false;
                setGarage();
                rentalExpiredPanel.SetActive(true);
                return true;
            }
            return false;
        }
        else
            return false;
    }
    void BuildCarLists()
    {
        ownedCars.Clear();
        shopCars.Clear();

        foreach (var entry in carDatabase.cars)
        {
            if (entry.IsOwned || RentalManager.IsRentalActive(entry.carID))
                ownedCars.Add(entry);
            else
                shopCars.Add(entry);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Garage / shop state
    // ─────────────────────────────────────────────────────────────────────────

    public void setGarage()
    {
        inShop = false;
        DestroyCurrentVehicle();
        StartCoroutine(SetGarageCoroutine());
    }

    IEnumerator SetGarageCoroutine()
    {
        inShop = false;
        inRentShop = false;
        bool carFound = false;
        int number = PlayerPrefs.GetInt("SelectedVehicle");
        if (number == 0) { number = 1; PlayerPrefs.SetInt("SelectedVehicle", 1); }

        for (int i = 0; i < ownedCars.Count; i++)
        {
            if (ownedCars[i].carNumber == number)
            {
                currentCarIndex = i;
                carFound = true;
                yield return StartCoroutine(InstantiateVehicleAsync(ownedCars[i]));
                break;
            }
            else if (i >= ownedCars.Count - 1 && !carFound)
            {
                PlayerPrefs.SetInt("SelectedVehicle", 1);
                yield return StartCoroutine(InstantiateVehicleAsync(ownedCars[0]));
            }
        }
        HomePanelAnim();
        loadingPanel.gameObject.SetActive(false);
    }

    public void setCarShop()
    {
        inShop = true;
        DestroyCurrentVehicle();
        if (shopCars.Count > 0)
        {
            currentCarIndex = 0;
            StartCoroutine(InstantiateVehicleAsync(shopCars[0]));
        }
    }

    public void exitGarage()
    {
        inShop = false;
        DestroyCurrentVehicle();
        StartCoroutine(SetGarageCoroutine());
    }

    public void setRentShop()
    {
        RentalManager.GetRentShopData(carDatabase, maxRentableCars,
            out var availableToday, out _);

        rentCars.Clear();
        rentCars.AddRange(availableToday);

        if (rentCars.Count == 0)
        {
            rentShopButton.gameObject.SetActive(false);
            return;
        }

        inShop = false;
        inRentShop = true;
        DestroyCurrentVehicle();
        currentCarIndex = 0;
        StartCoroutine(InstantiateVehicleAsync(rentCars[0]));
    }

    public void exitRentShop()
    {
        inRentShop = false;
        DestroyCurrentVehicle();
        StartCoroutine(SetGarageCoroutine());
    }

    public void RentCurrentCar()
    {
       

        if (currentEntry == null) return;
        // Cache entry before ad callback — DestroyCurrentVehicle nulls currentEntry
        CarEntry entryToRent = currentEntry;
        if (adsManager != null)
        {
            adsManager.ShowRewardedAdEnforced("rent_car_" + entryToRent.carID, () =>
            {
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    RentalManager.GrantRental(entryToRent.carID, rentDurationMinutes);
                    rentTimer.SetCar(entryToRent.carID);

                    if (!ownedCars.Contains(entryToRent))
                        ownedCars.Add(entryToRent);

                    rentCars.Remove(entryToRent);

                    DestroyCurrentVehicle();

                    PlayerPrefs.SetInt("SelectedVehicle", entryToRent.carNumber);
                    PlayerPrefs.SetString("SelectedVehicleID", entryToRent.carID);
                    PlayerPrefs.Save();
                    _ = GameSession.LoadCarAsync(entryToRent);

                    RefreshUI();

                    if (rentCars.Count == 0)
                        exitRentShop();
                    else
                        ShowCurrentVehicle();
                });
            }, adLoadingPanel, adNotAvailablePanel, adLoadingCircle);
        }
       
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Vehicle instantiation  (async — loads from Addressables on demand)
    // ─────────────────────────────────────────────────────────────────────────
    bool carLoading;
    IEnumerator InstantiateVehicleAsync(CarEntry entry)
    {
        currentEntry = entry;
        carLoading = true;
        // Load the prefab into memory via Addressables
        var handle = UnityEngine.AddressableAssets.Addressables
                        .LoadAssetAsync<GameObject>(entry.prefab);

        // Update rental timer if this is a rented car
        if (rentTimer != null)
        {
            if (RentalManager.IsRentalActive(entry.carID))
            {

                rentTimer.SetCar(entry.carID);

            }
            else
            {
                rentTimer.gameObject.SetActive(false);
                rentTimer.GetComponent<RentalTimerDisplay>().timerBg.SetActive(false);
            }
        }

        yield return handle;   // wait without blocking the main thread

        if (handle.Status != UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
        {
            Debug.LogError($"[MainMenu] Could not load prefab for car: {entry.carID}");
            yield break;
        }

        GameObject prefab = handle.Result;
        currentVehicle = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);
        carLoading = false;

        // Configure the spawned car for display
        RCC_CarControllerV4 rcc = currentVehicle.GetComponent<RCC_CarControllerV4>();
        if (rcc != null) rcc.engineRunning = false;

        VehicleProgress vp = currentVehicle.GetComponent<VehicleProgress>();
        if (vp != null) vp.enabled = false;

        RCC_AICarController ai = currentVehicle.GetComponent<RCC_AICarController>();
        if (ai != null) ai.enabled = false;

        Rigidbody rb = currentVehicle.GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezePositionX |
                         RigidbodyConstraints.FreezePositionZ;
        PlayerScript player = currentVehicle.GetComponent<PlayerScript>();
        if(player != null) player.minimapCamera.gameObject.SetActive(false);

        if (inRentShop)
        {
            cashBuyButton.gameObject.SetActive(false);
            driftCoinBuyButton.gameObject.SetActive(false);
            rentButton.gameObject.SetActive(true);
            carPriceText.gameObject.SetActive(false);
        }
        else
        {
            bool isCash = entry.currencyType == CarCurrency.Cash;
            cashBuyButton.gameObject.SetActive(isCash);
            driftCoinBuyButton.gameObject.SetActive(!isCash);
            rentButton.gameObject.SetActive(false);
            carPriceText.gameObject.SetActive(true);
            carPriceText.text = entry.price.ToString();
        }
        CheckCarData(entry);
        carSpecsCard.SetCarSpecs(entry);
        // If this is the selected car, also load it into GameSession
        // so the gameplay scene can use it immediately from RAM
        int selected = PlayerPrefs.GetInt("SelectedVehicle");
        if (entry.carNumber == selected)
            _ = GameSession.LoadCarAsync(entry);   // fire-and-forget async
        InitCustomizationShop();

    }

    void DestroyCurrentVehicle()
    {
        if (currentVehicle != null)
        {
            Destroy(currentVehicle);
            currentVehicle = null;
           // currentEntry = null;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Navigation
    // ─────────────────────────────────────────────────────────────────────────

    public void nextVehicle()
    {
        if (!carLoading)
        {
            DestroyCurrentVehicle();
            currentCarIndex++;
            ShowCurrentVehicle();
        }

    }

    public void previousVehicle()
    {
        if (!carLoading)
        {
            DestroyCurrentVehicle();
            currentCarIndex--;
            ShowCurrentVehicle();
        }

    }

    void ShowCurrentVehicle()
    {
        List<CarEntry> list = inRentShop ? rentCars : (inShop ? shopCars : ownedCars);
        if (list.Count == 0) return;
        currentCarIndex = (int)Mathf.Repeat(currentCarIndex, list.Count);
        StartCoroutine(InstantiateVehicleAsync(list[currentCarIndex]));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Select / continue
    // ─────────────────────────────────────────────────────────────────────────

    public void selectVehicle()
    {
        if (currentEntry == null) return;
        PlayerPrefs.SetInt("SelectedVehicle", currentEntry.carNumber);

        // Preload into GameSession immediately on select
        _ = GameSession.LoadCarAsync(currentEntry);
    }
    public void openLoadingScreen()
    {
        StartCoroutine(startLoadingScreen());
    }
    IEnumerator startLoadingScreen()
    {
        if(adsManager != null)
            adsManager.ShowLoadingScreenBanner();
        loadingPanel.gameObject.SetActive(true);
        
        yield return new WaitForSeconds(.5f);
        if (adsManager != null)
            adsManager.HideAllBanners();
        loadingPanel.gameObject.SetActive(false);
        openModSelectionPanel();
    }
    public void selectRaceLevel(int raceNumber)
    {
        string raceName = "race" + raceNumber;
        PlayerPrefs.SetInt("CurrentRaceNumber", raceNumber);
        startRaceButton.interactable = true;
    }
    public void openModSelectionPanel()
    {
        if (adsManager != null)
            adsManager.ShowMenuBottomBanner();
        buyButtonBlur.HideBlur();
        buyButtonBlur.blurImage = modSelectionBlurImage;
        buyButtonBlur.CaptureBlur();
        modSelectionPanel.SetActive(true);
        UiPopupAnimations(modSelectionPanel.GetComponent<RectTransform>(), 0.5f);
    }
    public void openRaceSelectionPanel()
    {
        if (adsManager != null)
            adsManager.ShowMenuBottomBanner();
        //modSelectionPanel.SetActive(false);
        SetActiveAndAnimate(raceSelectionPanel.GetComponent<RectTransform>(), 1000, 0);
    }
    public void loadGame(int mod)
    {
        if (CheckRentalExpiry()) return;
        loadingPanel.gameObject.SetActive(true);
       
        // Make sure GameSession has the car before switching scenes
        if (!GameSession.IsLoaded)
        {
            int number = PlayerPrefs.GetInt("SelectedVehicle");
            CarEntry entry = carDatabase.GetByNumber(number);
            if (entry != null)
                _ = GameSession.LoadCarAsync(entry);
        }
        if (adsManager != null)
            adsManager.ShowLoadingScreenBanner();
        loadingPanel.gameObject.SetActive(true);
        PlayerPrefs.SetInt("GameMod", mod);
        loadingPanel.DOFade(255, 1f);
        AnimateLoading();
        AsyncOperation op = SceneManager.LoadSceneAsync("GameScene");
        op.allowSceneActivation = false;
        if (!PlayerProgress.NoAds)
        {
            
            adsManager.ShowInterstitialAdEnforced("Start_Game_ad", () => MobileAdsEventExecutor.ExecuteInUpdate(() => op.allowSceneActivation = true)
            );

        }
        else
        {
            //loadingPanel.gameObject.SetActive(true);
            op.allowSceneActivation = true;
        }

    }


    void AnimateLoading()
    {
        int dots = 0;
        loadingTween = DOTween.To(
            () => dots,
            x => { dots = x; loadingText.text = "Loading" + new string('.', dots); },
            3, 1f
        ).SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart)
         .OnStepComplete(() => dots = 0);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Purchasing
    // ─────────────────────────────────────────────────────────────────────────
    public void hideAllBanners()
    {
        if(adsManager!= null) 
            adsManager.HideAllBanners();
    }
    public void buyButtonPress()
    {
        buyButtonBlur.HideBlur();
        buyButtonBlur.blurImage = confirmationBlurImage.GetComponent<RawImage>();
        buyButtonBlur.CaptureBlur();

        confirmationBlurImage.SetActive(true);

        confirmationPanel.SetActive(true);
        UiPopupAnimations(confirmationPanel.GetComponent<RectTransform>(), 0.5f);
    }
    //public void coinShopButtonPress()
    //{
    //    buyButtonBlur.CaptureBlur();
    //    shopContent.SetActive(true);
    //    UiPopupAnimations(shopContent.GetComponent<RectTransform>(), 0.5f);

    //}
    public void buyCar()
    {
        if (currentEntry == null) return;

        var result = CarShopManager.TryBuyCar(currentEntry);

        // Prepare parameters for cleaner code
        string currencyName = currentEntry.currencyType == CarCurrency.Cash ? "Cash" : "DriftCoin";

        switch (result)
        {
            case CarShopManager.PurchaseResult.Success:
                RefreshUI();
                ownedCars.Add(shopCars[currentCarIndex]);
                shopCars.RemoveAt(currentCarIndex);
                // Save as selected vehicle so it spawns correctly in garage
                PlayerPrefs.SetInt("SelectedVehicle", currentEntry.carNumber);
                PlayerPrefs.SetString("SelectedVehicleID", currentEntry.carID);
                PlayerPrefs.Save();
                _ = GameSession.LoadCarAsync(currentEntry);
                movedToGaragePanel.SetActive(true);
                popupAnimations(movedToGaragePanel.GetComponent<RectTransform>());
                CheckCarData(currentEntry);

                // 1. LOG TO FIREBASE: Track successful vehicle unlocks
                FirebaseAnalytics.LogEvent(FirebaseAnalytics.EventSpendVirtualCurrency, new Parameter[] {
                new Parameter(FirebaseAnalytics.ParameterItemName, currentEntry.carName),
                new Parameter(FirebaseAnalytics.ParameterValue, currentEntry.price),
                new Parameter(FirebaseAnalytics.ParameterVirtualCurrencyName, currencyName)
            });

                if (shopCars.Count > 0) nextVehicle();
                break;

            case CarShopManager.PurchaseResult.NotEnoughCurrency:
                if (currentEntry.currencyType == CarCurrency.Cash)
                {
                    notEnoughCashPanel.SetActive(true);
                    popupAnimations(notEnoughCashPanel.GetComponent<RectTransform>());
                }
                else
                {
                    notEnoughDriftCoinPanel.SetActive(true);
                    popupAnimations(notEnoughDriftCoinPanel.GetComponent<RectTransform>());
                }

                // 2. LOG TO FIREBASE: Track when players run out of money trying to buy a car
                FirebaseAnalytics.LogEvent("no_funds_to_buy_car", new Parameter[] {
                new Parameter("item_name", currentEntry.carName),
                new Parameter("item_cost", currentEntry.price),
                new Parameter("currency_type", currencyName)
            });
                break;

            case CarShopManager.PurchaseResult.LevelTooLow:

                break;

            case CarShopManager.PurchaseResult.AlreadyOwned:
                break;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Car lock / level check
    // ─────────────────────────────────────────────────────────────────────────

    public void CheckCarData(CarEntry entry)
    {
        bool locked = PlayerProgress.Level < entry.requiredLevel;
        lockImage.SetActive(locked);

        Button activeButton = inRentShop
            ? rentButton
            : (entry.currencyType == CarCurrency.Cash ? cashBuyButton : driftCoinBuyButton);

        if (locked)
        {
            UiPopupAnimations(lockImageRect, 0.5f);
            requiredLevel.gameObject.SetActive(true);
            requiredLevel.text = "reach level " + entry.requiredLevel + " to unlock";
            if(!inRentShop)
                activeButton.interactable = false;
        }
        else
        {
            requiredLevel.gameObject.SetActive(false);
            activeButton.interactable = true;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Player progress UI
    // ─────────────────────────────────────────────────────────────────────────

    public void RefreshUI()
    {
        RefreshFuelUI();
        cashText.text = "" + PlayerProgress.Cash;
        driftCoinText.text = "" + PlayerProgress.DriftCoin;
        levelText.text = PlayerProgress.Level.ToString();
        trophyText.text = PlayerProgress.Trophies.ToString();
        RefreshProfileUI();

        // ADD - XP slider fill toward next level
        if (xpSlider != null)
            xpSlider.value = (float)PlayerProgress.Xp / PlayerProgress.XPForNextLevel(PlayerProgress.Level);
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Player Profile Setup (first launch)
    // ─────────────────────────────────────────────────────────────────────────

    void CheckProfileSetup()
    {
        if (!PlayerProgress.HasProfile)
        {
            profileSetupPanel.SetActive(true);
            selectedAvatarIndex = 0;
            selectedFlagIndex = 0;
            InitProfilePreview();   // sets avatar preview
            SelectFlag(0);          // highlights first flag in grid
        }
        else
        {
            profileSetupPanel.SetActive(false);
            RefreshProfileUI();
        }
    }
    void InitProfilePreview()
    {
        avatarPreviewImage.sprite = avatarSprites[selectedAvatarIndex];
    }
    public void NextAvatar()
    {
        selectedAvatarIndex = (selectedAvatarIndex + 1) % avatarSprites.Length;
        SwipePreview(avatarPreviewImage.rectTransform, -1, () =>
            avatarPreviewImage.sprite = avatarSprites[selectedAvatarIndex]);
    }

    // Wire avatarPrevButton.OnClick -> PreviousAvatar()
    public void PreviousAvatar()
    {
        selectedAvatarIndex = (selectedAvatarIndex - 1 + avatarSprites.Length) % avatarSprites.Length;
        SwipePreview(avatarPreviewImage.rectTransform, 1, () =>
            avatarPreviewImage.sprite = avatarSprites[selectedAvatarIndex]);
    }
    void SwipePreview(RectTransform rt, int direction, System.Action swapSprite)
    {
        rt.DOKill();
        float startX = rt.anchoredPosition.x;

        rt.DOAnchorPosX(startX - (direction * profileSwipeDistance), profileSwipeDuration)
            .SetEase(Ease.InQuad)
            .OnComplete(() =>
            {
                swapSprite();
                rt.anchoredPosition = new Vector2(startX + (direction * profileSwipeDistance), rt.anchoredPosition.y);
                rt.DOAnchorPosX(startX, profileSwipeDuration).SetEase(Ease.OutQuad);
            });
    }

    // Wire each avatar Button's OnClick -> SelectAvatar(int), static param = its index
    public void SelectAvatar(int index)
    {
        
    }

    // Wire each flag Button's OnClick -> SelectFlag(int), static param = its index
    public void SelectFlag(int index)
    {
        selectedFlagIndex = index;
        for (int i = 0; i < flagSelectedHighlights.Length; i++)
            flagSelectedHighlights[i].SetActive(i == index);
    }

    // Wire confirmProfileButton's OnClick -> ConfirmProfile()
    public void ConfirmProfile()
    {
        string enteredName = playerNameInput.text.Trim();
        if (string.IsNullOrEmpty(enteredName))
            enteredName = "Racer_" + Random.Range(1000, 9999);

        PlayerProgress.SetProfile(enteredName, selectedAvatarIndex, selectedFlagIndex);

        profileSetupPanel.SetActive(false);
        RefreshProfileUI();
    }

    public void RefreshProfileUI()
    {
        if (profileNameText != null)
            profileNameText.text = PlayerProgress.PlayerName;

        if (profileAvatarImage != null && avatarSprites.Length > PlayerProgress.AvatarIndex)
            profileAvatarImage.sprite = avatarSprites[PlayerProgress.AvatarIndex];

        if (profileFlagImage != null && flagSprites.Length > PlayerProgress.FlagIndex)
            profileFlagImage.sprite = flagSprites[PlayerProgress.FlagIndex];
    }
    /// <summary>
    /// Updates the fuel display, optional countdown, and greys out the
    /// buy/ad buttons when the tank is already full.
    /// </summary>
    public void RefreshFuelUI()
    {
        PlayerProgress.RegenFuel();

        int fuel = PlayerProgress.Fuel;
        int max = PlayerProgress.MaxFuelGallons;
        bool isFull = fuel >= max;

        if (fuelText != null)
            fuelText.text = fuel + "/" + max;
        if (fuelSlider != null)          // ADD
            fuelSlider.value = fuel;
        if (fuelTimerText != null)
        {
            if (isFull)
            {
                fuelTimerText.gameObject.SetActive(false);
            }
            else
            {
                fuelTimerText.gameObject.SetActive(true);
                System.TimeSpan remaining = PlayerProgress.TimeUntilNextFuel();
                fuelTimerText.text = string.Format("{0:00}:{1:00}:{2:00}",
                    (int)remaining.TotalHours, remaining.Minutes, remaining.Seconds);
            }
        }

        if (buyFuelCashButton != null)
            buyFuelCashButton.interactable = !isFull;

        if (buyFuelDriftCoinButton != null)
            buyFuelDriftCoinButton.interactable = !isFull;

        if (watchAdForFuelButton != null)
            watchAdForFuelButton.interactable = !isFull;
    }

    /// <summary>
    /// Buys "amount" gallons with Cash. Wire a button's OnClick to this with
    /// a static int parameter (e.g. 1) set in the Inspector.
    /// </summary>
    public void BuyFuelWithCash(int amount)
    {
        if (!PlayerProgress.CanAddFuel(amount))
            return; // shouldn't happen if button is greyed correctly

        int totalPrice = fuelCashPrice * amount;

        if (PlayerProgress.SpendCash(totalPrice))
        {
            PlayerProgress.AddFuel(amount);
            RefreshUI();
        }
        else
        {
            // TODO: hook up "not enough cash" popup if desired.
        }
    }

    /// <summary>
    /// Watches a rewarded ad for fuelPerAd gallons - same pattern as
    /// WatchAdForDriftCoins / WatchAdForDriftCash.
    /// </summary>
    public void WatchAdForFuel()
    {
        if (!PlayerProgress.CanAddFuel(fuelPerAd))
            return;
        if (adsManager != null)
        {
            adsManager.ShowRewardedAdEnforced("ad_for_fuel_mainMenu", () =>
            {
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    PlayerProgress.AddFuel(fuelPerAd);
                    RefreshUI();
                });
            }, adLoadingPanel, adNotAvailablePanel, adLoadingCircle, 5f);
        }
       
    }
    /// <summary>
    /// Buys "amount" gallons with DriftCoin. Wire a button's OnClick to this
    /// with a static int parameter (e.g. 1) set in the Inspector.
    /// </summary>
    public void BuyFuelWithDriftCoin(int amount)
    {
        if (!PlayerProgress.CanAddFuel(amount))
            return;

        int totalPrice = fuelDriftCoinPrice * amount;

        if (PlayerProgress.SpendDriftCoin(totalPrice))
        {
            PlayerProgress.AddFuel(amount);
            RefreshUI();
        }
        else
        {
            // TODO: hook up "not enough DriftCoin" popup if desired.
        }
    }
    public void openFuelPanel()
    {
        if(adsManager != null) 
            adsManager.ShowMenuBottomBanner();
        buyButtonBlur.HideBlur();
        buyButtonBlur.blurImage = fuelBlurImage;
        buyButtonBlur.CaptureBlur();
        mainResourcesPanel.SetActive(true);
        buyFuelPanel.gameObject.SetActive(true);
        resourcesPanel.SetActive(false);
        UiPopupAnimations(buyFuelPanel, 0.5f);

    }

    // ════════════════════════════════════════════════════════════════════════
    // 5) FUEL BOOST PURCHASES (DriftCoin) - parameterized by minutes
    // ════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Buys a temporary unlimited-fuel window with DriftCoin. Wire two
    /// buttons to this: one passing 15, one passing 60.
    /// </summary>
    public void BuyFuelBoostWithDriftCoin(int minutes)
    {
        int price = GetFuelBoostPrice(minutes);

        if (price <= 0)
        {
            Debug.LogError("[MainMenu] No DriftCoin price configured for a " + minutes + "-minute fuel boost.");
            return;
        }

        if (PlayerProgress.SpendDriftCoin(price))
        {
            PlayerProgress.AddUnlimitedFuelTime(System.TimeSpan.FromMinutes(minutes));
            RefreshUI();
        }
        else
        {
            // TODO: hook up a "not enough DriftCoin" popup here if desired.
        }
    }

    int GetFuelBoostPrice(int minutes)
    {
        switch (minutes)
        {
            case 15: return fuelBoost15MinPrice;
            case 60: return fuelBoost60MinPrice;
            default: return -1;
        }
    }

    public void openShopPanel()
    {
        if (adsManager != null)
            adsManager.ShowMenuBottomBanner();
        buyButtonBlur.HideBlur();
        buyButtonBlur.blurImage = fuelBlurImage;
        buyButtonBlur.CaptureBlur();
        mainResourcesPanel.SetActive(true);
        buyFuelPanel.gameObject.SetActive(false);
        resourcesPanel.SetActive(true);
        UiPopupAnimations(resourcesPanel.GetComponent<RectTransform>(), 0.5f);
    }
    // ─────────────────────────────────────────────────────────────────────────
    // UI animations
    // ─────────────────────────────────────────────────────────────────────────
    bool isAnimating;
    void animationDone()
    {
        isAnimating = false;
    }
    void UiAnimations(RectTransform panel, int dx, int dy, float duration)
    {
        Vector2 dest = panel.position;
        panel.position = new Vector2(dest.x + dx, dest.y + dy);
        panel.DOMove(dest, duration, false).SetEase(Ease.InOutFlash);
       
    }

    void UiPopupAnimations(RectTransform panel, float duration)
    {
        isAnimating = true;
        Vector3 originalScale = panel.localScale;
        panel.localScale = Vector3.zero;
        panel.DOScale(originalScale, duration).SetEase(Ease.OutBounce);
        Invoke("animationDone", 1.5f);

    }

    public void popupAnimations(RectTransform obj) => UiPopupAnimations(obj, 0.5f);

    void SetActiveAndAnimate(RectTransform panel, int dx, int dy)
    {
        panel.gameObject.SetActive(true);
        UiAnimations(panel, dx, dy, 0.5f);
    }

    public void HomePanelAnim()
    {
        if(adsManager != null) 
            adsManager.HideAllBanners();
        homePanel.SetActive(true);
        SetActiveAndAnimate(homeLowerPanel, 0, -500);
      //  SetActiveAndAnimate(homeSettingsButton, 0, 500);
        SetActiveAndAnimate(cashBg, 0, 500);
        SetActiveAndAnimate(rentShopButton, 500, 0);
        StartPulse(rentShopButton, 0.5f);

    }

    public void garageUiAnim()
    {
        SetActiveAndAnimate(carSpecsCard.GetComponent<RectTransform>(), -500, 0);

      //  SetActiveAndAnimate(garageUiUpper, 0, 500);
        SetActiveAndAnimate(garageUiLower, 0, -500);
        SetActiveAndAnimate(cashBg, 0, 500);
        StopPulse(rentShopButton);
    }

    public void shopUiAnim()
    {

        StopPulse(rentShopButton);
        SetActiveAndAnimate(carSpecsCard.GetComponent<RectTransform>(), -500, 0);

      //  SetActiveAndAnimate(shopUiUpper, 0, 500);
        SetActiveAndAnimate(shopUiLower, 0, -500);
        SetActiveAndAnimate(cashBg, 0, 500);
    }

    public void settingsPanelAnim()
    {
        StopPulse(rentShopButton);
        if (adsManager != null)
            adsManager.ShowMenuBottomBanner();
        SetActiveAndAnimate(settingUpperPanel, 0, 500);
        foreach (var panel in settingsLayout)
            UiPopupAnimations(panel, 0.5f);
    }

    public void customizationAnimMain()
    {
        StopPulse(rentShopButton);

        SetActiveAndAnimate(customizatinoUpper, 0, 500);
        SetActiveAndAnimate(customizationButtons, -500, 0);
        OpenCustomizationPanel();
    }

    public void customizationAnim(RectTransform obj) => UiAnimations(obj, 0, -500, 0.5f);
    public void customizationAnimPopup(RectTransform obj) => UiPopupAnimations(obj, 0.5f);
    public void StartSpinner(RectTransform target)
    {
        target.DORotate(new Vector3(0f, 0f, -360f), 1f, RotateMode.FastBeyond360)
              .SetLoops(-1, LoopType.Restart)
              .SetEase(Ease.Linear);
    }

    public void StopSpinner(RectTransform target)
    {
        target.DOKill();
        target.localRotation = Quaternion.identity;
    }
    public void StartPulse(RectTransform target, float t)
    {
        target.DOScale(1.15f, t)
              .SetLoops(-1, LoopType.Yoyo)
              .SetEase(Ease.InOutSine);
    }

    public void StopPulse(RectTransform target)
    {
        target.DOKill();
        target.localScale = Vector3.one;
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Drag / camera
    // ─────────────────────────────────────────────────────────────────────────

    public void OnPanelDrag(BaseEventData data)
    {
        isDragging = true;
        PointerEventData ped = (PointerEventData)data;
        Vector2 delta = ped.delta;

        target.Rotate(Vector3.up, delta.x * rotationSpeed, Space.World);
        dampingDelta = delta;
        rotationVelocity = rotationSpeed;

        currentVerticalAngle -= delta.y * verticalSpeed;
        currentVerticalAngle = Mathf.Clamp(currentVerticalAngle, minVerticalAngle, maxVerticalAngle);
        target.localRotation = Quaternion.Euler(0f, target.localEulerAngles.y, currentVerticalAngle);
    }

    public void OnPanelPointerUp(BaseEventData data) => isDragging = false;

    // ─────────────────────────────────────────────────────────────────────────
    // Settings / audio
    // ─────────────────────────────────────────────────────────────────────────

    public void controlSettings(int controllerType)
    {
        PlayerPrefs.SetInt("controller", controllerType);
        switch (controllerType)
        {
            case 0: RCC.SetMobileController(RCC_Settings.MobileController.TouchScreen); break;
            case 1: RCC.SetMobileController(RCC_Settings.MobileController.SteeringWheel); break;
            case 2: RCC.SetMobileController(RCC_Settings.MobileController.Gyro); break;
        }
    }

    public void UpdateMusicVolume(float volume)
    {
        MusicAudioMixer.SetFloat("MusicVolume", volume);
        PlayerPrefs.SetFloat("musicVolume", volume);
    }

    public void UpdateSFXVolume(float volume)
    {
        rcc_audioMixer.SetFloat("RCCVolume", volume);
        PlayerPrefs.SetFloat("SFXvolume", volume);
    }

    public void UpdateUIVolume(float volume)
    {
        uiAudioMixer.SetFloat("UIVolume", volume);
        PlayerPrefs.SetFloat("uiVolume", volume);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Ads / rewards
    // ─────────────────────────────────────────────────────────────────────────


    public void WatchAdForDriftCoins()
    {
        if (adsManager != null)
        {
             adsManager.ShowRewardedAdEnforced("ad_for_DTC_mainMenu", () => {
                    MobileAdsEventExecutor.ExecuteInUpdate(() => {
                        PlayerProgress.AddDriftCoin(driftCoinsPerAd);
                        RefreshUI();
                    });
                },adLoadingPanel, adNotAvailablePanel, adLoadingCircle);
        }
       
    }
    public void WatchAdForCash()
    {
        if (adsManager != null)
        {
               adsManager.ShowRewardedAdEnforced("ad_for_cash_mainMenu", () => {
                    MobileAdsEventExecutor.ExecuteInUpdate(() => {
                        PlayerProgress.AddCash(cashPerAd);
                        RefreshUI();
                    });
                }, adLoadingPanel, adNotAvailablePanel, adLoadingCircle);
        }
     
    }





    // 2) Call once, e.g. in Start().

    void InitCustomizationShop()
    {
        foreach (PartButton pb in customizationPartButtons)
            pb.Init(this);

        if (buyButton != null)
            buyButton.GetComponent<Button>().onClick.AddListener(OnBuyButtonClicked);

        if (applyButton != null)
            applyButton.GetComponent<Button>().onClick.AddListener(OnApplyButtonClicked);

        if (customizationSaveButton != null)
            customizationSaveButton.onClick.AddListener(OnCustomizationSave);

        if (customizationBackButton != null)
            customizationBackButton.onClick.AddListener(OnCustomizationBack);

        // Hide shared buttons until a part is selected.
        if (buyButton != null) buyButton.SetActive(false);
        if (applyButton != null) applyButton.SetActive(false);
    }

    // 3) Call when the Customization Panel is OPENED.
    //    IMPORTANT: set RCC_Customizer.autoSave = FALSE on the car prefab.

    public void OpenCustomizationPanel()
    {
        if (currentVehicle == null || currentEntry == null)
            return;

        RCC_Customizer customizer = currentVehicle.GetComponent<RCC_Customizer>();

        if (customizer == null)
        {
            Debug.LogError("[MainMenu] Current vehicle has no RCC_Customizer component.");
            return;
        }

        customizationShop.SetTarget(customizer, currentEntry.carID);

        selectedPart = null;
        if (buyButton != null) buyButton.SetActive(false);
        if (applyButton != null) applyButton.SetActive(false);
    }

    // 4) Called by PartButton when its thumbnail is clicked.
    //    Previews the part AND updates the shared Buy/Apply button.

    public void OnPartButtonClicked(PartButton part)
    {
        selectedPart = part;

        // Preview (safe - autoSave is off, so this doesn't persist).
        switch (part.category)
        {
            case CustomizationShopController.PartCategory.Wheel:
                customizationShop.TryWheel(part.index);
                break;

            case CustomizationShopController.PartCategory.Spoiler:
                customizationShop.TrySpoiler(part.index);
                break;
        }

        RefreshSharedBuyApplyUI();
    }

    // 5) Updates the single shared Buy/Apply button + price text based on
    //    whichever part is currently selected.

    void RefreshSharedBuyApplyUI()
    {
        if (selectedPart == null)
        {
            if (buyButton != null) buyButton.SetActive(false);
            if (applyButton != null) applyButton.SetActive(false);
            return;
        }

        // index -1 (None/Stock) is always unlocked - no buy needed.
        bool unlocked = customizationShop.IsUnlocked(selectedPart.category, selectedPart.index);

        if (!unlocked)
        {
            if (buyButton != null) buyButton.SetActive(true);
            if (applyButton != null) applyButton.SetActive(false);
            if (selectedPart.currency == CustomizationShopController.CurrencyType.Cash)
            {
                customizationCashIcon.SetActive(true);
                customizationDTCIcon.SetActive(false);
            }
            if (selectedPart.currency == CustomizationShopController.CurrencyType.DriftCoin)
            {
                customizationCashIcon.SetActive(false);
                customizationDTCIcon.SetActive(true);
            }
            if (buyPriceText != null)
                buyPriceText.text = selectedPart.price.ToString();
        }
        else
        {
            if (buyButton != null) buyButton.SetActive(false);
            if (applyButton != null) applyButton.SetActive(true);
        }
    }

    public void OnBuyButtonClicked()
    {
        if (selectedPart == null)
            return;

        bool bought = customizationShop.TryBuy(
            selectedPart.category,
            selectedPart.index,
            selectedPart.price,
            selectedPart.currency
        );

        if (!bought)
        {
            // TODO: show "not enough currency" popup here if desired.
            return;
        }
        RefreshUI();
        RefreshSharedBuyApplyUI();
    }

    public void OnApplyButtonClicked()
    {
        if (selectedPart == null)
            return;

        switch (selectedPart.category)
        {
            case CustomizationShopController.PartCategory.Wheel:
                customizationShop.TryWheel(selectedPart.index);
                break;

            case CustomizationShopController.PartCategory.Spoiler:
                customizationShop.TrySpoiler(selectedPart.index);
                break;
        }
    }

    // 8) Save button - persists whatever has been "tried" so far.

    public void OnCustomizationSave()
    {
        customizationShop.SaveLoadout();
    }

    public void OnCustomizationBack()
    {
        customizationShop.CancelLoadout();
        selectedPart = null;
        if (buyButton != null) buyButton.SetActive(false);
        if (applyButton != null) applyButton.SetActive(false);
    }


    public void OpenPrivacyPolicy()
    {
        Application.OpenURL("https://sites.google.com/view/unbending-studios-privacy/home");
    }

    public void activateShop(bool shopActive) => inShop = shopActive;
}