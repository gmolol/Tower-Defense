using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static UnityEngine.Rendering.DebugUI;

// Holds the Settings and Character Select panels; survives scene changes
public class PersistentUI : MonoBehaviour
{
    public static PersistentUI Instance;

    public GameObject settingsPanel;
    public GameObject characterPanel;
    public GameObject menu;
    public SettingsPanel settings;
    //[SerializeField] AudioMixer mixer;
    float prevTimeScale = 1f;

    // Spawns the prefab from Resources before any scene loads, so it exists in every scene
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        var prefab = Resources.Load<GameObject>("PersistentUI");
        if (prefab != null) Instantiate(prefab);
        else Debug.LogError("PersistentUI prefab missing from Assets/Resources");
    }

    void Awake()
    {
        //mixer = Resources.Load<AudioMixer>("MainMixer");
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        settingsPanel.SetActive(false);
        characterPanel.SetActive(false);
        menu.SetActive(false);
    }

    void OnEnable()  => SceneManager.sceneLoaded += OnSceneLoaded;
    void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    // Every scene comes with its own EventSystem; keep only ours so there's exactly one
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Instance != this) return;
        foreach (EventSystem es in FindObjectsByType<EventSystem>())
        {
            if (es.transform.IsChildOf(transform)) continue;
            //es.gameObject.SetActive(false);
            Destroy(es.gameObject);
        }
    }

    void Start()
    {
        settings.ApplySaved(); // apply saved volume at launch, even if the panel is never opened
        GetComponentInChildren<CharacterSelectPanel>(true)?.LoadPick();   // restore the last picked champion
    }

    // Esc toggles settings, which doubles as a pause menu in-game
    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (AnyOpen()) CloseAll();
        else OpenMenu();
    }

    public void OpenSettings()   => Open(settingsPanel);
    public void OpenCharacters() => Open(characterPanel);
    public void OpenMenu() => Open(menu);

    void Open(GameObject panel)
    {
        if (!AnyOpen()) { prevTimeScale = Time.timeScale; Time.timeScale = 0f; } // pause the game
        settingsPanel.SetActive(panel == settingsPanel);
        characterPanel.SetActive(panel == characterPanel);
        menu.SetActive(panel == menu);
    }

    public void CloseAll()
    {
        if (!AnyOpen()) return;
        settingsPanel.SetActive(false);
        characterPanel.SetActive(false);
        menu.SetActive(false);
        Time.timeScale = prevTimeScale; // restores 2x speed etc., not just 1
    }

    public void changeAudio(float sliderVal) 
    {
        AudioListener.volume = sliderVal;      // 0 to 1
        PlayerPrefs.SetFloat("volume", sliderVal);
    }
    bool AnyOpen() => settingsPanel.activeSelf || characterPanel.activeSelf || menu.activeSelf;
}