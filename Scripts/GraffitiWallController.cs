using UnityEngine;

/// <summary>
/// GraffitiWallController
/// ─────────────────────────────────────────────────────────────
/// Attach to ANY GameObject that has a Renderer using
/// GraffitiArrowWall shader, or to a parent with multiple
/// wall renderers.
///
/// Optional: hook up CarController to boost effects when
/// the player activates nitrous / goes fast.
/// </summary>
[AddComponentMenu("RCC/Effects/Graffiti Wall Controller")]
public class GraffitiWallController : MonoBehaviour
{
    // ── Inspector ────────────────────────────────────────────────
    [Header("Wall Renderers")]
    [Tooltip("Leave empty to auto-find all Renderers in children.")]
    public Renderer[] wallRenderers;

    [Header("Base Animation Speeds")]
    [Range(0f, 5f)]  public float scrollSpeed  = 1.2f;
    [Range(0f, 10f)] public float pulseSpeed   = 3.0f;
    [Range(0f, 10f)] public float chaseSpeed   = 2.5f;

    [Header("Nitrous / Boost Reaction")]
    [Tooltip("Set this from your nitrous/boost system via SetBoost(true/false).")]
    public bool boostActive = false;

    [Range(1f, 5f)]  public float boostScrollMultiplier = 3.5f;
    [Range(1f, 3f)]  public float boostPulseMultiplier  = 2.0f;
    [Range(1f, 4f)]  public float boostChaseMultiplier  = 3.0f;
    [Range(0f, 1f)]  public float transitionSpeed       = 4.0f;  // lerp speed

    [Header("Emission Color")]
    public Color baseEmissionColor  = new Color(1f, 0.55f, 0.05f, 1f); // orange
    public Color boostEmissionColor = new Color(0f, 0.9f,  1f,   1f);  // cyan

    // ── Private ──────────────────────────────────────────────────
    // Cached shader property IDs (much faster than string lookup every frame)
    static readonly int ID_ScrollSpeed   = Shader.PropertyToID("_ScrollSpeed");
    static readonly int ID_PulseSpeed    = Shader.PropertyToID("_PulseSpeed");
    static readonly int ID_ChaseSpeed    = Shader.PropertyToID("_ChaseSpeed");
    static readonly int ID_EmissionColor = Shader.PropertyToID("_EmissionColor");

    // We use a MaterialPropertyBlock so ALL instances share one material
    // but can have per-renderer overrides — zero extra draw calls.
    MaterialPropertyBlock _mpb;

    float _currentScroll;
    float _currentPulse;
    float _currentChase;
    Color _currentEmission;

    // ── Unity ─────────────────────────────────────────────────────
    void Awake()
    {
        _mpb = new MaterialPropertyBlock();

        // Auto-collect renderers if not set in inspector
        if (wallRenderers == null || wallRenderers.Length == 0)
            wallRenderers = GetComponentsInChildren<Renderer>(true);

        // Init current values
        _currentScroll    = scrollSpeed;
        _currentPulse     = pulseSpeed;
        _currentChase     = chaseSpeed;
        _currentEmission  = baseEmissionColor;
    }

    void Update()
    {
        // Target values depend on boost state
        float targetScroll   = boostActive ? scrollSpeed * boostScrollMultiplier : scrollSpeed;
        float targetPulse    = boostActive ? pulseSpeed  * boostPulseMultiplier  : pulseSpeed;
        float targetChase    = boostActive ? chaseSpeed  * boostChaseMultiplier  : chaseSpeed;
        Color targetEmission = boostActive ? boostEmissionColor : baseEmissionColor;

        // Smooth lerp toward targets
        float t = transitionSpeed * Time.deltaTime;
        _currentScroll   = Mathf.Lerp(_currentScroll,   targetScroll,   t);
        _currentPulse    = Mathf.Lerp(_currentPulse,    targetPulse,    t);
        _currentChase    = Mathf.Lerp(_currentChase,    targetChase,    t);
        _currentEmission = Color.Lerp(_currentEmission, targetEmission, t);

        // Push to all wall renderers via property block (1 SetPropertyBlock per renderer)
        _mpb.SetFloat(ID_ScrollSpeed,   _currentScroll);
        _mpb.SetFloat(ID_PulseSpeed,    _currentPulse);
        _mpb.SetFloat(ID_ChaseSpeed,    _currentChase);
        _mpb.SetColor(ID_EmissionColor, _currentEmission);

        foreach (Renderer r in wallRenderers)
        {
            if (r != null)
                r.SetPropertyBlock(_mpb);
        }
    }

    // ── Public API — call from your NitrousSystem / BoostSystem ──

    /// <summary>Call this when player activates nitrous.</summary>
    public void SetBoost(bool active)
    {
        boostActive = active;
    }

    /// <summary>Drive scroll speed directly from car speed (0-1 normalized).</summary>
    public void SetSpeedFactor(float normalizedSpeed)
    {
        // normalizedSpeed: 0=stopped, 1=max speed
        float speedScroll = Mathf.Lerp(0.3f, scrollSpeed * boostScrollMultiplier, normalizedSpeed);
        _currentScroll = speedScroll;
    }

    // ── Editor helper — preview in edit mode ─────────────────────
#if UNITY_EDITOR
    void OnValidate()
    {
        if (!Application.isPlaying) return;
        boostActive = boostActive; // trigger Update next frame
    }
#endif
}
