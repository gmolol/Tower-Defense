using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class Hover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    Vector3 start;
    Vector3 offset = new Vector3(0f, 80f,0f);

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
        if (isup) { return; }
        if (Time.timeScale <= 0) { return; }
        curr = transform.position += offset;
        isup = true;
        keyPress = true;
        StartCoroutine(TweenPosition(start, curr, 0.2f));
    }

    public void endRoutine()
    {
        if (Time.timeScale <= 0) { return; }
        StartCoroutine(TweenPosition(curr, start, 0.2f));
        isup = false;
        keyPress = false;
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
