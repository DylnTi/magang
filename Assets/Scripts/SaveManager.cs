using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    private static SaveManager instance;
    private static FarmSaveData loadedSave;
    private static string SavePath => Path.Combine(Application.persistentDataPath, "farm-save.json");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;

        GameObject saveObject = new GameObject(nameof(SaveManager));
        saveObject.AddComponent<SaveManager>();
        DontDestroyOnLoad(saveObject);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        LoadFromDisk();
    }

    private void OnEnable()
    {
        GameTimeManager.OnDayChanged += HandleDayChanged;
    }

    private void OnDisable()
    {
        GameTimeManager.OnDayChanged -= HandleDayChanged;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveFarm();
    }

    private void OnApplicationQuit()
    {
        SaveFarm();
    }

    private void HandleDayChanged(int day)
    {
        StartCoroutine(SaveAfterDayTransition());
    }

    private IEnumerator SaveAfterDayTransition()
    {
        yield return null;
        SaveFarm();
    }

    private static void LoadFromDisk()
    {
        if (!File.Exists(SavePath))
        {
            loadedSave = new FarmSaveData();
            return;
        }

        try
        {
            loadedSave = JsonUtility.FromJson<FarmSaveData>(File.ReadAllText(SavePath));
            if (loadedSave == null)
                loadedSave = new FarmSaveData();
            if (loadedSave.tiles == null)
                loadedSave.tiles = new List<FarmTileSaveData>();
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"[SaveManager] Gagal membaca save farm: {exception.Message}");
            loadedSave = new FarmSaveData();
        }
    }

    public static bool TryGetSavedDay(out int day)
    {
        day = loadedSave != null ? Mathf.Max(1, loadedSave.currentDay) : 1;
        return loadedSave != null && loadedSave.tiles.Count > 0;
    }

    public static void ApplySavedTiles(GridTile[] tiles)
    {
        if (loadedSave == null || loadedSave.tiles == null || loadedSave.tiles.Count == 0 || tiles == null)
            return;

        Dictionary<string, FarmTileSaveData> savedTiles = new Dictionary<string, FarmTileSaveData>();
        foreach (FarmTileSaveData savedTile in loadedSave.tiles)
        {
            if (savedTile == null) continue;
            savedTiles[GetPositionKey(savedTile.positionX, savedTile.positionY)] = savedTile;
        }

        bool restoredAnyTile = false;
        foreach (GridTile tile in tiles)
        {
            if (tile == null) continue;
            Vector3 position = tile.transform.position;
            string key = GetPositionKey(
                Mathf.RoundToInt(position.x * 1000f),
                Mathf.RoundToInt(position.y * 1000f));
            if (savedTiles.TryGetValue(key, out FarmTileSaveData tileData))
            {
                tile.RestoreSaveData(tileData);
                restoredAnyTile = true;
            }
        }

        if (restoredAnyTile)
            GridTile.NotifyPlantPopulationChanged();
    }

    public static CropData ResolveCropData(string cropId)
    {
        if (string.IsNullOrWhiteSpace(cropId)) return null;

        CropData[] cropAssets = Resources.FindObjectsOfTypeAll<CropData>();
        foreach (CropData cropAsset in cropAssets)
        {
            if (cropAsset != null && cropAsset.GetStableId() == cropId)
                return cropAsset;
        }

        return null;
    }

    public static void SaveFarm()
    {
        if (instance == null) return;

        FarmSaveData saveData = new FarmSaveData
        {
            currentDay = GameTimeManager.Instance != null ? GameTimeManager.Instance.CurrentDay : 1,
            tiles = new List<FarmTileSaveData>()
        };

        foreach (GridTile tile in FindObjectsByType<GridTile>(FindObjectsSortMode.None))
        {
            if (tile != null)
                saveData.tiles.Add(tile.CaptureSaveData());
        }

        try
        {
            string directory = Path.GetDirectoryName(SavePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllText(SavePath, JsonUtility.ToJson(saveData, true));
            loadedSave = saveData;
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"[SaveManager] Gagal menyimpan farm: {exception.Message}");
        }
    }

    private static string GetPositionKey(int x, int y)
    {
        return $"{x}:{y}";
    }
}