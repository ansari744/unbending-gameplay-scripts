using UnityEngine;

public class LookAt : MonoBehaviour
{
    Transform target;
    public GameManager gm;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (target == null)
        {
            if(gm.currentVehicle)
                target = gm.currentVehicle.transform;
        }
        if(target)
            transform.LookAt(target.position);
    }
}
