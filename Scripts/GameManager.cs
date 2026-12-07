using DG.Tweening;
using Dreamteck.Splines;
using Firebase.Analytics;
using Gley.TrafficSystem;
using GoogleMobileAds.Common;
using MPUIKIT;
using MTAssets.EasyMinimapSystem;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    // ── Scene setup ──────────────────────────────────────────────────────────
    public GameObject city;
    public Transform cityTrasform;
    public Transform[] spawnPoint;
    public RaceCollider[] raceColliders;
    public TrafficComponent trafficComponent;
    public GameObject currentVehicle;
    public GameObject respawnButton;
    public CameraScript cameraScript;
    public PlayerScript playerScript;
    RCC_CarControllerV4 car;
    Rigidbody rb;

    public bool raceStarted = false;
    public Camera mainCamera;
    public RCC_Camera rcc_cam;
    int raceTimer = 3;
    public List<GameObject> aiCars = new List<GameObject>();
    RaceCollider currentRaceCollider;
    public RaceLevelData ld;
    public bool isfinishing;
    public int result;
    [Header("UI Objects")]
    public TextMeshProUGUI kmhSpeed;
    public CanvasGroup loadingPanel;
    public GameObject adLoadingPanel;
    public GameObject adNotLoaded;
    public RectTransform[] countdownImages;
    public GameObject wrongWay;
    public Canvas mainCanvas;
    public GameObject finishPanel;
    public GameObject youWOn;
    public GameObject youLose;
    public GameObject statsPanel;
    public GameObject pauseDuringRace;
    public GameObject pausePanel;
    public GameObject mobileControls;
    public RectTransform racePanel;
    public RectTransform[] PauseUiPopupObjs;
    public RectTransform[] finishRightToLeftPanels;
    public RectTransform[] finishUpDownPanels;
    public RectTransform[] finishLeftPanels;
    public RectTransform[] finishOtherUi;
    public GameObject resetButton;
    public TextMeshProUGUI finishTime, bestTimeText;
    public TextMeshProUGUI raceNumber, raceDificulty;
    public PauseBlur finishBlur;
    public PauseBlur pauseBlur;
    public GameObject pauseButton;
    public RectTransform loadingCircle;
    public RectTransform adLoadingCircle;
    [Header("NOS UI")]                          // NOS
    public Slider nosBar;                       // NOS
    public Button nitroButton;                  // NOS

    [Header("Audio")]
    public AudioMixer musicAudioMixer, sfxAudioMixer;
    public Slider musicSlider, sfxSlider;
    [SerializeField] AudioSource sfxSource;
    [SerializeField] AudioClip countdownClip;

    [Header("Minimap")]
    public MinimapRenderer minimap;
    public MinimapRenderer fullScreenMap;
    public MinimapCamera fullMapCamera;
    public MinimapRoutes minimapRoutes;
    public MinimapRoutes routes;
    Transform selectedMapItem;

    [Header("Race Rewards")]
    public TextMeshProUGUI cashText;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI xpText;
    public TextMeshProUGUI trophyText;
    public GameObject doubleCoinsButton;
    [Tooltip("Panel shown when player tries to restart but rental has expired.")]
    public GameObject rentalExpiredPanel;

    public AdManager adsManager;
    float raceElapsedTime = 0f;


    [Header("Fuel System")]
    [Tooltip("Vertical slider/tank UI showing car.fuelTank / car.fuelTankCapacity.")]
    public Slider fuelSlider;

    [Tooltip("Small button that appears when fuel is low. Tapping it tops up the tank using 1 gallon.")]
    public GameObject refillButtonHUD;
    public GameObject refillButtonWithAd;
    public GameObject lowFuelWarning;
    public GameObject fuelPointer;
    [Tooltip("Pause panel shown when fuelTank hits 0. Contains: Refill button, Back to Home button.")]
    public GameObject outOfFuelPanel;
    public GameObject pauseMenus;
    [Tooltip("Sub-panel shown when Refill is pressed but PlayerProgress.Fuel == 0. Contains: Watch Ad button, Buy with DriftCoin button, Close button.")]
    public GameObject getFuelPanel;
    public GameObject notEnoughDTC;
    public GameObject tankFull;

    [Tooltip("Race-start warning panel shown if fuel < raceFuelWarningThreshold. Contains: Refill button, Start Anyway button.")]
    public GameObject lowFuelWarningPanel;

    [Tooltip("Shows PlayerProgress.Fuel (e.g. '2/5'). Used on outOfFuelPanel / getFuelPanel / lowFuelWarningPanel.")]
    public TextMeshProUGUI gallonsText;

    [Tooltip("Shows the DriftCoin price for buying 1 gallon. Used on getFuelPanel.")]
    public TextMeshProUGUI buyGallonPriceText;

    [Tooltip("Blur effect for the out-of-fuel pause panel. Can reuse pauseBlur if you only have one blur object in the scene.")]
    public PauseBlur fuelBlur;

    [Header("Fuel Settings")]
    [Tooltip("HUD refill button appears when fuelTank/fuelTankCapacity drops below this (0-1).")]
    public float lowFuelThreshold = 0.15f;

    [Tooltip("Race-start warning triggers when fuelTank/fuelTankCapacity is below this (0-1).")]
    public float raceFuelWarningThreshold = 0.5f;

    [Tooltip("DriftCoin cost to buy 1 fuel gallon.")]
    public int gallonDriftCoinPrice = 50;

    // Runtime state
    bool isOutOfFuel;

    // NOS: private state
    private bool nitroActive = false;           // NOS

    [Header("Drift zone")]
    public RectTransform driftPanel;
    public GameObject gleyTrafficHolder;
    public GameObject driftPausePanel;
    public GameObject driftLapsPanel; // contains 1/2/3 lap buttons + a Start button
    int selectedDriftLaps = 1;
    // ─────────────────────────────────────────────────────────────────────────
    // Unity lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    void Start()
    {
        adsManager = AdManager.Instance;
        adsManager.ShowLoadingScreenBanner();
        loadingPanel.gameObject.SetActive(true);

        StartSpinner(loadingCircle);
        setVolumes();
        
        StartCoroutine(InstantiateCity());
    }

    void Update()
    {
        bool unlimitedActive = PlayerProgress.IsUnlimitedFuelActive;
        if (raceStarted)
            raceElapsedTime += Time.deltaTime;
        if (currentVehicle != null && car != null)
        {
            int speed = (int)car.speed;
            kmhSpeed.text = speed.ToString("0");
            UpdateNOS();

            if (car.useFuelConsumption == unlimitedActive)
                car.useFuelConsumption = !unlimitedActive;

            if (!unlimitedActive)
            {
                UpdateFuelUI();
                //CheckFuelEmpty();
            }

            // Continuously save last position while on navmesh
            if (UnityEngine.AI.NavMesh.SamplePosition(currentVehicle.transform.position, out UnityEngine.AI.NavMeshHit hit, navMeshCheckRadius, UnityEngine.AI.NavMesh.AllAreas))
            {
                lastValidNavPos = currentVehicle.transform.position;
                lastValidNavRot = currentVehicle.transform.rotation;
            }
        }



        showResetButton();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // NOS Methods
    // ─────────────────────────────────────────────────────────────────────────

    void SetupNOS()                             // NOS
    {                                           // NOS
        if (car == null) return;                // NOS
        car.useNOS = true;

        car.NoS = 100f;                         // NOS
        UpdateNOS();                            // NOS
    }                                           // NOS

    void UpdateNOS()                            // NOS
    {                                           // NOS
        if (nosBar != null)                     // NOS
            nosBar.value = car.NoS / 100f;      // NOS
        if (nosBar.value <= 0.05f)
            nitroButton.interactable = false;
        if (nosBar.value >= 0.9f)
            nitroButton.interactable = true;

    }
   
    // ─────────────────────────────────────────────────────────────────────────
    // Initialisation
    // ─────────────────────────────────────────────────────────────────────────

    IEnumerator InstantiateCity()
    {
       
        //Instantiate(city, cityTrasform.position, cityTrasform.rotation);
        //yield return null;
        city.SetActive(true);
        SetupNOS();
        // NOS
        int mod = PlayerPrefs.GetInt("GameMod");
        if (mod == 0) // open world
        {
            InstantiateVehicle(spawnPoint[0]);
            RCC.SetBehavior(3);
            adsManager.HideAllBanners();
            yield return new WaitForSeconds(2f);
            loadingPanel.DOFade(0, 1.5f);
            yield return new WaitForSeconds(2f);
            loadingPanel.gameObject.SetActive(false);
        }
        else if (mod == 1) // quick races
        {
            RCC.SetBehavior(3);

            int raceNumber = PlayerPrefs.GetInt("CurrentRaceNumber");
            currentRaceCollider = raceColliders[raceNumber - 1];
            currentRaceCollider.GetComponent<Collider>().enabled = false;
            InstantiateVehicle(currentRaceCollider.playerSpawnPoint);

            SetArea(currentRaceCollider.transform);
            yield return new WaitForEndOfFrame();
            StartCoroutine(starRace("race", raceNumber));

        }
        else if (mod == 2) // drift zone
        {
            adsManager.ShowLoadingScreenBanner();
            StartCoroutine(loadDriftZoneFromMainMenu());
        }

    }
    IEnumerator loadDriftZoneFromMainMenu()
    {
        pauseButton.SetActive(false);
        AsyncOperation op = new AsyncOperation();
        op = SceneManager.LoadSceneAsync("DriftZone", LoadSceneMode.Additive);

        yield return new WaitUntil(() => op.isDone);
        DriftManager driftManager = FindAnyObjectByType<DriftManager>();
        InstantiateVehicle(driftManager.firstSpawnPoint);
        RCC.SetBehavior(2);
        currentVehicle.GetComponent<VehicleProgress>().driftTrack = driftManager;
        city.SetActive(false);
        yield return new WaitUntil(() => car.isGrounded);
        currentVehicle.GetComponent<Rigidbody>().isKinematic = true;
       
        
        driftLapsPanel.SetActive(true);
        yield return new WaitForSeconds(5f);
        adsManager.HideAllBanners();
        yield return new WaitForEndOfFrame();
        StopSpinner(loadingCircle);
        loadingPanel.DOFade(0, 1.5f);
        loadingPanel.gameObject.SetActive(false);
    }
    public RentalTimerDisplay rentTimer;
    void InstantiateVehicle(Transform spawnPoint)
    {
        if (!GameSession.IsLoaded || GameSession.SelectedCarPrefab == null)
        {
            Debug.LogError("[GameManager] GameSession has no car loaded. " +
                           "Make sure the player selected a car in the main menu.");
            return;
        }

        currentVehicle = Instantiate(
            GameSession.SelectedCarPrefab,
            spawnPoint.position,
            spawnPoint.rotation
        );
        if (RentalManager.IsRentalActive(GameSession.SelectedCarEntry.carID))
            rentTimer.SetCar(GameSession.SelectedCarEntry.carID);
        currentVehicle.GetComponent<VehicleProgress>().gm = this;
        car = currentVehicle.GetComponent<RCC_CarControllerV4>();
        rb = currentVehicle.GetComponent<Rigidbody>();
        playerScript = currentVehicle.GetComponent<PlayerScript>();
        playerScript.gm = this;
        int mod = PlayerPrefs.GetInt("GameMod");
        if (mod != 2)
        {

            trafficComponent.gameObject.SetActive(true);
            trafficComponent.player = currentVehicle.transform;
        }
        minimap.gameObject.SetActive(true);
        minimap.minimapCameraToShow = playerScript.minimapCamera;
        minimapRoutes.startingPoint = playerScript.minimapCamera.transform;
        cameraScript.getParticleSystem();
        playerScript.exhaustSystem.SetActive(true);

        //fuel system 
        car.useFuelConsumption = !PlayerProgress.IsUnlimitedFuelActive;
        car.fuelTank = Mathf.Clamp(
            PlayerPrefs.GetFloat("RemainingFuel", car.fuelTankCapacity),
            0f, car.fuelTankCapacity);
        UpdateFuelUI();
        StartPulse(lowFuelWarning.GetComponent<RectTransform>(), 0.2f);
        StartPulse(outOfFuelPanel.GetComponent<RectTransform>(), 0.2f);
        StartPulse(fuelPointer.GetComponent<RectTransform>(), 0.5f);

    }

    // ─────────────────────────────────────────────────────────────────────────
    // Audio / settings
    // ─────────────────────────────────────────────────────────────────────────

    void setVolumes()
    {
        float musicVolume = PlayerPrefs.GetFloat("musicVolume");
        musicAudioMixer.SetFloat("MusicVolume", musicVolume);
        musicSlider.value = musicVolume;

        float sfxVolume = PlayerPrefs.GetFloat("SFXvolume");
        sfxAudioMixer.SetFloat("RCCVolume", sfxVolume);
        sfxSlider.value = sfxVolume;


    }

    public void controlSettings(int controllerType)
    {
        switch (controllerType)
        {
            case 0: RCC.SetMobileController(RCC_Settings.MobileController.TouchScreen); break;
            case 1: RCC.SetMobileController(RCC_Settings.MobileController.SteeringWheel); break;
            case 2: RCC.SetMobileController(RCC_Settings.MobileController.Gyro); break;
        }
    }

    public void UpdateMusicVolume(float volume)
    {
        musicAudioMixer.SetFloat("MusicVolume", volume);
        PlayerPrefs.SetFloat("musicVolume", volume);
    }

    public void UpdateSFXVolume(float volume)
    {
        sfxAudioMixer.SetFloat("RCCVolume", volume);
        PlayerPrefs.SetFloat("SFXvolume", volume);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // UI animations
    // ─────────────────────────────────────────────────────────────────────────
    bool isAnimating;
    public void StartSpinner(RectTransform target) { if (target != null) target.DORotate(new Vector3(0f, 0f, -360f), 1f, RotateMode.FastBeyond360).SetLoops(-1, LoopType.Restart).SetEase(Ease.Linear); }
    public void StopSpinner(RectTransform target) { if (target != null) { target.DOKill(); target.localRotation = Quaternion.identity; } }
    void animationDone()
    {
        isAnimating = false;
    }
    Tween UiAnimations(RectTransform uiPanel, int x, int y, float t)
    {
        uiPanel.gameObject.SetActive(true);
        
        Vector2 targetPos = uiPanel.position;
        uiPanel.position = new Vector2(targetPos.x + x, targetPos.y + y);
        
        return uiPanel.DOMove(targetPos, t).SetEase(Ease.InOutFlash).SetUpdate(true);

        
            

    }

    Tween UiPopupAnimations(RectTransform uiPanel, float t)
    {
        uiPanel.gameObject.SetActive(true);
        
        Vector3 targetScale = uiPanel.localScale;
        uiPanel.localScale = Vector3.zero;
        Debug.Log("UI animating");
        return uiPanel.DOScale(targetScale, t).SetEase(Ease.OutBounce).SetUpdate(true);
       
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Minimap
    // ─────────────────────────────────────────────────────────────────────────

    public void openFullMap()
    {
        Vector3 playerPos = currentVehicle.transform.position;

        fullMapCamera.transform.position = new Vector3(
            playerPos.x,
            fullMapCamera.transform.position.y, // keep its height/zoom level
            playerPos.z
        );

        fullScreenMap.gameObject.SetActive(true);
    }

    public void OnDragInMinimapRendererArea(Vector3 onStartThisDragWorldPos, Vector3 onDraggingWorldPos)
    {
        Vector3 delta = (onDraggingWorldPos - onStartThisDragWorldPos) * -1f;
        fullMapCamera.transform.position += delta * 10f * Time.deltaTime;
    }

    int clicksToCreateMarkInMinimap;
    Vector3 lastWorldPosClickInMinimap;

    public void OnClickInMinimapRendererArea(Vector3 clickWorldPos, MinimapItem clickedMinimapItem)
    {
        clicksToCreateMarkInMinimap++;
        lastWorldPosClickInMinimap = clickWorldPos;
        if (clickedMinimapItem != null) selectItemFromMap(clickedMinimapItem);
    }

    MinimapItem selectedItem;

    public void selectItemFromMap(MinimapItem item)
    {
        if (item == selectedItem)
        {
            deselectMinmapItem();
            selectedItem = null;
        }
        else
        {
            routes.destinationPoint = item.transform;
            routes.gameObject.SetActive(true);
            selectedItem = item;
        }
    }

    public void deselectMinmapItem()
    {
        if (routes.destinationPoint != null)
        {
            routes.destinationPoint = null;
            routes.gameObject.SetActive(false);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Race flow
    // ─────────────────────────────────────────────────────────────────────────


    public void showDriftOption(RaceCollider collider)
    {

        collider.billBoard.SetActive(false);
        driftPanel.gameObject.SetActive(true);
        driftPanel.GetComponent<CanvasGroup>().DOFade(1f, 0.5f);
        UiAnimations(driftPanel, 0, 500, .5f);
        currentRaceCollider = collider;
    }
    public void hideDriftOption(RaceCollider collider)
    {
        collider.billBoard.SetActive(true);
        collider.billBoard.GetComponent<RaceMarkerBillboard>().animateBanner();
        driftPanel.GetComponent<CanvasGroup>().DOFade(0, 0.5f);
        StartCoroutine(DeactivateAfter(driftPanel.gameObject, 0.5f));
    }
    public void showRaceOptions(RaceCollider collider)
    {

        collider.billBoard.SetActive(false);
        racePanel.gameObject.SetActive(true);
        racePanel.GetComponent<CanvasGroup>().DOFade(1f, 0.5f);
        UiAnimations(racePanel, 0, 500, .5f);
        currentRaceCollider = collider;
        raceNumber.text = "race Numeber: " + currentRaceCollider.sceneNumber.ToString();
        raceDificulty.text = currentRaceCollider.difficulty;
        string key = currentRaceCollider.raceType + currentRaceCollider.sceneNumber + "_bestTime";
        float savedBest = PlayerPrefs.GetFloat(key, float.MaxValue);
        if (PlayerPrefs.HasKey(key))
            bestTimeText.text = FormatTime(PlayerPrefs.GetFloat(key));
        else
            bestTimeText.text = "--:--";
    }

    public void hideRaceOptions(RaceCollider collider)
    {
        collider.billBoard.SetActive(true);
        collider.billBoard.GetComponent<RaceMarkerBillboard>().animateBanner();
        racePanel.GetComponent<CanvasGroup>().DOFade(0, 0.5f);
        StartCoroutine(DeactivateAfter(racePanel.gameObject, 0.5f));
    }

    IEnumerator DeactivateAfter(GameObject obj, float t)
    {
        yield return new WaitForSeconds(t);
        obj.SetActive(false);
    }
    public void setDriftZone()
    {
        loadingPanel.gameObject.SetActive(true);
        loadingPanel.alpha = 1f;
        StartSpinner(loadingCircle);
        adsManager.ShowLoadingScreenBanner();
        StartCoroutine(loadDriftZone());
    }
    IEnumerator loadDriftZone()
    {
        pauseButton.SetActive(false);

        PlayerPrefs.SetInt("GameMod", 2);
        routes.destinationPoint = null;
        routes.gameObject.SetActive(false);
        gleyTrafficHolder.SetActive(false);
        AsyncOperation op = SceneManager.LoadSceneAsync("DriftZone", LoadSceneMode.Additive);
        yield return new WaitUntil(() => op.isDone);
        car.canControl = false;
        currentVehicle.GetComponent<Rigidbody>().isKinematic = true;
        yield return new WaitForEndOfFrame();
        RCC.SetBehavior(2);
        DriftManager DM = FindAnyObjectByType<DriftManager>();

        currentVehicle.transform.position = DM.firstSpawnPoint.position;
        currentVehicle.transform.rotation = DM.firstSpawnPoint.rotation;
        currentVehicle.GetComponent<VehicleProgress>().driftTrack = DM;

        yield return new WaitForSeconds(0.1f);
        city.SetActive(false);
        currentVehicle.GetComponent<Rigidbody>().isKinematic = false;
        yield return new WaitUntil(() => car.isGrounded);
        car.canControl = true;
        currentVehicle.GetComponent<Rigidbody>().isKinematic = true;
        // Car stays frozen/uncontrollable until the player picks laps and hits Start.
        yield return new WaitForSeconds(3f);
        loadingPanel.gameObject.SetActive(false);
        StopSpinner(loadingCircle);
        adsManager.HideAllBanners();
        driftLapsPanel.SetActive(true);
        //Time.timeScale = 0f;
    }
    public void SelectDriftLaps(int laps)
    {
        selectedDriftLaps = laps;
        // TODO: toggle button highlight visuals here if you want selected-state feedback
    }

    public void beginDriftRun()
    {
        pauseButton.SetActive(false);

        if (IsRentalExpired())
            return;
        driftLapsPanel.SetActive(false);
        DriftManager DM = FindAnyObjectByType<DriftManager>();
        DM.targetLaps = selectedDriftLaps;
        Time.timeScale = 1f;
        StartCoroutine(driftCountdown(DM));
    }
    IEnumerator driftCountdown(DriftManager DM)
    {
        RectTransform canvasRect = mainCanvas.GetComponent<RectTransform>();
        float offscreenX = -canvasRect.rect.width;

        int timer = 3;
        while (timer > 0)
        {
            Image img = countdownImages[timer].GetComponent<Image>();
            RectTransform rt = img.GetComponent<RectTransform>();

            img.gameObject.SetActive(true);
            img.DOKill(); rt.DOKill();
            rt.anchoredPosition = new Vector2(offscreenX, 0);

            Sequence seq = DOTween.Sequence();
            seq.Append(img.DOFade(1f, 0.15f));
            seq.Append(rt.DOAnchorPosX(0f, 0.3f).SetEase(Ease.OutCubic));
            seq.AppendCallback(() => PlayCountdownSfx(timer));
            seq.AppendInterval(0.12f);
            seq.Append(rt.DOAnchorPosX(canvasRect.rect.width, .5f).SetEase(Ease.InQuad));
            seq.Join(img.DOFade(0f, 0.8f));

            yield return new WaitForSeconds(0.8f);

            img.DOFade(0f, 0.25f);
            yield return new WaitForSeconds(0.2f);

            img.gameObject.SetActive(false);
            timer--;
        }

        Image goImg = countdownImages[0].GetComponent<Image>();
        RectTransform goRT = goImg.GetComponent<RectTransform>();

        goImg.gameObject.SetActive(true);
        goImg.DOKill(); goRT.DOKill();
        goRT.anchoredPosition = new Vector2(offscreenX, 0);

        Sequence goSeq = DOTween.Sequence();
        goSeq.Append(goImg.DOFade(1f, 0.1f));
        goSeq.Append(goRT.DOAnchorPosX(0f, 0.28f).SetEase(Ease.OutExpo));
        goSeq.AppendInterval(0.3f);
        goSeq.Append(goImg.DOFade(0f, 0.3f));

        // Release the car right as GO appears - same timing as the race countdown.
        currentVehicle.GetComponent<Rigidbody>().isKinematic = false;
        car.canControl = true;

        yield return new WaitForSeconds(0.75f);
        goImg.gameObject.SetActive(false);

        DM.StartSession(car);
        pauseButton.SetActive(true);

    }
    public void backToCity()
    {
        loadingPanel.alpha = 1;
        loadingPanel.gameObject.SetActive(true);
        StartSpinner(loadingCircle);
        if (PlayerProgress.NoAds)
        {
            Time.timeScale = 1;
            if (IsRentalExpired())
                return;
            StartCoroutine(unloadDriftZone());
        }
        else
            adsManager.ShowInterstitialAd("back_to_city_interstitial", () => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                Time.timeScale = 1;
                if (IsRentalExpired())
                    return;
                StartCoroutine(unloadDriftZone());
            }));
       
    }
    IEnumerator unloadDriftZone()
    {
        car.canControl = false;
        currentVehicle.GetComponent<Rigidbody>().isKinematic = true;
        
        Time.timeScale = 1f;
       
        yield return new WaitForEndOfFrame();
        adsManager.ShowLoadingScreenBanner();
        currentVehicle.GetComponent<VehicleProgress>().Reset();
       
        yield return new WaitForEndOfFrame();
        city.SetActive(true);
      
        currentVehicle.transform.position = spawnPoint[0].position;
        currentVehicle.transform.rotation = spawnPoint[0].rotation;
        yield return new WaitForSeconds(0.1f);
        currentVehicle.GetComponent<Rigidbody>().isKinematic = false;
        car.canControl = true;
        yield return new WaitForSeconds(2f);
        gleyTrafficHolder.SetActive(true);
        trafficComponent.gameObject.SetActive(true);
        trafficComponent.player = currentVehicle.transform;
        adsManager.HideAllBanners();
        loadingPanel.gameObject.SetActive(false);
        StopSpinner(loadingCircle);
        SceneManager.UnloadSceneAsync("DriftZone");
        PlayerPrefs.SetInt("GameMod", 0);
        RCC.SetBehavior(3);
    }
    Transform areaToRemoveTraffic;
    public void SetArea(Transform area) => areaToRemoveTraffic = area;

    public void removeTraffic()
    {
        API.ClearTrafficOnArea(areaToRemoveTraffic.position, currentRaceCollider.removeTrafficRadius);
        API.SetTrafficDensity(0);
    }

    void PlayCountdownSfx(int step)
    {
        sfxSource.pitch = 1f + 0.05f * step;
        sfxSource.PlayOneShot(countdownClip);
    }
    int currentRaceNumber;
    string currentRaceType;
    string currentLevel;
    public void setRaceScene()
    {
        if (IsRentalExpired())
            return;
        string type = currentRaceCollider.raceType;
        int number = currentRaceCollider.sceneNumber;
        StartCoroutine(starRace(type, number));
    }
    IEnumerator starRace(string type, int number)
    {
        loadingPanel.gameObject.SetActive(true);
        loadingPanel.alpha = 1f;
        StartSpinner(loadingCircle);
        adsManager.ShowLoadingScreenBanner();
        
        pauseButton.SetActive(false);
        currentRaceNumber = number;
        currentRaceType = type;

        result = 0;
        raceTimer = 3;
        removeTraffic();

        routes.destinationPoint = null;
        routes.gameObject.SetActive(false);

        currentVehicle.GetComponent<VehicleProgress>().Reset();
        respawnButton.SetActive(true);

        foreach (var r in raceColliders)
            r.gameObject.SetActive(false);



        // 1. LOG TO FIREBASE: Track the exact race track and mode the player is entering
        FirebaseAnalytics.LogEvent(FirebaseAnalytics.EventLevelStart, new Parameter[] {
        new Parameter(FirebaseAnalytics.ParameterLevelName, type + number), // e.g., "Circuit2" or "Drift1"
        new Parameter("race_type", type),                                   // e.g., "Circuit", "Drift"
        new Parameter("track_number", number)
        });

        SceneManager.LoadSceneAsync(type + number, LoadSceneMode.Additive);
        car.canControl = false;
        currentVehicle.GetComponent<Rigidbody>().isKinematic = true;
        yield return new WaitForEndOfFrame();

        currentVehicle.transform.position = currentRaceCollider.playerSpawnPoint.position;
        currentVehicle.transform.rotation = currentRaceCollider.playerSpawnPoint.rotation;
        yield return new WaitForSeconds(0.1f);
        StopCar(currentVehicle, true);

        yield return new WaitForEndOfFrame();
        currentVehicle.GetComponent<Rigidbody>().isKinematic = false;
        car.canControl = true;
    }

    public void StopCar(GameObject vehicle, bool stopped)
    {
        Rigidbody r = vehicle.GetComponent<Rigidbody>();
        r.constraints = stopped
            ? RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ
            : RigidbodyConstraints.None;
    }

    public void initiateCountDown() => StartCoroutine(raceCountdown());

    IEnumerator raceCountdown()
    {
        yield return new WaitForSeconds(5f);
        
        adsManager.HideAllBanners();
        loadingPanel.DOFade(0, 1.5f);
        yield return new WaitForSeconds(1.5f);
        loadingPanel.gameObject.SetActive(false);

        mainCamera.enabled = false;
        RectTransform canvasRect = mainCanvas.GetComponent<RectTransform>();
        float offscreenX = -canvasRect.rect.width;


        while (raceTimer > 0)
        {
            ld.raceCams[raceTimer - 1].SetActive(true);

            Image img = countdownImages[raceTimer].GetComponent<Image>();
            RectTransform rt = img.GetComponent<RectTransform>();

            img.gameObject.SetActive(true);
            img.DOKill(); rt.DOKill();
            rt.anchoredPosition = new Vector2(offscreenX, 0);

            Sequence seq = DOTween.Sequence();
            seq.Append(img.DOFade(1f, 0.15f));
            seq.Append(rt.DOAnchorPosX(0f, 0.3f).SetEase(Ease.OutCubic));
            seq.AppendCallback(() => PlayCountdownSfx(raceTimer));
            seq.AppendInterval(0.12f);
            seq.Append(rt.DOAnchorPosX(canvasRect.rect.width, .5f).SetEase(Ease.InQuad));
            seq.Join(img.DOFade(0f, 0.8f));

            yield return new WaitForSeconds(0.8f);

            img.DOFade(0f, 0.25f);
            yield return new WaitForSeconds(0.2f);

            img.gameObject.SetActive(false);
            ld.raceCams[raceTimer - 1].SetActive(false);
            raceTimer--;
        }

        mainCamera.enabled = true;

        Image goImg = countdownImages[0].GetComponent<Image>();
        RectTransform goRT = goImg.GetComponent<RectTransform>();

        goImg.gameObject.SetActive(true);
        goImg.DOKill(); goRT.DOKill();
        goRT.anchoredPosition = new Vector2(offscreenX, 0);

        Sequence goSeq = DOTween.Sequence();
        goSeq.Append(goImg.DOFade(1f, 0.1f));
        goSeq.Append(goRT.DOAnchorPosX(0f, 0.28f).SetEase(Ease.OutExpo));
        goSeq.AppendInterval(0.3f);
        goSeq.Append(goImg.DOFade(0f, 0.3f));

        foreach (GameObject vehicle in ld.instantiatedAICars)
            StopCar(vehicle, false);

        // currentVehicle.GetComponent<Rigidbody>().isKinematic = false;
        StopCar(currentVehicle, false);
        yield return new WaitForSeconds(0.75f);

        goImg.gameObject.SetActive(false);
        raceElapsedTime = 0;

        raceStarted = true;
        pauseButton.SetActive(true);
        API.SetTrafficDensity(currentRaceCollider.trafficCount);
        //  CreateArrows();
    }

    //void CreateArrows()
    //{
    //    float length = ld.spline.CalculateLength();
    //    for (float d = 0; d < length; d += ld.spacing)
    //    {
    //        double percent = ld.spline.Travel(0, d, Spline.Direction.Forward);
    //        SplineSample sample = new SplineSample();
    //        ld.spline.Evaluate(percent, ref sample);
    //        Instantiate(
    //            ld.arrowPrefab,
    //            sample.position + Vector3.up * ld.heightOffset,
    //            Quaternion.LookRotation(sample.forward),
    //            transform
    //        );
    //    }
    //}

    // ─────────────────────────────────────────────────────────────────────────
    // Finish / results
    // ─────────────────────────────────────────────────────────────────────────



    public void finishRaceNow() => StartCoroutine(finishingRace());

    IEnumerator finishingRace()
    {
        respawnButton.SetActive(false);

        if (result == 0)
        {
            isfinishing = true;
            mainCamera.enabled = false;
            ld.finishCamera.gameObject.SetActive(true);

            yield return new WaitForSeconds(0.25f);
            Time.timeScale = 0.2f;
            yield return new WaitForSeconds(0.2f);
            Time.timeScale = 1f;
            yield return new WaitForSeconds(0.25f);

            ld.finishCamera.gameObject.SetActive(false);
            mainCamera.enabled = true;

            PlayerProgress.AddCash(5000);
            PlayerProgress.AddXP(120);
            PlayerProgress.AddTrophy();
            PlayerPrefs.Save();

            cashText.text = "5000";
            levelText.text = PlayerProgress.Level.ToString();
            xpText.text = "120";
          //  doubleCoinsButton.SetActive(true);
            youWOn.SetActive(true);
        }
        else if (result > 0)
        {
            doubleCoinsButton.SetActive(false);
            PlayerProgress.AddCash(500);
            PlayerProgress.AddXP(50);
            PlayerPrefs.Save();

            cashText.text = "500";
            levelText.text = PlayerProgress.Level.ToString();
            xpText.text = "50";
            youLose.SetActive(true);
        }
        adsManager.ShowLoadingScreenBanner();
        finishBlur.CaptureBlur();
        finishPanel.SetActive(true);

        Sequence finishUISeq = DOTween.Sequence().SetUpdate(true);
        
        foreach (var panel in finishUpDownPanels) finishUISeq.Join(UiAnimations(panel, 0, 500, 0.5f));
        foreach (var obj in finishOtherUi) finishUISeq.Join(UiAnimations(obj,1000,0, 2f));
        foreach (var panel in finishRightToLeftPanels) finishUISeq.Join(UiAnimations(panel, 1000, 0, 0.7f));
        foreach (var panel in finishLeftPanels) finishUISeq.Join(UiAnimations(panel, -1000, 0, 0.7f));
        string key = currentRaceCollider.raceType + currentRaceCollider.sceneNumber + "_bestTime";
        float savedBest = PlayerPrefs.GetFloat(key, float.MaxValue);

        if (raceElapsedTime < savedBest)
        {
            PlayerPrefs.SetFloat(key, raceElapsedTime);
            PlayerPrefs.Save();
        }
       
       // adsManager.HideAllBanners();
        

        // Show it on finish panel
        finishTime.text = "Time: " + FormatTime(raceElapsedTime);
        finishUISeq.OnComplete(() => {
            Time.timeScale = 0f;
            foreach (var obj in finishOtherUi)
            {
                if (obj.GetComponent<Button>())
                {
                    obj.GetComponent<Button>().interactable = true;
                }
            }
            });

    }
    public TextMeshProUGUI driftScoreText, driftCashReward, driftCoinReward, driftPreviousBest;
    public GameObject driftWinPanel;
    
    public void finishDrift()
    {
        foreach (var obj in finishOtherUi)
        {
            if (obj.GetComponent<Button>())
            {
                obj.GetComponent <Button>().interactable = false;
            }
        }
        car.canControl = false;
        currentVehicle.GetComponent<Rigidbody>().isKinematic = true;
        
        adsManager.ShowLoadingScreenBanner();
        driftWinPanel.SetActive(true);
        finishBlur.CaptureBlur();
        finishPanel.SetActive(true);
        Sequence finishUISeq = DOTween.Sequence().SetUpdate(true);
        
        foreach (var panel in finishUpDownPanels) finishUISeq.Join(UiAnimations(panel, 0, 500, 0.5f));
        foreach (var obj in finishOtherUi) finishUISeq.Join(UiAnimations(obj,1000,0, 3f));
        foreach (var panel in finishRightToLeftPanels) finishUISeq.Join(UiAnimations(panel, 1000, 0, 0.5f));
        foreach (var panel in finishLeftPanels) finishUISeq.Join(UiAnimations(panel, -1000, 0, 0.5f));
        youLose.SetActive(false);
        youWOn.SetActive(false);
        statsPanel.SetActive(false);
        DriftManager DM = FindAnyObjectByType<DriftManager>();
        DM.EndSession();
        driftCashReward.text = DM.EndSession().cashAwarded.ToString();
        driftCoinReward.text = DM.EndSession().driftCoinsAwarded.ToString();
        driftScoreText.text = DM.EndSession().finalScore.ToString();
        driftPreviousBest.text = DM.EndSession().bestScore.ToString();
       
        PlayerProgress.AddXP(120);
        PlayerProgress.AddTrophy();
        currentVehicle.GetComponent<VehicleProgress>().Reset();
        finishUISeq.OnComplete(() => {
           // Time.timeScale = 0f;
            foreach (var obj in finishOtherUi)
            {
                if (obj.GetComponent<Button>())
                {
                    obj.GetComponent<Button>().interactable = true;
                }
            }
        });

    }
    public void restartDrift()
    {
        if (PlayerProgress.NoAds)initRestartDrift();
        else
            adsManager.ShowInterstitialAd("restart_drift_ad", () => MobileAdsEventExecutor.ExecuteInUpdate(() => StartCoroutine(initRestartDrift())));
        
    }
    IEnumerator initRestartDrift()
    {
        pauseButton.SetActive(false);
        loadingPanel.alpha = 1f;
        loadingPanel.gameObject.SetActive(true);
        StartSpinner(loadingCircle);
        adsManager.ShowLoadingScreenBanner();
        Time.timeScale = 1.0f;
        currentVehicle.GetComponent<VehicleProgress>().Reset();
        DriftManager DM = FindAnyObjectByType<DriftManager>();
        DM.EndSession();
        car.canControl = false;
        currentVehicle.GetComponent<Rigidbody>().isKinematic = true;
        yield return new WaitForEndOfFrame();
        currentVehicle.transform.position = DM.firstSpawnPoint.position;
        currentVehicle.transform.rotation = DM.firstSpawnPoint.rotation;
        currentVehicle.GetComponent<VehicleProgress>().driftTrack = DM;
        yield return new WaitForSeconds(0.1f);
        city.SetActive(false);
        currentVehicle.GetComponent<Rigidbody>().isKinematic = false;
        yield return new WaitUntil(() => car.isGrounded);
        car.canControl = true;
        currentVehicle.GetComponent<Rigidbody>().isKinematic = true;
        // Car stays frozen/uncontrollable until the player picks laps and hits Start.
        driftLapsPanel.SetActive(true);
        yield return new WaitForSeconds(2f);
        adsManager.HideAllBanners();
        yield return new WaitForEndOfFrame();
        loadingPanel.gameObject.SetActive(false);
        StopSpinner(loadingCircle);
    }

    string FormatTime(float seconds)
    {
        int m = (int)(seconds / 60);
        int s = (int)(seconds % 60);
        int ms = (int)((seconds * 100) % 100);
        return string.Format("{0:00}:{1:00}:{2:00}", m, s, ms);
    }
    public void doubleCoins()
    {
        FindAnyObjectByType<AdManager>().ShowRewardedAdEnforced("ad_for_double_cash_GameScene", () => {
            PlayerProgress.AddCash(5000);
            doubleCoinsButton.SetActive(false);
            PlayerPrefs.Save();
            cashText.text = "10000";
        }, adLoadingPanel, adNotLoaded, adLoadingCircle,10f);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Race management
    // ─────────────────────────────────────────────────────────────────────────

    public void unloadScene()
    {
        adsManager.HideAllBanners();
        if (IsRentalExpired())
            return;
        currentVehicle.GetComponent<VehicleProgress>().Reset();
        raceStarted = false;

        youLose.SetActive(false);
        youWOn.SetActive(false);
        finishPanel.SetActive(false);

        foreach (GameObject c in aiCars) { c.SetActive(false); Destroy(c); }
        aiCars.Clear();

        foreach (var arrow in GetComponentsInChildren<Transform>())
            if (arrow != gameObject.transform)
                Destroy(arrow.gameObject);

        SceneManager.UnloadSceneAsync(currentRaceCollider.raceType + currentRaceCollider.sceneNumber);

        foreach (var r in raceColliders) r.gameObject.SetActive(true);

        API.SetTrafficDensity(7);
        Time.timeScale = 1f;
    }

    public void leaveRaceWithAds()
    {
        if (!PlayerProgress.NoAds)
            adsManager.ShowInterstitialAd("leave_race_GameScene", () => MobileAdsEventExecutor.ExecuteInUpdate(() => unloadScene()));
        else
            unloadScene();
    }

    public void restartRace()
    {
        // If player is in a rented car, check rental is still active before allowing restart
        string selectedID = PlayerPrefs.GetString("SelectedVehicleID", "");
        if (!string.IsNullOrEmpty(selectedID) && RentalManager.IsRentalActive(selectedID) == false)
        {
            // Rental expired — block restart, inform player
            if (rentalExpiredPanel != null)
            {
                rentalExpiredPanel.SetActive(true);
                UiPopupAnimations(rentalExpiredPanel.GetComponent<RectTransform>(), 0.5f);
            }
            return;
        }

        int raceNumber = PlayerPrefs.GetInt("CurrentRaceNumber");
        string raceType = PlayerPrefs.GetString("CurrentRaceType");
        if (!PlayerProgress.NoAds)
            adsManager.ShowInterstitialAd("restart_race_GameScene", () => MobileAdsEventExecutor.ExecuteInUpdate(() => { unloadScene(); StartCoroutine(starRace(currentRaceType, currentRaceNumber)); }));
        else
        {
            unloadScene();
            StartCoroutine(starRace(currentRaceType, currentRaceNumber));
        }
    }

    public void backToMainMenu()
    {
        loadingPanel.gameObject.SetActive(true);
        loadingPanel.alpha = 1f;
        adsManager.ShowLoadingScreenBanner();
        // If rental expired during race, reset selected car to first owned car
        string selectedID = PlayerPrefs.GetString("SelectedVehicleID", "");
        if (!string.IsNullOrEmpty(selectedID) && !RentalManager.IsRentalActive(selectedID))
        {
            RentalManager.ClearRental(selectedID);
            // Fall back to car number 1 (starter car)
            PlayerPrefs.SetInt("SelectedVehicle", 1);
            PlayerPrefs.SetString("SelectedVehicleID", "");
            PlayerPrefs.Save();
        }

        SaveFuel();
        AsyncOperation op = SceneManager.LoadSceneAsync("MainMenu");
        op.allowSceneActivation = false;
        
       
        if (!PlayerProgress.NoAds)
        {

            adsManager.ShowInterstitialAd("back_to_home_GameScene", () => MobileAdsEventExecutor.ExecuteInUpdate(() => op.allowSceneActivation = true));
            

        }
        else
            op.allowSceneActivation = true;
    }

    void UpdateFuelUI()
    {
        if (car == null)
            return;

        float capacity = Mathf.Max(car.fuelTankCapacity, 0.01f);
        float ratio = car.fuelTank / capacity;

        if (fuelSlider != null)
            fuelSlider.value = ratio;

        // Hide HUD refill button once tank is empty - the out-of-fuel panel
        // takes over at that point.
        refillButtonHUD.SetActive(ratio < lowFuelThreshold && PlayerProgress.Fuel > 0);
        refillButtonWithAd.SetActive(ratio < lowFuelThreshold && PlayerProgress.Fuel <= 0);
        lowFuelWarning.SetActive(ratio < lowFuelThreshold && car.fuelTank > 0f);

        outOfFuelPanel.SetActive(car.fuelTank <= 0f);
        fuelPointer.SetActive(car.fuelTank <= 0f);
        if (gallonsText != null)
            gallonsText.text = PlayerProgress.Fuel.ToString();
        
      
       
    }
    void StartPulse(RectTransform target, float t)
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
    void RefreshFuelPanelUI()
    {
        notEnoughDTC.SetActive(false);

       

        if (buyGallonPriceText != null)
            buyGallonPriceText.text = gallonDriftCoinPrice.ToString();
    }

    // ── Out of fuel (forced pause) ──────────────────────────────────────────

    //void CheckFuelEmpty()
    //{
    //    if (isOutOfFuel)
    //        return;

    //    if (car.fuelTank <= 0f)
    //        TriggerOutOfFuel();
    //}

    //void TriggerOutOfFuel()
    //{
    //    isOutOfFuel = true;

    //    if (fuelBlur != null)
    //        fuelBlur.CaptureBlur();
    //    pauseMenus.SetActive(true);
    //    outOfFuelPanel.SetActive(true);

    //    Sequence seq = DOTween.Sequence().SetUpdate(true);
    //    seq.Join(UiPopupAnimations(outOfFuelPanel.GetComponent<RectTransform>(), 0.5f));
    //    seq.OnComplete(() => Time.timeScale = 0f);

    //    RefreshFuelPanelUI();
    //}

    void ResumeFromOutOfFuel()
    {
        isOutOfFuel = false;
        Time.timeScale = 1f;

        if (fuelBlur != null)
            fuelBlur.HideBlur();

        outOfFuelPanel.SetActive(false);
    }

    // ── Refill (used by HUD button, out-of-fuel panel, and race warning) ───

    /// <summary>
    /// Refills the tank using 1 gallon from PlayerProgress.Fuel.
    /// If no gallons are available, opens getFuelPanel instead.
    /// </summary>
    public void RefillTank()
    {
        if (PlayerProgress.SpendFuel(1))
        {
            car.fuelTank = car.fuelTankCapacity;
            UpdateFuelUI();

            if (getFuelPanel != null)
                getFuelPanel.SetActive(false);

            if (isOutOfFuel)
                ResumeFromOutOfFuel();
            car.StartEngine(true);
        }
        else
        {
            if (getFuelPanel != null)
            {
                RefreshFuelPanelUI();
                getFuelPanel.SetActive(true);
                Time.timeScale = 0f;
                Sequence seq = DOTween.Sequence().SetUpdate(true);
                seq.Join(UiPopupAnimations(getFuelPanel.GetComponent<RectTransform>(), 0.5f));
                seq.OnComplete(() => Time.timeScale = 0f);
            }
        }
    }

    public void CloseGetFuelPanel()
    {
        if (getFuelPanel != null)
            getFuelPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    // ── Acquiring gallons (getFuelPanel buttons) ────────────────────────────
    // Both auto-refill the tank immediately after granting the gallon.
    public void WatchAdForFuel()
    {
        adsManager.ShowRewardedAdEnforced("ad_for_fuel_GameScene", () => {
            MobileAdsEventExecutor.ExecuteInUpdate(() => {
                PlayerProgress.AddFuel(1);
                RefillTank();
                //CloseGetFuelPanel();
                //tankFull.SetActive(true);
            });
        }, adLoadingPanel, adNotLoaded, adLoadingCircle, 10f);
    }
    public void BuyFuelWithDriftCoin()
    {
        if (PlayerProgress.SpendDriftCoin(gallonDriftCoinPrice))
        {
            PlayerProgress.AddFuel(1);
            RefillTank();
            CloseGetFuelPanel();
        }
        else
        {
            notEnoughDTC.SetActive(true);
        }
    }

    // ── Persistence ──────────────────────────────────────────────────────────

    void SaveFuel()
    {
        if (car == null)
            return;

        PlayerPrefs.SetFloat("RemainingFuel", car.fuelTank);
        PlayerPrefs.Save();
    }

    void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
            SaveFuel();
    }

    void OnApplicationQuit()
    {
        SaveFuel();
    }

    // ── Back to home from out-of-fuel panel ─────────────────────────────────

    //public void BackToHomeFromOutOfFuel()
    //{
    //    Time.timeScale = 1f;
    //    backToMainMenu(); // already calls SaveFuel() per edit #4 above
    //}

    // ── Race-start fuel warning ─────────────────────────────────────────────

    public void AttemptStartRace()
    {
        //float capacity = Mathf.Max(car.fuelTankCapacity, 0.01f);
        //float ratio = car.fuelTank / capacity;

        //if (ratio < raceFuelWarningThreshold && lowFuelWarningPanel != null)
        //{
        //    RefreshFuelPanelUI();
        //    lowFuelWarningPanel.SetActive(true); Sequence seq = DOTween.Sequence().SetUpdate(true);
        //    seq.Join(UiPopupAnimations(lowFuelWarningPanel.GetComponent<RectTransform>(), 0.5f));
        //    seq.OnComplete(() => Time.timeScale = 0f);
        //    return;
        //}

        setRaceScene();
    }

    public void StartRaceAnyway()
    {
        Time.timeScale = 1f;
        if (lowFuelWarningPanel != null)
            lowFuelWarningPanel.SetActive(false);

        setRaceScene();
    }

    public void RefillFromWarning()
    {
        Time.timeScale = 1f;

        RefillTank();
        AttemptStartRace();
        // Close the warning panel either way - if gallons were available the
        // tank is now full, otherwise getFuelPanel has opened on top of it.
        if (lowFuelWarningPanel != null)
            lowFuelWarningPanel.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Pause
    // ─────────────────────────────────────────────────────────────────────────

    public void pauseGame()
    {
        if (PlayerPrefs.GetInt("GameMod") == 2)
        {
          

        }
        adsManager.ShowMenuBottomBanner();
        Sequence seq = DOTween.Sequence().SetUpdate(true);
        pauseBlur.CaptureBlur();
        if (PlayerPrefs.GetInt("GameMod") == 2)
        {
            FindAnyObjectByType<DriftManager>().scoreText.gameObject.SetActive(false);
            FindAnyObjectByType<DriftManager>().comboText.gameObject.SetActive(false);
            driftPausePanel.SetActive(true);
            seq.Join(UiAnimations(driftPausePanel.GetComponent<RectTransform>(), 500, 0, 0.5f));
           
        }
        else
        {
            if (raceStarted)
            {

                seq.Join(UiAnimations(pauseDuringRace.GetComponent<RectTransform>(), 500, 0, 0.5f));
            }
            else
            {
                seq.Join(UiAnimations(pausePanel.GetComponent<RectTransform>(), 500, 0, 0.5f));
            }

        }
      
       
       
        seq.Join(UiAnimations(musicSlider.GetComponent<RectTransform>(), 500, 0, 0.5f));
        seq.Join(UiAnimations(sfxSlider.GetComponent<RectTransform>(), 500, 0, 0.5f));
        //foreach (var obj in PauseUiPopupObjs)
        //    seq.Join(UiPopupAnimations(obj, 0.5f));

        seq.OnComplete(() => Time.timeScale = 0f);
    }

    public void resumeGame()
    {
        adsManager.HideAllBanners();
        Time.timeScale = 1f;
        pauseBlur.HideBlur();
        if (PlayerPrefs.GetInt("GameMod") == 2)
        {
            FindAnyObjectByType<DriftManager>().scoreText.gameObject.SetActive(true);
            FindAnyObjectByType<DriftManager>().comboText.gameObject.SetActive(true);

        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Out of bounds / reset
    // ─────────────────────────────────────────────────────────────────────────

    public void outOFCity()
    {
        if (resetting) return;
        StartCoroutine(OutOfCityRoutine());
    }

    IEnumerator OutOfCityRoutine()
    {
        resetting = true;

        Rigidbody rbv = currentVehicle.GetComponent<Rigidbody>();

        car.canControl = false;
        rbv.isKinematic = true;
        rbv.linearVelocity = Vector3.zero;
        rbv.angularVelocity = Vector3.zero;

        Vector3 targetPos;
        Quaternion targetRot;

        if (raceStarted)
        {
            int index = currentVehicle.GetComponent<VehicleProgress>().currentCheckpointIndex;
            targetPos = ld.checkPoints[index].transform.position;
            targetRot = ld.checkPoints[index].transform.rotation;
        }
        else
        {
            targetPos = lastValidNavPos != Vector3.zero ? lastValidNavPos : spawnPoint[0].position;
            targetRot = lastValidNavPos != Vector3.zero ? lastValidNavRot : spawnPoint[0].rotation;
        }

        currentVehicle.transform.position = targetPos + Vector3.up * 0.5f;
        currentVehicle.transform.rotation = Quaternion.Euler(0f, targetRot.eulerAngles.y, 0f);

        yield return new WaitForEndOfFrame();

        rbv.isKinematic = false;
        car.canControl = true;
        resetting = false;
    }

    public void reloadLastCheckPoint()
    {
        VehicleProgress vp = currentVehicle.GetComponent<VehicleProgress>();
        StartCoroutine(vp.respawnVehile());
    }

    [Header("Stuck / Reset System")]
    public float stuckSpeedThreshold = 1f;
    public float stuckTimeThreshold = 3f;
    public float navMeshCheckRadius = 1f; // small radius - just checking if currently ON navmesh

    Vector3 lastValidNavPos;
    Quaternion lastValidNavRot;

    float resetButtonTimer;
    bool resetting;

    void showResetButton()
    {
        if (currentVehicle == null) return;

        Transform t = currentVehicle.transform;
        Rigidbody rbv = currentVehicle.GetComponent<Rigidbody>();
        float dot = Vector3.Dot(t.up, Vector3.up);
        float speed = rbv.linearVelocity.magnitude;

        bool isFlipped = dot < 0.5f;
        bool isSlow = speed < stuckSpeedThreshold;

        if (isFlipped || isSlow)
        {
            resetButtonTimer += Time.deltaTime;

            // Flipped car can show button faster, stuck car waits the full threshold
            float threshold = isFlipped ? 1.2f : stuckTimeThreshold;

            if (resetButtonTimer > threshold)
                resetButton.SetActive(true);
        }
        else
        {
            resetButtonTimer = 0f;
            resetButton.SetActive(false);
        }
    }



    public void ResetCar()
    {
        if (resetting) return;
        StartCoroutine(ResetRoutine());
    }
    IEnumerator ResetRoutine()
    {
        resetting = true;

        Rigidbody rbv = currentVehicle.GetComponent<Rigidbody>();

        car.canControl = false;
        rbv.isKinematic = true;
        rbv.linearVelocity = Vector3.zero;
        rbv.angularVelocity = Vector3.zero;

        // Use last known valid on-road position
        Vector3 targetPos = lastValidNavPos != Vector3.zero ? lastValidNavPos : spawnPoint[0].position;
        Quaternion targetRot = lastValidNavPos != Vector3.zero ? lastValidNavRot : spawnPoint[0].rotation;

        currentVehicle.transform.position = targetPos + Vector3.up * 0.5f;
        currentVehicle.transform.rotation = Quaternion.Euler(0f, targetRot.eulerAngles.y, 0f);

        yield return new WaitForSeconds(0.1f);

        rbv.isKinematic = false;
        car.canControl = true;

        resetButton.SetActive(false);
        resetButtonTimer = 0f;
        resetting = false;
    }
    void stopTime()
    {
        Time.timeScale = 0f;
        adsManager.ShowMenuBottomBanner();
    }
    public bool IsRentalExpired()
    {

        string carID = PlayerPrefs.GetString("SelectedVehicleID", "");
        if (string.IsNullOrEmpty(carID)) return false;
        if (RentalManager.IsRentalActive(carID)) return false;
        if (GameSession.SelectedCarEntry.IsOwned) return false;

        // Rental has expired — show panel
        if (rentalExpiredPanel != null)
        {
            
            rentalExpiredPanel.SetActive(true);
            UiPopupAnimations(rentalExpiredPanel.GetComponent<RectTransform>(), 0.5f);
            Invoke("stopTime", 0.5f);
        }
        return true;
    }
}