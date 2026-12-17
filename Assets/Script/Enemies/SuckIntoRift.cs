using UnityEngine;

// ===================================================================
// SuckIntoRift 
// Added by Enemy when a ghost reaches the end of the path.
// Instead of vanishing, it spins faster and faster while shrinking
// into the middle of the rift, then gets deleted.
// ===================================================================
public class SuckIntoRift : MonoBehaviour
{
    public Vector3 riftCenter;            // set by Enemy
    public float time = 0.45f;            // seconds to disappear

    Vector3 startPos;
    Vector3 startScale;
    float age;

    void Start()
    {
        startPos = transform.position;
        startScale = transform.localScale;
    }

    void Update()
    {
        age += Time.deltaTime;
        float p = Mathf.Clamp01(age / time);          // 0 -> 1
        float eased = p * p;                          // slow start, fast finish = "pulled in"

        transform.position = Vector3.Lerp(startPos, riftCenter, eased);
        transform.localScale = startScale * (1f - eased);
        transform.Rotate(0f, 720f * p * Time.deltaTime * 4f, 0f);   // spins faster as it goes

        if (p >= 1f) Destroy(gameObject);
    }
}