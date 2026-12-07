using TMPro;
using UnityEngine;

/// <summary>
/// Attach to any TextMeshProUGUI to show a live rental countdown.
/// Set carID in Inspector or call SetCar() from code.
/// Hides the GameObject automatically when rental expires.
/// </summary>
public class RentalTimerDisplay : MonoBehaviour
{
    [Tooltip("The carID of the rented car to track.")]
    public string carID;
    public GameObject timerBg;
    TextMeshProUGUI _text;

    void Awake()
    {
        _text = GetComponent<TextMeshProUGUI>();
    }

    /// <summary>Call this from code to set which car to track.</summary>
    public void SetCar(string id)
    {
        carID = id;
        gameObject.SetActive(true);
        timerBg.SetActive(true);
    }

    void Update()
    {
        if (string.IsNullOrEmpty(carID)) return;

        long remaining = RentalManager.GetSecondsRemaining(carID);

        if (remaining <= 0)
        {
            gameObject.SetActive(false);
            timerBg.SetActive(false);

            return;
        }

        long h = remaining / 3600;
        long m = (remaining % 3600) / 60;
        long s = remaining % 60;

        _text.text = h > 0
            ? string.Format("{0:00}:{1:00}:{2:00}", h, m, s)
            : string.Format("{0:00}:{1:00}", m, s);
    }
}