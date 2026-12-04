using UnityEngine;
using TMPro;

// End-of-run results panel with Play Again / Main Menu buttons
public class SummaryScreen : MonoBehaviour
{
    public TMP_Text titleText;             // big heading
    public TMP_Text statsText;             // the list of results
    public string gameScene = "MainScene"; // scene Play Again reloads
    public string menuScene = "MainMenu";  // scene Main Menu goes to

    // Called by GameManager.endRun() with this run's results
        // Called by GameManager.endRun() with this run's results
    public void Show(bool won, int waves, int kills, int coinsEarned, int shards)
    {
        gameObject.SetActive(true);
        titleText.text = won ? "THE RIFT IS SEALED" : "THE KEEP HAS FALLEN";
        statsText.text =
            $"Waves survived: {waves}\n" +
            $"Enemies defeated: {kills}\n" +
            $"Coins earned: {coinsEarned}\n" +
            $"Shards earned: +{shards}  (total {Wallet.Coins})";
    }

    // Play Again button: restarts the run with a fresh map
    public void PlayAgain() => SceneFader.Instance.Load(gameScene);

    // Main Menu button: returns to the menu, where shards can be spent on champions
    public void MainMenu() => SceneFader.Instance.Load(menuScene);
}