using UnityEngine;

// ===================================================================
// GroundPainter
// Put this on the PlayArea (the ground). When the game starts it paints
// a texture in code so the ground isn't one flat color:
//   - big soft patches of darker and lighter grass
//   - a little fine speckle on top
//   - a few bare dirt spots
// ===================================================================
public class GroundPainter : MonoBehaviour
{
    [Header("Colors")]
    public Color darkGrass  = new Color32(26, 38, 27, 255);
    public Color midGrass   = new Color32(40, 55, 38, 255);   // the old flat ground color
    public Color lightGrass = new Color32(58, 74, 46, 255);
    public Color dirt       = new Color32(58, 48, 38, 255);

    [Header("Patches")]
    public float patchSize = 7f;              // world units across one big patch (bigger = larger blotches)
    [Range(0f, 1f)] public float speckle = 0.25f;   // how much fine grain is mixed in
    [Range(0f, 1f)] public float dirtAmount = 0.2f; // 0 = no dirt, 1 = lots of dirt

    [Header("Quality")]
    public int pixelsPerUnit = 8;             // texture detail (8 is plenty from the game camera)

    Material mat;
    Texture2D tex;
    float seedA, seedB, seedC;

    void Start()
    {
        Renderer r = GetComponent<Renderer>();
        if (r == null) return;

        mat = r.material;                     // this object's own copy, so Ground.mat stays untouched
        seedA = Random.Range(0f, 1000f);      // new pattern every game
        seedB = Random.Range(0f, 1000f);
        seedC = Random.Range(0f, 1000f);
        paint();
    }

    // change a value in the Inspector while playing -> repaint right away (same pattern, new settings)
    void OnValidate()
    {
        if (Application.isPlaying && mat != null) paint();
    }

    void paint()
    {
        // size of the ground in world units (PlayArea is a scaled cube: x = width, z = depth)
        float sizeX = transform.lossyScale.x;
        float sizeZ = transform.lossyScale.z;
        int w = Mathf.Clamp(Mathf.RoundToInt(sizeX * pixelsPerUnit), 16, 1024);
        int h = Mathf.Clamp(Mathf.RoundToInt(sizeZ * pixelsPerUnit), 16, 1024);

        if (tex == null || tex.width != w || tex.height != h)
        {
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;   // soft edges between patches
        }

        Color[] pixels = new Color[w * h];
        float big = 1f / Mathf.Max(0.1f, patchSize);   // noise steps per world unit

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                // this pixel's spot on the ground, in world units
                float wx = x / (float)pixelsPerUnit;
                float wz = y / (float)pixelsPerUnit;

                // 1. big patches: 0 = darkest grass, 1 = lightest grass
                float patch = Mathf.PerlinNoise(seedA + wx * big, seedA + wz * big);

                // 2. fine speckle on top, so flat areas aren't perfectly smooth
                float fine = Mathf.PerlinNoise(seedB + wx * 1.5f, seedB + wz * 1.5f);
                float v = Mathf.Lerp(patch, fine, speckle);
                v = Mathf.Clamp01((v - 0.2f) / 0.6f);              // Perlin rarely hits 0 or 1, so stretch 0.2-0.8 to 0-1

                // dark -> mid -> light grass
                Color c = v < 0.5f
                    ? Color.Lerp(darkGrass, midGrass, v * 2f)
                    : Color.Lerp(midGrass, lightGrass, (v - 0.5f) * 2f);

                // 3. dirt spots: only where a third noise is high, blended in softly at the edges
                float d = Mathf.PerlinNoise(seedC + wx * big * 1.3f, seedC + wz * big * 1.3f);
                float start = 0.85f - dirtAmount * 0.4f;          // dirtAmount 0.2 -> dirt where noise is above 0.77
                float blend = Mathf.SmoothStep(0f, 1f, (d - start) / 0.08f);
                c = Color.Lerp(c, dirt, blend);

                pixels[y * w + x] = c;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        // URP Lit multiplies the texture by Base Color, so set Base Color to white
        // to show the painted colors exactly
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", Color.white);
    }
}