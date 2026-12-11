using UnityEngine;
using TMPro;

// Main menu buttons. Play only starts a run once a champion is picked.
public class MainMenu : MonoBehaviour
{
    public string gameScene = "MainScene";

    [Header("Champion reminder")]
    public TMP_Text championLabel;          // shows the picked champion, or a reminder to pick one
    public RectTransform championsButton;   // pulses while no champion is picked
    public Color remindColor = new Color(1f, 0.45f, 0.4f);
    public float pulseSize = 0.08f;

    Vector3 baseScale;
    Color normalColor;

    void Start()
    {
        if (championsButton != null) baseScale = championsButton.localScale;
        if (championLabel != null) normalColor = championLabel.color;
    }

    void Update()
    {
        CharacterData c = PlayerSelection.character;

        if (championLabel != null)
        {
            championLabel.text = c != null ? "champion: " + c.displayName.ToUpper() : "select a champion to play!";
            championLabel.color = c != null ? normalColor : remindColor;
        }

        // unscaled time: keeps pulsing while a menu panel pauses the game
        if (championsButton != null)
            championsButton.localScale = c != null
                ? baseScale
                : baseScale * (1f + pulseSize * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f)));
    }

    // Play button: without a champion it opens the champion panel instead of starting
    public void Play()
    {
        if (PlayerSelection.character == null)
        {
            PersistentUI.Instance.OpenCharacters();
            return;
        }
        SceneFader.Instance.Load(gameScene);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // Application.Quit does nothing in the Editor
#else
        Application.Quit();
#endif
    }
}