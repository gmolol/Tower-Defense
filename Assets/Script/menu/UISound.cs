using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Every UI and game sound in one place. Lives on the PersistentUI prefab so it works in every scene.
// Buttons click automatically; game code calls e.g. UISound.Play(s => s.place)  (added by Jal)
public class UISound : MonoBehaviour
{
    public static UISound I;
    public AudioMixerGroup sfxGroup;    // so the SFX slider controls all of these
    [Range(0f, 1f)] public float volume = 0.5f;   // overall level for every UI/game sound

    [Header("Menus")]
    public AudioClip click;             // any button
    public AudioClip open;              // settings / champions / pause opened
    public AudioClip close;             // panel or stat window closed
    public AudioClip speed;             // x1 / x2 button
    public AudioClip error;             // can't afford, can't place, hand full

    [Header("Cards & towers")]
    public AudioClip hover;             // mouse over a card
    public AudioClip cardSelect;        // picked a card (1-5 or click)
    public AudioClip cardCancel;        // put the card back
    public AudioClip roll;              // dice roll
    public AudioClip place;             // tower placed
    public AudioClip towerSelect;       // clicked a placed tower
    public AudioClip upgrade;           // normal upgrade
    public AudioClip shapeChange;       // upgrade that changes the attack shape
    public AudioClip sell;              // tower sold
    public AudioClip target;            // target mode changed

    [Header("Game")]
    public AudioClip waveStart;
    public AudioClip waveClear;
    public AudioClip newGhost;          // ghost info panel pops up
    public AudioClip win;
    public AudioClip lose;

    [Header("Champions")]
    public AudioClip championUnlock;
    public AudioClip championPick;

    AudioSource src;
    bool clickQueued;
    int lastPlayedFrame = -1;

    void Awake()
    {
        I = this;
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.outputAudioMixerGroup = sfxGroup;
    }

    void OnEnable()  => SceneManager.sceneLoaded += OnSceneLoaded;
    void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
    void Start() => HookButtons();
    void OnSceneLoaded(Scene s, LoadSceneMode m) => HookButtons();

    // gives every button a click, including ones in hidden panels
    void HookButtons()
    {
        foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include))
        {
            b.onClick.RemoveListener(QueueClick);   // never add it twice
            b.onClick.AddListener(QueueClick);
        }
    }

    // the click waits until the end of the frame, and is skipped if the button already played its own sound
    void QueueClick() => clickQueued = true;
    void LateUpdate()
    {
        if (clickQueued && lastPlayedFrame != Time.frameCount) PlayClip(click, 0.8f);
        clickQueued = false;
    }

    // usage: UISound.Play(s => s.place);   safe to call even if there's no UISound
    public static void Play(System.Func<UISound, AudioClip> pick, float volume = 1f)
    {
        if (I != null) I.PlayClip(pick(I), volume);
    }

    void PlayClip(AudioClip clip, float volume)
    {
        if (clip == null) return;
        lastPlayedFrame = Time.frameCount;
        src.pitch = Random.Range(0.95f, 1.05f);   // small variation so repeats don't sound robotic
        src.PlayOneShot(clip, volume);
        src.PlayOneShot(clip, volume * this.volume);
    }
}