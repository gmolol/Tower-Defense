using UnityEngine;

// Melee hit effect. Sweeps sideways (arc) or jabs forward (thrust) so the
// Trail Renderer on its "Tip" child draws a slash or a stab. Spawned by TowerAttack.
public class SwingFX : MonoBehaviour
{
    public float arc = 120f;        // degrees to sweep (0 = no sweep)
    public float thrust = 0f;       // distance to jab forward (0 = no jab)
    public float duration = 0.1f;   // seconds for the swing

    Quaternion startRot;
    Vector3 startPos, fwd;
    float t;

    void Start()
    {
        fwd = transform.forward;
        startRot = transform.rotation * Quaternion.Euler(0f, -arc / 2f, 0f);
        startPos = transform.position - fwd * thrust;
        Swing(0f);
        foreach (TrailRenderer tr in GetComponentsInChildren<TrailRenderer>()) tr.Clear(); // no streak from the spawn point
    }

    void Update()
    {
        t = Mathf.Min(t + Time.deltaTime / duration, 1f);
        Swing(t);
    }

    void Swing(float p)
    {
        transform.SetPositionAndRotation(startPos + fwd * thrust * p, startRot * Quaternion.Euler(0f, arc * p, 0f));
    }
}