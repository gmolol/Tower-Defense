using UnityEngine;
using System.Collections.Generic;
using Unity.VisualScripting;
using System.Linq.Expressions;

// =====================================================
// Enemy: goes on every enemy prefab
// Copies stats from an EnemyData card, walks the path
// from PathGenerator.GetWorldPath(), takes damage, and dies
// Towers will call takeDamage() once they can attack
// =====================================================

public class Enemy : MonoBehaviour
{
    [Header("Stat")]
    public string enemyName;
    public float health;
    public float speed;
    public int damageToBase;
    public int reward;
    public bool isFlying;                // added: copied from EnemyData; only "Air" towers can hit flyers

    [Header("Path")]
    List<Vector3> waypoints;
    int targetIndex = 0;
    public float distanceTravelled;      // added: how far along the path (towers use it for First/Last)
    bool dead = false;                   // added: stops die() running twice when several attacks land in one frame

    // healthMultiplier comes from WaveSpawner (wave 1 = 1.0, wave 2 = 1.1, ...)
    public void initializeEnemy(EnemyData ed, List<Vector3> path, float healthMultiplier = 1f)
    {
        enemyName = ed.enemyName;
        health = ed.health * healthMultiplier;
        speed = ed.speed;
        damageToBase = ed.damageToBase;
        reward = ed.reward;
        isFlying = ed.isFlying;                                  // added

        waypoints = new List<Vector3>(path);                     // added: own copy of the path
        if (isFlying)                                            // added: flyers move above the road
            for (int i = 0; i < waypoints.Count; i++) waypoints[i] += Vector3.up * 2f;

        targetIndex = 0;
        transform.position = waypoints[0];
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
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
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
        if (dead) return;              // added: already dying, ignore extra hits
        health -= amount;
        if (health <= 0)
        {
            dead = true;               // added
            die();
        }
    }

    void die()
    {
        GameManager.Instance?.enemyCoinDrop(reward);     // added: give the player coins (skipped in the menu, which has no GameManager)
        Debug.Log(enemyName + " died");
        Destroy(gameObject);
    }

    void reachEnd()
    {
        GameManager.Instance?.damageBase(damageToBase);  // added: hurt the base (skipped in the menu)
        Debug.Log(enemyName + " reached the base");
        Destroy(gameObject);
    }
}