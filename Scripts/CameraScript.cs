using UnityEngine;

public class CameraScript : MonoBehaviour
{
    public GameManager gameManager;
    public RCC_UI_Controller NosController;
    [Header("References")]
    public RCC_Camera rccCamera;

    [Header("Speed Settings")]
    public float maxSpeed = 300f;

    [Header("Distance Effect")]
    float baseDistance;
    public float maxDistance = 8f;
    public float distanceSmooth = 5f;

    [Header("Height Effect")]
    float baseHeight;
    public float maxHeight = 3f;

    [Header("FOV Effect")]
    float baseMaxFOV;
    public float speedMaxFOV = 80f;

    [Header("Boost FX")]
    public float boostFOV = 92f;

    public float boostEmissionMultiplier = 2f;
    public float boostParticleSpeedMultiplier = 1.5f;
    public float boostParticleSizeMultiplier = 1.3f;

    [Header("Camera Shake")]
    public float shakeAmount = 0.04f;
    public float shakeReturnSpeed = 18f;

    [Header("Wind Lines")]
    public ParticleSystem windLinesPS;

    public float minEmission = 0f;
    public float maxEmission = 120f;

    public float minParticleSpeed = 20f;
    public float maxParticleSpeed = 80f;

    public float minSize = 0.05f;
    public float maxSize = 0.15f;

    bool isBoosting;

    ParticleSystem.EmissionModule emissionModule;
    ParticleSystem.MainModule mainModule;

    Vector3 originalCamLocalPos;

    void Start()
    {
        if (!rccCamera)
            rccCamera = GetComponent<RCC_Camera>();

        // Cache camera values
        baseDistance = rccCamera.TPSDistance;
        baseHeight = rccCamera.TPSHeight;
        baseMaxFOV = rccCamera.TPSMaximumFOV;
        
        // Save original camera position
        originalCamLocalPos = rccCamera.transform.localPosition;
    }

    public void getParticleSystem()
    {
        RCC_Customizer customizer = gameManager.currentVehicle
           .GetComponent<RCC_Customizer>();
        windLinesPS =
            gameManager.currentVehicle
            .GetComponent<PlayerScript>()
            .windlineParticles;
        if(customizer.loadout.paint.a > 0)
             windLinesPS.startColor = customizer.loadout.paint;
        if (windLinesPS == null)
            return;

        windLinesPS.gameObject.SetActive(true);

        // Cache particle modules
        emissionModule = windLinesPS.emission;
        mainModule = windLinesPS.main;
    }

    public void nosButton(bool isPressed)
    {
        isBoosting = isPressed;
    }

    void Update()
    {
        

        if (!gameManager.currentVehicle)
            return;

        if (windLinesPS == null)
            return;

        float speed =
            gameManager.currentVehicle
            .GetComponent<RCC_CarControllerV4>()
            .speed;

        float t = Mathf.InverseLerp(0f, maxSpeed, speed);

        // =====================================
        // CAMERA DISTANCE
        // =====================================

        float targetDistance =
            Mathf.Lerp(baseDistance, maxDistance, t);

        rccCamera.TPSDistance = Mathf.Lerp(
            rccCamera.TPSDistance,
            targetDistance,
            Time.deltaTime * distanceSmooth
        );

        // =====================================
        // CAMERA HEIGHT
        // =====================================

        rccCamera.TPSHeight =
            Mathf.Lerp(
                baseHeight,
                maxHeight,
                t
            );

        // =====================================
        // WIND LINE VALUES
        // =====================================

        float emissionRate =
            Mathf.Lerp(
                minEmission,
                maxEmission,
                t
            );

        float particleSpeed =
            Mathf.Lerp(
                minParticleSpeed,
                maxParticleSpeed,
                t
            );

        float particleSize =
            Mathf.Lerp(
                minSize,
                maxSize,
                t
            );

        // =====================================
        // FOV
        // =====================================

        float targetFOV =
            Mathf.Lerp(
                baseMaxFOV,
                speedMaxFOV,
                t
            );

        // =====================================
        // BOOST EFFECTS
        // =====================================

        if (NosController.pressing)
        {
            emissionRate *= boostEmissionMultiplier;

            particleSpeed *= boostParticleSpeedMultiplier;

            particleSize *= boostParticleSizeMultiplier;

            // Bigger FOV during boost
            targetFOV = boostFOV;

            // Camera shake
            Vector3 shakeOffset =
                Random.insideUnitSphere * shakeAmount;

            rccCamera.transform.localPosition =
                originalCamLocalPos + shakeOffset;
        }
        else
        {
            // Smoothly reset camera position
            rccCamera.transform.localPosition =
                Vector3.Lerp(
                    rccCamera.transform.localPosition,
                    originalCamLocalPos,
                    Time.deltaTime * shakeReturnSpeed
                );
        }

        // =====================================
        // APPLY FOV
        // =====================================

        rccCamera.TPSMaximumFOV =
            Mathf.Lerp(
                rccCamera.TPSMaximumFOV,
                targetFOV,
                Time.deltaTime * 5f
            );

        // =====================================
        // APPLY PARTICLES
        // =====================================

        emissionModule.rateOverTime = emissionRate;

        mainModule.startSpeed = particleSpeed;

       mainModule.startSize = particleSize;
    }
}