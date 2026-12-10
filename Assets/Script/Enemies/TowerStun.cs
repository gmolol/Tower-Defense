using UnityEngine;

// =================================================================
// TowerStun 
// Added to a tower by StunAura. Switches the tower's attack off
// for a few seconds, shows dizzy stars, then switches it back on.
// ================================================================
public class TowerStun : MonoBehaviour
{
    float timer;
    TowerAttack attack;
    Transform stars;

    // runs the moment AddComponent adds this script
    void Awake()
    {
        attack = GetComponent<TowerAttack>();
        attack.enabled = false;            // tower stops attacking
        makeStars();
    }

    // called by StunAura (getting stunned again just refreshes the time)
    public void stun(float seconds)
    {
        timer = Mathf.Max(timer, seconds);
    }

    void Update()
    {
        timer -= Time.deltaTime;
        stars.Rotate(0f, 360f * Time.deltaTime, 0f);   // spin the stars around its head
        if (timer <= 0) Destroy(this);                 // removes this script -> OnDestroy below
    }

    // wake up: turn the attack back on and remove the stars
    void OnDestroy()
    {
        if (attack != null) attack.enabled = true;
        if (stars != null) Destroy(stars.gameObject);
    }

    // 3 small yellow balls circling above the tower
    void makeStars()
    {
        Renderer r = GetComponentInChildren<Renderer>();
        float top = r != null ? r.bounds.max.y : transform.position.y + 1f;

        stars = new GameObject("StunStars").transform;
        stars.SetParent(transform, false);
        stars.position = new Vector3(transform.position.x, top + 0.3f, transform.position.z);

        for (int i = 0; i < 3; i++)
        {
            GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(s.GetComponent<Collider>());                 // don't block clicks
            s.transform.SetParent(stars, false);

            float angle = i * 120f * Mathf.Deg2Rad;              // 0, 120, 240 degrees = evenly spaced
            s.transform.localPosition = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.4f;
            s.transform.localScale = Vector3.one * 0.15f;
            s.GetComponent<Renderer>().material.color = Color.yellow;
        }
    }
}