using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class Hover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    Vector3 start;
    Vector3 offset = new Vector3(0f, 80f, 0f);

    Vector3 curr;

    bool isup;
    bool keyPress;

    private void Awake()
    {
        start = transform.position;
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isup) { return; }
        if (keyPress) { return; }
        if (Time.timeScale <= 0) { return; }
        curr = transform.position += offset;
        isup = true;
        StartCoroutine(TweenPosition(start, curr, 0.2f));
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (keyPress) { return; }
        if (Time.timeScale <= 0) { return; }
        StartCoroutine(TweenPosition(curr, start, 0.2f));
        isup = false;
    }

    public void startRoutine() 
    {
        keyPress = true;   // moved up (Jal): keeps the card raised even if it was already up from hovering
        if (isup) { return; }
        if (Time.timeScale <= 0) { return; }
        curr = transform.position += offset;
        isup = true;
        StartCoroutine(TweenPosition(start, curr, 0.2f));
    }

    public void endRoutine()
    {
        if (Time.timeScale <= 0) { return; }
        StartCoroutine(TweenPosition(curr, start, 0.2f));
        isup = false;
        keyPress = false;
    }

    // clicking a card picks that unit, same as pressing its number key (added by Jal)
    public void OnPointerClick(PointerEventData eventData)
    {
        if (Time.timeScale <= 0) return;
        InputManager im = FindAnyObjectByType<InputManager>();
        if (im != null) im.selectUnit(transform.GetSiblingIndex());   // card 1 = slot 0, card 2 = slot 1...
    }


    private IEnumerator TweenPosition(Vector3 start, Vector3 end, float time)
    {
        float elapsed = 0f;

        while (elapsed < time)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / time);

            // Optional: Add SmoothStep for natural ease-in and ease-out
            t = Mathf.SmoothStep(0f, 1f, t);

            transform.position = Vector3.Lerp(start, end, t);
            yield return null;
        }

        // Ensure it lands on the exact target position
        transform.position = end;
    }
}

