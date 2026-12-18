using UnityEngine;
using TMPro;
using System.Collections;
// Runs one game: in-game coins, base health, stats for the summary screen, and shard rewards
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;   // lets any script reach this, e.g. GameManager.Instance.AddCoins(5)

    [Header("Coins (in-game, reset every run)")]
    public int startingCoins = 100;       // coins at the start of a run
    public int coinsPerWave = 25;         // bonus for clearing a wave
    public int coinsPerWaveGrowth = 10;   // added (Jal): wave bonus grows by this much every wave
    public TMP_Text coinText;             // HUD text

    [Header("Base")]
    public int maxBaseHealth = 20;
    public TMP_Text baseHealthText;       // HUD text
    public int lowHealthAt = 4;           // warning shows at this health or lower (Gmo)

    [Header("Shards (permanent, saved in Wallet)")]
    public int shardsPerWave = 5;         // shards earned per wave cleared

    [Header("End of run")]
    public SummaryScreen summaryScreen;   // results panel shown at game over

    [Header("Win condition")]
    public int wavesToWin = 0;          // 0 = endless (only defeat ends the run)
    public int victoryBonusShards = 20; // extra shards for winning

    // Read-only from other scripts; only GameManager changes these
    public int coins { get; private set; }
    public int baseHealth { get; private set; }
    public int wavesCleared { get; private set; }
    public int enemiesKilled { get; private set; }
    public int coinsEarned { get; private set; }

    bool runEnded;   // stops the run ending twice



    [Header("Audio")]
    public AudioClip hurt;
    public AudioSource aus;
    public AudioSource ausbg;
    public AudioClip musik;
    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; }   // clear it when leaving the scene

    [Header("Camera")]
    public Camera cam;

    [Header("UI")]
    public GameObject healthWarn;

    void Start()
    {
        // added: apply the picked champion's boosts
        CharacterData champ = PlayerSelection.character;
        aus = GetComponent<AudioSource>();
        if (champ != null)
        {
            startingCoins += champ.bonusStartingCoins;
            maxBaseHealth += champ.bonusBaseHealth;
            coinsPerWave  += champ.bonusCoinsPerWave;
        }
        baseHealth = maxBaseHealth;
        startingCoin();
        UpdateHUD();

        // changed (Jal): PlayOneShot plays once; a looping clip keeps going
        ausbg.clip = musik;
        ausbg.loop = true;
        ausbg.Play();
    }

    // ===================================
    //              COINS
    // ===================================
    // GIVE A PLAYER STARTING COIN SO THEY CAN GET ONE OR TWO UNIT
    public void startingCoin() => coins = startingCoins;

    // EACH WAVE GIVE A PLAYER COINS REWARDS (called by WaveSpawner when a wave is cleared)
    public void coinPerWave(int wave)
    {
        wavesCleared = wave;
        AddCoins(coinsPerWave + coinsPerWaveGrowth * (wave - 1));   // changed (Jal): wave 1 = 25, wave 5 = 65, wave 10 = 115
        if (wavesToWin > 0 && wave >= wavesToWin) endRun(true);   // survived every wave: victory
    }

    // EACH ENEMY GIVE A SMALL AMOUNT OF COIN WHEN KILLED (called by Enemy.die)
    public void enemyCoinDrop(int amount)
    {
        enemiesKilled++;
        AddCoins(amount);
    }

    public void AddCoins(int amount)
    {
        coins += amount;
        coinsEarned += amount;
        UpdateHUD();
    }

    // Spends coins if the player has enough. Returns false if they can't afford it.
    public bool TrySpendCoins(int amount)
    {
        if (coins < amount) { CoinWarning.Show(); return false; }   // "Not enough coins!" feedback
        coins -= amount;
        UpdateHUD();
        return true;
    }

    // Pays out shards into Wallet, freezes the game, and shows the summary screen
    public void endRun(bool won = false)
    {
        if (runEnded) return;
        runEnded = true;
        if (healthWarn != null) healthWarn.SetActive(false);
        StopAllCoroutines();
        int shards = rewardCalc() + (won ? victoryBonusShards : 0);
        Wallet.Add(shards);

        Time.timeScale = 0f;
        if (summaryScreen != null) summaryScreen.Show(won, wavesCleared, enemiesKilled, coinsEarned, shards);
    }

    // ===================================
    //              BASE
    // ===================================
    // Called by Enemy.reachEnd. The run ends when health reaches 0.
    public void damageBase(int amount)
    {
        if (runEnded) return;
        if (CamShake.Instance != null) CamShake.Instance.Shake(0.25f, 0.15f);   // null check (Gmo)

        if (aus != null && hurt != null) aus.PlayOneShot(hurt);
        baseHealth = Mathf.Max(baseHealth - amount, 0);
        UpdateHUD();

        if (baseHealth == 0)
        {
            endRun();
            return;
        }

        // low health warning: checked AFTER the damage, so it uses the new health (Gmo)
        if (baseHealth <= lowHealthAt && healthWarn != null && !healthWarn.activeSelf)
        {
            healthWarn.SetActive(true);
            Color from = new Color32(168, 56, 56, 255);
            Color to = new Color32(221, 77, 77, 255);
            StartCoroutine(DoTween(from, to, 0.3f));
        }
    }

    // ===================================
    //              REWARDS
    // ===================================
    // CALCULATIONS OF SHARD REWARDS FOR PERMANENT UPGRADES BASED ON WAVES
    public int rewardCalc() => wavesCleared * shardsPerWave;

    IEnumerator DoTween(Color from, Color to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            healthWarn.transform.GetChild(0).GetComponent<TMP_Text>().color = Color.Lerp(from, to, t / duration);
            yield return null;
        }
        healthWarn.transform.GetChild(0).GetComponent<TMP_Text>().color = to;
    }

    void UpdateHUD()
    {
        if (coinText != null) coinText.text = coins.ToString();
        if (baseHealthText != null) baseHealthText.text = baseHealth + "/" + maxBaseHealth;
    }
}