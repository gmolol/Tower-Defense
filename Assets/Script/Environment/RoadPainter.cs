using UnityEngine;

// ===================================================================
// RoadPainter 
// Bao's PathGenerator builds the road tiles when the game starts.
// This waits for them, then gives every tile the dirt material.
// ===================================================================
public class RoadPainter : MonoBehaviour
{
    public PathGenerator pathGenerator;
    public Material roadMaterial;

    bool painted;

    void Update()
    {
        if (painted) return;
        if (pathGenerator.GetWorldPath().Count == 0) return;   // road not built yet, try next frame

        // Bao puts every road tile inside guideParent, so recolor all of its children
        foreach (Transform tile in pathGenerator.guideParent.transform)
        {
            Renderer r = tile.GetComponent<Renderer>();
            if (r != null) r.material = roadMaterial;
        }
        painted = true;
    }
}