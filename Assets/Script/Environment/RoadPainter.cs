using System.Collections.Generic;
using UnityEngine;

// ===================================================================
// RoadPainter - Gmo
// Bao's PathGenerator builds the road as straight boxes with square
// corners. This reshapes it Bloons-style: wider, rounded corners, and
// a stone border along the edges. Visual only - ghosts still walk the
// same center line, and Bao's code isn't changed.
// ===================================================================
public class RoadPainter : MonoBehaviour
{
    public PathGenerator pathGenerator;
    public Material roadMaterial;         // dirt
    public Material borderMaterial;       // stone edge
    public float roadWidth = 1.4f;
    public float borderWidth = 0.2f;      // how far the border sticks out on each side

    bool painted;

    void Update()
    {
        if (painted) return;

        List<Vector3> path = pathGenerator.GetWorldPath();
        if (path.Count == 0) return;          // road not built yet, try next frame
        painted = true;

        float roadY = 0f;

        // ===== 1. reshape Bao's tiles: wider, and ending exactly at each turn point =====
        foreach (Transform tile in pathGenerator.guideParent.transform)
        {
            Vector3 s = tile.localScale;
            tile.localScale = new Vector3(roadWidth, s.y, s.z - 1f);   // Bao added +1 length = the square overhang; remove it
            tile.GetComponent<Renderer>().material = roadMaterial;
            roadY = tile.position.y;

            // border: same tile, a bit wider and a bit lower, so it only shows along the edges
            GameObject edge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(edge.GetComponent<Collider>());
            edge.transform.SetParent(transform);
            edge.transform.position = tile.position + Vector3.down * 0.02f;
            edge.transform.rotation = tile.rotation;
            edge.transform.localScale = new Vector3(roadWidth + borderWidth * 2f, s.y, s.z - 1f);
            edge.GetComponent<Renderer>().material = borderMaterial;
        }

        // ===== 2. round discs at every point = smooth corners =====
        foreach (Vector3 p in path)
        {
            Vector3 pos = new Vector3(p.x, roadY, p.z);
            makeDisc(pos, roadWidth, roadMaterial, true);
            makeDisc(pos + Vector3.down * 0.02f, roadWidth + borderWidth * 2f, borderMaterial, false);
        }
    }

    // flat cylinder lying on the ground (a cylinder is 2 tall, so y scale 0.1 = 0.2 thick, same as the tiles)
    void makeDisc(Vector3 pos, float width, Material mat, bool solid)
    {
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.transform.SetParent(transform);
        disc.transform.position = pos;
        disc.transform.localScale = new Vector3(width, 0.1f, width);
        disc.GetComponent<Renderer>().material = mat;

        Destroy(disc.GetComponent<Collider>());
        if (solid)
        {
            disc.layer = 6;                          // same layer as the road, so towers can't be placed on corners
            disc.AddComponent<MeshCollider>();
        }
    }
}