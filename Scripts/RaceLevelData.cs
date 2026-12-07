using Dreamteck.Splines;
using System.Collections.Generic;
using System.Linq;
using Unity.Burst;
using UnityEngine;

public class RaceLevelData : MonoBehaviour
{

    public GameObject[] aiCars;
    public Transform[] aiSpawnPoints;
    public List<GameObject> instantiatedAICars = new List<GameObject>();
    public RCC_AIWaypointsContainer WaypointsContainer;
    public GameObject[] raceCams;
    GameManager gm;
    public SplineComputer spline;
    public GameObject arrowPrefab;
    public float spacing = 5f;
    public float heightOffset = 0.03f;
    public GameObject[] raceNumbers;
    public List<VehicleProgress> vehicles = new List<VehicleProgress>();
    public GameObject[] checkPoints;
    public Sprite[] positionSprites;
    public GameObject finishLine;
    public Transform finishCamera;
    

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        gm = FindAnyObjectByType<GameManager>();
        gm.ld = this;
           
         
        for (int i = 0; i < aiCars.Length; i++)
        {
            
            GameObject AiVehicle = Instantiate(aiCars[i], aiSpawnPoints[i].position, aiSpawnPoints[i].rotation);
            VehicleProgress vehicleprogress = AiVehicle.GetComponent<VehicleProgress>();
            vehicleprogress.enabled = true;
            //AiVehicle.GetComponent<VehicleProgress>().rcc_waypoints = WaypointsContainer;
            gm.StopCar(AiVehicle, true);
            instantiatedAICars.Add(AiVehicle);
            gm.aiCars.Add(AiVehicle);
            vehicles.Add(vehicleprogress);
            vehicleprogress.isPlayer = false;
        }
        //gm.currentVehicle.GetComponent<VehicleProgress>().rcc_waypoints = WaypointsContainer;
        vehicles.Add(gm.currentVehicle.GetComponent<VehicleProgress>());

        gm.initiateCountDown();
    }
    void UpdatePositions()
    {
        vehicles = vehicles
            .OrderByDescending(v => v.totalProgress)
            .ToList();

        for (int i = 0; i < vehicles.Count; i++)
        {
            int position = i + 1;

            VehicleProgress indicator =
                vehicles[i].GetComponent<VehicleProgress>();

            if (indicator != null)
                indicator.SetPosition(position);
        }
    }
    // Update is called once per frame
    void Update()
    {
        if (gm.isfinishing)
        {
            finishCamera.LookAt(gm.currentVehicle.transform.position);
          
        }

        if (gm.raceStarted)
            UpdatePositions();
    }
}
