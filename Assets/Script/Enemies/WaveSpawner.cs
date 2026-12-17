using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using TMPro;

// =====================================================
// WaveSpawner
// Spawns waves of enemies on the path
// Each wave will have more enemies and health
// 
// Math:
// enemies = startEnemies + extraEnemiesPerWave * (wave - 1)
// health multiplier = 1 + healthGrowth * (wave - 1)
// speed multiplier = 1 + speedGrowth * (wave - 1), capped at maxSpeedMultiplier
// boss: every "bossEvery" waves, 1 boss is added and spawned last
// start: waits for the player (Space / Start button) before wave 1
// new ghosts: the first time a type appears, the info panel explains it
// wave cleared: a "WAVE N CLEARED" banner shows the bonus coins (Gmo)
// next-wave preview: during the break, small text under "Wave N" says what to press
//   and how many ghosts / which new type are coming next (Gmo)
// during a wave, the same text shows how many ghosts are left and how much tougher they are (Gmo)
// new ghost types are guaranteed to spawn at least once in their first wave (Gmo)
// elite ghosts: a small chance any ghost spawns bigger, tougher, worth more coins, with a gold glow (Gmo)
//   the first elite of the game shows an "ELITE GHOST!" banner explaining it (Gmo)
//   a type's first appearance is never elite, so the info panel always shows normal stats (Gmo)
// =====================================================

public class WaveSpawner : MonoBehaviour
{
    [Header("Map Generator")]
    public PathGenerator pathGenerator;

    [Header("Enemy Types")]
    public List<EnemyData> enemyTypes = new List<EnemyData>();

    [Header("Wave Timing")]
    public float timeBetweenWaves = 5f;     // break before each wave (seconds)
    public float timeBetweenSpawns = 1f;    // gap between each enemy (seconds)

    [Header("Difficulty Scaling")]
    public int startEnemies = 5;            // enemies in wave 1
    public int extraEnemiesPerWave = 1;     // enemies added each wave
    public float healthGrowth = 0.1f;       // +10% health each wave

    public float speedGrowth = 0.01f;       // +1% speed each wave
    public float maxSpeedMultiplier = 1.5f; // enemies capped at 1.5x speed

    [Header("Boss Waves")]
    public EnemyData bossData;              // boss card (do not put inside Enemy Types)
    public int bossEvery = 10;

    [Header("Elite Ghosts")]                // (Gmo)
    [Range(0f, 1f)]
    public float eliteChance = 0.1f;        // 10% of ghosts are elite
    public int eliteFromWave = 3;           // no elites before this wave
    public float eliteHealth = 2.5f;        // x2.5 health (and shield)
    public int eliteReward = 3;             // x3 coins
    public float eliteSize = 1.25f;         // 25% bigger
    public Color eliteColor = new Color(1f, 0.8f, 0.2f);   // gold

    [Header("Wave Start")]
    public bool waitBeforeFirstWave = true; // let the player build towers before wave 1
    public bool waitEveryWave = false;      // Bloons style: the player starts every wave themselves
    public GameObject startButton;          // optional UI button (its OnClick calls startWaveButton)

    [Header("Effects")]
    public GameObject deathPopEffect;       // particle burst when an enemy is killed
    public TMP_FontAsset bossFont;          // font for the floating "BOSS" label
    public TMP_FontAsset popupFont;         // font for the floating "+coins" text
    public GameObject soulEffect;           // particle burst that rises out of a banished ghost

    [Header("UI")]
    public TMP_Text waveText;               // HUD text: "Wave 5" / "BOSS WAVE 10!" / "Wave 6 in 3"
    public float previewGap = -6f;          // how far below the wave banner the preview sits (Gmo)
    [Range(0.3f, 1.2f)]
    public float previewSize = 0.8f;        // preview font size, as a fraction of the banner's (Gmo)

    [Header("Wave Info (just for checking)")]
    public int currentWave = 0;
    public int enemiesLeftToSpawn = 0;
    public int enemiesAlive = 0;
    public float healthMultiplier = 1f;
    public float speedMultiplier = 1f;

    float timer = 0f;
    bool onBreak = false;
    bool waitingForPlayer = false;          // true = break doesn't end until the player presses start
    bool bossPending = false;               // true = this wave still has a boss to send
    HashSet<EnemyData> seenTypes = new HashSet<EnemyData>();   // ghost types already introduced this game
    List<EnemyData> mustSpawn = new List<EnemyData>();         // new types this wave, sent out first (Gmo)
    TextMeshProUGUI previewText;                               // small text under the banner, made in code (Gmo)
    bool eliteShown = false;                                   // has the "ELITE GHOST!" banner been shown yet (Gmo)
    int waveTotal = 0;                                         // how many ghosts this wave started with (Gmo)

    void Start()
    {
        FloatingText.font = popupFont;      // every floating text uses this font
        Enemy.soulEffect = soulEffect;      // every ghost uses this when it's banished
        makePreviewText();                  // (Gmo)
        
    }

    void Update()
    {
        // count how many enemies are still on the map
        enemiesAlive = FindObjectsByType<Enemy>().Length;

        // count the timer down every frame
        timer -= Time.deltaTime;

        //  1. spawning: still enemies to send out
        if (enemiesLeftToSpawn > 0)
        {
            if (timer <= 0f)
            {
                // the boss is saved for the very last spawn of the wave
                if (bossPending && enemiesLeftToSpawn == 1)
                {
                    spawnEnemy(bossData);
                    bossPending = false;
                }
                else
                {
                    spawnEnemy(pickEnemy());
                }
                enemiesLeftToSpawn--;
                timer = timeBetweenSpawns;
            }
        }

        //  2. wave cleared: start the break
        else if (enemiesAlive == 0 && !onBreak)
        {
            if (currentWave > 0)
            {
                Debug.Log($"Wave {currentWave} cleared!");
                GameManager.Instance?.coinPerWave(currentWave);   // added: wave reward coins (and victory check)

                // "WAVE 5 CLEARED" banner slams in and fades out (Gmo)
                if (GameManager.Instance != null)                  // not in the menu diorama
                {
                    bool bossWave = bossData != null && currentWave % bossEvery == 0;
                    string title = bossWave ? $"BOSS WAVE {currentWave} CLEARED!" : $"WAVE {currentWave} CLEARED";
                    // same math as GameManager.coinPerWave (Jal's growing wave bonus), so the banner shows the real amount
                    GameManager gm = GameManager.Instance;
                    int bonus = gm.coinsPerWave + gm.coinsPerWaveGrowth * (currentWave - 1);
                    WaveBanner.show(title, $"+{bonus} coins", popupFont, bossWave);
                }
            }
            onBreak = true;
            timer = timeBetweenWaves;

            // decide if this break needs the player to press start
            waitingForPlayer = (currentWave == 0 && waitBeforeFirstWave) || (currentWave > 0 && waitEveryWave);
        }
        //  3. break over: start the next wave (only counts down if we're not waiting for the player)
        else if (onBreak && !waitingForPlayer && timer <= 0f)
        {
            startWave();
        }

        // Space: start the next wave now (also skips a countdown)
        if (onBreak && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            startWaveButton();
        }

        // only show the start button during a break
        if (startButton != null) startButton.SetActive(onBreak);

        // HUD text (Gmo):
        //   top line:     "Wave 4"  or  "Wave 4 in 3"
        //   small lines:  break  -> "Press SPACE to start / skip" + "8 ghosts  -  NEW: Axe Ghost"
        //                 wave   -> "Ghosts left: 5 / 8" + "Ghost health +30%"
        if (onBreak && waveText != null)
        {
            waveText.text = waitingForPlayer
                ? $"Wave {currentWave + 1}"
                : $"Wave {currentWave + 1} in {Mathf.CeilToInt(timer)}";
        }
        if (previewText != null)
        {
            previewText.fontSize = waveText.fontSize * previewSize;   // live, so you can tune it in Play mode

            if (onBreak)
            {
                string press = waitingForPlayer ? "Press SPACE to start" : "Press SPACE to skip";
                previewText.text = press + "\n" + getPreview(currentWave + 1);
            }
            else if (currentWave > 0)
            {
                // still to spawn + still walking = ghosts left to deal with
                int left = enemiesLeftToSpawn + enemiesAlive;
                int pct = Mathf.RoundToInt((healthMultiplier - 1f) * 100f);
                string tough = pct > 0 ? $"Ghost health +{pct}%" : "Ghost health: normal";
                previewText.text = $"Ghosts left: {left} / {waveTotal}\n{tough}";
            }
        }

        // TEST: press K to deal 5 damage to every enemy
        if (Keyboard.current.kKey.wasPressedThisFrame)
        {
            foreach (Enemy e in FindObjectsByType<Enemy>())
            {
                e.takeDamage(5);
            }
        }
    }


    // called by Space or the UI button - must be public so the button can see it
    public void startWaveButton()
    {
        if (!onBreak) return;            // a wave is already running, ignore
        startWave();
    }

    // Wave Helper
    void startWave()
    {
        UISound.Play(s => s.waveStart);
        onBreak = false;
        waitingForPlayer = false;
        currentWave++;

        enemiesLeftToSpawn = getEnemyCount(currentWave);
        healthMultiplier = getHealthMultiplier(currentWave);
        speedMultiplier = getSpeedMultiplier(currentWave);
        timer = 0f;     // first enemy spawns right away

        // new ghost types this wave: send each one out at least once (Gmo)
        mustSpawn.Clear();
        foreach (EnemyData ed in enemyTypes)
        {
            if (ed.firstWave == currentWave) mustSpawn.Add(ed);
        }

        // boss wave: add 1 extra enemy (boss), spawns last
        if (bossData != null && currentWave % bossEvery == 0)
        {
            bossPending = true;
            enemiesLeftToSpawn++;
            Debug.Log($"BOSS WAVE {currentWave}: {bossData.enemyName} incoming!");
        }
        waveTotal = enemiesLeftToSpawn;   // for the "Ghosts left: 5 / 8" line (Gmo)
        Debug.Log($"Wave {currentWave} started: {enemiesLeftToSpawn} enemies, health x{healthMultiplier:F1}, speed x{speedMultiplier:F2}");
        // update the HUD
        if (waveText != null)
        {
            waveText.text = bossPending ? $"BOSS WAVE {currentWave}!" : $"Wave {currentWave}";
        }
    }

    // Difficulty Math
    // wave 1 = 5, wave 10 = 14, wave 50 = 54
    int getEnemyCount(int wave)
    {
        return startEnemies + extraEnemiesPerWave * (wave - 1);
    }

    // wave 1 = x1.0, wave 10 = x1.9, wave 50 = x5.9
    float getHealthMultiplier(int wave)
    {
        return 1f + healthGrowth * (wave - 1);
    }

    // wave 1 = x1.0, wave 26 = x1.25, wave 51+ = x1.5 (capped)
    float getSpeedMultiplier(int wave)
    {
        return Mathf.Min(1f + speedGrowth * (wave - 1), maxSpeedMultiplier);
    }



    // Next-wave preview (Gmo)
    // builds a small text in code and hangs it just under the wave banner,
    // so nothing has to be added to MainScene
    void makePreviewText()
    {
        if (waveText == null) return;

        GameObject obj = new GameObject("WavePreview");
        obj.transform.SetParent(waveText.transform, false);     // moves with the banner text
        TextMeshProUGUI t = obj.AddComponent<TextMeshProUGUI>();
        t.font = waveText.font;                                  // same font as the banner
        t.fontStyle = waveText.fontStyle;                        // added (Jal): same style as the banner (e.g. ALL CAPS)
        t.fontSize = waveText.fontSize * previewSize;            // size set in the Inspector
        t.alignment = TextAlignmentOptions.Top;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;                                 // clicks go through it
        t.color = Color.white;
        t.outlineWidth = 0.2f;                                   // dark outline so it reads over the map
        t.outlineColor = new Color32(30, 15, 40, 255);

        // pin its top edge to the bottom edge of the banner text
        RectTransform r = t.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);       // bottom-middle of the banner
        r.pivot = new Vector2(0.5f, 1f);                         // our top-middle
        r.anchoredPosition = new Vector2(0f, previewGap);
        r.sizeDelta = new Vector2(900f, 120f);

        previewText = t;
    }

    // the preview line, e.g. "7 ghosts  -  NEW: Axe Ghost"
    // uses the same math as startWave(), so the numbers always match what actually spawns
    string getPreview(int wave)
    {
        bool boss = bossData != null && wave % bossEvery == 0;
        int count = getEnemyCount(wave) + (boss ? 1 : 0);

        string line = $"{count} ghosts";

        // ghost types that show up for the first time next wave
        foreach (EnemyData ed in enemyTypes)
        {
            if (ed.firstWave == wave) line += $"  -  NEW: {ed.enemyName}";
        }

        if (boss) line += "  -  <color=#FF5A50>BOSS INCOMING</color>";   // red

        return line;
    }

    // Spawn Helper
    // pick a random enemy type that is allowed this wave (checks firstWave on the card)
    EnemyData pickEnemy()
    {
        // new types go first so the preview's promise comes true (Gmo)
        if (mustSpawn.Count > 0)
        {
            EnemyData first = mustSpawn[0];
            mustSpawn.RemoveAt(0);
            return first;
        }

        List<EnemyData> allowed = new List<EnemyData>();
        foreach (EnemyData ed in enemyTypes)
        {
            if (ed.firstWave <= currentWave)
            {
                // add the card once per raffle ticket (spawnWeight)
                // WhiteGhost (3) + OrangeGhost (1) = [White, White, White, Orange]
                for (int i = 0; i < ed.spawnWeight; i++)
                {
                    allowed.Add(ed);
                }
            }
        }

        if (allowed.Count == 0)
        {
            Debug.LogWarning("No enemy types allowed this wave. Check First Wave on your EnemyData cards.");
            return null;
        }

        return allowed[Random.Range(0, allowed.Count)];
    }

    // create the enemy at the start of the path and give it its card + path
    void spawnEnemy(EnemyData ed)
    {
        if (ed == null) return;

        List<Vector3> path = pathGenerator.GetWorldPath();
        GameObject enemy = Instantiate(ed.enemyModel, path[0], Quaternion.identity);
        Enemy e = enemy.GetComponent<Enemy>();

        // elite roll (Gmo): never the boss, never before eliteFromWave,
        // and never a type's first appearance (the info panel should show its normal stats)
        bool elite = ed.type != EnemyData.enemyType.Boss
                     && currentWave >= eliteFromWave
                     && seenTypes.Contains(ed)
                     && Random.value < eliteChance;

        // elites get extra health through the same multiplier the waves use,
        // so the health bar, shield and rage all treat it as their normal full health
        float hp = elite ? healthMultiplier * eliteHealth : healthMultiplier;
        e.initializeEnemy(ed, path, hp);
        e.speed *= speedMultiplier;     // speed scaling (done here so Enemy.cs doesn't need change)

        if (elite)
        {
            // more coins (the gold pop shows it). Enemy scales reward by the health multiplier (Jal),
            // which for elites includes eliteHealth, so redo it with the normal wave multiplier first
            e.reward = Mathf.Max(1, Mathf.RoundToInt(ed.reward * healthMultiplier)) * eliteReward;
            e.enemyName = "Elite " + e.enemyName;
            enemy.transform.localScale *= eliteSize;              // bigger (before HitFlash remembers its size)

            // reuse the boss marker, but gold and smaller: "ELITE" label + glowing light
            BossMarker glow = enemy.AddComponent<BossMarker>();
            glow.labelText = "ELITE";
            glow.bossColor = eliteColor;
            glow.labelSize = 4f;
            glow.labelFont = bossFont;

            // first elite of the game: explain it once (Gmo)
            if (!eliteShown && GameManager.Instance != null)
            {
                eliteShown = true;
                WaveBanner.show("ELITE GHOST!", $"{eliteHealth}x health  -  {eliteReward}x coins", popupFont, false);
            }
        }

        // give every wave enemy a health bar
        if (enemy.GetComponent<EnemyHealthBar>() == null)
        {
            enemy.AddComponent<EnemyHealthBar>();
        }

        // particle burst when enemy is killed
        DeathPop dp = enemy.AddComponent<DeathPop>();
        dp.popEffect = deathPopEffect;

        // boss: floating "BOSS" label + red aura
        if (ed.type == EnemyData.enemyType.Boss)
        {
            BossMarker marker = enemy.AddComponent<BossMarker>();
            marker.labelFont = bossFont;    // hand over the font before its Start() runs
        }

        // first time this ghost type shows up: pause and explain it
        if (!seenTypes.Contains(ed))
        {
            seenTypes.Add(ed);
            GhostInfoPanel.Instance?.show(ed);
        }
    }
}