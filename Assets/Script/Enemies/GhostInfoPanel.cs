using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using JetBrains.Annotations;

// ===================================================================
// GhostInfoPanel 
// The first time a ghost type appears, WaveSpawner calls show().
// The game pauses and a card explains the new ghost.
// Space / Enter / the "Got it" button closes it and the game resumes.
// ===================================================================
public class GhostInfoPanel : MonoBehaviour
{
    public static GhostInfoPanel Instance;   // lets WaveSpawner find this without a slot

    [Header("UI Pieces")]
    public GameObject panel;                 // the popup itself (starts hidden)
    public TMP_Text nameText;
    public TMP_Text descriptionText;
    public TMP_Text statsText;
    public Image iconImage;                  // optional
    private float prevTime;
    bool showing;

    void Awake()
    {
        Instance = this;
        panel.SetActive(false);
    }

    // ===== fill in the card and freeze the game =====
    public void show(EnemyData ed)
    {
        nameText.text = ed.enemyName;
        descriptionText.text = ed.description;
        statsText.text = $"Health {ed.health}   Speed {ed.speed}   Base damage {ed.damageToBase}";

        if (iconImage != null)
        {
            iconImage.sprite = ed.icon;
            iconImage.enabled = (ed.icon != null);   // hide the picture box if this ghost has no picture
        }

        panel.SetActive(true);
        prevTime = Time.timeScale;
        Time.timeScale = 0f;      // freeze everything that uses time
        showing = true;
    }

    // ===== hide the card and unfreeze (the "Got it" button calls this) =====
    public void close()
    {
        panel.SetActive(false);
        Time.timeScale = prevTime;
        showing = false;
    }

    void Update()
    {
        if (showing && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
            close();
    }
}