using UnityEngine;
using System.Collections;

using UnityEngine.UI;
public class Spin : MonoBehaviour
{
    public float duration = 0.4f;
    public float degrees = 360f;
    public HandManager hand;

    Coroutine running;
    Quaternion startRot;

    public float magnitude = 8f;      // in UI pixels
    public float frequency = 40f;     // shakes per second

    RectTransform rt;
    Vector2 startPos;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    void Awake()
    {
        startRot = transform.localRotation;
        rt = (RectTransform)transform;
        startPos = rt.anchoredPosition;
        
    }

    public void Spinin()
    {
        if (running != null) StopCoroutine(running);

        if (!hand.rand_n_addUnit()) { Vibrate(); return; }
        transform.localRotation = startRot;   // reset so rapid clicks don't drift
        running = StartCoroutine(DoSpin());
    }

    IEnumerator DoSpin()
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;                        // works while paused
            float eased = Mathf.SmoothStep(0f, 1f, t / duration);
            transform.localRotation = startRot * Quaternion.Euler(0f, 0f, -degrees * eased);
            yield return null;
        }
        transform.localRotation = startRot;
        running = null;
    }


    public void Vibrate()
    {
        if (running != null) StopCoroutine(running);
        rt.anchoredPosition = startPos;   // reset so rapid clicks don't drift
        running = StartCoroutine(DoVibrate());
    }

    IEnumerator DoVibrate()
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;                 // works while paused
            float falloff = 1f - (t / duration);         // fades out
            float x = Mathf.Sin(t * frequency * Mathf.PI * 2f);
            float y = Mathf.Cos(t * frequency * 1.3f * Mathf.PI * 2f) * 0.5f;
            rt.anchoredPosition = startPos + new Vector2(x, y) * magnitude * falloff;
            yield return null;
        }
        rt.anchoredPosition = startPos;
        running = null;
    }

}
