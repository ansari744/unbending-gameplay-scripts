using UnityEngine;

using DG.Tweening;
using System.Collections;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class ChaseSceneManager : MonoBehaviour
{
    public GameObject[] AI_cars;
    public Transform[] spawnpoints;
    public GameObject[] raceCams;
    public GameObject playerCarWithAI;
    public Transform playerSpawnPoint;
    public GameObject currentVehicle;
    public GameObject getReadyImage;
    public GameObject camFade;
    int raceTimer;
    
    public GameObject mobileControls;
    public Camera mainCamera;
    public RCC_AIWaypointsContainer waypointContainer;
    public RCC_Camera rcc_cam;
    PlayerScript playerScript;
    public GameObject finishPanel;
    private void Start()
    {
        raceTimer = 3;
        currentVehicle = Instantiate(playerCarWithAI, playerSpawnPoint.position, playerSpawnPoint.rotation);
        playerScript = currentVehicle.GetComponent<PlayerScript>();
        playerScript.chaseSceneManager = this;
        playerCarWithAI.GetComponent<RCC_AICarController>().enabled = true;

        playerCarWithAI.GetComponent<RCC_AICarController>().waypointsContainer = waypointContainer;

        //if (gm.currentVehicle.GetComponent<RCC_AICarController>() != null )
        //    gm.currentVehicle.GetComponent<RCC_AICarController>().waypointsContainer = waypointContainer;

        for (int i = 0; i < AI_cars.Length; i++)
        {

            Instantiate(AI_cars[i], spawnpoints[i].position, spawnpoints[i].rotation);
            AI_cars[i].GetComponent<RCC_AICarController>().waypointsContainer = waypointContainer;

        }
        StartCoroutine(startChaseScene());
        
    }
   
    IEnumerator startChaseScene()
    {
        yield return new WaitForSeconds(1);
        getReadyImage.GetComponent<Image>().DOFade(0, 1f);
        //yield return new WaitForSeconds(1);

        mainCamera.enabled = false;
        while (raceTimer > 0)
        {
            raceCams[raceTimer - 1].SetActive(true);
            raceCams[raceTimer - 1].transform.DOMove(currentVehicle.transform.position, 2f);

            //yield return new WaitUntil(() => ld);
            camFade.GetComponent<Image>().DOFade(0, 0.5f);

            yield return new WaitForSeconds(1f);

            camFade.GetComponent<Image>().DOFade(1, 0.5f);

            yield return new WaitForSeconds(1f);

            raceCams[raceTimer - 1].SetActive(false);

            raceTimer--;
        }
        enableControls();
        camFade.GetComponent<Image>().DOFade(0, 0.2f);
        camFade.SetActive(false);
    }
    public void enableControls()
    {
        rcc_cam.cameraTarget.playerVehicle = currentVehicle.GetComponent<RCC_CarControllerV4>();

        currentVehicle.GetComponent<RCC_AICarController>().enabled = false;
        mobileControls.SetActive(true);
        foreach (var cam in raceCams)
        {
            cam.SetActive(false);
        }
        mainCamera.enabled = true;
        getReadyImage.SetActive(false);

    }
    public void endChase()
    {
        currentVehicle.GetComponent <Rigidbody >().isKinematic = true;
        Time.timeScale = 0f;
        finishPanel.SetActive(true);
    }
    public void backToHome()
    {
        SceneManager.LoadScene("mainMenu");
    }
    private void Update()
    {
        foreach (var cam in raceCams)
        {
            cam.transform.LookAt(currentVehicle.transform.position);
        }
        //if(raceTimer > 0)

    }
}
