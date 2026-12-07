using System;
using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class VehicleProgress : MonoBehaviour
{
    [HideInInspector] public int currentCheckpointIndex;
    [HideInInspector] public int lapCount;
    [HideInInspector] public float distanceToNextCheckpoint;
     float lastDistance;
     float currentDistance;
    public GameManager gm;
    float respawnTimer;
    [HideInInspector] public RaceCollider currentCollider;
    //public RCC_AIWaypointsContainer rcc_waypoints;
    //public GameObject[] checkPoints;
    public SpriteRenderer spriteRenderer;
    public float totalProgress; // used by PositionManager
    RaceLevelData ld;

    [Header("Drift Mode")]
    [Tooltip("Assigned by GameManager when entering the drift zone. Leave null for races.")]
    public DriftManager driftTrack;

    [Header("Wrong Way Detection")]
    public bool isPlayer;
    [HideInInspector]  public bool isWrongWay;

    
    float wrongWayTimer;
    public float wrongWayDelay = 0f;
    public float respawnDelay = 10f;

    /// <summary>Checkpoint set for whichever context is active - drift circuit if assigned, otherwise the race track.</summary>
    GameObject[] CheckPoints => driftTrack != null ? driftTrack.checkPoints : ld.checkPoints;

    /// <summary>How many laps this session needs to complete before it counts as "finished".</summary>
    int TargetLaps => driftTrack != null ? driftTrack.targetLaps : 1;

    /// <summary>Whether progress/wrong-way tracking should currently run - drift session state or race-started flag.</summary>
    bool SessionIsActive => driftTrack != null ? driftTrack.SessionActive : gm.raceStarted;

    private void Start()
    {
        if (!isPlayer)
        {
            ld = FindAnyObjectByType<RaceLevelData>();


        }
       

    }
    public void Reset()
    {
        totalProgress = 0;
        currentCheckpointIndex = 0;
        distanceToNextCheckpoint = 0;
        spriteRenderer.sprite = null;
        lapCount= 0;
        reachedEnd = false;

    }


    void CheckWrongWay()
    {
        if (!isPlayer)
            return;

         currentDistance = distanceToNextCheckpoint;

        if (currentDistance > lastDistance + 0.2f)
        {
            wrongWayTimer += Time.deltaTime;
            if (wrongWayTimer >= wrongWayDelay)
                isWrongWay = true;
           
        }
        else if (currentDistance < lastDistance + 0.2f)
        {
            wrongWayTimer = 0f;
            isWrongWay = false;
        }

        
    }
    
    public void SetPosition(int position)
    {

        int index = Mathf.Clamp(position - 1, 0, ld.positionSprites.Length - 1);
        spriteRenderer.sprite = ld.positionSprites[index];

    }
    void UpdateDistance()
    {
        GameObject[] checkPoints = CheckPoints;
        if (currentCheckpointIndex >= checkPoints.Length)
            return;
        
        distanceToNextCheckpoint =
            Vector3.Distance(transform.position, checkPoints[currentCheckpointIndex].transform.position);
        //CheckWrongWay();
    }

    void CalculateProgress()
    {
        totalProgress =
            (lapCount * CheckPoints.Length)
            + currentCheckpointIndex
            - (distanceToNextCheckpoint * 0.001f); // fine ordering
    }
    bool reachedEnd = false;
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("checkpoint"))
        {
            GameObject[] checkPoints = CheckPoints;
            Checkpoint checkpoint = other.GetComponent<Checkpoint>();
            int index = checkpoint.index;
        

            if (index >= checkPoints.Length)
            {
                //Debug.Log(currentCheckpointIndex);
                currentCheckpointIndex = 0;
                lapCount++;
                if (lapCount >= TargetLaps)
                    reachedEnd = true;
            }
            //currentCheckpointIndex++;
            else if (index < checkPoints.Length)
            {
                if (currentCheckpointIndex == index - 1)
                {
                    currentCheckpointIndex = index;

                    OnWaypointPassed();
                }
            }
            if (lapCount == TargetLaps - 1 && currentCheckpointIndex >= checkPoints.Length-2 && driftTrack != null)
            {
                DriftManager dm = FindAnyObjectByType<DriftManager>();
                dm.finishCollider.SetActive(true); 
            }

            // Race-only: auto-enables the finish line trigger on the last checkpoint.
            // Drift circuits handle their own finish collider separately, so skip this.
            if (driftTrack == null && index == checkPoints.Length - 1)
            {
                checkPoints[checkPoints.Length - 1].GetComponent<FinishLine>().enabled = true;
            }
            //if (currentCheckpointIndex >= index)
            //    isWrongWay = true;
           


        }
    }
    public void OnWaypointPassed()
    {

        wrongWayTimer = 0f;
        isWrongWay = false;
        lastDistance = Mathf.Infinity;
        
       
    }
    private void LateUpdate()
    {
        if (Camera.main != null)
            spriteRenderer.transform.forward = Camera.main.transform.forward;

        lastDistance = currentDistance;
    }
    //public bool reachedEnd;
   
    public IEnumerator respawnVehile() 
    {
        GetComponent<RCC_CarControllerV4>().canControl = false;
        GetComponent<Rigidbody>().isKinematic = true;
        if (currentCheckpointIndex > 0)
        {
            Transform respawnPosition = CheckPoints[currentCheckpointIndex - 1].GetComponent<Checkpoint>().respawnPoint;

            transform.position = respawnPosition.position;
            transform.rotation = respawnPosition.rotation;

        }
        if (currentCheckpointIndex <= 0)
        {

            transform.position = currentCollider.playerSpawnPoint.position;
            transform.rotation = currentCollider.playerSpawnPoint.rotation;
            //transform.position = ld.checkPoints[0].transform.position;
            //transform.rotation = ld.checkPoints[0].transform.rotation;
        }

        yield return new WaitForSeconds(0.25f);
        respawnTimer = 0;
        GetComponent<RCC_CarControllerV4>().canControl = true;
        GetComponent<Rigidbody>().isKinematic = false;
        
    }
    void Update()
    {

        //Debug.Log(isWrongWay);
        if (isPlayer)
        {
            Debug.Log("SessionIsActive " + SessionIsActive);

            if (ld == null && driftTrack == null)
                ld = gm.ld;

            if (reachedEnd)
            {
                spriteRenderer.sprite = null;
            }
            if (SessionIsActive && !reachedEnd)
            {
                UpdateDistance();
                CalculateProgress();
                CheckWrongWay();
                if (isWrongWay)
                {
                    gm.wrongWay.SetActive(true);
                    respawnTimer += Time.deltaTime;
                    //Debug.Log(respawnTimer);
                    //respawnVehile();
                    if (respawnTimer > respawnDelay)
                    {
                        StartCoroutine(respawnVehile());

                    }
                }
                else
                {
                    gm.wrongWay.SetActive(false);
                    respawnTimer = 0;
                }
            }
          
        }
        else if(!reachedEnd)
        {
            UpdateDistance();
            CalculateProgress();
        }

    }
}