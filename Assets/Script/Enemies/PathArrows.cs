using UnityEngine;
using System.Collections.Generic;

// ===================================================================
// PathArrows 
// Arrows that slide along the road from the spawn to the
// rift, so the player can see which way the ghosts will walk.
//  - cartoony: chunky chevrons with a dark outline that bounce in a wave
//  - shown at the start of each break for a few seconds, then they shrink away
//  - can be set to only show before wave 1
//  - the arrow shape is built in code (a flat chevron), no art needed
//  - unlit, so they stay bright even in the dark graveyard
// Put this on any object in MainScene (e.g. the WaveSpawner object).
// ===================================================================
public class PathArrows : MonoBehaviour
{
    public PathGenerator pathGenerator;       // left empty = found automatically
    public WaveSpawner waveSpawner;           // left empty = found automatically

    [Header("When")]
    public float showSeconds = 5f;            // how long they show at the start of each break (0 = the whole break)
    public bool firstWaveOnly = false;        // true = only before wave 1

    [Header("Look")]
    public Color arrowColor = new Color(1f, 0.85f, 0.35f);     // warm cartoon yellow
    public Color outlineColor = new Color(0.18f, 0.08f, 0.22f); // dark purple outline
    public float outlineSize = 1.35f;         // how much bigger the outline is than the arrow
    public float arrowSize = 1.3f;            // 1 = about half the road's width
    public float spacing = 2.5f;              // distance between arrows along the road
    public float speed = 1.5f;                // how fast they slide (units per second)
    public float heightAboveRoad = 0.03f;     // just above the road so they don't flicker into it

    [Header("Bounce")]
    public float bounceAmount = 0.18f;        // 0.18 = arrows pulse 18% bigger and smaller
    public float bounceSpeed = 6f;            // how fast they pulse

    List<Vector3> path;
    List<float> distAt = new List<float>();   // how far along the road each path point is
    float total;                              // whole road length
    float roadY;                              // height of the road's top surface
    List<Transform> arrows = new List<Transform>();
    float show;                               // 0 = hidden, 1 = fully shown (smooth in/out)
    bool wasOnBreak = false;                  // was it a break last frame? (to notice when a break starts)
    float breakStarted;                       // when the current break began

    void Start()
    {
        if (pathGenerator == null) pathGenerator = FindAnyObjectByType<PathGenerator>();
        if (waveSpawner == null) waveSpawner = FindAnyObjectByType<WaveSpawner>();
    }

    void Update()
    {
        // the road is built a moment after the game starts, so wait for it
        if (path == null)
        {
            if (pathGenerator == null) return;
            List<Vector3> p = pathGenerator.GetWorldPath();
            if (p == null || p.Count < 2) return;
            setup(p);
        }

        // a break = nothing walking and nothing left to spawn
        bool onBreak = waveSpawner == null ||
                       (waveSpawner.enemiesLeftToSpawn == 0 && waveSpawner.enemiesAlive == 0);

        // a new break just started: remember when
        if (onBreak && !wasOnBreak) breakStarted = Time.unscaledTime;
        wasOnBreak = onBreak;

        // should the arrows be showing right now?
        bool want = onBreak;
        if (showSeconds > 0f && Time.unscaledTime - breakStarted > showSeconds) want = false;   // shown long enough
        if (firstWaveOnly && waveSpawner != null && waveSpawner.currentWave > 0) want = false;   // only before wave 1

        show = Mathf.MoveTowards(show, want ? 1f : 0f, Time.unscaledDeltaTime * 3f);

        // slide every arrow forward; when one passes the end it wraps back to the start
        float offset = (Time.unscaledTime * speed) % spacing;
        for (int i = 0; i < arrows.Count; i++)
        {
            float d = i * spacing + offset;
            if (d > total) d -= arrows.Count * spacing;
            if (d < 0f || d > total || show <= 0.01f)
            {
                arrows[i].gameObject.SetActive(false);
                continue;
            }
            arrows[i].gameObject.SetActive(true);

            pointAt(d, out Vector3 pos, out Vector3 dir);
            arrows[i].position = new Vector3(pos.x, roadY + heightAboveRoad, pos.z);
            arrows[i].rotation = Quaternion.LookRotation(dir);

            // shrink near the spawn and the rift so they don't pop in and out, and with "show"
            float edge = Mathf.Clamp01(Mathf.Min(d, total - d) / 1.5f);

            // cartoon bounce: each arrow pulses a little later than the one before it,
            // so the pulse looks like a wave rolling down the road
            float bounce = 1f + bounceAmount * Mathf.Sin(Time.unscaledTime * bounceSpeed - d * 1.2f);

            arrows[i].localScale = Vector3.one * arrowSize * edge * show * bounce;
        }
    }

    // ===== measure the road and make the arrows =====
    void setup(List<Vector3> p)
    {
        path = p;
        distAt.Clear();
        total = 0f;
        distAt.Add(0f);
        for (int i = 1; i < path.Count; i++)
        {
            total += flat(path[i] - path[i - 1]).magnitude;
            distAt.Add(total);
        }

        roadY = findRoadTop();

        Material fill = makeMaterial(arrowColor);
        Material outline = makeMaterial(outlineColor);
        Mesh mesh = makeChevron();
        int count = Mathf.CeilToInt(total / spacing) + 1;
        for (int i = 0; i < count; i++)
        {
            // the yellow arrow
            GameObject a = makePiece("PathArrow", mesh, fill);
            a.transform.SetParent(transform, true);

            // a bigger dark copy just underneath it = the cartoon outline
            GameObject o = makePiece("Outline", mesh, outline);
            o.transform.SetParent(a.transform, false);
            o.transform.localPosition = new Vector3(0f, -0.01f, 0f);
            o.transform.localScale = Vector3.one * outlineSize;

            arrows.Add(a.transform);
        }
    }

    GameObject makePiece(string name, Mesh mesh, Material mat)
    {
        GameObject g = new GameObject(name);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return g;
    }

    // ===== where is the point that is "d" units along the road, and which way does it go? =====
    void pointAt(float d, out Vector3 pos, out Vector3 dir)
    {
        for (int i = 1; i < path.Count; i++)
        {
            if (d <= distAt[i] || i == path.Count - 1)
            {
                float segLen = distAt[i] - distAt[i - 1];
                float t = segLen > 0.0001f ? (d - distAt[i - 1]) / segLen : 0f;
                pos = Vector3.Lerp(path[i - 1], path[i], Mathf.Clamp01(t));
                dir = flat(path[i] - path[i - 1]).normalized;
                if (dir == Vector3.zero) dir = Vector3.forward;
                return;
            }
        }
        pos = path[path.Count - 1];
        dir = Vector3.forward;
    }

    // ===== height of the road's surface: shoot a ray straight down onto it =====
    float findRoadTop()
    {
        // middle of the road, away from the spawn grave and the rift
        Vector3 mid = path[path.Count / 2];
        if (Physics.Raycast(mid + Vector3.up * 20f, Vector3.down, out RaycastHit hit, 40f))
            return hit.point.y;
        return mid.y + 0.15f;     // no collider found: a bit above the path point
    }

    // ===== chunky flat chevron ">" lying on the ground, pointing forward (+z) =====
    // thick arms = cartoony. centered around (0,0) so the outline copy grows evenly on every side.
    //   T = tip, Ti = inner tip, L/R = outer back corners, Li/Ri = inner back corners
    Mesh makeChevron()
    {
        Vector3 T  = new Vector3( 0f,    0f,  0.30f);
        Vector3 Ti = new Vector3( 0f,    0f,  0.00f);
        Vector3 L  = new Vector3(-0.38f, 0f, -0.08f);
        Vector3 Li = new Vector3(-0.38f, 0f, -0.36f);
        Vector3 R  = new Vector3( 0.38f, 0f, -0.08f);
        Vector3 Ri = new Vector3( 0.38f, 0f, -0.36f);

        Mesh m = new Mesh();
        m.vertices = new Vector3[] { T, Ti, L, Li, R, Ri };
        m.triangles = new int[]
        {
            2, 0, 1,   2, 1, 3,      // left arm
            0, 4, 5,   0, 5, 1,      // right arm
        };
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    // ===== unlit material, so the arrows stay bright at night =====
    Material makeMaterial(Color c)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Unlit");
        if (s == null) s = Shader.Find("Unlit/Color");
        Material mat = new Material(s);
        mat.color = c;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);   // visible from both sides
        return mat;
    }

    static Vector3 flat(Vector3 v) { v.y = 0f; return v; }
}