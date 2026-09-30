using UnityEngine;

/// <summary>
/// Listener opsional untuk keyboard shortcut B atau Tab (tidak mengganggu OnClick UI dua tombol di Inspector).
/// </summary>
public class ShowMainInventoryUI : MonoBehaviour
{
    [SerializeField] private KeyCode toggleKey = KeyCode.B;
    [SerializeField] private KeyCode altToggleKey = KeyCode.Tab;

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey) || Input.GetKeyDown(altToggleKey))
        {
            ToggleInventoryViaUI();
        }
    }

    private void ToggleInventoryViaUI()
    {
        GameObject group = GameObject.Find("Grup-MainInventory");
        if (group == null) group = GameObject.Find("Group-MainInventory");

        GameObject outsideBtn = GameObject.Find("Show Main Inventory");

        if (group != null)
        {
            bool willOpen = !group.activeSelf;
            group.SetActive(willOpen);

            if (outsideBtn != null)
            {
                outsideBtn.SetActive(!willOpen);
            }
        }
    }
}
