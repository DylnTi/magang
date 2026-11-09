using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
internal sealed class GameSaveData
{
    public int version = 1;
    public bool hasPlayerPosition;
    public float playerX;
    public float playerY;
    public float playerZ;
    public int coins;
    public int day;
    public int minuteOfDay;
    public float ispu;
    public List<InventoryCountSaveData> seeds = new List<InventoryCountSaveData>();
    public List<InventoryCountSaveData> harvests = new List<InventoryCountSaveData>();
    public List<InventorySlotSaveData> inventorySlots = new List<InventorySlotSaveData>();
    public List<HarvestQualitySaveData> harvestQualities = new List<HarvestQualitySaveData>();
    public List<GridTileSaveData> tiles = new List<GridTileSaveData>();
}

[Serializable]
internal sealed class InventoryCountSaveData
{
    public string cropId;
    public int count;
}

[Serializable]
internal sealed class InventorySlotSaveData
{
    public int slotIndex;
    public int count;
    public string kind;
    public string cropId;
    public string itemId;
    public string itemName;
    public int fertilizerLevel;
    public float fertilizerGrowthMultiplier;
    public int toolType;
    public bool isStackable;
}

[Serializable]
internal sealed class HarvestQualitySaveData
{
    public string cropId;
    public List<float> qualities = new List<float>();
}

[Serializable]
internal sealed class GridTileSaveData
{
    public float x;
    public float y;
    public float z;
    public bool isTilled;
    public bool wateredToday;
    public float wetMinutesRemaining;
    public bool hasCrop;
    public string cropId;
    public int currentStage;
    public float stageProgressMinutes;
    public float currentDryMinutes;
    public bool cropWateredToday;
    public bool isDead;
    public bool hasCompost;
    public int appliedFertilizerLevel;
    public float fertilizerGrowthMultiplier;
}

public static class GameSaveSystem
{
    private const string SaveFileName = "game-save.json";
    private static GameSaveData saveData;
    private static bool initialized;
    private static bool newGamePending;
    private static float autosaveTimer;

    internal static bool HasLoadedSave => initialized && saveData != null && saveData.version == 1;
    internal static GameSaveData Data => saveData;

    private static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

    public static void LoadIfPresent()
    {
        if (initialized)
        {
            newGamePending = false;
            return;
        }

        initialized = true;
        if (!File.Exists(SavePath))
            return;

        try
        {
            string json = File.ReadAllText(SavePath);
            GameSaveData loaded = JsonUtility.FromJson<GameSaveData>(json);
            if (loaded == null || loaded.version != 1)
            {
                Debug.LogError("[GameSave] File save kosong atau versinya tidak didukung. Game dimulai dengan data awal.");
                return;
            }

            saveData = loaded;
        }
        catch (IOException exception)
        {
            Debug.LogError($"[GameSave] Gagal membaca save: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.LogError($"[GameSave] Tidak memiliki izin untuk membaca save: {exception.Message}");
        }
        catch (ArgumentException exception)
        {
            Debug.LogError($"[GameSave] Format save tidak valid: {exception.Message}");
        }
    }

    public static bool SaveGame()
    {
        if (newGamePending)
            return false;

        LoadIfPresent();
        if (GameTimeManager.Instance == null || InventoryManager.Instance == null)
            return false;

        GameSaveData captured = new GameSaveData();
        if (Player.Instance != null)
        {
            Vector3 position = Player.Instance.transform.position;
            captured.hasPlayerPosition = true;
            captured.playerX = position.x;
            captured.playerY = position.y;
            captured.playerZ = position.z;
        }

        captured.coins = CoinManager.Instance != null ? CoinManager.Instance.Coins : 0;
        captured.day = GameTimeManager.Instance.CurrentDay;
        captured.minuteOfDay = GameTimeManager.Instance.CurrentHour * 60 + GameTimeManager.Instance.CurrentMinute;
        captured.ispu = ISPUManager.Instance != null ? ISPUManager.Instance.CurrentISPU : 0f;
        InventoryManager.Instance.CaptureSaveData(captured);

        foreach (GridTile tile in GridTile.GetTilesForSave())
        {
            if (tile != null)
                captured.tiles.Add(tile.CaptureSaveData());
        }

        try
        {
            string directory = Path.GetDirectoryName(SavePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            string temporaryPath = SavePath + ".tmp";
            File.WriteAllText(temporaryPath, JsonUtility.ToJson(captured));
            File.Copy(temporaryPath, SavePath, true);
            File.Delete(temporaryPath);
            saveData = captured;
            return true;
        }
        catch (IOException exception)
        {
            Debug.LogError($"[GameSave] Gagal menyimpan game: {exception.Message}");
            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.LogError($"[GameSave] Tidak memiliki izin untuk menyimpan game: {exception.Message}");
            return false;
        }
    }

    public static bool StartNewGame()
    {
        if (!initialized)
            LoadIfPresent();

        try
        {
            if (File.Exists(SavePath))
                File.Delete(SavePath);
        }
        catch (IOException exception)
        {
            Debug.LogError($"[GameSave] Gagal menghapus save lama: {exception.Message}");
            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.LogError($"[GameSave] Tidak memiliki izin untuk menghapus save lama: {exception.Message}");
            return false;
        }

        saveData = null;
        initialized = true;
        newGamePending = true;
        autosaveTimer = 0f;
        AchievementManager.ResetSavedProgress();
        ElderMissionManager.ResetSavedProgress();
        return true;
    }

    public static bool HasSaveFile()
    {
        return LoadSavedGame();
    }

    public static bool LoadSavedGame()
    {
        initialized = false;
        saveData = null;
        LoadIfPresent();
        return HasLoadedSave;
    }

    internal static CropData FindCrop(string cropId)
    {
        if (string.IsNullOrEmpty(cropId))
            return null;

        CropData match = null;
        foreach (CropData crop in Resources.FindObjectsOfTypeAll<CropData>())
        {
            if (crop == null || !string.Equals(GetCropId(crop), cropId, StringComparison.Ordinal))
                continue;

            if (match != null)
            {
                Debug.LogError($"[GameSave] ID CropData duplikat: {cropId}");
                return null;
            }

            match = crop;
        }

        return match;
    }

    internal static string GetCropId(CropData crop)
    {
        return crop == null ? string.Empty : crop.name + "|" + crop.plantName;
    }

    internal static bool TryGetTileData(Vector3 position, out GridTileSaveData tileData)
    {
        LoadIfPresent();
        if (HasLoadedSave && saveData.tiles != null)
        {
            foreach (GridTileSaveData candidate in saveData.tiles)
            {
                if (candidate == null)
                    continue;

                Vector3 savedPosition = new Vector3(candidate.x, candidate.y, candidate.z);
                if ((savedPosition - position).sqrMagnitude <= 0.0001f)
                {
                    tileData = candidate;
                    return true;
                }
            }
        }

        tileData = null;
        return false;
    }

    internal static void TickAutosave(float unscaledDeltaTime)
    {
        if (newGamePending)
            return;

        autosaveTimer += unscaledDeltaTime;
        if (autosaveTimer < 10f)
            return;

        autosaveTimer = 0f;
        SaveGame();
    }

    internal static void SaveOnApplicationPause(bool paused)
    {
        if (paused && !newGamePending)
            SaveGame();
    }

    internal static void SaveOnApplicationQuit()
    {
        if (!newGamePending)
            SaveGame();
    }
}
