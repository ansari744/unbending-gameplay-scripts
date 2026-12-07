using UnityEngine;

public class ArrowScript : MonoBehaviour
{
    public float speed = 1.5f;
    Renderer r;
    Vector2 offset;

    void Start()
    {
        r = GetComponent<Renderer>();
    }

    void Update()
    {
        offset.x += Time.deltaTime * -speed;
        r.material.SetTextureOffset("_MainTex", offset);
    }
}
