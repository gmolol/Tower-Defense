using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Handles the buttons in the tower stat window
public class UIManager : MonoBehaviour
{
    public InputManager inpMng;     // used to find which tower is selected
    public GameObject statWindow;   // the tower stat window panel

    [Header("Stat window buttons")]    // added
    public Button upgradeButton;       // greyed out when maxed or too expensive
    public TMP_Text upgradeLabel;      // next upgrade's name and cost
    public TMP_Text targetLabel;       // current target mode
    public TMP_Text sellLabel;         // coins you get back for selling

    // Added: keeps the window current while a tower is selected (after upgrades, target changes, coin changes)
    void Update()
    {
        TowerAttack ta = SelectedTowerAttack();
        if (ta == null || !statWindow.activeSelf) return;

        UnitStat s = ta.GetComponent<UnitStat>();
        Transform stats = statWindow.transform.Find("Stat");
        stats.GetChild(0).GetComponent<TMP_Text>().text = $"DMG: {s.damage:0.##}";
        stats.GetChild(1).GetComponent<TMP_Text>().text = $"SPA: {s.spa:0.##}";
        stats.GetChild(2).GetComponent<TMP_Text>().text = $"RNG: {s.range:0.##}";

        upgradeLabel.text = ta.Next == null ? "MAX" : $"{ta.Next.name}\n{ta.Next.cost}";
        upgradeButton.interactable = ta.Next != null &&
            (GameManager.Instance == null || GameManager.Instance.coins >= ta.Next.cost);
        targetLabel.text = ta.mode.ToString().ToUpper();
        sellLabel.text = $"SELL +{ta.SellValue}";
    }

    // Close (X) button: hides the stat window and the selected tower's range circle
    public void closeStatWindow() 
    { 
        inpMng.closeRangeLast();
        statWindow.SetActive(false);
    }

    // Upgrade button: buys the selected tower's next level
    public void upgradeSelected()
    {
        TowerAttack ta = SelectedTowerAttack();
        if (ta != null) ta.Upgrade();
    }

    // Target button: switches the selected tower between First, Last, Strongest and Weakest
    public void cycleTargetMode()
    {
        TowerAttack ta = SelectedTowerAttack();
        if (ta != null) ta.CycleMode();
    }

    // Added. Sell button: refunds part of what the tower cost and removes it
    public void sellSelected()
    {
        TowerAttack ta = SelectedTowerAttack();
        if (ta == null) return;
        closeStatWindow();   // hide the window and range circle while the tower still exists
        ta.Sell();
    }

    // Returns the TowerAttack on the currently selected tower, or null if nothing is selected
    TowerAttack SelectedTowerAttack()
    {
        if (inpMng.SelectedTower == null) return null;
        return inpMng.SelectedTower.GetComponent<TowerAttack>();
    }
}