using System.Collections.Generic;
using UnityEngine;

public enum TargetMode { First, Last, Strongest, Weakest }
public enum AttackShape { Single, Line, Cone, AoE }
[System.Flags] public enum TargetLayer { Ground = 1, Air = 2 }   // Flags = pick one or both in the Inspector

// One upgrade level. The first entry in the list is the tower's starting level.
[System.Serializable]
public class TowerLevel
{
    public string name = "Level";
    public int cost = 0;                  // coins to buy this level (ignored for the first level)
    public AttackShape shape = AttackShape.Single;
    public float damageMultiplier = 1f;   // x base damage
    public float speedMultiplier = 1f;    // x attack speed (2 = attacks twice as often)
    public float rangeBonus = 0f;         // + base range
}

// Goes on every tower prefab next to Bao's UnitStat.
// Picks targets, attacks in the current level's shape, and handles upgrades.
public class TowerAttack : MonoBehaviour
{
    [Header("Targeting")]
    public TargetMode mode = TargetMode.First;
    public TargetLayer canTarget = TargetLayer.Ground;

    [Header("Upgrade path (first entry = starting level)")]
    public List<TowerLevel> levels = new List<TowerLevel>
    {
        new TowerLevel { name = "Single" },
        new TowerLevel { name = "Line", cost = 75,  shape = AttackShape.Line },
        new TowerLevel { name = "Cone", cost = 150, shape = AttackShape.Cone, speedMultiplier = 1.25f },
        new TowerLevel { name = "AoE",  cost = 300, shape = AttackShape.AoE,  speedMultiplier = 1.25f, rangeBonus = 1f },
    };
    public int level = 0;

    [Header("Shape sizes")]
    public float lineWidth = 1f;          // how wide the Line hits
    public float coneAngle = 60f;         // full angle of the Cone
    public float aoeRadius = 2f;          // blast radius of AoE

    [Header("Visuals")]
    public Projectile projectilePrefab;   // used by Single and AoE
    public GameObject muzzleFlashPrefab;  // flash 
    public GameObject meleeEffectPrefab;  // slash/stab 
    public LineRenderer beamPrefab;       // Line
    public GameObject coneEffectPrefab;   // Cone
    public float firePointHeight = 0.5f;
    public bool faceTarget = true;

    [Header("Selling")]
    [Range(0f, 1f)] public float sellRefund = 0.6f;   // fraction of everything spent that selling gives back

    int spent;   // coins put into this tower: placement + upgrades
    public int SellValue => Mathf.RoundToInt(spent * sellRefund);

    UnitStat stat;
    float baseDamage, baseRange, baseSpa;
    float cooldown;

    public TowerLevel Current => levels[level];
    public TowerLevel Next => level + 1 < levels.Count ? levels[level + 1] : null;
    public string NextUpgradeLabel => Next == null ? "MAX" : $"{Next.name} ({Next.cost})";

    [Header("Upgrade feedback")]
    public GameObject levelUpEffect;      // burst on every upgrade
    public GameObject shapeChangeEffect;  // bigger burst when the attack shape changes (optional)

    // Only placed towers act: not the phantom being placed, not the preview copy in the stat window
    bool IsLive => CompareTag("Towers") && transform.parent == null;

    private AudioSource audioSource;
    void Awake() => stat = GetComponent<UnitStat>();

    void Start()
    {
        // Bao's InputManager fills UnitStat right after placing, so the base stats are ready here
        baseDamage = stat.damage;
        baseRange = stat.range;
        baseSpa = stat.spa;
        if (IsLive) { spent = stat.cost; ApplyLevel(); }
        audioSource = GetComponent<AudioSource>();
    }

    void Update()
    {
        if (!IsLive) return;

        cooldown -= Time.deltaTime;
        if (cooldown > 0f) return;

        Enemy target = FindTarget();
        if (target == null) return;

        cooldown = stat.spa;
        Attack(target);
    }

    // ===================================
    //            TARGETING
    // ===================================
    public bool CanHit(Enemy e) => (canTarget & (e.isFlying ? TargetLayer.Air : TargetLayer.Ground)) != 0;

    // Every enemy this tower may hit that is inside its range
    List<Enemy> EnemiesInRange()
    {
        var list = new List<Enemy>();
        foreach (Enemy e in FindObjectsByType<Enemy>())
            if (CanHit(e) && Flat(e.transform.position - transform.position).magnitude <= stat.range)
                list.Add(e);
        return list;
    }

    Enemy FindTarget()
    {
        Enemy best = null;
        float bestScore = 0f;

        foreach (Enemy e in EnemiesInRange())
        {
            float score = mode switch
            {
                TargetMode.First     =>  e.distanceTravelled,   // closest to the base
                TargetMode.Last      => -e.distanceTravelled,   // furthest from the base
                TargetMode.Strongest =>  e.health,
                _                    => -e.health,              // Weakest
            };
            if (best == null || score > bestScore) { best = e; bestScore = score; }
        }
        return best;
    }

    // Lets a stat-window button cycle First -> Last -> Strongest -> Weakest
    public void CycleMode() => mode = (TargetMode)(((int)mode + 1) % 4);

    // ===================================
    //             ATTACKS
    // ===================================
    void Attack(Enemy target)
    {
        if (GameManager.Instance != null) audioSource.PlayOneShot(stat.ac, 0.4f);   // 40% volume, and no attack sounds in the menu (Gmo)
        Vector3 origin = transform.position + Vector3.up * firePointHeight;
        Vector3 dir = Flat(target.transform.position - transform.position).normalized;
        Quaternion face = dir == Vector3.zero ? transform.rotation : Quaternion.LookRotation(dir);

        if (faceTarget) transform.rotation = face;
        GetComponent<TowerModel>()?.PlayAttack();   // swing/shoot animation
        if (muzzleFlashPrefab != null) Destroy(Instantiate(muzzleFlashPrefab, origin, Quaternion.identity), 0.08f);
        if (meleeEffectPrefab != null)               // slash/stab that passes through the target
            Destroy(Instantiate(meleeEffectPrefab, target.transform.position - dir * 0.6f, face), 0.5f);

        switch (Current.shape)
        {
            case AttackShape.Single:
                if (projectilePrefab != null)
                    Instantiate(projectilePrefab, origin, Quaternion.identity).Launch(target, stat.damage, 0f, this);
                else
                    target.takeDamage(stat.damage);   // melee: instant hit
                break;

            case AttackShape.AoE:
                if (projectilePrefab != null)
                    Instantiate(projectilePrefab, origin, Quaternion.identity).Launch(target, stat.damage, aoeRadius, this);
                else
                {
                    Vector3 c = target.transform.position;   // melee: hit everything around the target
                    foreach (Enemy e in FindObjectsByType<Enemy>())
                        if (CanHit(e) && (e.transform.position - c).sqrMagnitude <= aoeRadius * aoeRadius)
                            e.takeDamage(stat.damage);
                }
                break;

            case AttackShape.Line:
                foreach (Enemy e in EnemiesInRange())
                {
                    Vector3 v = Flat(e.transform.position - transform.position);
                    float along = Vector3.Dot(v, dir);            // how far down the line
                    float side = (v - dir * along).magnitude;     // how far off the line
                    if (along >= 0f && side <= lineWidth / 2f) e.takeDamage(stat.damage);
                }
                if (beamPrefab != null)
                {
                    LineRenderer beam = Instantiate(beamPrefab);
                    beam.SetPosition(0, origin);
                    beam.SetPosition(1, origin + dir * stat.range);
                    Destroy(beam.gameObject, 0.1f);
                }
                break;

            case AttackShape.Cone:
                foreach (Enemy e in EnemiesInRange())
                    if (Vector3.Angle(dir, Flat(e.transform.position - transform.position)) <= coneAngle / 2f)
                        e.takeDamage(stat.damage);
                if (coneEffectPrefab != null)
                    Destroy(Instantiate(coneEffectPrefab, origin, face), 0.3f);
                break;
        }
    }

    // ===================================
    //             UPGRADES
    // ===================================
    // Buys the next level. Returns false if maxed out or the player can't afford it.
    public bool Upgrade()
    {
        if (Next == null) return false;
        if (GameManager.Instance != null && !GameManager.Instance.TrySpendCoins(Next.cost)) return false;

        spent += Next.cost;   // counts toward the sell refund
        bool newShape = Next.shape != Current.shape;
        level++;
        ApplyLevel();

        // feedback: a burst (bigger when the attack shape changes) and a flourish from the character
        GameObject fx = newShape && shapeChangeEffect != null ? shapeChangeEffect : levelUpEffect;
        if (fx != null) Destroy(Instantiate(fx, transform.position + Vector3.up * 1.2f, Quaternion.identity), 2f);   // changed (Jal): above the head, not inside the model
        Debug.Log($"{name} upgraded, effect: {(fx != null ? fx.name : "NONE")}");   // temporary check
        UISound.Play(s => newShape ? s.shapeChange : s.upgrade);
        return true;
        
    }
    
    // Gives back part of what was spent and removes the tower
    public void Sell()
    {
        GameManager.Instance?.AddCoins(SellValue);
        Destroy(gameObject);
    }

    
    // Writes the level's stats (plus the champion's tower boosts) into UnitStat
    void ApplyLevel()
    {
        level = Mathf.Clamp(level, 0, levels.Count - 1);

        CharacterData champ = PlayerSelection.character;
        float dmgBoost   = champ != null ? champ.towerDamageMultiplier : 1f;
        float speedBoost = champ != null ? champ.towerSpeedMultiplier : 1f;
        float rangeBoost = champ != null ? champ.towerRangeBonus : 0f;

        stat.damage = baseDamage * Current.damageMultiplier * dmgBoost;
        stat.range  = baseRange + Current.rangeBonus + rangeBoost;
        stat.spa    = baseSpa / Mathf.Max(Current.speedMultiplier * speedBoost, 0.01f);
        ResizeRangeDisc();
    }

    // Bao's placement code adds a "range disc" child sized to the range; keep it matching
    void ResizeRangeDisc()
    {
        Transform disc = transform.Find("range disc");
        if (disc == null) return;
        Vector3 s = transform.lossyScale;
        disc.localScale = new Vector3(stat.range * 2f / s.x, disc.localScale.y, stat.range * 2f / s.z);
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
}