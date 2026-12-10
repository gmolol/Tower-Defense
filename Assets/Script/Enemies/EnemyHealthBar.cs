using UnityEngine;
using UnityEngine.Rendering;

// =================================================================
//  EnemyHealthBar
//  A small bar above the enemy that shrinks as it takes damage.
//  WaveSpawner automatically adds to every enemy it spawns.
//
//  Built from 2 flat quads: background (black) + fill (green → red)
//
//  percent = current health / max health
// =================================================================

public class EnemyHealthBar : MonoBehaviour
{
    [Header("Size")]
    public float width = 1f;
    public float height = 0.15f;
    public float gapAboveEnemy = 0.3f;

    [Header("Behavior")]
    public bool hideWhenFull = true;     // only show the bar after enemy gets hit

    Enemy enemy;
    float maxHealth;
    float heightAbove;

    Transform bar;          // the whole bar (follows the enemy)
    Transform fill;         // colored part that shrinks
    Renderer fillRenderer;
    Camera cam;
    // shield bar (only built if the enemy has a shield)
    float maxShield;
    Transform shieldFill;


    void Start()
    {
        enemy = GetComponent<Enemy>();
        maxHealth = enemy.health;       // health right after spawning = full health (already wave-scaled)
        cam = Camera.main;

        // put the bar just above top of enemy
        Renderer r = GetComponentInChildren<Renderer>();
        heightAbove = (r.bounds.max.y - transform.position.y) + gapAboveEnemy;

        // =================
        //  build the bar
        // =================
        bar = new GameObject("HealthBar").transform;
        makeQuad("Background", Color.black, 0f);
        fill = makeQuad("Fill", Color.green, -0.01f).transform;
        fillRenderer = fill.GetComponent<Renderer>();

        // shield bar: thin blue strip on top of the health bar
        maxShield = enemy.shield;
        if (maxShield > 0)
        {
            Transform back = makeQuad("ShieldBackground", Color.black, 0f).transform;
            back.localPosition = new Vector3(0f, height, 0f);
            back.localScale = new Vector3(width, height * 0.6f, 1f);

            shieldFill = makeQuad("ShieldFill", new Color(0.4f, 0.8f, 1f), -0.01f).transform;
        }
    }


    // LateUpdate: runs after Enemy.cs has moved the enemy this frame
    void LateUpdate()
    {
        if (bar == null) return;

        // follow the enemy and face the camera
        bar.position = transform.position + Vector3.up * heightAbove;
        if (cam != null) bar.rotation = cam.transform.rotation;

        // percent of health left: 1 = full, 0 = dead
        float percent = Mathf.Clamp01(enemy.health / maxHealth);

        // shrink the fill, keeping its left edge in place
        fill.localScale = new Vector3(width * percent, height, 1f);
        fill.localPosition = new Vector3(-width * (1f - percent) / 2f, 0f, -0.01f);

        // green when healthy, red when almost dead
        fillRenderer.material.color = Color.Lerp(Color.red, Color.green, percent);

        // shield bar shrinks the same way as the health fill 
        float shieldPercent = 0f;
        if (shieldFill != null)
        {
            shieldPercent = Mathf.Clamp01(enemy.shield / maxShield);
            shieldFill.localScale = new Vector3(width * shieldPercent, height * 0.6f, 1f);
            shieldFill.localPosition = new Vector3(-width * (1f - shieldPercent) / 2f, height, -0.01f);
        }

        // hide only if BOTH health and shield are untouched
        bool untouched = percent >= 1f && (shieldFill == null || shieldPercent >= 1f);
        bar.gameObject.SetActive(!(hideWhenFull && untouched));
    }


    // when the enemy is destroyed, remove its bar too
    void OnDestroy()
    {
        if (bar != null) Destroy(bar.gameObject);
    }


    // ===================================
    //      Helper
    // ===================================
    // makes one flat rectangle for the bar
    GameObject makeQuad(string name, Color color, float zOffset)
    {
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = name;
        Destroy(q.GetComponent<Collider>());        // so it doesn't block mouse clicks / tower placement
        q.transform.SetParent(bar, false);
        q.transform.localPosition = new Vector3(0f, 0f, zOffset);
        q.transform.localScale = new Vector3(width, height, 1f);

        Renderer r = q.GetComponent<Renderer>();
        r.material.color = color;
        r.shadowCastingMode = ShadowCastingMode.Off;  // no shadow on the ground
        return q;
    }
}