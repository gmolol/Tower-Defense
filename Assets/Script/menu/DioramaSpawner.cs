using System.Collections.Generic;
using UnityEngine;

// Main menu backdrop: a live mini-game with the real towers, enemies, and the picked champion
public class DioramaSpawner : MonoBehaviour
{
    public PathGenerator pathGenerator;
    public UnitList units;                       // the same UnitList the game uses
    public List<EnemyData> enemyTypes = new List<EnemyData>();
    public Transform riftCore;                   // optional: moved to the end of the path
    public int towerCount = 6;
    public bool randomLevels = true;             // start towers at random upgrade levels
    public float interval = 1.5f;                // seconds between enemies
    public float championScale = 1.3f;           // champion stands out from the towers
    public float championAhead = 2f;   // added (Jal): how far in front of the rift the champion stands (along the path)
    public float championSide = 0f;    // added (Jal): shift left/right off the road center (0 = middle of the road)

    List<Vector3> path;
    List<Vector3> used;
    Bounds ground;
    float timer;
    CharacterData shownChampion;
    GameObject champion;

    static readonly Vector3[] sides = { Vector3.left * 2f, Vector3.right * 2f, Vector3.forward * 2f, Vector3.back * 2f };

    void Update()
    {
        if (path == null || path.Count < 2)
        {
            if (pathGenerator.path.Count < 2) return;   // wait for Bao's PathGenerator
            path = pathGenerator.GetWorldPath();
            used = new List<Vector3>(path);
            ground = pathGenerator.map.GetComponent<MeshRenderer>().bounds;
            if (riftCore != null) riftCore.position = path[path.Count - 1];
            PlaceTowers();
        }

        UpdateChampion();

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = interval;

        EnemyData ed = enemyTypes[Random.Range(0, enemyTypes.Count)];
        GameObject enemy = Instantiate(ed.enemyModel, path[0], Quaternion.identity);
        enemy.GetComponent<Enemy>().initializeEnemy(ed, path);
    }

    // Puts towers one grid cell beside random path points, mixing all unit types
    void PlaceTowers()
    {
        var pool = new List<UnitData>(units.unit_list);
        for (int i = 0; i < pool.Count; i++) { int j = Random.Range(i, pool.Count); (pool[i], pool[j]) = (pool[j], pool[i]); }

        for (int placed = 0, tries = 0; placed < towerCount && tries < 200; tries++)
        {
            Vector3 spot = path[Random.Range(1, path.Count - 1)] + sides[Random.Range(0, 4)];
            if (!Free(spot)) continue;
            SpawnTower(pool[placed % pool.Count], spot);
            used.Add(spot);
            placed++;
        }
    }

    // Same steps as Bao's placement code, so the tower fights for real
    void SpawnTower(UnitData ud, Vector3 spot)
    {
        Vector3 pos = new Vector3(spot.x, ground.max.y, spot.z);
        GameObject t = Instantiate(ud.unitModel, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        t.transform.position += Vector3.up * t.GetComponent<Renderer>().bounds.extents.y;   // sit on the board
        t.GetComponent<UnitStat>().initializeUnit(ud);
        t.tag = "Towers";                                   // TowerAttack only fights on tagged towers

        TowerAttack ta = t.GetComponent<TowerAttack>();
        if (ta != null && randomLevels) ta.level = Random.Range(0, ta.levels.Count);
    }

    // Shows the picked champion guarding the end of the path; swaps when the pick changes
    // Shows the picked champion guarding the rift in combat stance; swaps when the pick changes
    void UpdateChampion()
    {
        if (PlayerSelection.character == shownChampion) return;
        shownChampion = PlayerSelection.character;
        if (champion != null) Destroy(champion);
        if (shownChampion == null || shownChampion.prefab == null) return;

        // changed (Jal): stand on the path in front of the rift, facing the ghosts coming down it
        Vector3 end = path[path.Count - 1];
        Vector3 toPath = path[path.Count - 2] - end; toPath.y = 0f;
        toPath.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, toPath);
        Vector3 spot = end + toPath * championAhead + side * championSide;

        champion = Instantiate(shownChampion.prefab, new Vector3(spot.x, ground.max.y, spot.z), Quaternion.LookRotation(toPath));
        champion.transform.localScale *= championScale;

        // keep animating while a menu panel pauses the game, and start in the combat stance
        foreach (Animator a in champion.GetComponentsInChildren<Animator>())
        {
            a.updateMode = AnimatorUpdateMode.UnscaledTime;
            a.Play("Ready", 0, 0f);
        }
    }
    // On the board, not on the road, not on another tower
    bool Free(Vector3 spot)
    {
        bool onMap = Mathf.Abs(spot.x - ground.center.x) <= ground.extents.x
                  && Mathf.Abs(spot.z - ground.center.z) <= ground.extents.z;
        return onMap && !used.Exists(p => (p - spot).sqrMagnitude < 0.1f);
    }
}