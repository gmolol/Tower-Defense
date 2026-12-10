using UnityEngine;
using UnityEngine.UI;
using TMPro;

// End-of-run results panel with Play Again / Main Menu buttons
public class SummaryScreen : MonoBehaviour
{
    public TMP_Text titleText;             // big heading
    public TMP_Text statsText;             // the list of results
    public string gameScene = "MainScene"; // scene Play Again reloads
    public string menuScene = "MainMenu";  // scene Main Menu goes to

    [Header("Win / lose look")]
    public Image window;                   // the framed box behind the text
    public Sprite winSprite;               // green frame
    public Sprite loseSprite;              // red frame
    public Color winTitleColor = new Color(0.55f, 1f, 0.55f);   // light green
    public Color loseTitleColor = new Color(1f, 0.45f, 0.4f);   // light red

    // Called by GameManager.endRun() with this run's results
    public void Show(bool won, int waves, int kills, int coinsEarned, int shards)
    {
        gameObject.SetActive(true);

        if (window != null) window.sprite = won ? winSprite : loseSprite;
        titleText.color = won ? winTitleColor : loseTitleColor;
        titleText.text = won ? "THE RIFT IS SEALED" : "THE KEEP HAS FALLEN";

        statsText.text =
            $"waves survived: {waves}\n" +
            $"enemies defeated: {kills}\n" +
            $"coins earned: {coinsEarned}\n" +
            $"shards earned: +{shards}  (total {Wallet.Coins})";
    }

    // Play Again button: restarts the run with a fresh map
    public void PlayAgain() => SceneFader.Instance.Load(gameScene);

    // Main Menu button: returns to the menu, where shards can be spent on champions
    public void MainMenu() => SceneFader.Instance.Load(menuScene);
}