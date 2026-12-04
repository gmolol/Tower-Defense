using UnityEngine;

// Handles the buttons in the tower stat window
public class UIManager : MonoBehaviour
{
    public InputManager inpMng;     // used to find which tower is selected
    public GameObject statWindow;   // the tower stat window panel

    // Close (X) button: hides the stat window and the selected tower's range circle
    public void closeStatWindow() 
    { 
        inpMng.closeRangeLast();
        statWindow.SetActive(false);
    }

    // Upgrade button: buys the selected tower's next level (Single -> Line -> Cone -> AoE)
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

    // Returns the TowerAttack on the currently selected tower, or null if nothing is selected
    TowerAttack SelectedTowerAttack()
    {
        if (inpMng.SelectedTower == null) return null;
        return inpMng.SelectedTower.GetComponent<TowerAttack>();
    }
}