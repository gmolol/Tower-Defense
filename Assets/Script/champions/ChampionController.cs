using UnityEngine;
using UnityEngine.InputSystem;

// The player's champion: WASD walks it around the map (relative to the camera), Shift sprints,
// it turns to face where it's going, plays Walk/Ready, slides around props, and stays on the board.
public class ChampionController : MonoBehaviour
{
    public float moveSpeed = 7f;
    public float sprintMultiplier = 1.6f; // hold Shift
    public float walkAnimSpeed = 4f;      // the move speed the walk animation was made for (keeps feet from sliding)
    public float turnSpeed = 720f;        // degrees per second
    public float radius = 0.4f;           // body size for bumping into things
    public bool blockHills = false;       // true = walk around hills instead of climbing them
    public bool blockTowers = true;       // true = can't walk through placed towers

    InputManager input;
    Bounds map;
    LayerMask ground;
    Animator anim;
    Transform cam;
    PropScatter props;
    HillGenerator hills;

    // Called by ChampionSpawner right after spawning
    public void Init(InputManager im, Bounds board, LayerMask groundMask)
    {
        input = im;
        map = board;
        ground = groundMask;
    }

    void Start()
    {
        anim = GetComponentInChildren<Animator>();
        cam = Camera.main.transform;
        props = FindFirstObjectByType<PropScatter>();
        hills = FindFirstObjectByType<HillGenerator>();

        Vector3 p = transform.position;
        p.y = GroundHeight(p);
        transform.position = p;
    }

    void Update()
    {
        Vector3 dir = Vector3.zero;
        Keyboard k = Keyboard.current;

        if (input.following)            // free camera (F) = the champion waits
        {
            Vector3 fwd = cam.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 right = cam.right; right.y = 0f; right.Normalize();
            if (k.wKey.isPressed) dir += fwd;
            if (k.sKey.isPressed) dir -= fwd;
            if (k.dKey.isPressed) dir += right;
            if (k.aKey.isPressed) dir -= right;
        }

        bool moving = dir.sqrMagnitude > 0.01f;
        float speed = moveSpeed * (k.leftShiftKey.isPressed ? sprintMultiplier : 1f);

        if (anim != null)
        {
            anim.SetBool("Moving", moving);
            anim.speed = moving ? speed / walkAnimSpeed : 1f;   // legs keep up with the faster walk
        }
        if (!moving) return;

        dir.Normalize();
        Vector3 p = transform.position + dir * speed * Time.deltaTime;
        p = AvoidObstacles(p);                                         // slide around props
        p.x = Mathf.Clamp(p.x, map.min.x + 0.5f, map.max.x - 0.5f);   // stay on the board
        p.z = Mathf.Clamp(p.z, map.min.z + 0.5f, map.max.z - 0.5f);
        p.y = GroundHeight(p);                                         // walk up onto hills and the road
        transform.position = p;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
    }

    // Height of whatever ground is under this spot (board, road or hill pad)
    float GroundHeight(Vector3 p)
    {
        if (Physics.Raycast(p + Vector3.up * 20f, Vector3.down, out RaycastHit hit, 50f, ground)) return hit.point.y;
        return map.max.y;
    }

    // Pushes the champion out of anything it walked into, so it slides around it
    Vector3 AvoidObstacles(Vector3 p)
    {
        if (props != null)
            for (int i = 0; i < props.obstacleSpots.Count; i++)
                p = PushOut(p, props.obstacleSpots[i], props.obstacleRadii[i]);

        if (hills != null && blockHills)
            for (int i = 0; i < hills.hillCenters.Count; i++)
                p = PushOut(p, hills.hillCenters[i], hills.hillRadii[i]);

        if (blockTowers)
            foreach (GameObject t in GameObject.FindGameObjectsWithTag("Towers"))
                if (t.transform.parent == null) p = PushOut(p, t.transform.position, 0.5f);   // skip the stat-window preview copy

        return p;
    }

    // If p is inside the circle (center, r), move it to the circle's edge
    Vector3 PushOut(Vector3 p, Vector3 center, float r)
    {
        Vector3 d = p - center; d.y = 0f;
        float min = r + radius;
        float dist = d.magnitude;
        if (dist >= min) return p;
        if (dist < 0.001f) { d = -transform.forward; dist = 0f; }   // exactly on top: push backward
        return p + d.normalized * (min - dist);
    }
}