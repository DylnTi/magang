using TMPro;
using UnityEngine;

public class CoinUI : MonoBehaviour
{
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private string prefix = "Koin: ";

    private void OnEnable()
    {
        CoinManager.OnCoinsChanged += UpdateCoins;
        Refresh();
    }

    private void OnDisable()
    {
        CoinManager.OnCoinsChanged -= UpdateCoins;
    }

    private void Refresh()
    {
        if (CoinManager.Instance != null)
            UpdateCoins(CoinManager.Instance.Coins);
    }

    private void UpdateCoins(int amount)
    {
        if (coinText != null)
            coinText.text = prefix + amount.ToString("N0");
    }
}