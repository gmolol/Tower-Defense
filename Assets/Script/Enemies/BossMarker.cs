using UnityEngine;
using TMPro;

// ===================================================================
// BossMarker 
// Added to the boss by WaveSpawner. Makes it obvious who the boss is:
//  - a red "BOSS" label floating above its health bar (faces the camera)
//  - a pulsing red light around it
// ===================================================================
public class BossMarker : MonoBehaviour
{
    public string labelText = "BOSS";
    public Color bossColor = new Color(1f, 0.2f, 0.2f);
    public float labelSize = 6f;          // text size in the world
    public float labelGap = 0.6f;         // how far above the health bar
    public TMP_FontAsset labelFont;       // set by WaveSpawner (empty = default font)

    Transform label;
    Light aura;
    float heightAbove;
    Camera cam;

    void Start()
    {
        cam = Camera.main;

        // how tall the boss is (same idea as the health bar)
        Renderer r = GetComponentInChildren<Renderer>();
        heightAbove = (r != null ? r.bounds.max.y - transform.position.y : 2f) + labelGap;

        // ===== floating "BOSS" text (NOT a child, so the boss turning doesn't spin it) =====
        GameObject textObj = new GameObject("BossLabel");
        TextMeshPro tmp = textObj.AddComponent<TextMeshPro>();
        tmp.text = labelText;
        if (labelFont != null) tmp.font = labelFont;    // use the pixel font if WaveSpawner gave us one
        tmp.fontSize = labelSize;
        tmp.color = bossColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        label = textObj.transform;

        // ===== red light on the boss =====
        GameObject lightObj = new GameObject("BossAura");
        lightObj.transform.SetParent(transform, false);
        lightObj.transform.localPosition = Vector3.up * 1f;
        aura = lightObj.AddComponent<Light>();
        aura.type = LightType.Point;
        aura.color = bossColor;
        aura.range = 5f;
    }

    void Update()
    {
        // pulse the light between 2 and 4 brightness, about once a second
        aura.intensity = 3f + Mathf.Sin(Time.time * 6f);
    }

    void LateUpdate()
    {
        // follow the boss and face the camera (same trick as the health bar)
        label.position = transform.position + Vector3.up * heightAbove;
        if (cam != null) label.rotation = cam.transform.rotation;
    }

    // boss died or reached the rift: remove the label too
    void OnDestroy()
    {
        if (label != null) Destroy(label.gameObject);
    }
}