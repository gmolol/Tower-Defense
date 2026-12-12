using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Live 3D champion portraits: puts each champion on a hidden stage far below the world,
// films each one into its own texture for its card, and keeps their idle animations in sync.
// Goes on the same object as CharacterSelectPanel.
public class ChampionPortraits : MonoBehaviour
{
    public RawImage[] portraits;            // one per card, same order as the panel's Characters
    public int textureSize = 256;
    public float cameraDistance = 3.5f;     // how far the camera stands from the champion
    public float cameraHeight = 1.2f;       // chest height for a life-size Mixamo character
    public float fieldOfView = 30f;
    public float modelYaw = 0f;             // turn the champions if they face away (try 180)
    public Color background = new Color(0f, 0f, 0f, 0f);   // alpha 0 = see-through to the card
    public string waveState = "Wave";   // state name in ChampionAnimator
    public float waveEvery = 6f;        // seconds between synchronized waves
    float waveTimer;

    static readonly Vector3 stageOrigin = new Vector3(0f, -2000f, 0f);   // beyond every other camera's view
    readonly List<Animator> animators = new List<Animator>();
    GameObject stage;

    void Awake()
    {
        CharacterSelectPanel panel = GetComponent<CharacterSelectPanel>();
        stage = new GameObject("ChampionPortraitStage");
        DontDestroyOnLoad(stage);          // the champion panel survives scene changes, so the stage does too

        for (int i = 0; i < portraits.Length && i < panel.characters.Length; i++)
        {
            CharacterData c = panel.characters[i];
            if (c.prefab == null || portraits[i] == null) continue;

            Vector3 spot = stageOrigin + Vector3.right * 10f * i;   // 10 apart so each camera sees only its own
            GameObject model = Instantiate(c.prefab, spot, Quaternion.Euler(0f, modelYaw, 0f), stage.transform);

            foreach (Animator a in model.GetComponentsInChildren<Animator>())
            {
                a.updateMode = AnimatorUpdateMode.UnscaledTime;     // keeps moving while the menu pauses the game
                animators.Add(a);
            }

            var rt = new RenderTexture(textureSize, textureSize, 16, RenderTextureFormat.ARGB32);
            var camObj = new GameObject("PortraitCam " + c.displayName);
            camObj.transform.SetParent(stage.transform);
            camObj.transform.position = spot + new Vector3(0f, cameraHeight, cameraDistance);
            camObj.transform.LookAt(spot + Vector3.up * (cameraHeight - 0.1f));

            Camera cam = camObj.AddComponent<Camera>();
            cam.targetTexture = rt;
            cam.fieldOfView = fieldOfView;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;

            portraits[i].texture = rt;
        }
    }

    // Panel opened: turn the stage on and restart every idle on the same frame so they move together
    // Panel opened: turn the stage on, reset everyone, and wave together
    void OnEnable()
    {
        if (stage == null) return;
        stage.SetActive(true);
        foreach (Animator a in animators) { a.Rebind(); a.Update(0f); }
        WaveAll();
    }

    // Every few seconds all champions wave together, then drop back into their combat stance
    void Update()
    {
        waveTimer += Time.unscaledDeltaTime;
        if (waveTimer >= waveEvery) WaveAll();
    }

    void WaveAll()
    {
        waveTimer = 0f;
        foreach (Animator a in animators) a.Play(waveState, 0, 0f);   // same frame, same clip = in sync
    }
    // Panel closed: stop filming
    void OnDisable()
    {
        if (stage != null) stage.SetActive(false);
    }

    void OnDestroy()
    {
        if (stage != null) Destroy(stage);
    }
}