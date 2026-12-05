using UnityEngine;

// ================================================
//  DeathPop
//  Plays a particle burst when the enemy dies.
//  WaveSpawner adds this to every enemy it spawns.
// ================================================

public class DeathPop : MonoBehaviour
{
    public GameObject popEffect;    // particle prefab

    // Unity calls this right before the enemy is removed
    void OnDestroy()
    {
        Enemy enemy = GetComponent<Enemy>();

        // only pop when killed (hp = 0)
        if (popEffect == null || enemy == null || enemy.health > 0) return;

        // don't spawn anything while the scene is closing (stopping Play mode)
        if (!gameObject.scene.isLoaded) return;

        GameObject pop = Instantiate(popEffect, transform.position, Quaternion.identity);

        // tint the particles the same color as the enemy
        Renderer r = GetComponentInChildren<Renderer>();
        ParticleSystem ps = pop.GetComponent<ParticleSystem>();
        if (r != null && ps != null)
        {
            var main = ps.main;
            main.startColor = r.material.color;
        }
    }
}