using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

// ===================================================================
// CoinWarning 
// Feedback when the player tries to buy something they can't afford
// (rolling the dice, placing a tower, upgrading):
//   1. "Not enough coins!" pops up at the mouse and floats away
//   2. the coin counter flashes red and shakes
//   3. the error sound plays
// GameManager.TrySpendCoins calls CoinWarning.Show() when it fails.
// Nothing to set up: it creates itself the first time it's needed.
// ===================================================================
public class CoinWarning : MonoBehaviour
{
    static CoinWarning instance;

    public Color warnColor = new Color32(255, 80, 70, 255);   // red
    public float popupTime = 0.9f;          // how long the message floats
    public float flashTime = 0.5f;          // how long the coin counter stays red / shakes
    public float shakeAmount = 6f;          // how far the coin counter shakes (pixels)

    Canvas canvas;
    TextMeshProUGUI popup;
    float popupAge = 99f;
    Vector2 popupStart;

    TMP_Text coinText;                      // the HUD coin counter (from GameManager)
    Color coinColor;
    Vector2 coinPos;
    float flashAge = 99f;

    // called by GameManager when a purchase fails
    public static void Show()
    {
        if (instance == null)
        {
            GameObject go = new GameObject("CoinWarning");
            instance = go.AddComponent<CoinWarning>();
            instance.build();
        }
        instance.trigger();
    }

    void build()
    {
        // overlay canvas on top of everything
        GameObject canvasObj = new GameObject("Canvas");
        canvasObj.transform.SetParent(transform, false);
        canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        // the "Not enough coins!" message
        GameObject textObj = new GameObject("Popup");
        textObj.transform.SetParent(canvasObj.transform, false);
        popup = textObj.AddComponent<TextMeshProUGUI>();
        if (FloatingText.font != null) popup.font = FloatingText.font;   // same font as the damage numbers
        popup.text = "Not enough coins!";
        popup.fontSize = 34f;
        popup.color = warnColor;
        popup.alignment = TextAlignmentOptions.Center;
        popup.textWrappingMode = TextWrappingModes.NoWrap;
        popup.raycastTarget = false;
        popup.outlineWidth = 0.2f;
        popup.outlineColor = new Color32(30, 5, 5, 255);
        popup.rectTransform.sizeDelta = new Vector2(600f, 60f);
        popup.gameObject.SetActive(false);
    }

    void trigger()
    {
        // 1. message at the mouse, a little above the cursor
        RectTransform canvasRect = (RectTransform)canvas.transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, Mouse.current.position.ReadValue(), null, out Vector2 local);
        popupStart = local + new Vector2(0f, 40f);

        // keep the whole message on screen (the dice is in the corner, so it was getting cut off)
        Vector2 size = popup.GetPreferredValues(popup.text);
        Rect area = canvasRect.rect;
        float margin = 20f;
        float halfW = size.x / 2f + margin;
        float halfH = size.y / 2f + margin;
        popupStart.x = Mathf.Clamp(popupStart.x, area.xMin + halfW, area.xMax - halfW);
        popupStart.y = Mathf.Clamp(popupStart.y, area.yMin + halfH, area.yMax - halfH - 60f);   // 60 = how far it floats up
        popupAge = 0f;
        popup.gameObject.SetActive(true);

        // 2. coin counter flash + shake (remember its normal color/position the first time)
        if (coinText == null && GameManager.Instance != null && GameManager.Instance.coinText != null)
        {
            coinText = GameManager.Instance.coinText;
            coinColor = coinText.color;
            coinPos = coinText.rectTransform.anchoredPosition;
        }
        flashAge = 0f;

        // 3. error sound
        UISound.Play(s => s.error);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;          // works at x2 and while paused

        // message floats up and fades out
        if (popupAge < popupTime)
        {
            popupAge += dt;
            float p = Mathf.Clamp01(popupAge / popupTime);
            popup.rectTransform.anchoredPosition = popupStart + new Vector2(0f, 60f * p);
            float pop = popupAge < 0.1f ? Mathf.Lerp(1.3f, 1f, popupAge / 0.1f) : 1f;   // small pop at the start
            popup.rectTransform.localScale = Vector3.one * pop;
            Color c = warnColor;
            c.a = p < 0.6f ? 1f : 1f - (p - 0.6f) / 0.4f;   // fade out over the last 40%
            popup.color = c;
            if (popupAge >= popupTime) popup.gameObject.SetActive(false);
        }

        // coin counter: red + shake, easing back to normal
        if (coinText != null && flashAge < flashTime)
        {
            flashAge += dt;
            float p = Mathf.Clamp01(flashAge / flashTime);
            coinText.color = Color.Lerp(warnColor, coinColor, p * p);
            float shake = (1f - p) * shakeAmount;
            coinText.rectTransform.anchoredPosition = coinPos + new Vector2(Random.Range(-shake, shake), Random.Range(-shake, shake));
            if (flashAge >= flashTime)
            {
                coinText.color = coinColor;
                coinText.rectTransform.anchoredPosition = coinPos;
            }
        }
    }
}