using UnityEngine;

public class RaceCam : MonoBehaviour
{
    public enum MoveDirection
    {
        X,
        Y,
        Z
    }
   

    [Header("Camera Control")]
    public bool isActive = false;
    public MoveDirection direction;

    [Header("Movement Settings")]
    public float speed = 5f;
    public bool useLocalSpace = true;

    public string playerTag = "Player";
    public Vector3 lookOffset;
    Transform player;
    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObj != null)
            player = playerObj.transform;
        else
            Debug.LogWarning("RaceIntroCamera: Player not found by tag!");
        isActive = true;
    }
    void Update()
    {
        if (!isActive) return;

        Vector3 moveVector = Vector3.zero;

        switch (direction)
        {
            case MoveDirection.X:
                moveVector = Vector3.right;
                break;
            case MoveDirection.Y:
                moveVector = Vector3.up;
                break;
            case MoveDirection.Z:
                moveVector = Vector3.forward;
                break;
        }

        if (useLocalSpace)
            transform.Translate(moveVector * speed * Time.deltaTime, Space.Self);
        else
            transform.Translate(moveVector * speed * Time.deltaTime, Space.World);

        if (!player) return;

        Vector3 targetPos = player.position + lookOffset;
        transform.LookAt(targetPos);
    }
}
