using UnityEngine;
using TMPro;

// ===================================================================
// FloatingText
// A small piece of text that moves, fades out, then deletes itself.
//  - coin pop: floats straight up (no gravity)
//  - damage numbers: pop out sideways and fall (with gravity)
// ===================================================================
public class FloatingText : MonoBehaviour
{
    public static TMP_FontAsset font;     // set once by WaveSpawner (empty = TextMeshPro's default font)

    TextMeshPro tmp;
    Color startColor;
    Vector3 velocity;                     // speed + direction it's moving
    float gravity;                        // pulls it down over time (0 = no pull)
    float lifeTime;
    float age;
    Camera cam;

    // ===== create a floating text anywhere in the world =====
    public static void spawn(string text, Vector3 position, Color color, float size,
                             Vector3 velocity, float gravity, float lifeTime)
    {
        GameObject obj = new GameObject("FloatingText");
        obj.transform.position = position;

        TextMeshPro t = obj.AddComponent<TextMeshPro>();
        t.text = text;
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;

        FloatingText ft = obj.AddComponent<FloatingText>();
        ft.velocity = velocity;
        ft.gravity = gravity;
        ft.lifeTime = lifeTime;
    }

    void Start()
    {
        tmp = GetComponent<TextMeshPro>();
        startColor = tmp.color;
        cam = Camera.main;
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = age / lifeTime;                              // 0 = just appeared, 1 = done

        velocity.y += gravity * Time.deltaTime;                // gravity slowly turns "up" into "down"
        transform.position += velocity * Time.deltaTime;       // move

        Color c = startColor;
        c.a = 1f - t * t;                                      // stays bright, then fades quickly at the end
        tmp.color = c;

        if (age >= lifeTime) Destroy(gameObject);              // clean up
    }

    void LateUpdate()
    {
        if (cam != null) transform.rotation = cam.transform.rotation;   // always face the camera
    }
}