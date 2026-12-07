using TMPro;
using UnityEngine;

public class FinishLine : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
   public GameManager gm;
    
    void Start()
    {
        gm = FindAnyObjectByType<GameManager>();
    }
    int counter = 0;
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            gm.finishRaceNow();
            //if (counter == 0)
            //    gm.finishRace(0);
            //else 
            //    gm.finishRace(1);
           // gm.result = counter;
            gm.raceStarted = false;
            gameObject.GetComponent<BoxCollider>().enabled = false; 
           
        }
        else if (other.CompareTag("AI Car"))
        {
            // Debug.Log(counter);
            gm.result++;
            //counter++;
           
        }
      
    }
    // Update is called once per frame
    void Update()
    {
        
    }
}
