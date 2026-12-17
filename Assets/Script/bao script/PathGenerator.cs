using NUnit.Framework;
using System.Collections.Generic;
using System.Text;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Timeline;
using UnityEngine.UI;
using UnityEngine.UIElements;

public class PathGenerator : MonoBehaviour
{
    [Header("Map")]
    public GameObject map;
    public float edgeInset = 1f;     // keeps path tiles off the map's edge (half a grid cell) - added by Gmo
    public float bottomInset = 10f;   // added (Jal): keeps the path off the near edge so it stays above the card bar
    public float topInset = 5f;       // added (Jal): keeps the path off the far edge, under the wave banner
    MeshRenderer mr;
    float map_length;
    float map_width;
    public GameObject guideParent;


    [Header("Grid")]
    int row;
    int col;
    Vector3[,] posMatrix;
    List<(float x, float z)> posList = new List<(float, float)>();



    

    [Header("Path Generations")]
    [UnityEngine.Range(1, 10)]
    public int forwardWeight = 3;
    public int minLength = 20;
    public bool noTouching = true;
    public int maxAttempts =  100;
    public List<Vector2Int> path = new List<Vector2Int>();
    HashSet<Vector2Int> onPath = new HashSet<Vector2Int>();
    Vector2Int startNode;
    Vector2Int endNode;

    [Header("Crossings - added by Gmo")]
    public bool allowCrossings = false;                        // let the path loop back and cross over itself (Bloons style)
    [UnityEngine.Range(0, 5)] public int backWeight = 1;       // how often it may step left (needed to loop back)
    [UnityEngine.Range(1, 10)] public int crossingWeight = 6;  // how strongly it takes a crossing when one is possible
    public int maxCrossings = 2;
    public int minCrossings = 1;                               // try for at least this many (falls back if it can't)
    int crossings;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        mr = map.GetComponent<MeshRenderer>();
        map_length = mr.bounds.size.x;
        map_width = mr.bounds.size.z;


        initializeMatrix();

        makeGrid();
        pickStartEnd();
        generatePath();
        drawPath();
        
    }



    // Debug print the size of the platform
    public void printSize() 
    {
        print("Length: " + map_length.ToString());
        print("Width: " + map_width.ToString());
    }


    // initialize matrix with columns and row

    /* ================================
                GRID STUFF 
       ================================ */
    // divide the platform into grid
    void makeGrid() 
    {
        // top left/ starting location
        // (moved in by edgeInset so the path stays fully on the map - added by Gmo)

        float start_x = map.transform.position.x - map_length / 2 + edgeInset;
        float start_z = map.transform.position.z + map_width / 2 - topInset;      // changed (Jal): was edgeInset

        float end_x = map.transform.position.x + map_length / 2 - edgeInset;
        float end_z = map.transform.position.z - map_width / 2 + bottomInset;     // changed (Jal): was edgeInset
        



        (float x, float z) pos;
        Vector3 start_pos = new Vector3(start_x, map.transform.position.y + 0.5f, start_z);
        Vector3 start_pos_z = new Vector3(start_x, map.transform.position.y + 0.5f, start_z);

        int c = 0;
        int r = 0;
        while (start_pos.z >= end_z) 
        {
            c = 0;
            start_pos = start_pos_z;
            while (start_pos.x <= end_x) 
            {
                pos = (start_pos.x, start_pos.z);
                posMatrix[c, r] = new Vector3(start_pos.x, map.transform.position.y + 0.5f, start_pos.z);
                start_pos = start_pos + new Vector3(2, 0, 0);
                
                c++;
                posList.Add(pos);
                
            }

            r++;
            start_pos_z = start_pos_z - new Vector3(0, 0, 2);
        }
    }

    // DEBUG ONLY
    public void makeGuide() 
    {
        foreach (var position in posList)
        {
            Debug.Log($"x: {position.x}, z: {position.z}");


            GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            tmp.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
            tmp.transform.position = new Vector3(position.x, map.transform.position.y + 0.5f, position.z);
            tmp.transform.SetParent(guideParent.transform);
        }
    }


    /* ================================
                MATRIX STUFF 
       ================================ */
    private void initializeMatrix()
    {
        // same inset as makeGrid (added by Gmo)
        float start_x = map.transform.position.x - map_length / 2 + edgeInset;
        float start_z = map.transform.position.z + map_width / 2 - topInset;      // changed (Jal): must match makeGrid

        float end_x = map.transform.position.x + map_length / 2 - edgeInset;
        float end_z = map.transform.position.z - map_width / 2 + bottomInset;     // changed (Jal): must match makeGrid

        Vector3 start_pos = new Vector3(start_x, map.transform.position.y + 0.5f, start_z);
        Vector3 start_pos_z = new Vector3(start_x, map.transform.position.y + 0.5f, start_z);


        while (start_pos.z >= end_z)
        {
            start_pos = start_pos_z;
            int c = 0;
            while (start_pos.x <= end_x)
            {
                c++;
                start_pos = start_pos + new Vector3(2, 0, 0);
            }
            col = c;
            start_pos_z = start_pos_z - new Vector3(0, 0, 2);
            row++;
        }

        posMatrix = new Vector3[col, row];
    }

    // DEBUG ONLY
    public void printMatrix() 
    {
        StringBuilder sb = new StringBuilder();
        int c = posMatrix.GetLength(0);
        int r = posMatrix.GetLength(1);

        Debug.Log($"{r} {c}");

        for (int i = 0; i < r; i++) 
        {
            for (int j = 0; j < c; j++) 
            {
                sb.Append(posMatrix[j, i]);
                sb.Append("\t");

            }
            sb.AppendLine();

        }

        Debug.Log(sb.ToString());
    }

    // DEBUG FUNCTION
    public void genKey(string a) 
    {
        
        string[] part = a.Split(",");
        int c = int.Parse(part[0]);
        int r = int.Parse(part[1]);
        print(posMatrix[c, r]);
        GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        tmp.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        tmp.transform.position = posMatrix[c,r];
        tmp.transform.SetParent(guideParent.transform);
    }

    // PICK A START AND END NODE ANDF SAVE IT +  CREATE A DEBUG SPHERE
    public void pickStartEnd() 
    {
        print(row);
        print(col);
        startNode = new Vector2Int(0, Random.Range(0, row));
        endNode = new Vector2Int(col-1, Random.Range(0, row));

        
        makeNode(startNode,"Start");
        makeNode(endNode,"End");
    }

    // pass in a position as a vector 2 and a name to create a sphere there, used by pick start and end
    void makeNode(Vector2Int n,string name)
    {
        GameObject tmp =   GameObject.CreatePrimitive(PrimitiveType.Sphere);
        tmp.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        tmp.transform.position = posMatrix[n.x, n.y];
        tmp.transform.name = name;
        //tmp.transform.SetParent(guideParent.transform);
        tmp.GetComponent<Renderer>().material.color = Color.red;
    }

    /* ================================
                Path STUFF 
       ================================ */

    /*
        For each attempt, start at a start node, pick an availiable position in the matrix in the surrounding forward area
        make sure it doesn't touch the already created path, not off path
        
     */
    public void generatePath()
    {
        List<Vector2Int> backup = null;   // a long-enough path without enough crossings, just in case (added by Gmo)

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            walk();

            if (path.Count >= minLength)
            {
                if (!allowCrossings || crossings >= minCrossings)
                {
                    Debug.Log($"Path found: {path.Count} nodes, {crossings} crossings (attempt {attempt + 1})");
                    return;
                }
                if (backup == null) backup = new List<Vector2Int>(path);
            }
        }

        // couldn't get enough crossings: use the backup path instead (added by Gmo)
        if (backup != null)
        {
            path = backup;
            onPath = new HashSet<Vector2Int>(backup);
            Debug.Log("No path with enough crossings found - using one without.");
            return;
        }

        // last resort: original behavior (no loops), which always finishes
        bool saved = allowCrossings;
        allowCrossings = false;
        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            walk();
            if (path.Count >= minLength) break;
        }
        allowCrossings = saved;

        if (path.Count < minLength)
            Debug.LogWarning("Could not reach minLength. Lower it, lower forwardWeight, or turn off noTouching.");
    }

    
    void walk()
    {
        path.Clear();
        onPath.Clear();
        crossings = 0;

        Vector2Int pos = startNode;
        path.Add(pos);
        onPath.Add(pos);

        int safety = row * col * 2;   // give up if it wanders too long (added by Gmo)

        while (pos != endNode)
        {
            if (--safety < 0) { path.Clear(); return; }

            if (pos.x == col - 1)
            {
                // last column: walk straight up or down to the end row
                int step = endNode.y > pos.y ? 1 : -1;
                pos = new Vector2Int(pos.x, pos.y + step);
                path.Add(pos);
                onPath.Add(pos);
                continue;
            }

            // each option is the list of cells that move adds (1 cell = normal step, 3 cells = a crossing)
            List<Vector2Int[]> options = new List<Vector2Int[]>();

            Vector2Int right = new Vector2Int(1, 0);
            Vector2Int up = new Vector2Int(0, -1);     // row 0 is the top
            Vector2Int down = new Vector2Int(0, 1);
            Vector2Int left = new Vector2Int(-1, 0);

            // right is always allowed (unless it's already road), added several times so the path favors moving forward
            Vector2Int r = pos + right;
            bool rightOk = allowCrossings ? canStep(r, pos) : (inGrid(r) && !onPath.Contains(r));
            if (rightOk) addOption(options, new[] { r }, forwardWeight);

            if (canStep(pos + up, pos)) addOption(options, new[] { pos + up }, 1);
            if (canStep(pos + down, pos)) addOption(options, new[] { pos + down }, 1);
            if (allowCrossings && canStep(pos + left, pos)) addOption(options, new[] { pos + left }, backWeight);

            // crossings (added by Gmo): step up to old road, straight over it, and land on the far side
            if (allowCrossings && crossings < maxCrossings)
            {
                foreach (Vector2Int d in new[] { right, up, down, left })
                    if (canCross(pos, d)) addOption(options, new[] { pos + d, pos + d * 2, pos + d * 3 }, crossingWeight);
            }

            if (options.Count == 0) { path.Clear(); return; }   // boxed in: throw this attempt away and retry

            Vector2Int[] move = options[Random.Range(0, options.Count)];
            if (move.Length == 3) crossings++;

            foreach (Vector2Int cell in move)
            {
                path.Add(cell);
                onPath.Add(cell);    // the crossing cell is already in onPath - adding it again is harmless
            }
            pos = move[move.Length - 1];
        }
    }

    
    bool canStep(Vector2Int cell, Vector2Int cameFrom)
    {
        if (!inGrid(cell)) return false;                      // off the grid (now checks left/right too - Gmo)
        if (onPath.Contains(cell)) return false;               // already used
        if (noTouching && touchesPath(cell, cameFrom)) return false;
        return true;
    }

    
    bool touchesPath(Vector2Int cell, Vector2Int cameFrom)
    {
        Vector2Int[] around = {
        new Vector2Int(1, 0), new Vector2Int(-1, 0),
        new Vector2Int(0, 1), new Vector2Int(0, -1)
    };

        foreach (Vector2Int d in around)
        {
            Vector2Int n = cell + d;
            if (n != cameFrom && onPath.Contains(n)) return true;
        }
        return false;
    }

    // ===== crossing check (added by Gmo) =====
    // from pos going direction d: a = free cell, c = old road, b = free cell on the far side
    bool canCross(Vector2Int pos, Vector2Int d)
    {
        Vector2Int a = pos + d;
        Vector2Int c = a + d;
        Vector2Int b = c + d;
        Vector2Int side = new Vector2Int(d.y, d.x);        // 90 degrees from our direction

        if (!inGrid(a) || !inGrid(b)) return false;
        if (onPath.Contains(a) || !onPath.Contains(c) || onPath.Contains(b)) return false;

        // the old road must run straight across us at c (a "+"), not turn there
        if (!onPath.Contains(c + side) || !onPath.Contains(c - side)) return false;

        // the approach cell may only touch the road straight ahead of it
        if (onPath.Contains(a + side) || onPath.Contains(a - side)) return false;

        // the landing cell has to be clear (the crossing behind it doesn't count)
        if (noTouching && touchesPath(b, c)) return false;
        return true;
    }

    bool inGrid(Vector2Int c)
    {
        return c.x >= 0 && c.x < col && c.y >= 0 && c.y < row;
    }

    // add the same move several times = a higher chance it gets picked
    void addOption(List<Vector2Int[]> options, Vector2Int[] cells, int weight)
    {
        for (int i = 0; i < weight; i++) options.Add(cells);
    }

    
    public void drawPath()
    {
        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector3 a = posMatrix[path[i].x, path[i].y];
            Vector3 b = posMatrix[path[i + 1].x, path[i + 1].y];
            Debug.DrawLine(a, b, Color.red, 100f);


        }
        visualizePath();
    }

    public void visualizePath() 
    {
        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector3 a = posMatrix[path[i].x, path[i].y];
            Vector3 b = posMatrix[path[i + 1].x, path[i + 1].y];

            a.y = map.transform.position.y + 0.1f;
            b.y = map.transform.position.y + 0.1f;

            GameObject road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.transform.position = (a + b) / 2f;
            road.transform.rotation = Quaternion.LookRotation(b - a);
            road.transform.localScale = new Vector3(1f,0.2f,Vector3.Distance(a, b) + 1f);
            road.transform.parent = guideParent.transform;
            road.layer = 6;
        }
    }
    // added by gmo:
    // returns the path as world positions for enemies to walk it
    public List<Vector3> GetWorldPath()
    {
        List<Vector3> points = new List<Vector3>();
        foreach (Vector2Int p in path)
            points.Add(posMatrix[p.x, p.y]);
        return points;
    }
}