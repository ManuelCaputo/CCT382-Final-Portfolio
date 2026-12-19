// NightManager.cs  (one empty object in the NIGHT scene)
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

[Serializable]
public class MonsterEntry
{
    public string name = "Monster";
    public GameObject prefab;
    [Tooltip("Higher = spawns more often compared to the other entries.")]
    [Min(0f)] public float weight = 1f;
    [Tooltip("Player = hunts the player. Base = goes for the camp.")]
    public EnemyGoal goal = EnemyGoal.Player;
    [Tooltip("Player-goal only: starts chasing the player the moment it spawns.")]
    public bool huntPlayerFromSpawn = true;
}

[Serializable]
public class NightSettings
{
    public string label = "Night";
    [Tooltip("Number of regular monsters (the boss is extra).")]
    public int regularCount = 10;
    public float firstSpawnDelay = 3f;
    [Tooltip("Random wait between spawns: x = shortest, y = longest (seconds).")]
    public Vector2 spawnInterval = new Vector2(2f, 5f);
    [Tooltip("Pause spawning while this many monsters are alive. 0 = no limit.")]
    public int maxAliveAtOnce = 0;
    [Tooltip("Leave empty for no boss.")]
    public GameObject bossPrefab;
    [Tooltip("The boss appears after this many regular monsters have spawned.")]
    public int bossAfterRegularSpawns = 10;
}

public class NightManager : MonoBehaviour
{
    [Header("Nights (element 0 = Night 1)")]
    public NightSettings[] nights =
    {
        new NightSettings { label = "Night 1", regularCount = 10, spawnInterval = new Vector2(3f, 6f) },
        new NightSettings { label = "Night 2", regularCount = 15, spawnInterval = new Vector2(2f, 5f) },
        new NightSettings { label = "Night 3", regularCount = 20, spawnInterval = new Vector2(1.5f, 4f), bossAfterRegularSpawns = 10 },
    };

    [Header("Spawning")]
    [Tooltip("Drag empty objects here. Monsters spawn at a random one each time.")]
    public Transform[] spawnPoints;
    [Tooltip("The kinds of regular monsters. Add new monster types here later.")]
    public MonsterEntry[] monsters;

    [Header("Scenes")]
    public string townScene = "Town";
    public string gameOverScene = "GameOver";   // Step 5. Falls back to retrying the night until it exists.
    public string victoryScene = "Victory";     // Step 5. Falls back to the Town until it exists.
    public float endDelay = 3f;

    [Header("Testing")]
    [Tooltip("0 = use the real night from GameSession. 1-3 = force a night (for testing this scene directly).")]
    public int overrideNight = 0;

    readonly HashSet<EnemyAI> alive = new HashSet<EnemyAI>();
    NightSettings config;
    int nightNumber;
    int planned;        // everything that will spawn this night (regular + boss)
    int finished;       // monsters already dead
    bool allSpawned;
    bool ended;
    int lastSpawnIndex = -1;

    PlayerHealth playerHealth;
    BaseCamp camp;
    TMP_Text counterText, bannerText;

    void Awake()
    {
        nightNumber = overrideNight > 0 ? overrideNight
                    : (GameSession.Instance != null ? GameSession.Instance.CurrentNight : 1);
        config = nights[Mathf.Clamp(nightNumber - 1, 0, nights.Length - 1)];

        planned = config.regularCount + (config.bossPrefab != null ? 1 : 0);
        BuildUI();
    }

    void OnEnable() => EnemyAI.Died += OnEnemyDied;
    void OnDisable() => EnemyAI.Died -= OnEnemyDied;

    void Start()
    {
        camp = BaseCamp.Instance;
        if (camp != null) camp.Destroyed += OnCampDestroyed;
        else Debug.LogError("NightManager: no BaseCamp in the scene. Add the BaseCamp script to the carriage.");

        playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (spawnPoints == null || spawnPoints.Length == 0)
            Debug.LogError("NightManager: assign at least one Spawn Point.");
        if (monsters == null || monsters.Length == 0)
            Debug.LogError("NightManager: add at least one Monster entry.");

        StartCoroutine(Banner($"{config.label.ToUpper()}", 2.5f));
        StartCoroutine(SpawnRoutine());
        RefreshCounter();
    }

    void OnDestroy()
    {
        if (camp != null) camp.Destroyed -= OnCampDestroyed;
    }

    void Update()
    {
        if (ended) return;

        // Monsters removed some other way (fell out of the map, etc.) still count as finished.
        int removed = alive.RemoveWhere(e => e == null);
        if (removed > 0) { finished += removed; RefreshCounter(); }

        if (playerHealth != null && playerHealth.IsDead)
        {
            StartCoroutine(LoseRoutine("YOU DIED"));
            return;
        }

        // Complete only when EVERYTHING has spawned and EVERYTHING is dead (the boss included).
        if (allSpawned && alive.Count == 0)
            StartCoroutine(WinRoutine());
    }

    // ================= Spawning =================
    IEnumerator SpawnRoutine()
    {
        yield return new WaitForSeconds(config.firstSpawnDelay);

        int regularSpawned = 0;
        bool bossDone = config.bossPrefab == null;
        int bossAt = Mathf.Min(config.bossAfterRegularSpawns, config.regularCount);

        while (!ended && (regularSpawned < config.regularCount || !bossDone))
        {
            if (config.maxAliveAtOnce > 0 && alive.Count >= config.maxAliveAtOnce)
            {
                yield return null;
                continue;
            }

            if (!bossDone && regularSpawned >= bossAt)
            {
                Spawn(config.bossPrefab, EnemyGoal.Base, false);   // the boss always goes for the camp
                bossDone = true;
            }
            else if (regularSpawned < config.regularCount)
            {
                var entry = PickMonster();
                if (entry != null) Spawn(entry.prefab, entry.goal, entry.huntPlayerFromSpawn);
                else planned--;
                regularSpawned++;
            }

            RefreshCounter();
            yield return new WaitForSeconds(Random.Range(config.spawnInterval.x, config.spawnInterval.y));
        }

        allSpawned = true;
    }

    MonsterEntry PickMonster()
    {
        if (monsters == null) return null;

        float total = 0f;
        foreach (var m in monsters) if (m.prefab != null) total += m.weight;
        if (total <= 0f) return null;

        float roll = Random.value * total;
        foreach (var m in monsters)
        {
            if (m.prefab == null) continue;
            roll -= m.weight;
            if (roll <= 0f) return m;
        }
        return null;
    }

    void Spawn(GameObject prefab, EnemyGoal goal, bool hunt)
    {
        if (prefab == null || spawnPoints == null || spawnPoints.Length == 0) { planned--; return; }

        // Random spawn point, but never the same one twice in a row.
        int index = Random.Range(0, spawnPoints.Length);
        if (spawnPoints.Length > 1 && index == lastSpawnIndex) index = (index + 1) % spawnPoints.Length;
        lastSpawnIndex = index;

        Transform point = spawnPoints[index];
        Vector3 pos = point.position;
        if (NavMesh.SamplePosition(point.position, out NavMeshHit hit, 4f, NavMesh.AllAreas)) pos = hit.position;
        else Debug.LogWarning($"NightManager: spawn point '{point.name}' is not near the NavMesh.", point);

        GameObject go = Instantiate(prefab, pos, point.rotation);
        var ai = go.GetComponent<EnemyAI>();
        if (ai == null)
        {
            Debug.LogWarning($"NightManager: prefab '{prefab.name}' has no EnemyAI, skipped.");
            Destroy(go);
            planned--;
            return;
        }

        ai.Configure(goal, hunt);
        alive.Add(ai);
    }

    void OnEnemyDied(EnemyAI enemy)
    {
        if (alive.Remove(enemy))
        {
            finished++;
            RefreshCounter();
        }
    }

    // ================= Win / Lose =================
    void OnCampDestroyed()
    {
        if (!ended) StartCoroutine(LoseRoutine("THE CARRIAGE WAS DESTROYED"));
    }

    IEnumerator WinRoutine()
    {
        ended = true;
        var gs = GameSession.Instance;
        int night = nightNumber;

        // CompleteNight refuses to pay the same night twice.
        bool paid = gs != null && gs.CompleteNight();
        string text = paid ? $"NIGHT {night} COMPLETE\n+${gs.nightReward}" : $"NIGHT {night} COMPLETE";
        StartCoroutine(Banner(text, endDelay + 5f));

        yield return new WaitForSeconds(endDelay);

        if (gs != null && gs.GameFinished) LoadOrFallback(victoryScene, townScene);
        else SceneFader.Load(townScene);
    }

    IEnumerator LoseRoutine(string message)
    {
        ended = true;
        StopCoroutine(nameof(SpawnRoutine));
        StartCoroutine(Banner(message, endDelay + 5f));

        yield return new WaitForSeconds(endDelay);

        // No GameOver scene yet (Step 5): retry the same night. Money and upgrades are kept.
        if (Application.CanStreamedLevelBeLoaded(gameOverScene)) SceneFader.Load(gameOverScene);
        else SceneFader.Load(SceneManager.GetActiveScene().name);
    }

    void LoadOrFallback(string preferred, string fallback)
    {
        SceneFader.Load(Application.CanStreamedLevelBeLoaded(preferred) ? preferred : fallback);
    }

    // ================= UI =================
    void BuildUI()
    {
        var canvas = UIBuilder.CreateCanvas("NightCanvas", 25, transform);

        counterText = UIBuilder.Text(canvas.transform, "", 34f, TextAlignmentOptions.Center, Vector2.zero, new Vector2(700f, 50f));
        var cr = counterText.rectTransform;
        cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(0.5f, 1f);
        cr.anchoredPosition = new Vector2(0f, -80f);

        bannerText = UIBuilder.Text(canvas.transform, "", 90f, TextAlignmentOptions.Center, new Vector2(0f, 150f), new Vector2(1400f, 300f));
        bannerText.fontStyle = FontStyles.Bold;
        bannerText.gameObject.SetActive(false);
    }

    void RefreshCounter()
    {
        if (counterText != null)
            counterText.text = $"Monsters left: {Mathf.Max(0, planned - finished)}";
    }

    IEnumerator Banner(string text, float seconds)
    {
        bannerText.text = text;
        bannerText.gameObject.SetActive(true);
        yield return new WaitForSeconds(seconds);
        if (bannerText != null) bannerText.gameObject.SetActive(false);
    }

    // ================= Debug (right-click the component header in Play mode) =================
    [ContextMenu("Debug: Kill all alive monsters")]
    void DebugKillAll()
    {
        foreach (var e in new List<EnemyAI>(alive))
            if (e != null) e.TakeDamage(99999f);
    }
}