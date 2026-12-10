using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// ===================================================================
// StunAura - Gmo
// Goes on the Debuff Ghost. Every few seconds it puffs up, then sends
// out a shockwave that stuns every placed tower within range.
// ===================================================================
public class StunAura : MonoBehaviour
{
    [Header("Stun")]
    public float radius = 3f;          // how far the pulse reaches
    public float stunTime = 2f;        // how long towers stay frozen
    public float pulseEvery = 5f;      // seconds between pulses

    [Header("Effect")]
    public GameObject pulseEffect;     // particle burst
    public Material lineMaterial;      // StunLine material (ring + zaps)
    public Color lineColor = new Color(1f, 0.25f, 0.2f);   // red to match his hat
    public float ringTime = 0.4f;      // how long the ring takes to reach full size
    public float windUpTime = 0.6f;    // how long the ghost puffs up before attacking

    float timer;
    Vector3 startScale;

    void Start()
    {
        timer = pulseEvery * 0.5f;     // first pulse comes a bit sooner
        startScale = transform.localScale;
    }

    void Update()
    {
        timer -= Time.deltaTime;

        // ===== wind-up: swell bigger in the last moments before the pulse =====
        float windUp = Mathf.Clamp01(1f - timer / windUpTime);   // 0 = normal ... 1 = about to fire
        transform.localScale = startScale * (1f + 0.3f * windUp);

        if (timer > 0) return;

        timer = pulseEvery;            // reset (also shrinks it back next frame)
        pulse();
    }

    // ===== stun every real tower inside the radius =====
    void pulse()
    {
        foreach (TowerAttack tower in FindObjectsByType<TowerAttack>())
        {
            // skip the tower you're still placing and the stat-window preview (same rule Jalen uses)
            if (!tower.CompareTag("Towers") || tower.transform.parent != null) continue;

            Vector3 offset = tower.transform.position - transform.position;
            offset.y = 0f;                                 // only count flat distance
            if (offset.magnitude > radius) continue;       // too far away

            TowerStun s = tower.GetComponent<TowerStun>();
            if (s == null) s = tower.gameObject.AddComponent<TowerStun>();
            s.stun(stunTime);

            zap(tower.transform.position);                 // show who got hit
        }

        StartCoroutine(shockwave());

        if (pulseEffect != null)
            Destroy(Instantiate(pulseEffect, transform.position, Quaternion.identity), 2f);
    }

    // ===== circle that grows out to the stun radius, then fades =====
    IEnumerator shockwave()
    {
        LineRenderer ring = makeLine("StunRing", 41);
        Destroy(ring.gameObject, ringTime + 0.5f);     // backup cleanup if this ghost dies mid-way

        float t = 0f;
        while (t < ringTime && ring != null)
        {
            t += Time.deltaTime;
            float percent = t / ringTime;      // 0 -> 1 over ringTime seconds
            float r = radius * percent;        // ring grows out to the real stun radius

            // place 41 points around a circle (point 40 = point 0, so it closes)
            for (int i = 0; i < 41; i++)
            {
                float angle = i / 40f * Mathf.PI * 2f;
                ring.SetPosition(i, transform.position + new Vector3(Mathf.Cos(angle) * r, 0.1f, Mathf.Sin(angle) * r));
            }

            // get thinner as it grows, until it disappears (no see-through = color stays red)
            ring.widthMultiplier = 0.08f * (1f - percent);

            yield return null;                 // wait one frame, then keep going
        }

        if (ring != null) Destroy(ring.gameObject);    // done growing: remove it
    }

    // ===== quick line from the ghost to a tower it stunned =====
    void zap(Vector3 towerPos)
    {
        LineRenderer line = makeLine("StunZap", 2);
        line.SetPosition(0, transform.position + Vector3.up * 0.5f);
        line.SetPosition(1, towerPos + Vector3.up * 0.5f);
        Destroy(line.gameObject, 0.2f);        // just a flash
    }

    // ===== helper: makes an empty line with our look =====
    LineRenderer makeLine(string name, int points)
    {
        LineRenderer line = new GameObject(name).AddComponent<LineRenderer>();
        line.positionCount = points;
        line.widthMultiplier = 0.08f;
        line.material = lineMaterial;
        line.material.color = lineColor;
        line.startColor = lineColor;
        line.endColor = lineColor;
        line.shadowCastingMode = ShadowCastingMode.Off;
        return line;
    }
}