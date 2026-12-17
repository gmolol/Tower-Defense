using UnityEngine;
using System.Collections;
public class CamShake : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public static CamShake Instance;

    // changed (Gmo): the shake no longer moves the camera itself.
    // It only works out a small wobble ("offset"), and InputManager adds it on top of
    // wherever the camera currently is. Before, the shake snapped the camera back to the
    // spot it was in when the game started (fully zoomed out), so getting hit made the
    // camera jump to the wrong place.
    public Vector3 offset { get; private set; }   // x = right, y = up, in camera space
    Coroutine running;

    void Awake()
    {
        Instance = this;
    }

    public void Shake(float duration = 0.25f, float magnitude = 0.15f)
    {
        if (running != null) StopCoroutine(running);
        offset = Vector3.zero;                   // reset so repeated hits don't drift
        running = StartCoroutine(DoShake(duration, magnitude));
    }

    IEnumerator DoShake(float duration, float magnitude)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;         // changed (Gmo): keeps shaking normally at x2 or when paused
            float falloff = 1f - (t / duration);   
            Vector2 o = Random.insideUnitCircle * magnitude * falloff;
            offset = new Vector3(o.x, o.y, 0f);
            yield return null;
        }
        offset = Vector3.zero;
        running = null;
    }
}