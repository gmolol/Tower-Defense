using UnityEngine;

// ========================================================
//  FlyingBob
//  Extra floating motion for FLYING enemies: a bigger bob
//  up and down plus a gentle side-to-side sway.
//
//  Goes on the ghost CHILD so it never affects the path 
//  movement in Enemy.cs.
// ========================================================

public class FlyingBob : MonoBehaviour
{
    [Header("Bob (up and down)")]
    public float bobHeight = 0.3f;      // how far it floats up/down
    public float bobSpeed = 3f;         // how fast

    [Header("Sway (tilt)")]
    public float swayAngle = 8f;        // how far it tilts (degrees)
    public float swaySpeed = 1.5f;      // how fast

    Vector3 startPos;
    Quaternion startRot;
    float offset;


    void Start()
    {
        startPos = transform.localPosition;
        startRot = transform.localRotation;
        offset = Random.Range(0f, 10f);     // so flyers don't all bob in sync
    }


    // runs after the Animator, so this motion is added on top
    void LateUpdate()
    {
        float t = Time.time + offset;

        // bob: Sin goes -1 → 1 → -1, times bobHeight
        float bob = Mathf.Sin(t * bobSpeed) * bobHeight;
        transform.localPosition = startPos + new Vector3(0f, bob, 0f);

        // sway: a slow tilt forward/back and side to side
        float sway = Mathf.Sin(t * swaySpeed) * swayAngle;
        transform.localRotation = startRot * Quaternion.Euler(sway, 0f, sway * 0.5f);
    }
}