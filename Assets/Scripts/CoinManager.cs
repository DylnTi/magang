using System;
using UnityEngine;

public class CoinManager : MonoBehaviour
{
    public static CoinManager Instance { get; private set; }
    public static event Action<int> OnCoinsChanged;

    [SerializeField, Min(0)] private int startingCoins = 50;

    [Header("Testing (Play Mode)")]
    [SerializeField, Min(0), Tooltip("Edit saat Play Mode untuk mengubah saldo langsung.")]
    private int inspectorCoins;

    public int Coins { get; private set; }
    private int lastAppliedInspectorCoins;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        GameSaveSystem.LoadIfPresent();
        Coins = GameSaveSystem.HasLoadedSave
            ? Mathf.Max(0, GameSaveSystem.Data.coins)
            : startingCoins;
        inspectorCoins = Coins;
        lastAppliedInspectorCoins = inspectorCoins;
        OnCoinsChanged?.Invoke(Coins);
    }

    private void Update()
    {
        if (inspectorCoins == lastAppliedInspectorCoins)
            return;

        SetCoins(inspectorCoins);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public bool TrySpend(int amount)
    {
        if (amount < 0 || Coins < amount)
            return false;

        SetCoins(Coins - amount);
        return true;
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0)
            return;

        SetCoins(Coins + amount);
    }

    private void SetCoins(int amount)
    {
        Coins = Mathf.Max(0, amount);
        inspectorCoins = Coins;
        lastAppliedInspectorCoins = inspectorCoins;
        OnCoinsChanged?.Invoke(Coins);
    }
}