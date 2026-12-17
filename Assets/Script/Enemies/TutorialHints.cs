using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ===================================================================
// TutorialHints - Gmo
// Step-by-step tips before wave 1, so a new player knows what to do.
// Each tip waits until the player actually does it, then moves on:
//   1. Press F for the free camera        (skipped if there's no champion)
//   2. Ghosts come from the graveyard -> roll the dice
//   3. Pick a card and place it by the road
//   4. Press SPACE to start wave 1
// Everything disappears as soon as wave 1 starts.
// Sits right under the wave panel, so it reads as part of the wave info.
// Builds its own box in code. Just add this component to the WaveSpawner object.
// ===================================================================
public class TutorialHints : MonoBehaviour
{
    [Header("Found automatically if left empty")]
    public WaveSpawner waveSpawner;
    public HandManager handManager;
    public InputManager inputManager;
    public TMP_FontAsset font;              // empty = uses the wave panel's font

    [Header("Look")]
    public float fontSize = 30f;
    public float posFromTop = 235f;         // distance from the top of the screen (just under the wave panel)
    public Color boxColor = new Color(0.05f, 0.03f, 0.08f, 0.8f);   // dark purple, see-through
    public Color textColor = Color.white;
    public Color keyColor = new Color32(255, 217, 89, 255);         // gold, same as the path arrows

    int step = -1;
    float popAge = 1f;                      // time since the tip changed (for the pop animation)
    GameObject canvasObj;
    RectTransform box;
    TextMeshProUGUI text;

    void Start()
    {
        if (waveSpawner == null) waveSpawner = FindAnyObjectByType<WaveSpawner>();
        if (handManager == null) handManager = FindAnyObjectByType<HandManager>();
        if (inputManager == null) inputManager = FindAnyObjectByType<InputManager>();
        if (font == null && waveSpawner != null && waveSpawner.waveText != null) font = waveSpawner.waveText.font;

        build();
    }

    void Update()
    {
        if (canvasObj == null) return;

        // wave 1 started (SPACE, the button, or the timer): the tutorial is over
        if (waveSpawner != null && waveSpawner.currentWave >= 1)
        {
            Destroy(canvasObj);
            return;
        }

        int now = currentStep();
        if (now != step)
        {
            step = now;
            text.text = tipFor(step);
            popAge = 0f;
        }

        // size the box around the text
        Vector2 size = text.GetPreferredValues(text.text);
        box.sizeDelta = new Vector2(size.x + 70f, size.y + 30f);

        // small pop when the tip changes, so the player notices the new one
        // unscaled time = works at x2 speed too
        popAge += Time.unscaledDeltaTime;
        float p = Mathf.Clamp01(popAge / 0.2f);
        box.localScale = Vector3.one * Mathf.Lerp(1.15f, 1f, 1f - (1f - p) * (1f - p));
    }

    // which tip to show, based on what the player has done so far
    int currentStep()
    {
        bool hasChampion = inputManager != null && inputManager.follow != null;
        bool freeCam = !hasChampion || !inputManager.following;
        bool rolled = handManager != null && handManager.unitList.Count > 0;

        if (towerPlaced()) return 3;            // placed a tower -> start the wave
        if (rolled) return 2;                   // has cards -> place one
        if (!freeCam && step < 1) return 0;     // still locked on the champion -> press F
        return 1;                               // roll the dice
    }

    // is any real tower on the board? (skips the stat-window preview copy, which has a parent)
    bool towerPlaced()
    {
        foreach (GameObject t in GameObject.FindGameObjectsWithTag("Towers"))
            if (t.transform.parent == null) return true;
        return false;
    }

    string tipFor(int s)
    {
        string k = "#" + ColorUtility.ToHtmlStringRGB(keyColor);
        switch (s)
        {
            case 0:
                return $"Press <color={k}>F</color> to switch to the free camera and look around\n" +
                       $"<size=70%><color={k}>WASD</color> move  -  <color={k}>Q / E</color> rotate  -  <color={k}>Scroll</color> zoom</size>";
            case 1:
                return $"Ghosts rise from the <color={k}>graveyard</color> and follow the arrows to your <color={k}>rift</color>\n" +
                       $"<size=70%>Click the <color={k}>dice</color> to roll for tower cards</size>";
            case 2:
                return $"Pick a card (<color={k}>1 - 5</color> or click it), then click <color={k}>next to the road</color> to place it\n" +
                       $"<size=70%>Purple circle = good spot  -  Red = can't place there</size>";
            default:
                return $"Press <color={k}>SPACE</color> to start wave 1\n" +
                       $"<size=70%>Roll and place more towers anytime with your coins</size>";
        }
    }

    void build()
    {
        // ===== canvas on top of the game, below the wave banners =====
        canvasObj = new GameObject("TutorialHints");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        // ===== dark box, top middle, right under the wave panel =====
        GameObject boxObj = new GameObject("Box");
        boxObj.transform.SetParent(canvasObj.transform, false);
        Image img = boxObj.AddComponent<Image>();
        img.color = boxColor;
        img.raycastTarget = false;              // clicks go through to the game
        box = img.rectTransform;
        box.anchorMin = box.anchorMax = new Vector2(0.5f, 1f);
        box.pivot = new Vector2(0.5f, 1f);
        box.anchoredPosition = new Vector2(0f, -posFromTop);

        // ===== the tip text =====
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(boxObj.transform, false);
        text = textObj.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = fontSize;
        text.color = textColor;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.outlineWidth = 0.15f;
        text.outlineColor = new Color32(20, 10, 30, 255);

        RectTransform r = text.rectTransform;
        r.anchorMin = Vector2.zero;             // fill the box
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    void OnDestroy()
    {
        if (canvasObj != null) Destroy(canvasObj);
    }
}