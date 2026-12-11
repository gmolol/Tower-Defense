using UnityEngine;

// ==================================================================
// EnemyData: stat card for one enemy type (WhiteGhost, ShieldGhost, ...)
// Create one: right-click > Create > Scriptable Objects > EnemyData
// ==================================================================
[CreateAssetMenu(fileName = "EnemyData", menuName = "Scriptable Objects/EnemyData")]
public class EnemyData : ScriptableObject
{
    public enum enemyType
    {
        Normal,
        Fast,
        Tank,
        Boss
    };

    [Header("Enemy Type")]
    public enemyType type;

    [Header("Enemy Info")]
    public string enemyName;
    public GameObject enemyModel;

    [Header("Stat")]
    public float health;
    public float speed;
    public int damageToBase;
    public int reward;
    public bool isFlying;            // air enemy: only towers with "Air" ticked can hit it

    [Header("Defense")]
    public float armor;              // blocked from every hit (but every hit still does at least 1)
    public float shield;             // extra HP that soaks damage before health
    public float rageSpeedBonus;     // berserk: extra speed at 0 HP (1 = double speed when almost dead)

    [Header("Waves")]
    public int firstWave;
    public int spawnWeight = 1;

    [Header("Info Panel")]
    [TextArea(2, 4)] public string description;   // shown the first time this ghost appears
    public Sprite icon;                            // optional picture for the info panel
}