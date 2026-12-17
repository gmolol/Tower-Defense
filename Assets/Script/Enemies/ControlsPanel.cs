using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

// ===================================================================
// ControlsPanel - Gmo
// A small "H - Controls" reminder in the corner of the screen.
// Pressing H opens a panel with every control in the game; H again closes it.
// It doesn't pause the game, so the player can peek at it mid-wave.
// Builds everything in code. Just add this component to the WaveSpawner object.
// ===================================================================
public class ControlsPanel : MonoBehaviour
{
    [Header("Found automatically if left empty")]
    public TMP_FontAsset font;              // empty = uses the wave panel's font

    [Header("Look")]
    public float fontSize = 30f;
    public float hintSize = 24f;            // the little "H - Controls" label
    public Color boxColor = new Color(0.05f, 0.03f, 0.08f, 0.96f);  // dark purple, almost solid so text behind doesn't show through
    public Color keyColor = new Color32(255, 217, 89, 255);         // gold, same as the tips and path arrows
    public Color headerColor = new Color32(190, 150, 255, 255);     // light purple for the section titles

    GameObject canvasObj;
    GameObject panel;
    RectTransform panelRect;
    float popAge = 1f;

    void Start()
    {
        if (font == null)
        {
            WaveSpawner ws = FindAnyObjectByType<WaveSpawner>();
            if (ws != null && ws.waveText != null) font = ws.waveText.font;
        }
        build();
        panel.SetActive(false);
    }

    void Update()
    {
        if (Keyboard.current.hKey.wasPressedThisFrame)
        {
            panel.SetActive(!panel.activeSelf);
            popAge = 0f;
        }

        // small pop when it opens (unscaled time = works while paused or at x2)
        if (panel.activeSelf)
        {
            popAge += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(popAge / 0.15f);
            panelRect.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, 1f - (1f - p) * (1f - p));
        }
    }

    // every control: { key, what it does }. A key of "" starts a new section with that title.
    static readonly string[,] controls =
    {
        { "", "CAMERA" },
        { "F",          "Free camera / follow champion" },
        { "WASD",       "Move camera (or champion)" },
        { "Q / E",      "Rotate camera" },
        { "Scroll",     "Zoom in / out" },
        { "Shift",      "Champion sprint" },
        { "", "TOWERS" },
        { "Dice",       "Roll for tower cards" },
        { "1 - 5",      "Pick a card (press again to cancel)" },
        { "Left-click", "Place tower / select a tower" },
        { "", "WAVES" },
        { "Space",      "Start the next wave / skip countdown" },
        { "x1 / x2",    "Game speed" },
        { "Esc",        "Settings / pause" },
    };

    static string hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

    // keyCol = where the "what it does" column starts, measured from the actual text width
    string controlsText(float keyCol)
    {
        string s = "";
        for (int i = 0; i < controls.GetLength(0); i++)
        {
            string key = controls[i, 0], action = controls[i, 1];
            if (key == "")
            {
                if (i > 0) s += "\n";                                   // gap before every section but the first
                s += $"<color={hex(headerColor)}><size=110%>{action}</size></color>\n";
            }
            else
            {
                // gold key on the left, action lined up in a column on the right
                s += $"<color={hex(keyColor)}>{key}</color><pos={keyCol:0}>{action}\n";
            }
        }
        s += $"\n<align=center><size=80%>Press <color={hex(keyColor)}>H</color> to close</size></align>";
        return s;
    }

    void build()
    {
        // ===== canvas on top of the game =====
        canvasObj = new GameObject("ControlsPanel");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 45;                       // above the tips, below the wave banners
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        // ===== "H - Controls" reminder, bottom-right corner =====
        TextMeshProUGUI hint = makeText(canvasObj.transform, $"<color={hex(keyColor)}>H</color>  Controls", hintSize);
        hint.alignment = TextAlignmentOptions.BottomRight;
        RectTransform hr = hint.rectTransform;
        hr.anchorMin = hr.anchorMax = hr.pivot = new Vector2(1f, 0f);
        hr.sizeDelta = new Vector2(400f, 60f);
        hr.anchoredPosition = new Vector2(-30f, 25f);

        // ===== the panel, middle of the screen =====
        panel = new GameObject("Panel");
        panel.transform.SetParent(canvasObj.transform, false);
        Image img = panel.AddComponent<Image>();
        img.color = boxColor;
        img.raycastTarget = false;                     // clicks go through to the game
        panelRect = img.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);

        TextMeshProUGUI body = makeText(panel.transform, "", fontSize);
        body.alignment = TextAlignmentOptions.TopLeft;
        RectTransform br = body.rectTransform;
        br.anchorMin = Vector2.zero;                    // fill the panel, with padding
        br.anchorMax = Vector2.one;
        br.offsetMin = new Vector2(50f, 35f);
        br.offsetMax = new Vector2(-50f, -35f);

        // measure the widest key and the widest action, so the panel always fits its text
        // (changed: it used a fixed width before, and the long lines ran out of the box)
        float keyW = 0f, actionW = 0f;
        for (int i = 0; i < controls.GetLength(0); i++)
        {
            if (controls[i, 0] == "") continue;
            keyW = Mathf.Max(keyW, body.GetPreferredValues(controls[i, 0]).x);
            actionW = Mathf.Max(actionW, body.GetPreferredValues(controls[i, 1]).x);
        }
        float keyCol = keyW + 50f;                      // gap between the two columns
        body.text = controlsText(keyCol);

        float textW = keyCol + actionW;
        float textH = body.GetPreferredValues(body.text, textW + 10f, 0f).y;
        panelRect.sizeDelta = new Vector2(textW + 100f + 10f, textH + 70f);   // + padding on each side
    }

    TextMeshProUGUI makeText(Transform parent, string s, float size)
    {
        GameObject go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = s;
        t.fontSize = size;
        t.color = Color.white;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.outlineWidth = 0.15f;
        t.outlineColor = new Color32(20, 10, 30, 255);
        return t;
    }

    void OnDestroy()
    {
        if (canvasObj != null) Destroy(canvasObj);
    }
}