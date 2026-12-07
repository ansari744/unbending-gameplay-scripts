using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class BackgroundCover : MonoBehaviour
{
    void Start()
    {
        Resize();
    }

    void Resize()
    {
        Image img = GetComponent<Image>();

        RectTransform rt = GetComponent<RectTransform>();

        float screenRatio = (float)Screen.width / Screen.height;
        float imageRatio = img.sprite.bounds.size.x / img.sprite.bounds.size.y;

        if (screenRatio >= imageRatio)
        {
            // Screen wider
            rt.sizeDelta = new Vector2(0, rt.rect.width / imageRatio - rt.rect.height);
        }
        else
        {
            // Screen taller
            rt.sizeDelta = new Vector2(rt.rect.height * imageRatio - rt.rect.width, 0);
        }
    }
}