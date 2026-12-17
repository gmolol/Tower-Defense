using UnityEngine;

// ===================================================================
// HitFlash
// Added to each ghost. Enemy.takeDamage() calls hit(): the ghost turns
// red for a split second and puffs up slightly, so every hit "lands".
// Uses a MaterialPropertyBlock, so it tints only this ghost and never
// changes the shared material that every other ghost uses.
// ===================================================================
public class HitFlash : MonoBehaviour
{
    public Color flashColor = new Color(1f, 0.45f, 0.45f);  // red tint
    public float flashTime = 0.12f;                         // seconds
    public float punch = 0.12f;                             // how much bigger it puffs (12%)

    Renderer[] bodies;
    Vector3 baseScale;
    MaterialPropertyBlock block;
    float timer;

    void Start()
    {
        // only the meshes (not particles like blood drips)
        var meshes = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            if (r is MeshRenderer || r is SkinnedMeshRenderer) meshes.Add(r);
        bodies = meshes.ToArray();

        baseScale = transform.localScale;
        block = new MaterialPropertyBlock();
    }

    // ===== called by Enemy every time it takes damage =====
    public void hit()
    {
        timer = flashTime;
    }

    void LateUpdate()
    {
        if (timer <= 0f) return;

        timer -= Time.deltaTime;
        float k = Mathf.Clamp01(timer / flashTime);   // 1 right after the hit -> 0 when done

        if (timer > 0f)
        {
            block.SetColor("_BaseColor", Color.Lerp(Color.white, flashColor, k));
            foreach (Renderer r in bodies) if (r != null) r.SetPropertyBlock(block);
            transform.localScale = baseScale * (1f + punch * k);
        }
        else
        {
            // flash over: back to the normal look
            foreach (Renderer r in bodies) if (r != null) r.SetPropertyBlock(null);
            transform.localScale = baseScale;
        }
    }
}