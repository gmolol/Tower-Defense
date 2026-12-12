using System.Collections.Generic;
using UnityEngine;

// Spawns the champion picked in the main menu in front of the rift, makes it playable,
// gives it a marker so it's easy to spot, and tells the camera to follow it.
public class ChampionSpawner : MonoBehaviour
{
    public PathGenerator pathGenerator;
    public InputManager inputManager;
    public LayerMask groundMask;            // board + road + hill pads
    public float championScale = 0.7f;      // Mixamo characters are life-size; shrink to fit the board
    public CharacterData testChampion;      // used when you press Play in MainScene without picking one

    [Header("Movement")]
    public float moveSpeed = 7f;
    public float sprintMultiplier = 1.6f;   // hold Shift

    [Header("Indicator")]
    public Material ringMaterial;           // e.g. M_Ring_Legend (gold)
    public Material gemMaterial;            // e.g. M_Flash (glowing)

    bool spawned;

    void Update()
    {
        if (spawned || pathGenerator.path.Count < 2) return;   // wait for the road
        spawned = true;

        CharacterData c = PlayerSelection.character != null ? PlayerSelection.character : testChampion;
        if (c == null || c.prefab == null) return;              // no champion: the camera works like before

        List<Vector3> path = pathGenerator.GetWorldPath();
        Vector3 end = path[path.Count - 1];
        Vector3 back = end - path[path.Count - 2]; back.y = 0f; back.Normalize();
        Bounds map = pathGenerator.map.GetComponent<Renderer>().bounds;

        Vector3 pos = end - back * 3f;          // a few steps down the road from the rift
        pos.y = map.max.y;
        GameObject champ = Instantiate(c.prefab, pos, Quaternion.LookRotation(-back));   // facing the incoming ghosts
        champ.transform.localScale *= championScale;

        ChampionController ctrl = champ.AddComponent<ChampionController>();
        ctrl.Init(inputManager, map, groundMask);
        ctrl.moveSpeed = moveSpeed;
        ctrl.sprintMultiplier = sprintMultiplier;

        ChampionMarker marker = champ.AddComponent<ChampionMarker>();
        marker.ringMaterial = ringMaterial;
        marker.gemMaterial = gemMaterial;

        inputManager.follow = champ.transform;

        Animator anim = champ.GetComponentInChildren<Animator>();
        if (anim != null) anim.SetTrigger("Wave");                // greets the player at the start
    }
}