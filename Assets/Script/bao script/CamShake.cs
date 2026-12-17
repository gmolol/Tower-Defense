using UnityEngine;
using System.Collections;
public class CamShake : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public static CamShake Instance;

    Vector3 originalPos;
    Coroutine running;

    void Awake()
    {
        Instance = this;
        originalPos = transform.localPosition;
    }

    public void Shake(float duration = 0.25f, float magnitude = 0.15f)
    {
        if (running != null) StopCoroutine(running);
        transform.localPosition = originalPos;   // reset so repeated hits don't drift
        running = StartCoroutine(DoShake(duration, magnitude));
    }

    IEnumerator DoShake(float duration, float magnitude)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float falloff = 1f - (t / duration);   
            Vector2 offset = Random.insideUnitCircle * magnitude * falloff;
            transform.localPosition = originalPos + new Vector3(offset.x, offset.y, 0f);
            yield return null;
        }
        transform.localPosition = originalPos;
        running = null;
    }
}
