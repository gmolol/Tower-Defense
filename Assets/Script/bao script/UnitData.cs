using UnityEngine;

// Template for one tower/unit. Create one: right-click > Create > Scriptable Objects > UnitData
[CreateAssetMenu(fileName = "UnitData", menuName = "Scriptable Objects/UnitData")]
public class UnitData : ScriptableObject
{

    public enum unitType
    {
        Hill,
        Hybrid,
        Ground,
        Farm

    };

    [Header("Rarity")]   // added (Jal)
    [Range(1, 3)] public int tier = 1;   // 1 = common (early), 2 = middle, 3 = rare (late)


    [Header("Unit Type")]
    [SerializeField] public unitType type;

    [Header("Unit Info")]
    public string unitName;
    public GameObject unitModel;
    

    [Header("Stat")]
    public float damage;
    public float range;
    public float spa;
    public int placement;

    [Header("Cost")]                // added
    public int cost = 50;           // added: coins needed to place this unit

    //public string unitType;

    [Header("Sound")]
    public AudioClip sfx;
    //TODO: UPGRADES COST, STAT CHANGES(through classes and hashmap), UPDATE VISUAL
}