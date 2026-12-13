using System.Collections.Generic;
using UnityEngine;

// ===================================================================
// PropScatter
// After the road and hills exist, decorates the map with Kenney props:
//  - grave plots (little rows of gravestones)
//  - lanterns along the road (with a small warm light)
//  - crooked pines, mostly near the map edges
// Same "throw darts, reject bad spots" idea as HillGenerator.
// ===================================================================
public class PropScatter : MonoBehaviour
{
    [Header("References")]
    public PathGenerator pathGenerator;
    public HillGenerator hillGenerator;

    [Header("Grave Plots")]
    public GameObject[] gravestones;
    public int plotCount = 5;
    public float graveHeight = 1.2f;

    [Header("Monuments (stacked graves)")]
    [Range(0f, 1f)] public float monumentChance = 0.3f;   // chance a grave becomes a stacked monument
    public GameObject[] monumentBases;        // blocky stones that can have things on top
    public GameObject[] monumentTops;         // finishing piece (crosses)
    public int maxLevels = 3;                 // tallest stack (including the top piece)
    [Range(0.5f, 1f)] public float levelShrink = 0.85f;   // each level is this much of the one below (0.85 = 85%)

    [Header("Lanterns")]
    public GameObject lanternModel;
    public float lanternSpacing = 8f;         // distance along the road between lanterns
    public float lanternOffset = 1.4f;        // how far from the road's center line (wider road now)
    public float lanternHeight = 1.8f;
    public Color lanternColor = new Color(1f, 0.65f, 0.3f);   // warm orange
    public float lanternFacingOffset = 0f;    // tweak (0 / 90 / 180 / 270) until the arm points over the road

    [Header("Trees")]
    public GameObject[] trees;
    public int treeCount = 15;
    public float treeHeight = 3.5f;
    public float edgeBand = 6f;               // trees prefer to be this close to the map edge

    [Header("Standing Stones")]
    public GameObject[] standingStones;       // stone_tallA, B, C
    public int stoneCount = 7;
    public float stoneRingRadius = 3.5f;      // distance from the rift's center
    public float stoneHeight = 1.8f;
    public Color stoneTint = new Color(0.75f, 0.75f, 0.75f);

    [Header("Spawn Grave")]
    public GameObject spawnGravestone;        // gravestone-cross (big headstone behind the spawn)
    public GameObject spawnGraveMound;        // grave (the dirt mound ghosts rise out of)
    public float spawnStoneScale = 2f;        // how much bigger than a normal grave
    public float spawnStoneFacingOffset = 0f; // flip to 180 if the headstone faces away from the road

    [Header("Tints")]
    public Color treeTint = new Color(0.35f, 0.42f, 0.4f);   // dark, muted = night silhouettes
    public Color graveTint = new Color(0.85f, 0.85f, 0.8f);  // pulls out some of the lavender

    [Header("Spacing")]
    public float roadGap = 1.2f;              // props stay this far from the road
    public int maxTries = 400;

    [Header("Champion blocking")]   // added (Jal)
    public float obstacleScale = 0.5f;                                          // footprint size vs the model's width (trees are wider at the top)
    [HideInInspector] public List<Vector3> obstacleSpots = new List<Vector3>(); // the champion can't walk through these
    [HideInInspector] public List<float> obstacleRadii = new List<float>();

    bool built;
    float graveScale;
    List<Vector3> path;
    Bounds map;
    List<Vector3> usedSpots = new List<Vector3>();   // everything already placed (hills, rift, props)
    List<float> usedRadii = new List<float>();

    void Update()
    {
        if (built) return;
        if (!hillGenerator.built) return;     // wait for the hills (which already waited for the road)

        built = true;
        path = pathGenerator.GetWorldPath();
        map = pathGenerator.map.GetComponent<Renderer>().bounds;

        // hills and the rift count as taken space
        for (int i = 0; i < hillGenerator.hillCenters.Count; i++)
            claim(hillGenerator.hillCenters[i], hillGenerator.hillRadii[i] + 0.5f);
        Vector3 rift = path[path.Count - 1];
        placeStandingStones(rift);
        claim(rift, stoneRingRadius + 1f);        // nothing else goes inside or right next to the stone circle

        graveScale = graveHeight / measureHeight(gravestones[0]);   // needed by the spawn grave too
        placeSpawnGrave();
        placeLanterns();
        placeGravePlots();
        placeTrees();
    }

        // ===== walk along the road and drop a lantern every lanternSpacing units =====
    void placeLanterns()
    {
        float walked = 0f;                        // how far along the road we are
        float nextAt = lanternSpacing * 0.5f;     // first lantern half a gap in, not right at the spawn
        int n = 0;

        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector3 a = path[i];
            Vector3 b = path[i + 1];
            float segLen = Vector3.Distance(a, b);

            // could be 0, 1 or more lanterns on this piece of road
            while (nextAt <= walked + segLen)
            {
                float t = (nextAt - walked) / segLen;           // how far along THIS piece (0 to 1)
                Vector3 onRoad = Vector3.Lerp(a, b, t);

                Vector3 dir = b - a;
                dir.y = 0f;
                dir.Normalize();
                Vector3 side = new Vector3(-dir.z, 0f, dir.x);
                if (n % 2 == 1) side = -side;                   // alternate sides
                n++;

                if (!tryLantern(onRoad, side)) tryLantern(onRoad, -side);   // blocked? try the other side

                nextAt += lanternSpacing;
            }
            walked += segLen;
        }
    }

    // ===== place one lantern beside the road if the spot is free =====
    bool tryLantern(Vector3 onRoad, Vector3 side)
    {
        Vector3 spot = onRoad + side * lanternOffset;
        spot.y = map.max.y;
        if (blocked(spot, 0.3f, lanternOffset - 0.4f)) return false;   // another road piece or a prop is in the way

        float faceRoad = Quaternion.LookRotation(-side).eulerAngles.y + lanternFacingOffset;
        spawn(lanternModel, spot, faceRoad, lanternHeight, Color.white);
        addLight(spot);
        claim(spot, 0.8f);
        return true;
    }

    // ===== a ring of tall stones around the rift, facing inward =====
    void placeStandingStones(Vector3 rift)
    {
        float startAngle = Random.Range(0f, 360f);          // spin the whole ring so it's different each game

        for (int i = 0; i < stoneCount; i++)
        {
            float angle = (startAngle + i * 360f / stoneCount) * Mathf.Deg2Rad;   // evenly spaced around the circle
            Vector3 pos = rift + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * stoneRingRadius;
            pos.y = map.max.y;

            if (blocked(pos, 0.4f, 0.6f)) continue;          // would sit on the road = leave a gap (the "doorway")

            Vector3 toRift = rift - pos;
            toRift.y = 0f;
            float faceRift = Quaternion.LookRotation(toRift).eulerAngles.y;

            spawn(standingStones[Random.Range(0, standingStones.Length)], pos, faceRift,
                  stoneHeight * Random.Range(0.85f, 1.2f), stoneTint);
            claim(pos, 0.6f);
        }
    }

    // ===== open grave where the ghosts rise out (replaces Bao's red "Start" sphere) =====
    void placeSpawnGrave()
    {
        Vector3 start = path[0];
        start.y = map.max.y;

        Vector3 dir = path[1] - path[0];          // the direction ghosts walk first
        dir.y = 0f;
        dir.Normalize();
        float faceRoad = Quaternion.LookRotation(dir).eulerAngles.y;

        // dirt mound right where they spawn
        if (spawnGraveMound != null)
            spawnScaled(spawnGraveMound, start, faceRoad, graveScale, new Color(0.55f, 0.45f, 0.4f));

        // big headstone just BEHIND the spawn (opposite of where they walk), facing down the road
        Vector3 stonePos = start - dir * 1.3f;
        spawnScaled(spawnGravestone, stonePos, faceRoad + spawnStoneFacingOffset, graveScale * spawnStoneScale, graveTint);

        // remove Bao's red debug sphere
        GameObject startSphere = GameObject.Find("Start");
        if (startSphere != null) Destroy(startSphere);

        claim(start, 2f);                         // keep other props away from the spawn
        claim(stonePos, 1f);
    }

    // ===== small warm light on top of a lantern =====
    void addLight(Vector3 spot)
    {
        GameObject obj = new GameObject("LanternLight");
        obj.transform.SetParent(transform);
        obj.transform.position = spot + Vector3.up * lanternHeight * 0.85f;

        Light light = obj.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = lanternColor;
        light.range = 3f;
        light.intensity = 2f;
    }

    // ===== rows of 2-4 gravestones facing the same way =====
    void placeGravePlots()
    {
        // one scale for every grave, based on the first one (put a normal standing gravestone first!)
        graveScale = graveHeight / measureHeight(gravestones[0]);

        int made = 0, tries = 0;
        while (made < plotCount && tries < maxTries)
        {
            tries++;
            Vector3 center = randomSpot(2f);
            if (blocked(center, 1.8f, roadGap)) continue;

            float facing = Random.Range(0f, 360f);
            Quaternion rot = Quaternion.Euler(0f, facing, 0f);
            int count = Random.Range(2, 5);                      // 2, 3 or 4 graves

            for (int g = 0; g < count; g++)
            {
                float offset = (g - (count - 1) / 2f) * 0.9f;   // spread them in a centered row, 0.9 apart
                Vector3 pos = center + rot * new Vector3(offset, 0f, 0f);
                placeGrave(pos, facing, graveScale * Random.Range(0.85f, 1.15f));
            }

            claim(center, 1.8f);
            made++;
        }
    }

    // ===== one normal grave, or (sometimes) a stacked monument =====
    void placeGrave(Vector3 pos, float facing, float scale)
    {
        // most graves: a single normal gravestone
        if (Random.value > monumentChance || monumentBases.Length == 0)
        {
            GameObject prefab = gravestones[Random.Range(0, gravestones.Length)];
            spawnScaled(prefab, pos, facing + Random.Range(-12f, 12f), scale, graveTint);
            return;
        }

        // monument: stack blocky stones, each one a bit smaller
        int levels = Random.Range(3, maxLevels + 1);              // 3 to maxLevels pieces tall
        Vector3 spot = pos;
        for (int i = 0; i < levels; i++)
        {
            bool lastPiece = (i == levels - 1);
            GameObject[] choices = (lastPiece && monumentTops.Length > 0) ? monumentTops : monumentBases;
            GameObject prefab = choices[Random.Range(0, choices.Length)];

            GameObject piece = spawnScaled(prefab, spot, facing + Random.Range(-6f, 6f), scale, graveTint);

            // line the stone's real center up with the stack (the model's pivot isn't always in the middle)
            Vector3 c = piece.GetComponentInChildren<Renderer>().bounds.center;
            piece.transform.position += new Vector3(pos.x - c.x, 0f, pos.z - c.z);

            // next piece sits exactly on top of this one, and is 25% smaller
            spot.y = piece.GetComponentInChildren<Renderer>().bounds.max.y;
            scale *= levelShrink;
        }
    }

    // ===== crooked pines, mostly hugging the map edges =====
    void placeTrees()
    {
        int made = 0, tries = 0;
        while (made < treeCount && tries < maxTries * 2)
        {
            tries++;
            Vector3 spot = randomSpot(0.5f);

            bool nearEdge = distanceToEdge(spot) < edgeBand;
            if (!nearEdge && Random.value > 0.15f) continue;     // 85% of middle spots get thrown away
            if (blocked(spot, 1.2f, roadGap + 0.5f)) continue;

            spawn(trees[Random.Range(0, trees.Length)], spot, Random.Range(0f, 360f), treeHeight * Random.Range(0.8f, 1.3f), treeTint);
            claim(spot, 1.2f);
            made++;
        }
    }

    // ===========
    //  helpers
    // ===========

    // place a model scaled to a target height (trees, lanterns)
    GameObject spawn(GameObject prefab, Vector3 pos, float yRot, float targetHeight, Color tint)
    {
        return spawnScaled(prefab, pos, yRot, targetHeight / measureHeight(prefab), tint);
    }

    // place a model with an exact scale factor (graves - keeps their sizes relative to each other)
    GameObject spawnScaled(GameObject prefab, Vector3 pos, float yRot, float scale, Color tint)
    {
        GameObject obj = Instantiate(prefab, pos, prefab.transform.rotation, transform);
        obj.transform.localScale *= scale;
        obj.transform.rotation = Quaternion.Euler(0f, yRot, 0f) * prefab.transform.rotation;

        foreach (Collider c in obj.GetComponentsInChildren<Collider>()) Destroy(c);   // decoration only

        // multiply every material's color by the tint (white = no change, darker = darker)
        foreach (Renderer rend in obj.GetComponentsInChildren<Renderer>())
            foreach (Material m in rend.materials)
                m.color *= tint;
        // added (Jal): remember this prop's footprint so the champion walks around it
        Bounds b = obj.GetComponentInChildren<Renderer>().bounds;
        foreach (Renderer rend in obj.GetComponentsInChildren<Renderer>()) b.Encapsulate(rend.bounds);
        obstacleSpots.Add(pos);
        obstacleRadii.Add(Mathf.Max(b.extents.x, b.extents.z) * obstacleScale);

        return obj;
    }

    // how tall is this model at its normal size?
    float measureHeight(GameObject prefab)
    {
        GameObject temp = Instantiate(prefab);
        float h = temp.GetComponentInChildren<Renderer>().bounds.size.y;
        Destroy(temp);
        return Mathf.Max(h, 0.001f);       // never divide by zero
    }

    Vector3 randomSpot(float margin)
    {
        return new Vector3(
            Random.Range(map.min.x + margin, map.max.x - margin),
            map.max.y,
            Random.Range(map.min.z + margin, map.max.z - margin));
    }

    // too close to the road, or overlapping something already placed?
    bool blocked(Vector3 spot, float radius, float roadDist)
    {
        for (int i = 0; i < path.Count - 1; i++)
            if (distanceToSegment(spot, path[i], path[i + 1]) < roadDist + radius) return true;

        for (int i = 0; i < usedSpots.Count; i++)
        {
            Vector3 d = spot - usedSpots[i];
            d.y = 0f;
            if (d.magnitude < radius + usedRadii[i]) return true;
        }
        return false;
    }

    void claim(Vector3 spot, float radius)
    {
        usedSpots.Add(spot);
        usedRadii.Add(radius);
    }

    float distanceToEdge(Vector3 p)
    {
        return Mathf.Min(p.x - map.min.x, map.max.x - p.x, p.z - map.min.z, map.max.z - p.z);
    }

    float distanceToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        p.y = 0f; a.y = 0f; b.y = 0f;
        Vector3 ab = b - a;
        if (ab.sqrMagnitude < 0.0001f) return Vector3.Distance(p, a);
        float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector3.Distance(p, a + ab * t);
    }
}