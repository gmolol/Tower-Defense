using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ===================================================================
// WaveBanner - Gmo
// Big "WAVE 5 CLEARED" text that slams onto the screen, holds,
// then floats up and fades away. Builds its own canvas in code,
// so nothing needs to be set up in the scene.
// Call it with: WaveBanner.show("WAVE 5 CLEARED", "+25 coins", font, false);
// ===================================================================
public class WaveBanner : MonoBehaviour
{
    // size
    const float titleSize = 60f;    // font size of "WAVE 5 CLEARED" (coins line is 45% of this)

    // colors
    static readonly Color normalColor   = new Color32(255, 255, 255, 255);  // white
    static readonly Color normalOutline = new Color32(30, 15, 40, 255);     // dark purple
    static readonly Color bossColor     = new Color32(255, 90, 80, 255);    // bright red
    static readonly Color bossOutline   = new Color32(40, 10, 10, 255);     // almost black

    // timing (seconds)
    const float slamTime = 0.25f;   // grows in from big to normal size
    const float holdTime = 1.3f;    // stays still so you can read it
    const float fadeTime = 0.5f;    // floats up and fades out

    TextMeshProUGUI text;
    RectTransform rect;
    Vector2 startPos;
    float age;

    static WaveBanner current;      // only one banner at a time

    public static void show(string title, string subtitle, TMP_FontAsset font, bool boss)
    {
        if (current != null) Destroy(current.gameObject);   // replace an old banner

        // ===== canvas that draws on top of the whole screen =====
        GameObject canvasObj = new GameObject("WaveBanner");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;                            // above the normal HUD
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); // same size on any screen

        // ===== the text =====
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(canvasObj.transform, false);
        TextMeshProUGUI t = textObj.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = $"{title}\n<size=45%>{subtitle}</size>";    // small coins line under the title
        t.fontSize = titleSize;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;                             // clicks go through it to the game

        // white for normal waves, red for boss waves, dark outline so it reads on any background
        t.color = boss ? bossColor : normalColor;
        t.outlineWidth = 0.2f;
        t.outlineColor = boss ? bossOutline : normalOutline;

        // a bit above the middle of the screen
        RectTransform r = t.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(1600, 300);
        r.anchoredPosition = new Vector2(0, 180);

        WaveBanner b = canvasObj.AddComponent<WaveBanner>();
        b.text = t;
        b.rect = r;
        b.startPos = r.anchoredPosition;
        current = b;
    }

    void Update()
    {
        // unscaled time: same speed at x1, x2, or while the game is paused
        age += Time.unscaledDeltaTime;

        if (age < slamTime)
        {
            // 1. SLAM: shrinks from 1.6x to normal size while fading in
            float p = age / slamTime;
            float eased = 1f - (1f - p) * (1f - p);          // fast start, soft landing
            rect.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, eased);
            text.alpha = p;
        }
        else if (age < slamTime + holdTime)
        {
            // 2. HOLD: sits still at full size
            rect.localScale = Vector3.one;
            text.alpha = 1f;
        }
        else
        {
            // 3. FADE: floats up and disappears
            float p = Mathf.Clamp01((age - slamTime - holdTime) / fadeTime);
            rect.anchoredPosition = startPos + Vector2.up * 60f * p;
            text.alpha = 1f - p;
            if (p >= 1f) Destroy(gameObject);
        }
    }

    void OnDestroy()
    {
        if (current == this) current = null;
    }
}