using UnityEngine;

// Shrinks a flash effect to nothing, then deletes it
public class FlashFade : MonoBehaviour
{
    public float life = 0.12f;   // seconds the flash stays visible

    Vector3 startScale;
    float t;

    void Start() => startScale = transform.localScale;

    void Update()
    {
        t += Time.deltaTime;
        transform.localScale = startScale * (1f - t / life);
        if (t >= life) Destroy(gameObject);
    }
}