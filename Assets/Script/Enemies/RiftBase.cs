using System.Collections.Generic;
using UnityEngine;

// =========================================================================
// RiftBase
// The portal at the end of the path that the ghosts are trying to reach.
// // Moves itself to the last path tile, spins, pulses,
// and flashes when the base takes damage.
// =========================================================================
public class RiftBase : MonoBehaviour
{
    [Header("References")]
    public PathGenerator pathGenerator;
    public Transform portal;          // the flat swirl on the ground (pulses)
    public Light glow;                // purple point light

    [Header("Pulse")]
    public float pulseAmount = 0.05f; // how much bigger/smaller it gets
    public float pulseSpeed = 2f;

    [Header("Hit Flash")]
    public Color hitColor = Color.red;
    public float flashTime = 0.3f;

    [Header("Swirl")]
    public Transform swirl;           // void core - spins
    public Transform wisps;           // bright streaks - spin faster
    public float spinSpeed = 60f;     // degrees per second

    bool placed;
    Vector3 startScale;
    Color glowColor;
    float glowIntensity;
    float flashTimer;
    int lastHealth = -1;              // -1 = haven't read the health yet
    float spinAngle;

    void Start()
    {
        startScale = portal.localScale;
        glowColor = glow.color;
        glowIntensity = glow.intensity;
    }

    void Update()
    {
        if (!placed) placeAtPathEnd();
        checkForHit();
        pulse();
    }

    void LateUpdate()
    {
        // ===== spin the swirl like water going down a drain =====
        spinAngle += spinSpeed * Time.deltaTime;
        swirl.localRotation = Quaternion.Euler(0, 0, spinAngle);
        wisps.localRotation = Quaternion.Euler(0, 0, spinAngle * 1.8f);
    }

    // ===== move onto the last path tile, sitting on the road surface =====
    void placeAtPathEnd()
    {
        List<Vector3> path = pathGenerator.GetWorldPath();
        if (path.Count == 0) return;              // path not made yet, try next frame

        Vector3 end = path[path.Count - 1];

        // path points float above the road (that's the height ghosts walk at),
        // so use the top of a real road tile instead
        Renderer road = pathGenerator.guideParent.GetComponentInChildren<Renderer>();
        if (road != null) end.y = road.bounds.max.y;

        transform.position = end;
        placed = true;

        // ===== remove Bao's red debug sphere so it doesn't poke through the rift =====
        GameObject endMarker = GameObject.Find("End");
        if (endMarker != null) Destroy(endMarker);
    }

    // ===== did the base lose health since last frame? =====
    void checkForHit()
    {
        if (GameManager.Instance == null) return;

        int hp = GameManager.Instance.baseHealth;
        if (lastHealth != -1 && hp < lastHealth) flashTimer = flashTime;
        lastHealth = hp;

        if (flashTimer > 0)
        {
            flashTimer -= Time.deltaTime;
            float t = flashTimer / flashTime;     // 1 right after the hit -> 0 when done
            glow.color = Color.Lerp(glowColor, hitColor, t);
            glow.intensity = glowIntensity * (1f + t * 2f);
        }
        else
        {
            glow.color = glowColor;
            glow.intensity = glowIntensity;
        }
    }

    // ===== gentle breathing + a bump when hit =====
    void pulse()
    {
        float wave = Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
        float punch = flashTimer > 0 ? 0.2f * (flashTimer / flashTime) : 0f;
        portal.localScale = startScale * (1f + wave + punch);
    }
}