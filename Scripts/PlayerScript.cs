using MTAssets.EasyMinimapSystem;
using Gley.TrafficSystem;

using UnityEngine;

public class PlayerScript : MonoBehaviour
{
    public GameManager gm;
    public ChaseSceneManager chaseSceneManager;
    Rigidbody rb;
    bool triggered = false;
    public MinimapCamera minimapCamera;
    VehicleProgress vehicleProgress;
    public ParticleSystem windlineParticles;
    public GameObject exhaustSystem;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        vehicleProgress = GetComponent<VehicleProgress>();
    }

    // Update is called once per frame
    void Update()
    {
        //if (Vector3.Dot(transform.up, Vector3.down) > 0.8f)
        //{
        //    gm.ResetCar();
        //}
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("RaceCollider"))
        {
            RaceCollider collider = other.GetComponent<RaceCollider>();
            gm.showRaceOptions(collider);
            gm.SetArea(other.transform);
            vehicleProgress.currentCollider = collider;
            if (!triggered)
            {
                triggered = true;
                
            }

         
        }
        if (other.CompareTag("DriftCollider"))
        {
            RaceCollider collider = other.GetComponent<RaceCollider>();
            gm.showDriftOption(collider);
            if (!triggered)
            {
                triggered = true;

            }
        }
        if (other.CompareTag("FinishChase"))
        {
            
            if (chaseSceneManager != null)
            {
                chaseSceneManager.endChase();
            }
        }
        if (other.CompareTag("OutOfCity"))
        {
            rb.isKinematic = true;
          gm.outOFCity();
        }
        if (other.CompareTag("checkpoint"))
        {
            
            Checkpoint checkpoint = other.GetComponent<Checkpoint>();
            if (gm.ld)
            {
                RaceLevelData ld = gm.ld;
                if (vehicleProgress.currentCheckpointIndex < ld.checkPoints.Length - 1)
                {
                    checkpoint.checkpointSprite.SetActive(false);

                    ld.checkPoints[vehicleProgress.currentCheckpointIndex + 1].GetComponent<Checkpoint>().checkpointSprite.SetActive(true);
                }
            }
            else
            {
                checkpoint.checkpointSprite.SetActive(false);
                DriftManager Dm = FindAnyObjectByType<DriftManager>();
                if (checkpoint.index < Dm.checkPoints.Length )
                {

                    Dm.checkPoints[checkpoint.index].GetComponent<Checkpoint>().checkpointSprite.SetActive(true);
                }
            }


        }
        if (other.CompareTag("driftFinish"))
        {
          
            
            gm.finishDrift();
            Time.timeScale = 0f;

        }
       
    }
    
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("RaceCollider"))
        {
            gm.hideRaceOptions(other.GetComponent<RaceCollider>());

        }
        if (other.CompareTag("DriftCollider"))
        {
            gm.hideDriftOption(other.GetComponent<RaceCollider>());

        }

    }

    //private void OnTriggerStay(Collider other)
    //{
    //    if (other.CompareTag("RaceCollider"))
    //    {
    //    }
    //}

}
