using UnityEngine;

public class UVScroller : MonoBehaviour
{
    public float scrollSpeed = 1.5f;

    Renderer rend;
    Vector2 offset;

    void Start()
    {
        rend = GetComponent<Renderer>();
    }

    void Update()
    {
        offset.x += scrollSpeed * Time.deltaTime;

        rend.material.mainTextureOffset = offset;
    }
}