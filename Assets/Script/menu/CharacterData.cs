using UnityEngine;

[CreateAssetMenu(menuName = "Tower Defense/Character")]
public class CharacterData : ScriptableObject
{
    public string displayName;
    [TextArea] public string description;
    public Sprite portrait;
    public GameObject prefab;    // the champion's character model (with an Animator)
    public int unlockCost = 0;   // 0 = free from the start

    [Header("Run boosts (negative = drawback)")]
    public int bonusStartingCoins = 0;
    public int bonusBaseHealth = 0;
    public int bonusCoinsPerWave = 0;
    public int bonusCoinsPerKill = 0;

    [Header("Tower boosts (all towers)")]
    public float towerDamageMultiplier = 1f;   // 1.35 = +35% damage
    public float towerSpeedMultiplier = 1f;    // 1.2 = attacks 20% faster
    public float towerRangeBonus = 0f;         // added to every tower's range

    // One line per boost, shown on the champion card
       // One line per boost, shown on the champion card: green = helps, red = drawback
    public string PerkText
    {
        get
        {
            var sb = new System.Text.StringBuilder();
            Line(sb, bonusStartingCoins, "starting coins");
            Line(sb, bonusBaseHealth, "base health");
            Line(sb, bonusCoinsPerWave, "coins per wave");
            Line(sb, bonusCoinsPerKill, "coins per kill");
            Line(sb, Mathf.RoundToInt((towerDamageMultiplier - 1f) * 100f), "tower damage", "%");
            Line(sb, Mathf.RoundToInt((towerSpeedMultiplier - 1f) * 100f), "tower attack speed", "%");
            if (towerRangeBonus != 0f)
                sb.AppendLine(Colored(towerRangeBonus > 0f, $"{towerRangeBonus:+0.#;-0.#} tower range"));
            return sb.ToString().TrimEnd();
        }
    }

    static void Line(System.Text.StringBuilder sb, int value, string label, string unit = "")
    {
        if (value != 0) sb.AppendLine(Colored(value > 0, $"{value:+#;-#}{unit} {label}"));
    }

    static string Colored(bool good, string text) => $"<color={(good ? "#2E7D32" : "#C0392B")}>{text}</color>";

    // Saved under the asset's file name, so don't rename the asset once players have unlocks
    string SaveKey => "Unlocked_" + name;

    public bool IsUnlocked => PlayerPrefs.GetInt(SaveKey, 0) == 1;   // even free champions must be unlocked once

    public void Unlock()
    {
        PlayerPrefs.SetInt(SaveKey, 1);
        PlayerPrefs.Save();
    }

    public void ResetUnlock() => PlayerPrefs.DeleteKey(SaveKey);
}