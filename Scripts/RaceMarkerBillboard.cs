using DG.Tweening;
using UnityEngine;

public class RaceMarkerBillboard : MonoBehaviour
{
    Transform player;

    [Header("Scale")]
    public float minScale = 0.4f;
    public float maxScale = 1.2f;
    public float maxDistance = 60f;
    public float scaleSmooth = 8f;

    [Header("Floating Animation")]
    public float floatHeight = 0.35f;
    public float floatDuration = 1.8f;
    public bool animateThis;

    Vector3 initialScale;
    Vector3 startPos;

    public GameManager gm;

    void Start()
    {
        initialScale = transform.localScale;
        startPos = transform.localPosition;

        if (!gm)
            gm = FindAnyObjectByType<GameManager>();

        animateBanner();

        //// OPTIONAL: Slight rotation sway
        //transform.DOLocalRotate(
        //        new Vector3(0, 0, 3f),
        //        2f,
        //        RotateMode.LocalAxisAdd
        //    )
        //    .SetEase(Ease.InOutSine)
        //    .SetLoops(-1, LoopType.Yoyo);
    }
    public void animateBanner()
    {
        if (animateThis)
        {
            // FLOATING ANIMATION
            transform.DOLocalMoveY(startPos.y + floatHeight, floatDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }
        
    }
    void OnDisable()
    {
        transform.DOKill();
    }

    void LateUpdate()
    {
        if (player == null)
        {
            if (gm.currentVehicle)
                player = gm.currentVehicle.transform;
        }
        else
        {

            // ---------- BILLBOARD (Y ONLY) ----------
            Vector3 dir = player.position - transform.position;
            dir.y = 0f;

            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir);
                transform.rotation = targetRot;
            }
            if (animateThis)
            {
               

                // ---------- SCALE BY DISTANCE ----------
                float distance = Vector3.Distance(player.position, transform.position);
                float t = Mathf.Clamp01(distance
                    / maxDistance);

                float scale = Mathf.Lerp(minScale, maxScale, t);
                Vector3 targetScale = initialScale * scale;

                transform.localScale = Vector3.Lerp(
                    transform.localScale,
                    targetScale,
                    Time.deltaTime * scaleSmooth
                );
            }
          
        }
    }
}