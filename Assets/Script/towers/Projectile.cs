using UnityEngine;

// A homing shot. Single: damages its target. AoE: explodes and damages everything nearby.
public class Projectile : MonoBehaviour
{
    public float speed = 15f;
    public GameObject hitFlashPrefab;   // optional flash where it lands

    Enemy target;
    TowerAttack owner;
    float damage;
    float splashRadius;

    public void Launch(Enemy t, float dmg, float splash, TowerAttack from)
    {
        target = t;
        damage = dmg;
        splashRadius = splash;
        owner = from;
    }

    void Update()
    {
        if (target == null) { Destroy(gameObject); return; }   // target already died

        Vector3 aim = target.transform.position;
        transform.position = Vector3.MoveTowards(transform.position, aim, speed * Time.deltaTime);
        transform.LookAt(aim);

        if ((transform.position - aim).sqrMagnitude > 0.01f) return;

        if (hitFlashPrefab != null)
        {
            GameObject flash = Instantiate(hitFlashPrefab, aim, Quaternion.identity);
            if (splashRadius > 0f) flash.transform.localScale = Vector3.one * splashRadius * 2f; // shows the blast size
            Destroy(flash, 0.15f);
        }

        if (splashRadius <= 0f)
            target.takeDamage(damage);
        else
            foreach (Enemy e in FindObjectsByType<Enemy>())
                if ((owner == null || owner.CanHit(e)) && (e.transform.position - aim).sqrMagnitude <= splashRadius * splashRadius)
                    e.takeDamage(damage);

        Destroy(gameObject);
    }
}