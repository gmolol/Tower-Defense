using System.Collections.Generic;
using UnityEngine;

// Main menu camera: films the road, the rift, the ghosts and the towers.
// Shots: glide along the road, follow the last stretch into the rift, circle the rift,
// chase a ghost, face a ghost head-on, and circle a tower in the middle of a fight.
// Glides smoothly between shots. Unscaled time keeps it moving while menu panels pause the game.
public class MenuCameraOrbit : MonoBehaviour
{
    [Header("What to film")]
    public PathGenerator pathGenerator;   // World → PathGen (the rift sits at the end of its path)

    [Header("Road shots")]
    public float shotLength = 8f;         // seconds per shot
    public float glideSpeed = 3f;         // how fast the camera travels along the road
    public float glideHeight = 4f;        // camera height above the road
    public float lookAhead = 7f;          // how far down the road it looks

    [Header("Rift shot")]
    public float riftDistance = 9f;
    public float riftHeight = 5f;

    [Header("Ghost & tower shots")]
    public float ghostAhead = 3f;         // face-off: how far in front of the ghost the camera waits
    public float towerDistance = 4.5f;    // circle size around a tower
    public float towerHeight = 2.2f;

    [Header("Feel")]
    public float smooth = 1.2f;           // glide speed between shots (lower = floatier)
    public float wideFov = 50f;
    public float closeFov = 40f;

    enum Shot { PathGlide, RiftApproach, RiftOrbit, ChaseGhost, GhostFaceOff, TowerAction }

    Camera cam;
    Shot shot = Shot.RiftOrbit;
    Transform subject;                    // the ghost or tower being filmed
    Enemy ghost;                          // set for the ghost shots
    List<Vector3> path;
    float pathLength, shotTime, spin, startDist;

    void Start()
    {
        cam = GetComponent<Camera>();
        spin = Random.Range(0f, 360f);
    }

    void LateUpdate()
    {
        if (path == null || path.Count < 2)   // wait for Bao's PathGenerator to build the road (also recovers after a recompile)
        {
            if (pathGenerator.path.Count < 2) return;
            path = pathGenerator.GetWorldPath();
            pathLength = 0f;
            for (int i = 0; i < path.Count - 1; i++) pathLength += Vector3.Distance(path[i], path[i + 1]);
            shot = Shot.RiftOrbit;            // always open on the rift
            shotTime = 0f;
            Pose(out Vector3 p0, out Vector3 l0);    // start in place, no glide
            transform.SetPositionAndRotation(p0, Quaternion.LookRotation(l0 - p0));
        }

        float dt = Time.unscaledDeltaTime;
        shotTime += dt;
        spin += dt;

        bool lostSubject = NeedsSubject(shot) && subject == null;   // the ghost died
        if (shotTime >= shotLength || lostSubject) NextShot();

        Pose(out Vector3 pos, out Vector3 look);
        pos.y += Mathf.Sin(Time.unscaledTime * 0.7f) * 0.2f;        // gentle handheld drift

        float k = 1f - Mathf.Exp(-smooth * dt);                      // smooth glide, same at any frame rate
        transform.position = Vector3.Lerp(transform.position, pos, k);
        transform.rotation = Quaternion.Slerp(transform.rotation,
                                              Quaternion.LookRotation(look - transform.position),
                                              Mathf.Min(1f, k * 2f));

        if (cam != null)
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, shot == Shot.PathGlide ? wideFov : closeFov, k);
    }

    // Where the camera wants to be (pos) and what it looks at (look) during the current shot
    void Pose(out Vector3 pos, out Vector3 look)
    {
        Vector3 rift = path[path.Count - 1];

        switch (shot)
        {
            case Shot.PathGlide:
            case Shot.RiftApproach:           // travel along the road, looking ahead down it
                float d = startDist + glideSpeed * shotTime;
                pos = PointAt(d) + Vector3.up * glideHeight;
                look = PointAt(d + lookAhead);
                break;

            case Shot.ChaseGhost:             // ride behind a ghost walking the road
                look = subject.position;
                pos = look + Quaternion.Euler(0f, spin * 8f, 0f) * new Vector3(0f, 4f, -6f);
                break;

            case Shot.GhostFaceOff:           // wait on the road ahead of the ghost, looking back at it
                look = subject.position + Vector3.up * 0.3f;
                pos = PointAt(ghost.distanceTravelled + ghostAhead);
                pos.y = subject.position.y + 1f;             // works for flying ghosts too
                break;

            case Shot.TowerAction:            // slow circle around a tower while it fights
                look = subject.position + Vector3.up;
                pos = look + Quaternion.Euler(0f, spin * 15f, 0f) * new Vector3(0f, towerHeight, -towerDistance);
                break;

            default:                          // slow circle around the rift
                look = rift + Vector3.up;
                pos = rift + Quaternion.Euler(0f, spin * 12f, 0f) * new Vector3(0f, riftHeight, -riftDistance);
                break;
        }
    }

    // Picks a different shot and what it films; falls back if there's nothing to film yet
    void NextShot()
    {
        Shot prev = shot;
        do shot = (Shot)Random.Range(0, 6); while (shot == prev);
        shotTime = 0f;
        subject = null;
        ghost = null;

        float travel = glideSpeed * shotLength;
        switch (shot)
        {
            case Shot.PathGlide:              // a random stretch of road
                startDist = Random.Range(0f, Mathf.Max(0f, pathLength - travel - lookAhead));
                break;

            case Shot.RiftApproach:           // the last stretch, ending just before the rift
                startDist = Mathf.Max(0f, pathLength - lookAhead - travel);
                break;

            case Shot.ChaseGhost:
            case Shot.GhostFaceOff:           // the ghost furthest back, so it lasts the whole shot
                float least = float.MaxValue;
                foreach (Enemy e in FindObjectsByType<Enemy>())
                    if (e.distanceTravelled < least) { least = e.distanceTravelled; ghost = e; }
                if (ghost != null) subject = ghost.transform;
                break;

            case Shot.TowerAction:            // the tower closest to a ghost, so it's mid-fight
                GameObject[] towers = GameObject.FindGameObjectsWithTag("Towers");
                Enemy[] enemies = FindObjectsByType<Enemy>();
                float best = float.MaxValue;
                foreach (GameObject t in towers)
                    foreach (Enemy e in enemies)
                    {
                        float dist = (t.transform.position - e.transform.position).sqrMagnitude;
                        if (dist < best) { best = dist; subject = t.transform; }
                    }
                if (subject == null && towers.Length > 0) subject = towers[Random.Range(0, towers.Length)].transform;
                break;
        }

        if (NeedsSubject(shot) && subject == null) shot = Shot.RiftOrbit;
    }

    static bool NeedsSubject(Shot s) => s == Shot.ChaseGhost || s == Shot.GhostFaceOff || s == Shot.TowerAction;

    // The point this far along the road (clamped to its ends)
    Vector3 PointAt(float dist)
    {
        for (int i = 0; i < path.Count - 1; i++)
        {
            float seg = Vector3.Distance(path[i], path[i + 1]);
            if (dist <= seg) return Vector3.Lerp(path[i], path[i + 1], dist / seg);
            dist -= seg;
        }
        return path[path.Count - 1];
    }
}