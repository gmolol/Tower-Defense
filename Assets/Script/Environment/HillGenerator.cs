using System.Collections.Generic;
using UnityEngine;

// ===================================================================
// HillGenerator
// places low-poly rock hills (Kenney models) around the map
// close enough to the road for towers on them to reach it, 
// but never on or right next to it. Each hill has an invisible 
// flat pad that towers stand on. Only anti-air towers will be allowed
//  on hills (InputManager, Phase 2).
// ===================================================================
public class HillGenerator : MonoBehaviour
{
    [Header("References")]
    public PathGenerator pathGenerator;
    public Material hillMaterial;     // replaces the model's "grass"
    public Material rockMaterial;     // replaces the model's "dirt" (and colors the small rocks)

    [Header("Models")]
    public GameObject[] hillModels;   // rock_largeA, C, E, F
    public GameObject[] smallRocks;   // rock_smallA, C, FlatA
    public float modelHeight = 1f;    // squash (<1) or stretch (>1) the hills' height

    [Header("Hills")]
    public int hillCount = 6;
    public float minRadius = 1.5f;
    public float maxRadius = 2.5f;
    public float roadGap = 2f;        // empty space between a hill's edge and the road
    public float maxRoadGap = 3.5f;   // a hill's edge can't be farther than this from the road
    public float hillGap = 2f;        // empty space between two hills
    public int maxTries = 200;        // give up after this many bad spots

    [Header("Rocks")]
    public int rocksPerHill = 3;

    [HideInInspector] public bool built;                                       // PropScatter waits for this
    [HideInInspector] public List<Vector3> hillCenters = new List<Vector3>();  // PropScatter avoids these
    [HideInInspector] public List<float> hillRadii = new List<float>();

    [Header("Tower pad")]   // added (Jal)
    public float padHeight = 1f;     // 1 = pad at the very top of the rock (lower to 0.95 if towers float)
    public float padWidth = 0.90f;   // pad radius as a fraction of the hill radius (smaller = only the grass top)

    void Update()
    {
        if (built) return;

        List<Vector3> path = pathGenerator.GetWorldPath();
        if (path.Count == 0) return;      // road not made yet, try next frame

        built = true;
        makeHills(path);
    }

    // ===== throw random darts until we have enough good spots =====
    void makeHills(List<Vector3> path)
    {
        Bounds map = pathGenerator.map.GetComponent<Renderer>().bounds;
        float groundY = map.max.y;        // top surface of the floor

        int tries = 0;
        while (hillCenters.Count < hillCount && tries < maxTries)
        {
            tries++;

            float r = Random.Range(minRadius, maxRadius);
            float edge = r + 2f;                                 // keep hills 2 units in from the map edge
            Vector3 spot = new Vector3(
                Random.Range(map.min.x + edge, map.max.x - edge),
                groundY,
                Random.Range(map.min.z + edge, map.max.z - edge));

            if (tooCloseToRoad(spot, r, path)) continue;        // bad spot, throw again
            if (tooFarFromRoad(spot, r, path)) continue;        // too far for towers on it to reach the road
            if (tooCloseToHills(spot, r)) continue;

            Vector3 toRift = spot - path[path.Count - 1];
            toRift.y = 0f;
            if (toRift.magnitude < r + 5f) continue;            // keep clear of the rift

            buildHill(spot, r);
            hillCenters.Add(spot);
            hillRadii.Add(r);
        }
    }

    // ===== is any road segment closer than the hill's edge + gap? =====
    bool tooCloseToRoad(Vector3 spot, float r, List<Vector3> path)
    {
        for (int i = 0; i < path.Count - 1; i++)
            if (distanceToSegment(spot, path[i], path[i + 1]) < r + roadGap) return true;
        return false;
    }

    // ===== is the whole road farther than the hill's edge + max gap? =====
    bool tooFarFromRoad(Vector3 spot, float r, List<Vector3> path)
    {
        for (int i = 0; i < path.Count - 1; i++)
            if (distanceToSegment(spot, path[i], path[i + 1]) <= r + maxRoadGap) return false;   // found a close enough segment
        return true;
    }

    // ===== would this hill overlap (or crowd) one we already made? =====
    bool tooCloseToHills(Vector3 spot, float r)
    {
        for (int i = 0; i < hillCenters.Count; i++)
        {
            Vector3 d = spot - hillCenters[i];
            d.y = 0f;
            if (d.magnitude < r + hillRadii[i] + hillGap) return true;
        }
        return false;
    }

    // ===== shortest flat distance from point p to the segment a-b =====
    float distanceToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        p.y = 0f; a.y = 0f; b.y = 0f;
        Vector3 ab = b - a;
        if (ab.sqrMagnitude < 0.0001f) return Vector3.Distance(p, a);

        float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);   // 0 = at a, 1 = at b
        Vector3 closest = a + ab * t;
        return Vector3.Distance(p, closest);
    }

    // ===== rock model you see + invisible flat pad towers stand on =====
    void buildHill(Vector3 spot, float r)
    {
        // ----- 1. the model -----
        GameObject prefab = hillModels[Random.Range(0, hillModels.Length)];
        GameObject model = Instantiate(prefab, spot, Quaternion.identity, transform);

        // measure it, then scale it so its width matches the hill size
        Bounds b = model.GetComponentInChildren<Renderer>().bounds;
        float width = Mathf.Max(b.size.x, b.size.z);
        float fit = (r * 2f) / width;
        model.transform.localScale = new Vector3(fit, fit * modelHeight, fit);

        // random spin so the same model doesn't look identical twice
        model.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        recolor(model, true);

        // ----- 2. the invisible pad -----
        float top = model.GetComponentInChildren<Renderer>().bounds.max.y;   // highest point of the rock
        float padTop = spot.y + (top - spot.y) * padHeight;   // changed (Jal): was 0.9, towers sank into the grass

        GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pad.name = "HillPad";
        pad.tag = "Hill";
        pad.layer = 6;                                    // same layer as the floor, so placement clicks hit it
        pad.transform.SetParent(transform);
        pad.transform.position = new Vector3(spot.x, (spot.y + padTop) / 2f, spot.z);
        pad.transform.localScale = new Vector3(r * 1.8f, (padTop - spot.y) / 2f, r * 1.8f);
        pad.AddComponent<MeshCollider>();
        pad.GetComponent<MeshRenderer>().enabled = false; // invisible

        // ----- 3. small rocks around the base -----
        for (int i = 0; i < rocksPerHill && smallRocks.Length > 0; i++)
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector3 edgePos = spot + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (r * 1.05f);

            GameObject rock = Instantiate(smallRocks[Random.Range(0, smallRocks.Length)],
                                          edgePos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
            rock.transform.localScale = Vector3.one * Random.Range(1.5f, 2.5f);
            recolor(rock, false);
        }
    }

    // ===== swap Kenney's bright colors for our moonlit ones =====
    void recolor(GameObject obj, bool keepGrass)
    {
        foreach (Renderer rend in obj.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = rend.materials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = (keepGrass && mats[i].name.Contains("grass")) ? hillMaterial : rockMaterial;
            rend.materials = mats;
        }
    }
}