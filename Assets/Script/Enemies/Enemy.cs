using UnityEngine;
using System.Collections.Generic;
using Unity.VisualScripting;
using System.Linq.Expressions;

// =========================================================
// Enemy: goes on every enemy prefab
// Copies stats from an EnemyData card, walks the path
// from PathGenerator.GetWorldPath(), takes damage, and dies
// Towers call takeDamage() when they hit
// =========================================================

public class Enemy : MonoBehaviour
{
    [Header("Stat")]
    public string enemyName;
    public float health;
    public float speed;
    public int damageToBase;
    public int reward;
    public bool isFlying;                // added: copied from EnemyData; only "Air" towers can hit flyers
    public float armor;                  // flat damage blocked per hit
    public float shield;                 // soaks damage before health
    public float rageSpeedBonus;         // speeds up as health drops
    float maxHealth;                     // remembered so we know the % of health left
    public GameObject shieldVisual;      // bubble that pops when the shield breaks
    public GameObject shieldPopEffect;   // burst when the shield breaks

    [Header("Path")]
    List<Vector3> waypoints;
    int targetIndex = 0;
    public float distanceTravelled;      // added: how far along the path (towers use it for First/Last)
    bool dead = false;                   // added: stops die() running twice when several attacks land in one frame
    public float riseDepth = 1.5f;       // how far underground walkers start (Gmo)
    HitFlash hitFlash;                   // flashes the ghost red when it's hit (Gmo)
    public static GameObject soulEffect; // set by WaveSpawner: rising soul particles on death (Gmo)

    // healthMultiplier comes from WaveSpawner (wave 1 = 1.0, wave 2 = 1.1, ...)
    public void initializeEnemy(EnemyData ed, List<Vector3> path, float healthMultiplier = 1f)
    {
        enemyName = ed.enemyName;
        health = ed.health * healthMultiplier;
        speed = ed.speed;
        damageToBase = ed.damageToBase;
        reward = Mathf.Max(1, Mathf.RoundToInt(ed.reward * healthMultiplier));   // changed (Jal): pay grows with ghost health (+10% per wave)
        isFlying = ed.isFlying;                                  // added
        armor = ed.armor;
        shield = ed.shield * healthMultiplier;                   // shield grows with waves too
        rageSpeedBonus = ed.rageSpeedBonus;
        maxHealth = health;                                      // full health after wave scaling

        waypoints = new List<Vector3>(path);                     // added: own copy of the path
        if (isFlying)                                            // added: flyers move above the road
            for (int i = 0; i < waypoints.Count; i++) waypoints[i] += Vector3.up * 2f;

        targetIndex = 0;
        transform.position = waypoints[0];

        // rise from the grave (Gmo): walkers start underground, below the first path point.
        // Update() walks them toward waypoint 0 first, which is straight up = they climb out.
        if (!isFlying) transform.position += Vector3.down * riseDepth;

        hitFlash = gameObject.AddComponent<HitFlash>();          // red flash + puff when hit (Gmo)
    }

    void Update()
    {
        if (waypoints == null) return;

        // reaches base if walked pass the last point
        if (targetIndex >= waypoints.Count)
        {
            reachEnd();
            return;
        }

        // move towards the next point
        Vector3 target = waypoints[targetIndex];
        Vector3 before = transform.position;                                          // added
        // berserk: lower health = faster (0 bonus = normal enemies unaffected)
        float rage = 1f + rageSpeedBonus * (1f - health / maxHealth);
        transform.position = Vector3.MoveTowards(transform.position, target, speed * rage * Time.deltaTime);
        distanceTravelled += Vector3.Distance(before, transform.position);            // added

        // if reached aim for next one
        if (transform.position == target)
        {
            targetIndex++;
        }
    }

    // towers call this when they hit
    public void takeDamage(float amount)
    {
        if (dead) return;              // already dying, ignore extra hits

        // ===== armor: blocks a flat amount, but every hit does at least 1 =====
        amount = Mathf.Max(amount - armor, 1f);

        float hitSize = amount;        // damage after armor = the number we show
        bool hitShield = shield > 0;   // is the shield soaking this hit?

        // ===== shield: soaks damage before health =====
        if (shield > 0)
        {
            float blocked = Mathf.Min(shield, amount);   // can't block more than the shield has
            shield -= blocked;
            amount -= blocked;                           // whatever's left goes to health

            if (shield <= 0 && shieldVisual != null && shieldVisual.activeSelf)        // shield just broke
            {
                shieldVisual.SetActive(false);                                          // hide the bubble
                if (shieldPopEffect != null)
                    Destroy(Instantiate(shieldPopEffect, shieldVisual.transform.position, Quaternion.identity), 2f);
            }
        }

        showDamage(hitSize, hitShield);    // floating damage number
        if (hitFlash != null) hitFlash.hit();   // red flash + puff (Gmo)

        health -= amount;
        if (health <= 0)
        {
            dead = true;               // added
            die();
        }
    }

    // ===== small number pops off the ghost's body when it's hit, then falls =====
    void showDamage(float dmg, bool onShield)
    {
        if (GameManager.Instance == null) return;     // no numbers in the menu diorama

        // start at the middle of the body (below the health bar and the coin pop)
        float middle = (transform.position.y + getTop()) / 2f;
        Vector3 at = new Vector3(transform.position.x, middle, transform.position.z);

        // fly out to a random side and a bit up, then gravity pulls it down
        Vector3 kick = new Vector3(Random.Range(-1.5f, 1.5f), 2.5f, 0f);

        Color c = onShield ? new Color(0.5f, 0.8f, 1f) : Color.white;   // blue = shield hit, white = health hit
        FloatingText.spawn(Mathf.RoundToInt(dmg).ToString(), at, c, 2.5f, kick, -9f, 0.4f);
    }

    // ===== height of the top of this ghost (they're all different sizes) =====
    float getTop()
    {
        Renderer r = GetComponentInChildren<Renderer>();
        return (r != null) ? r.bounds.max.y : transform.position.y + 1.5f;
    }

    void die()
    {
        if (GameManager.Instance != null)         // skipped in the menu, which has no GameManager
        {
            GameManager.Instance.enemyCoinDrop(reward);     // added: give the player coins

            // coin pop: gold "+reward" rises slowly and straight up from above the ghost
            Vector3 popAt = new Vector3(transform.position.x, getTop() + 0.3f, transform.position.z);
            FloatingText.spawn($"+{reward}", popAt, new Color(1f, 0.85f, 0.2f), 5f, Vector3.up * 1.2f, 0f, 1.2f);

            // its soul rises out of the body (Gmo)
            if (soulEffect != null)
            {
                float middle = (transform.position.y + getTop()) / 2f;
                Vector3 soulAt = new Vector3(transform.position.x, middle, transform.position.z);
                Destroy(Instantiate(soulEffect, soulAt, Quaternion.identity), 3f);   // cleaned up after 3 seconds
            }
        }
        Debug.Log(enemyName + " died");
        Destroy(gameObject);
    }

    void reachEnd()
    {
        if (GameManager.Instance == null)            // menu diorama: just vanish like before
        {
            Destroy(gameObject);
            return;
        }

        GameManager.Instance.damageBase(damageToBase);   // added: hurt the base
        Debug.Log(enemyName + " reached the base");

        // ===== get sucked into the rift instead of vanishing (Gmo) =====
        dead = true;                                      // towers' hits are ignored from now on
        Vector3 riftCenter = waypoints[waypoints.Count - 1];
        waypoints = null;                                 // stops Update() walking

        StunAura aura = GetComponent<StunAura>();         // Debuff Ghost: stop its puffing so it can shrink
        if (aura != null) aura.enabled = false;
        if (hitFlash != null) hitFlash.enabled = false;   // so a last-second flash can't undo the shrinking

        SuckIntoRift suck = gameObject.AddComponent<SuckIntoRift>();
        suck.riftCenter = riftCenter;                     // SuckIntoRift deletes the ghost when it's done
    }
}