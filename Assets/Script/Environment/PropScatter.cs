using System.Collections.Generic;
using UnityEngine;

// ===================================================================
// PropScatter
// After the road and hills exist, decorates the map with Kenney props:
//  - grave plots (little rows of gravestones)
//  - lanterns along the road (with a small warm light)
//  - crooked pines, mostly near the map edges
//  - iron fences around some grave plots, with a gap for a gate (Gmo)
//  - a couple of big landmarks (crypt, obelisk) so each map has a centerpiece (Gmo)
//  - a fenced cemetery around the spawn: the ghosts rise from here, the road leaves through a gate (Gmo)
//  - small clutter placed NEXT TO things, so nothing looks random (Gmo):
//      grass clumps and grass around hills, mushrooms/stumps/logs at tree bases,
//      candles at graves, broken stones near grave plots, pumpkins at the cemetery gate,
//      shovels inside the cemetery, and a few grass tufts out in the open
//  - plots and landmarks pick the emptiest free spot, so the map fills evenly (Gmo)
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

    [Header("Plot Fences")]                   // (Gmo)
    public GameObject[] fencePieces;          // iron-fence, iron-fence-damaged
    [Range(0f, 1f)] public float fenceChance = 0.6f;   // chance a grave plot gets a fence
    public float fenceHeight = 0.8f;
    public float fenceFacingOffset = 0f;      // set to 90 if the fence pieces point across the side instead of along it

    [Header("Landmarks")]                     // (Gmo)
    public GameObject[] landmarks;            // crypt-small, pillar-obelisk
    public int landmarkCount = 2;
    public float landmarkHeight = 3f;
    public float landmarkFacingOffset = 0f;   // flip to 180 if the crypt's door faces away from the camera

    [Header("Spawn Cemetery")]                // (Gmo)
    public bool spawnCemetery = true;
    public float yardBack = 2.2f;             // how far the yard reaches BEHIND the spawn
    public float yardFront = 5f;              // how far it reaches along the road
    public float yardHalfWidth = 3.2f;        // how far it reaches to each side of the road
    [Range(0f, 1f)] public float yardFullness = 0.75f;   // chance each grave spot is used
    public GameObject[] yardExtras;           // crypt-a, coffin-old: sometimes used instead of a gravestone
    [Range(0f, 1f)] public float yardExtraChance = 0.2f;

    [Header("Clutter (small props)")]         // (Gmo)
    public bool clutter = true;
    public Color clutterTint = new Color(0.75f, 0.75f, 0.75f);
    public GameObject[] grassTufts;           // grass_large
    public float grassHeight = 0.35f;
    [Range(0f, 1f)] public float roadGrass = 0f;      // chance of a tuft at each spot along the road (0 = off)
    public int openGrass = 20;                // grass CLUMPS (2-4 tufts each) in open ground
    public GameObject[] treeBits;             // mushroom_redGroup, stump_old, trunk, log
    public float treeBitHeight = 0.45f;       // clutter sizes are the prop's LONGEST side (so logs stay short)
    [Range(0f, 1f)] public float treeBitChance = 0.5f;
    public GameObject[] candles;              // candle-multiple
    public float candleHeight = 0.3f;
    [Range(0f, 1f)] public float candleChance = 0.3f;
    public GameObject[] graveDebris;          // gravestone-debris, debris
    public float debrisHeight = 0.35f;
    [Range(0f, 1f)] public float debrisChance = 0.6f;
    public GameObject[] gatePumpkins;         // pumpkin-carved
    public float pumpkinHeight = 0.45f;
    public GameObject[] yardTools;            // shovel-dirt
    public float toolHeight = 0.6f;
    public int toolCount = 2;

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

    // remembered for the clutter (Gmo)
    List<Vector3> solidSpots = new List<Vector3>();  // trunks, graves, landmarks: clutter must not sit inside these
    List<float> solidRadii = new List<float>();
    List<Vector3> treeSpots = new List<Vector3>();
    List<Vector3> graveSpots = new List<Vector3>();
    List<Vector3> plotCenters = new List<Vector3>();
    List<Vector3> yardSpots = new List<Vector3>();
    List<Vector3> gateSpots = new List<Vector3>();   // where the road goes through the cemetery fence
    List<Vector3> gateDirs = new List<Vector3>();    // the fence's direction there
    List<Vector3> clutterSpots = new List<Vector3>();
    Vector3 yardCenter;                              // middle of the spawn cemetery (pumpkins go on the outside of its gate)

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
        if (spawnCemetery) placeSpawnCemetery();  // (Gmo)
        placeLanterns();
        placeLandmarks();                         // big pieces first, while there's still room (Gmo)
        placeGravePlots();
        placeTrees();
        if (clutter) placeClutter();              // last, so it can sit next to everything else (Gmo)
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

        solid(start, 0.8f);                       // (Gmo) no clutter on the spawn mound
        claim(start, spawnCemetery ? 1f : 2f);    // keep other props away from the spawn (smaller when the cemetery fills around it - Gmo)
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

        for (int made = 0; made < plotCount; made++)
        {
            // decide first if this plot gets a fence, because a fenced plot needs more room (Gmo)
            bool fenced = fencePieces != null && fencePieces.Length > 0 && Random.value < fenceChance;
            float room = fenced ? 2.6f : 1.8f;

            // pick the emptiest of several free spots, so plots spread out instead of bunching up (Gmo)
            if (!roomiestSpot(2f, room, roadGap, out Vector3 center)) break;   // map is full

            float facing = Random.Range(0f, 360f);
            Quaternion rot = Quaternion.Euler(0f, facing, 0f);
            int count = Random.Range(2, 5);                      // 2, 3 or 4 graves

            for (int g = 0; g < count; g++)
            {
                float offset = (g - (count - 1) / 2f) * 0.9f;   // spread them in a centered row, 0.9 apart
                Vector3 pos = center + rot * new Vector3(offset, 0f, 0f);
                placeGrave(pos, facing, graveScale * Random.Range(0.85f, 1.15f));
                graveSpots.Add(pos);                             // (Gmo) candles go here later
                solid(pos, 0.4f);
            }
            plotCenters.Add(center);                             // (Gmo) broken stones go around here later

            // rectangle around the row: as wide as the row plus a margin, a bit deeper than a grave (Gmo)
            if (fenced)
                placeFence(center, facing, (count - 1) * 0.45f + 0.8f, 0.9f);

            claim(center, room);
        }
    }

    // ===== iron fence around a grave plot (Gmo) =====
    // walks the 4 sides of a rectangle and lines fence pieces up along each side.
    // the middle piece of the front side is left out = the gate.
    void placeFence(Vector3 center, float facing, float halfW, float halfD)
    {
        Quaternion rot = Quaternion.Euler(0f, facing, 0f);

        // corners in the plot's own space (x = along the row, z = front/back), turned to match the plot
        Vector3[] corners =
        {
            center + rot * new Vector3(-halfW, 0f, -halfD),   // front-left
            center + rot * new Vector3( halfW, 0f, -halfD),   // front-right
            center + rot * new Vector3( halfW, 0f,  halfD),   // back-right
            center + rot * new Vector3(-halfW, 0f,  halfD),   // back-left
        };

        float scale = fenceHeight / measureHeight(fencePieces[0]);
        float pieceLen = measureLength(fencePieces[0], out bool alongZ) * scale;

        for (int side = 0; side < 4; side++)
        {
            Vector3 a = corners[side];
            Vector3 b = corners[(side + 1) % 4];

            // the front side (side 0) leaves its middle piece out = the gate
            int pieces = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / pieceLen - 0.15f));
            int gate = (side == 0 && pieces >= 2) ? pieces / 2 : -1;
            fenceLine(a, b, scale, pieceLen, alongZ, gate, false);
        }
    }

    // ===== fenced cemetery around the spawn (Gmo) =====
    // a rectangle lined up with the first stretch of road:
    //   forward = the way the ghosts walk first, side = across the road.
    // graves fill both sides of the road inside it, and a fence goes around it.
    // the gate is automatic: any fence piece that would sit on the road is skipped.
    void placeSpawnCemetery()
    {
        Vector3 start = path[0];
        start.y = map.max.y;

        Vector3 forward = path[1] - path[0];
        forward.y = 0f;
        forward.Normalize();
        Vector3 side = new Vector3(-forward.z, 0f, forward.x);     // 90 degrees from forward

        // ----- 1. graves: rows along both sides of the road -----
        for (float along = -yardBack + 0.8f; along <= yardFront - 0.8f; along += 1.1f)
        {
            for (int s = -1; s <= 1; s += 2)                         // left side, then right side
            {
                for (float across = 1.7f; across <= yardHalfWidth - 0.6f; across += 1.1f)
                {
                    if (Random.value > yardFullness) continue;       // leave some gaps so it looks natural

                    Vector3 pos = start + forward * along + side * (s * across);
                    pos += new Vector3(Random.Range(-0.15f, 0.15f), 0f, Random.Range(-0.15f, 0.15f));
                    if (!onMap(pos, 0.5f)) continue;
                    if (blocked(pos, 0.4f, 0.9f)) continue;          // the road may bend inside the yard

                    // graves face the road, like an avenue
                    float faceRoad = Quaternion.LookRotation(-side * s).eulerAngles.y;

                    if (yardExtras != null && yardExtras.Length > 0 && Random.value < yardExtraChance)
                        spawnScaled(yardExtras[Random.Range(0, yardExtras.Length)], pos,
                                    faceRoad + Random.Range(-8f, 8f), graveScale, graveTint);
                    else
                        placeGrave(pos, faceRoad, graveScale * Random.Range(0.85f, 1.1f));

                    claim(pos, 0.45f);
                    solid(pos, 0.4f);                                // (Gmo)
                    yardSpots.Add(pos);
                }
            }
        }

        // ----- 2. fence around the whole yard -----
        if (fencePieces != null && fencePieces.Length > 0)
        {
            Vector3[] corners =
            {
                start - forward * yardBack - side * yardHalfWidth,   // back-left
                start + forward * yardFront - side * yardHalfWidth,  // front-left
                start + forward * yardFront + side * yardHalfWidth,  // front-right
                start - forward * yardBack + side * yardHalfWidth,   // back-right
            };

            float scale = fenceHeight / measureHeight(fencePieces[0]);
            float pieceLen = measureLength(fencePieces[0], out bool alongZ) * scale;

            for (int i = 0; i < 4; i++)
                fenceLine(corners[i], corners[(i + 1) % 4], scale, pieceLen, alongZ, -1, true);
        }

        // keep everything else out of the yard: a circle in the middle + the 4 corners
        Vector3 middle = start + forward * (yardFront - yardBack) / 2f;
        yardCenter = middle;
        claim(middle, Mathf.Max(yardHalfWidth, (yardFront + yardBack) / 2f));
        claim(start - forward * yardBack - side * yardHalfWidth, 1f);
        claim(start + forward * yardFront - side * yardHalfWidth, 1f);
        claim(start + forward * yardFront + side * yardHalfWidth, 1f);
        claim(start - forward * yardBack + side * yardHalfWidth, 1f);
    }

    // ===== a straight line of fence pieces from a to b (Gmo) =====
    // gateIndex: which piece to leave out (-1 = none).
    // skipBlocked: also leave out pieces that land on the road, off the map, or inside a hill.
    void fenceLine(Vector3 a, Vector3 b, float scale, float pieceLen, bool alongZ, int gateIndex, bool skipBlocked)
    {
        Vector3 dir = b - a;
        float len = dir.magnitude;
        dir /= len;

        int n = Mathf.Max(1, Mathf.CeilToInt(len / pieceLen - 0.15f));
        float yaw = Quaternion.LookRotation(dir).eulerAngles.y + (alongZ ? 0f : -90f) + fenceFacingOffset;

        for (int i = 0; i < n; i++)
        {
            if (i == gateIndex) continue;

            Vector3 mid = a + dir * (len * (i + 0.5f) / n);
            if (skipBlocked)
            {
                if (!onMap(mid, 0.3f)) continue;
                if (onRoad(mid, 1.1f)) { gateSpots.Add(mid); gateDirs.Add(dir); continue; }   // road goes through = gate (Gmo)
                if (inHill(mid)) continue;
            }

            GameObject prefab = fencePieces[Random.Range(0, fencePieces.Length)];
            GameObject piece = spawnScaled(prefab, mid, yaw, scale, graveTint);

            // the model's pivot may be at one end, so slide its real center onto the spot
            Vector3 c = piece.GetComponentInChildren<Renderer>().bounds.center;
            piece.transform.position += new Vector3(mid.x - c.x, 0f, mid.z - c.z);

            solid(mid, Mathf.Max(0.4f, pieceLen * 0.5f));       // clutter stays off the fence line (Gmo)
        }
    }

    // is this spot within dist of the road's center line? (road half-width is 0.9) (Gmo)
    bool onRoad(Vector3 p, float dist)
    {
        for (int i = 0; i < path.Count - 1; i++)
            if (distanceToSegment(p, path[i], path[i + 1]) < dist) return true;
        return false;
    }

    // is this spot inside a hill? (Gmo)
    bool inHill(Vector3 p)
    {
        for (int i = 0; i < hillGenerator.hillCenters.Count; i++)
        {
            Vector3 d = p - hillGenerator.hillCenters[i];
            d.y = 0f;
            if (d.magnitude < hillGenerator.hillRadii[i]) return true;
        }
        return false;
    }

    // is this spot on the ground (with a margin from the edge)?
    bool onMap(Vector3 p, float margin)
    {
        return p.x > map.min.x + margin && p.x < map.max.x - margin &&
               p.z > map.min.z + margin && p.z < map.max.z - margin;
    }

    // ===== small props, each one placed next to something it belongs with (Gmo) =====
    void placeClutter()
    {
        // 1. grass tufts along both edges of the road
        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector3 a = path[i], b = path[i + 1];
            Vector3 dir = b - a; dir.y = 0f;
            float len = dir.magnitude;
            if (len < 0.01f) continue;
            dir /= len;
            Vector3 side = new Vector3(-dir.z, 0f, dir.x);

            for (float t = 0f; t < len; t += 1.3f)
                for (int s = -1; s <= 1; s += 2)
                    if (Random.value < roadGrass)
                        putClutter(grassTufts, a + dir * t + side * (s * Random.Range(1.15f, 1.6f)), grassHeight, clutterTint);
        }

        // 2. grass tufts around the bottom of each hill
        for (int i = 0; i < hillGenerator.hillCenters.Count; i++)
        {
            int n = Random.Range(3, 7);
            for (int k = 0; k < n; k++)
                putClutter(grassTufts, ring(hillGenerator.hillCenters[i], hillGenerator.hillRadii[i] + 0.2f, hillGenerator.hillRadii[i] + 0.8f),
                           grassHeight, clutterTint);
        }

        // 3. mushrooms, stumps and logs at tree bases
        foreach (Vector3 tree in treeSpots)
            if (Random.value < treeBitChance)
                putClutter(treeBits, ring(tree, 0.8f, 1.4f), treeBitHeight, clutterTint);

        // 4. candles next to graves (grave plots and the cemetery)
        foreach (Vector3 grave in graveSpots)
            if (Random.value < candleChance)
                putClutter(candles, ring(grave, 0.6f, 0.75f), candleHeight, Color.white);
        foreach (Vector3 grave in yardSpots)
            if (Random.value < candleChance)
                putClutter(candles, ring(grave, 0.6f, 0.75f), candleHeight, Color.white);

        // 5. broken old gravestones scattered around grave plots
        foreach (Vector3 plot in plotCenters)
            if (Random.value < debrisChance)
            {
                int n = Random.Range(1, 3);
                for (int k = 0; k < n; k++)
                    putClutter(graveDebris, ring(plot, 1.4f, 2.2f), debrisHeight, graveTint);
            }

        // 6. pumpkins on both sides of the cemetery gate, just OUTSIDE the fence
        for (int i = 0; i < gateSpots.Count && i < 2; i++)   // only the first 2 gate spots get pumpkins
        {
            Vector3 along = gateDirs[i];
            Vector3 outward = new Vector3(-along.z, 0f, along.x);           // 90 degrees from the fence
            Vector3 toGate = gateSpots[i] - yardCenter;
            if (Vector3.Dot(outward, toGate) < 0f) outward = -outward;    // make it point away from the yard

            Vector3 front = gateSpots[i] + outward * 0.9f;
            putClutter(gatePumpkins, front + along * 1.0f, pumpkinHeight, Color.white);
            putClutter(gatePumpkins, front - along * 1.0f, pumpkinHeight, Color.white);
        }

        // 7. shovels next to a few graves inside the cemetery (freshly dug)
        for (int k = 0; k < toolCount && yardSpots.Count > 0; k++)
            putClutter(yardTools, ring(yardSpots[Random.Range(0, yardSpots.Count)], 0.5f, 0.7f), toolHeight, clutterTint);

        // 8. small CLUMPS of grass out in the open (real grass grows in patches, not evenly)
        for (int k = 0; k < openGrass; k++)
        {
            Vector3 spot = randomSpot(1f);
            if (blocked(spot, 0.4f, 1.1f)) continue;        // stays out of plots, the cemetery, the rift circle

            int tufts = Random.Range(2, 5);                  // 2-4 tufts packed together
            for (int t = 0; t < tufts; t++)
                putClutter(grassTufts, ring(spot, 0f, 0.5f), grassHeight, clutterTint, 0.2f);
        }
    }

    // place one random prop from the set, if the spot is free (Gmo)
    // size = the prop's LONGEST side, not its height, so a flat log comes out as long as
    // a stump is tall, instead of being stretched until it's 0.9 tall (and 4 units long)
    void putClutter(GameObject[] set, Vector3 pos, float size, Color tint, float gap = 0.35f)
    {
        if (set == null || set.Length == 0) return;
        pos.y = map.max.y;

        GameObject prefab = set[Random.Range(0, set.Length)];
        float scale = size * Random.Range(0.8f, 1.25f) / measureSize(prefab);

        // how far this prop reaches from its center, so longer ones need more room
        float reach = measureSize(prefab) * scale * 0.5f;
        if (!clutterFree(pos, Mathf.Max(gap, reach))) return;

        spawnScaled(prefab, pos, Random.Range(0f, 360f), scale, tint, false);
        clutterSpots.Add(pos);
    }

    // clutter can go here: on the map, off the road, not inside a hill/tree/grave, not on other clutter (Gmo)
    bool clutterFree(Vector3 p, float gap)
    {
        if (!onMap(p, 0.4f)) return false;
        if (onRoad(p, 1.05f)) return false;
        if (inHill(p)) return false;

        for (int i = 0; i < solidSpots.Count; i++)
        {
            Vector3 d = p - solidSpots[i]; d.y = 0f;
            if (d.magnitude < solidRadii[i] + gap * 0.5f) return false;   // bigger props keep more distance
        }
        for (int i = 0; i < clutterSpots.Count; i++)
        {
            Vector3 d = p - clutterSpots[i]; d.y = 0f;
            if (d.magnitude < gap) return false;
        }
        return true;
    }

    // random point in a ring around center (between minR and maxR away) (Gmo)
    Vector3 ring(Vector3 center, float minR, float maxR)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float r = Random.Range(minR, maxR);
        return center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * r;
    }

    // remember something clutter must stay out of (Gmo)
    void solid(Vector3 spot, float radius)
    {
        solidSpots.Add(spot);
        solidRadii.Add(radius);
    }

    // ===== a couple of big centerpieces (crypt, obelisk), away from the road (Gmo) =====
    void placeLandmarks()
    {
        if (landmarks == null || landmarks.Length == 0) return;

        int first = Random.Range(0, landmarks.Length);     // random starting landmark each game
        for (int made = 0; made < landmarkCount; made++)
        {
            // the emptiest free spot, so landmarks land in open areas (Gmo)
            if (!roomiestSpot(7f, 2.2f, roadGap + 1f, out Vector3 spot)) break;

            // go around the list from a random start: no repeats until every landmark is used
            GameObject prefab = landmarks[(first + made) % landmarks.Length];

            // roughly face the camera (which looks toward +z), so the front is visible
            float yaw = 180f + Random.Range(-35f, 35f) + landmarkFacingOffset;
            spawn(prefab, spot, yaw, landmarkHeight * Random.Range(0.9f, 1.1f), graveTint);

            claim(spot, 2.2f);
            solid(spot, 1.6f);                                   // (Gmo)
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
            solid(spot, 0.6f);                                   // (Gmo)
            treeSpots.Add(spot);
            made++;
        }
    }

    // ===========
    //  helpers
    // ===========

    // place a model scaled to a target height (trees, lanterns)
    GameObject spawn(GameObject prefab, Vector3 pos, float yRot, float targetHeight, Color tint, bool blocksChampion = true)
    {
        return spawnScaled(prefab, pos, yRot, targetHeight / measureHeight(prefab), tint, blocksChampion);
    }

    // place a model with an exact scale factor (graves - keeps their sizes relative to each other)
    // blocksChampion = false for tiny clutter, so the champion can walk over grass and candles (Gmo)
    GameObject spawnScaled(GameObject prefab, Vector3 pos, float yRot, float scale, Color tint, bool blocksChampion = true)
    {
        GameObject obj = Instantiate(prefab, pos, prefab.transform.rotation, transform);
        obj.transform.localScale *= scale;
        obj.transform.rotation = Quaternion.Euler(0f, yRot, 0f) * prefab.transform.rotation;

        foreach (Collider c in obj.GetComponentsInChildren<Collider>()) Destroy(c);   // decoration only

        // multiply every material's color by the tint (white = no change, darker = darker)
        foreach (Renderer rend in obj.GetComponentsInChildren<Renderer>())
            foreach (Material m in rend.materials)
                m.color *= tint;
        if (!blocksChampion) return obj;
        // added (Jal): remember this prop's footprint so the champion walks around it
        Bounds b = obj.GetComponentInChildren<Renderer>().bounds;
        foreach (Renderer rend in obj.GetComponentsInChildren<Renderer>()) b.Encapsulate(rend.bounds);
        obstacleSpots.Add(pos);
        obstacleRadii.Add(Mathf.Max(b.extents.x, b.extents.z) * obstacleScale);

        return obj;
    }

    // how tall is this model at its normal size?
    // remembered after the first time, since clutter asks about the same few models hundreds of times (Gmo)
    Dictionary<GameObject, float> heights = new Dictionary<GameObject, float>();
    float measureHeight(GameObject prefab)
    {
        if (heights.TryGetValue(prefab, out float known)) return known;

        GameObject temp = Instantiate(prefab);
        float h = temp.GetComponentInChildren<Renderer>().bounds.size.y;
        Destroy(temp);
        h = Mathf.Max(h, 0.001f);          // never divide by zero
        heights[prefab] = h;
        return h;
    }

    // longest side of this model in any direction (Gmo), remembered like measureHeight
    Dictionary<GameObject, float> sizes = new Dictionary<GameObject, float>();
    float measureSize(GameObject prefab)
    {
        if (sizes.TryGetValue(prefab, out float known)) return known;

        GameObject temp = Instantiate(prefab);
        Vector3 v = temp.GetComponentInChildren<Renderer>().bounds.size;
        Destroy(temp);
        float m = Mathf.Max(v.x, Mathf.Max(v.y, v.z), 0.001f);
        sizes[prefab] = m;
        return m;
    }

    // how long is this model's longest flat side? alongZ = true if that side runs along z (Gmo)
    float measureLength(GameObject prefab, out bool alongZ)
    {
        GameObject temp = Instantiate(prefab);
        Vector3 size = temp.GetComponentInChildren<Renderer>().bounds.size;
        Destroy(temp);
        alongZ = size.z > size.x;
        return Mathf.Max(Mathf.Max(size.x, size.z), 0.001f);
    }

    Vector3 randomSpot(float margin)
    {
        return new Vector3(
            Random.Range(map.min.x + margin, map.max.x - margin),
            map.max.y,
            Random.Range(map.min.z + margin, map.max.z - margin));
    }

    // ===== "best of several darts" (Gmo) =====
    // throws darts until it has a few FREE spots, then keeps the one farthest from everything
    // already placed. one dart = pure luck (things can bunch up and leave holes);
    // best of 12 = things spread out and fill the empty areas first.
    bool roomiestSpot(float margin, float radius, float roadDist, out Vector3 best)
    {
        best = Vector3.zero;
        float bestRoom = -1f;
        int found = 0;

        for (int tries = 0; tries < maxTries && found < 12; tries++)
        {
            Vector3 spot = randomSpot(margin);
            if (blocked(spot, radius, roadDist)) continue;
            found++;

            // room = distance to the edge of the nearest thing already placed
            // (the map edge counts too, otherwise everything would pick the empty corners)
            float room = distanceToEdge(spot);
            for (int i = 0; i < usedSpots.Count; i++)
            {
                Vector3 d = spot - usedSpots[i];
                d.y = 0f;
                room = Mathf.Min(room, d.magnitude - usedRadii[i]);
            }

            if (room > bestRoom)
            {
                bestRoom = room;
                best = spot;
            }
        }
        return found > 0;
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