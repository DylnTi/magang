using UnityEngine;

public static class FarmManager
{
    public static void ResolveDaily(GridTile[] tiles)
    {
        if (tiles == null) return;

        float totalISPUChange = 0f;
        foreach (GridTile tile in tiles)
        {
            if (tile != null)
                totalISPUChange += tile.GetDailyISPUContribution();
        }

        ISPUManager ispuManager = ISPUManager.Instance;
        if (ispuManager != null)
            ispuManager.ChangeISPU(totalISPUChange);

        float resolvedISPU = ispuManager != null ? ispuManager.CurrentISPU : 0f;
        foreach (GridTile tile in tiles)
        {
            if (tile != null)
                tile.ResolveDaily(resolvedISPU);
        }

    }
}