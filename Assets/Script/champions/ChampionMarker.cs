using UnityEngine;

// Makes the champion easy to spot: a pulsing ring under its feet, a spinning gem above its head,
// and a soft light that follows it. Added by ChampionSpawner.
public class ChampionMarker : MonoBehaviour
{
    public Material ringMaterial;
    public Material gemMaterial;
    public Color lightColor = new Color(1f, 0.85f, 0.4f);
    public float ringSize = 1.4f;       // ring width in world units
    public float gemHeight = 2.5f;      // world units above the feet

    Transform ring, gem;
    Vector3 ringBase;
    float gemBaseY;

    void Start()
    {
        ring = MakePart(PrimitiveType.Cylinder, ringMaterial, new Vector3(ringSize, 0.02f, ringSize), 0.03f);
        ringBase = ring.localScale;

        gem = MakePart(PrimitiveType.Cube, gemMaterial, Vector3.one * 0.35f, gemHeight);
        gemBaseY = gem.localPosition.y;

        Light glow = new GameObject("ChampionLight").AddComponent<Light>();
        glow.transform.SetParent(transform, false);
        glow.transform.localPosition = Vector3.up * 1.5f / transform.lossyScale.y;
        glow.type = LightType.Point;
        glow.color = lightColor;
        glow.range = 4f;
        glow.intensity = 1.5f;
    }

    void Update()
    {
        float t = Time.time;
        ring.localScale = new Vector3(ringBase.x, ringBase.y, ringBase.z) * 1f
                        + new Vector3(ringBase.x, 0f, ringBase.z) * 0.08f * Mathf.Sin(t * 3f);   // gentle pulse

        gem.rotation = Quaternion.Euler(45f, t * 90f, 45f);                                       // spinning diamond
        Vector3 gp = gem.localPosition;
        gp.y = gemBaseY + Mathf.Sin(t * 2f) * 0.15f / transform.lossyScale.y;                      // bob up and down
        gem.localPosition = gp;
    }

    // A decoration piece sized in world units, so the champion's own scale doesn't stretch it
    Transform MakePart(PrimitiveType type, Material mat, Vector3 worldSize, float worldHeight)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        Destroy(g.GetComponent<Collider>());                   // decoration only: never blocks clicks
        Renderer r = g.GetComponent<Renderer>();
        if (mat != null) r.material = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        g.transform.SetParent(transform, false);
        Vector3 s = transform.lossyScale;
        g.transform.localScale = new Vector3(worldSize.x / s.x, worldSize.y / s.y, worldSize.z / s.z);
        g.transform.localPosition = Vector3.up * worldHeight / s.y;
        return g.transform;
    }
}