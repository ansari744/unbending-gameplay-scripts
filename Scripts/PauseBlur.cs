using UnityEngine;
using UnityEngine.UI;

public class PauseBlur : MonoBehaviour
{
    public Camera mainCam;
    public RawImage blurImage;
    RenderTexture blurRT;
    int screenW = Screen.width;
    int screenH = Screen.height;
    int downscale = 2; // try 2 or 3

    void Start()
    {
        blurImage.gameObject.SetActive(false);
        blurRT = new RenderTexture(
         screenW / downscale,
         screenH / downscale,
            16,
            RenderTextureFormat.ARGB32);
        blurRT.filterMode = FilterMode.Bilinear;
        blurRT.wrapMode = TextureWrapMode.Clamp;
        blurRT.useMipMap = false;
        blurRT.autoGenerateMips = false;

        blurRT.Create();
    }

    public void CaptureBlur()
    {

        //blurRT.
        mainCam.targetTexture = blurRT;
        mainCam.Render();
        mainCam.targetTexture = null;

        blurImage.texture = blurRT;
        blurImage.gameObject.SetActive(true);
    }

    public void HideBlur()
    {
        blurImage.gameObject.SetActive(false);
    }
}
