using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveLoadManager : Singleton<SaveLoadManager>
{
    public const int MaxSaveSlots = 15;
    internal static RunLeaderboard? CurrentRunLeaderboard { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRunLeaderboard() => CurrentRunLeaderboard = null;
    [SerializeField] private ES3SlotManager slotManager;

    private ES3Settings CurrentSettings
    {
        get
        {
            if (string.IsNullOrEmpty(ES3SlotManager.selectedSlotPath))
            {
                Debug.LogWarning("No save slot selected!");
                return null;
            }

            return new ES3Settings(ES3SlotManager.selectedSlotPath)
            {
                format = ES3.Format.JSON
            };
        }
    }

    public ES3Settings GetSettings() =>  CurrentSettings;

    public bool CreateNewSaveForNewGame(
        OutfitItemSO startingHeroOutfit = null,
        string startingSceneName = "START_MAP")
    {
        if (slotManager == null)
        {
            Debug.LogError("Cannot create a save: the slot manager is not assigned.", this);
            return false;
        }

        if (ES3.DirectoryExists(slotManager.slotDirectory))
        {
            var saveFiles = ES3.GetFiles(slotManager.slotDirectory)
                .Where(file => file.EndsWith(slotManager.slotExtension, StringComparison.OrdinalIgnoreCase))
                .ToList();

            while (saveFiles.Count >= MaxSaveSlots)
            {
                var oldestSave = saveFiles
                    .OrderBy(GetLastSavedAt)
                    .First();
                var oldestSavePath = slotManager.slotDirectory + oldestSave;

                ES3.DeleteFile(oldestSavePath, new ES3Settings(ES3.Location.Cache));
                ES3.DeleteFile(oldestSavePath, new ES3Settings(ES3.Location.File));
                Debug.Log($"Deleted the oldest save slot to make room for a new game: {oldestSavePath}", this);
                saveFiles.Remove(oldestSave);
            }
        }

        var slotName = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var baseName = slotName;
        var suffix = 1;
        while (ES3.FileExists(slotManager.GetSlotPath(slotName)))
            slotName = $"{baseName}_{suffix++}";

        var slot =
            slotManager.CreateNewSlot(slotName);

        ES3SlotManager.selectedSlotPath =
            slot.GetSlotPath();

        // InventorySO is a shared runtime asset and may still hold values from
        // the previously loaded save. A genuinely new game starts with no crystals.
        InventoryController.ResetCrystalBalancesForNewGame();

        ES3.Save("playerInventory_aullaCrystals", 0, CurrentSettings);
        ES3.Save("playerInventory_udrosCrystals", 0, CurrentSettings);

        if (TutorialManager.Instance != null)
            TutorialManager.Instance.InitializeForNewSave();

        // ES3.DeleteFile(
            // ES3SlotManager.selectedSlotPath);

        ES3.Save(
            "SceneName",
            startingSceneName, CurrentSettings);
        
        Debug.Log(
            "Slot path: " +
            ES3SlotManager.selectedSlotPath
        );

        Debug.Log(
            "File exists: " +
            ES3.FileExists(
                ES3SlotManager.selectedSlotPath
            )
        );

        ES3.Save(
            "CurrentNight",
            1, CurrentSettings);

        ES3.Save(
            OutfitManager.HeroOutfitSaveKey,
            OutfitManager.GetOutfitSaveId(startingHeroOutfit),
            CurrentSettings);
        CurrentRunLeaderboard = RunLeaderboard.NoLoad;
        return true;
    }

    private DateTime GetLastSavedAt(string saveFile)
    {
        var settings = new ES3Settings(slotManager.slotDirectory + saveFile)
        {
            format = ES3.Format.JSON
        };

        try
        {
            if (ES3.KeyExists("LastSavedAt", settings))
                return DateTime.FromBinary(ES3.Load<long>("LastSavedAt", settings));
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Could not read the save timestamp for {saveFile}. Using the file timestamp instead. {exception.Message}", this);
        }

        return ES3.GetTimestamp(slotManager.slotDirectory + saveFile).ToLocalTime();
    }

    public void Save()
    {
        if (string.IsNullOrEmpty(
                ES3SlotManager.selectedSlotPath))
            return;

        var settings = CurrentSettings;
        if (settings == null)
            return;

        ES3.Save("SceneName", SceneManager.GetActiveScene().name, settings);

        var saveables = FindObjectsOfType<MonoBehaviour>(true);

        foreach (var mono in saveables)
        {
            if (mono is ISaveable saveable)
            {
                saveable.Save();
            }
        }

        ES3.Save(
            "CurrentNight",
            HordeManager.Instance.currentHorde, CurrentSettings);

        ES3.Save(
            "LastSavedAt",
            System.DateTime.Now.ToBinary(), CurrentSettings);
    }

    public async void Load()
    {
        if (string.IsNullOrEmpty(
                ES3SlotManager.selectedSlotPath))
            return;

        var settings = CurrentSettings;
        if (settings == null || !ES3.KeyExists("SceneName", settings))
        {
            Debug.LogWarning("The selected save has no saved scene name.", this);
            return;
        }

        var sceneName = ES3.Load<string>("SceneName", settings);

        if (TutorialManager.Instance != null)
            TutorialManager.Instance.BeginLoadingSeenTutorials();

        // Gameplay can resume before the transition's final delay finishes.
        var previousScene = SceneManager.GetActiveScene();
        var previousCategory = CurrentRunLeaderboard;
        CurrentRunLeaderboard = RunLeaderboard.Loaded;
        try
        {
            await LoadingSceneManager.Instance.LoadScene(sceneName, true);
        }
        catch
        {
            if (SceneManager.GetActiveScene() == previousScene)
                CurrentRunLeaderboard = previousCategory;
            throw;
        }
        if (HordeManager.Instance != null && ES3.KeyExists("CurrentNight", settings))
            HordeManager.Instance.currentHorde = ES3.Load<int>("CurrentNight", settings);

        var saveables = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .OfType<ISaveable>()
            .OrderBy(GetLoadPriority)
            .ToArray();

        foreach (var saveable in saveables)
        {
            saveable.Load();
        }

        MigrateLegacyEquippedOutfitIfNeeded();

        if (Player.Instance != null && Player.Instance.PlayerAttack != null)
            Player.Instance.PlayerAttack.RecalculateDamage();

        if (sceneName == "Base_Demo")
            StartMapTutorialBootstrap.ShowVillageArrivalIfNeeded();
    }

    private static int GetLoadPriority(ISaveable saveable)
    {
        if (saveable is Player) return 0;
        if (saveable is InventoryController) return 1;
        if (saveable is OutfitManager) return 2;
        if (saveable is PlayerSkillManager) return 3;
        if (saveable is SkillsManager) return 4;
        if (saveable is NPCManager) return 5;
        if (saveable is TavernManager) return 6;
        if (saveable is WorldManager) return 7;
        return 8;
    }

    private void MigrateLegacyEquippedOutfitIfNeeded()
    {
        var settings = CurrentSettings;
        if (settings == null || ES3.KeyExists(OutfitManager.HeroOutfitSaveKey, settings))
            return;

        var equippedItemsManager = EquippedItemsManager.Instance;
        var equippedItems = equippedItemsManager != null ? equippedItemsManager.EquippedItems : null;
        if (equippedItems == null || equippedItems.Count <= 2 ||
            equippedItems[2].item is not OutfitItemSO legacyOutfit)
            return;

        OutfitManager.ApplyHeroOutfit(legacyOutfit);
        equippedItems[2] = InventoryItem.GetEmptyItem();
        equippedItemsManager.InitializeEquippedSlots();

        ES3.Save(OutfitManager.HeroOutfitSaveKey, OutfitManager.GetOutfitSaveId(legacyOutfit), settings);
        ES3.Save("playerInventory_equippedItems", equippedItems, settings);
    }

}
