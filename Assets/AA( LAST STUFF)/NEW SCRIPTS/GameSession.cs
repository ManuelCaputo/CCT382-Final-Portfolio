// GameSession.cs
using System;
using UnityEngine;

public enum UpgradeType { GunDamage = 0, BaseDurability = 1, HorseDuration = 2 }

// Persistent data: night, money, upgrades. Creates itself if no scene contains one.
public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    [Header("Economy")]
    public int startingMoney = 100;
    public int upgradeCost = 100;
    public int nightReward = 100;
    public int totalNights = 3;

    [Header("Upgrade strength")]
    public float gunDamageMultiplier = 1.5f;
    public float baseHealthMultiplier = 1.5f;
    public float horseDurationMultiplier = 1.5f;

    public int Money { get; private set; }
    public int CurrentNight { get; private set; } = 1;   // the night the player is about to play
    public bool GameFinished => CurrentNight > totalNights;

    public event Action Changed;   // UI listens to this to refresh

    readonly bool[] owned = new bool[3];
    int lastRewardedNight = 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance == null)
            new GameObject("GameSession").AddComponent<GameSession>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        NewGame();
    }

    public void NewGame()
    {
        Money = startingMoney;
        CurrentNight = 1;
        lastRewardedNight = 0;
        for (int i = 0; i < owned.Length; i++) owned[i] = false;
        Changed?.Invoke();
    }

    // ----- Upgrades -----
    public bool Owns(UpgradeType t) => owned[(int)t];
    public bool CanAfford => Money >= upgradeCost;

    public bool TryBuy(UpgradeType t)
    {
        if (Owns(t) || Money < upgradeCost) return false;
        Money -= upgradeCost;
        owned[(int)t] = true;
        Changed?.Invoke();
        return true;
    }

    // Read these from gameplay scripts.
    public float GunDamageMultiplier => Owns(UpgradeType.GunDamage) ? gunDamageMultiplier : 1f;
    public float BaseHealthMultiplier => Owns(UpgradeType.BaseDurability) ? baseHealthMultiplier : 1f;
    public float HorseDurationMultiplier => Owns(UpgradeType.HorseDuration) ? horseDurationMultiplier : 1f;

    // ----- Nights -----
    // Pays the reward and advances to the next night. Returns false if this night was already paid.
    public bool CompleteNight()
    {
        if (lastRewardedNight >= CurrentNight) return false;   // never reward the same night twice
        Money += nightReward;
        lastRewardedNight = CurrentNight;
        CurrentNight++;
        Changed?.Invoke();
        return true;
    }

    // ----- Debug (right-click the component header in Play mode) -----
    [ContextMenu("Debug: Add 100 money")]
    void DebugAddMoney() { Money += 100; Changed?.Invoke(); }

    [ContextMenu("Debug: Complete current night (+reward, next night)")]
    void DebugCompleteNight() => CompleteNight();
}