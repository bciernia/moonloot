using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

[Serializable]
public class NpcDialogueHistoryEntry
{
    public int Sequence;
    public string EventName;
    public string Subject;
    public string Detail;
}

public class HordeManager : Singleton<HordeManager>, ISaveable
{
    [Header("Horde Settings")]
    public int currentHorde = 1;
    public int enemiesPerHorde = 1;
    public int enemiesIncreasePerHorde = 1;

    [Header("Enemies")]
    [SerializeField] private GameObject corruptedVillager;

    [Header("Shared damage for normal enemies and elites")]
    [SerializeField, Min(0f)] private float normalEnemyDamageMin = 1f;
    [SerializeField, Min(0f)] private float normalEnemyDamageMax = 3f;
    [SerializeField, Min(0f)] private float eliteEnemyDamageMin = 2f;
    [SerializeField, Min(0f)] private float eliteEnemyDamageMax = 5f;
    [SerializeField, Min(0f)] private float enemyDamageIncreasePerNight = 0.05f;
    [SerializeField, Min(1f)] private float enemyDamageMultiplierCap = 1.75f;

    [Header("Tutorial map")]
    [SerializeField] private EnemyPoolSO tutorialEnemyPool;

    private EnemyPoolSO CurrentEnemyPool =>
        _tutorialRun && tutorialEnemyPool != null
            ? tutorialEnemyPool
            : CurrentNightLocation != null
                ? CurrentNightLocation.EnemyPool
                : null;
    
    [SerializeField] private HordeConfigSO hordeConfig;
    public BoostPickup RollBoostDrop(EnemyStatistics enemy) =>
        IsNightRunning && hordeConfig != null ? hordeConfig.RollBoostDrop(enemy) : null;
    private string _previousScene;
    private readonly HashSet<EnemyStatistics> _livingEnemies = new();
    private HordeMapPopulation _mapPopulation = HordeMapPopulation.Standard;
    private float _nextPopulationCleanup;
    private HordeObjective _currentObjective;

    [Header("Defend objective object")]
    [SerializeField] private GameObject defendPrefab;
    [SerializeField] private float defendMultiplier = 0.5f;
    
    [Header("ExitPrefab")]
    [SerializeField] private GameObject exitPrefab;
    [Header("BossExitPrefab")]
    [SerializeField] private GameObject bossExitPrefab;
    
    [Header("Villagers")]
    [SerializeField] public List<VillageNpcData> workerPool;
    [SerializeField] private GameObject rescueCagePrefab;
    
    [SerializeField] private NpcDatabase _npcDatabase;
    [SerializeField] private MutationDatabase _mutationDatabase;
    
    [SerializeField] private NightDatabaseSO _nightDatabase;
    
    [Header("Obelisk Objective")]
    [SerializeField] private GameObject obeliskPrefab;
    
    [Header("Horde chests")]
    [SerializeField] private GameObject[] specialChestPrefabs = Array.Empty<GameObject>();
    private Coroutine _mimicRoutine;

    [Header("Wave count")]
    [SerializeField] private int wavesCount = 5;
    [SerializeField] private float timeBetweenWaves = 60f;
    [SerializeField] private int baseEnemiesPerWave = 25;
    [SerializeField] private int additionalEnemiesPerWave = 5;
    [SerializeField] private float spawnDelay = 0.5f;
    
    [Header("Elite chances")]
    [SerializeField, Range(0f, 1f)] private float eliteChanceStart = 0.04f;
    [SerializeField, Min(0f)] private float eliteChanceIncreasePerWave = 0.04f;
    [Tooltip("Maximum final elite chance in a regular wave, including the moon bonus.")]
    [SerializeField, Range(0f, 1f)] private float eliteChanceMax = 0.45f;
    
    [Header("Endless")]
    [SerializeField] private float endlessSpawnInterval = 2f;
    [SerializeField] private float endlessMinSpawnInterval = 0.25f;
    [SerializeField] private float endlessDifficultyIncreaseTime = 30f;
    [SerializeField] private float endlessDifficultyIncrease = 0.15f;
    [SerializeField] private float endlessSpeedIncrease = 0.08f;
    [SerializeField] private float endlessEliteChanceIncrease = 0.05f;
    [SerializeField] private float endlessEliteChanceMax = 0.9f;
    [SerializeField] private int endlessMaxAliveEnemies = 50;
    [SerializeField] private float bossToEndlessTime = 90f;
    [SerializeField] private float endlessSpawnIntervalDecrease = 0.15f;
    
    private int _endlessStage;
    private float _endlessTime;
    private float _bossToEndlessTimer;
    private bool _endlessStarted;
    
    private float _timeToNextWave;
    private int _currentWave;
    private bool _isWaveActive;
    private bool _isWaitingForNextWave;
    
    private int _activatedObelisks;
    private int _spawnedObelisks;
    private NightStartType _nightStartType;
    private Coroutine _waveSpawnRoutine;
    private Coroutine _endlessRoutine;
    private Coroutine _sceneSpawnRoutine;
    
    public NightLocationSO CurrentNightLocation { get; private set; }

    public string GetLocationSceneName(string sceneName)
    {
        var location = _nightDatabase?.NormalNights?.Find(night => night != null && night.ContainsScene(sceneName));
        return location != null ? location.SceneName : sceneName;
    }
    
    public HordeData PreparedData { get; private set; }
    public MutationData PreparedMutation { get; private set; }
    
    private readonly List<PreparedNightOption> _preparedNightOptions = new();

    public IReadOnlyList<PreparedNightOption> PreparedNightOptions =>
        _preparedNightOptions;
    
    public Transform DefendTarget { get; private set; }
    public HordeObjective CurrentObjective => _currentObjective;
    public bool IsTutorialRun => _tutorialRun;
    public bool IsNightRunning => _isNightRunning;
    public int CurrentWave => _currentWave;
    public bool IsHeroNight => NightCycleStep == 3;

    private GameObject _defendTarget;
    private bool _defendActive = false;
    private const float _defendDuration = 60f;
    private const int _maxAliveEnemies = 5;

    private HordeMutation _currentMutationType;
    private bool _bossSpawned = false;
    private int _rescuedNpcCount = 0;
    
    private Coroutine _nightRoutine;
    private bool _isNightRunning;
    
    private bool _bossAlive;
    
    private bool _hordePrepared;
    private bool _tutorialRun;

    [Header("NPC dialogue history")]
    [SerializeField] private string _lastDialogueLocation = string.Empty;
    [SerializeField] private int _lastDialogueHordeNumber;
    [SerializeField] private string _lastDialogueEvent = string.Empty;
    [SerializeField] private string _lastDialogueEventSubject = string.Empty;
    [SerializeField] private string _lastDialogueEventDetail = string.Empty;
    [SerializeField] private int _dialogueEventSequence;
    [SerializeField] private int _dialogueEventConsumedSequence;
    [SerializeField] private List<NpcDialogueHistoryEntry> _dialogueEvents = new();

    public string LastDialogueLocation => _lastDialogueLocation;
    public int LastDialogueHordeNumber => _lastDialogueHordeNumber;
    public string LastDialogueEvent => _lastDialogueEvent;
    public string LastDialogueEventSubject => _lastDialogueEventSubject;
    public string LastDialogueEventDetail => _lastDialogueEventDetail;
    public int DialogueEventSequence => _dialogueEventSequence;

    public NpcDialogueHistoryEntry GetNextPendingDialogueEvent()
    {
        return _dialogueEvents.FirstOrDefault(entry =>
            entry != null && entry.Sequence > _dialogueEventConsumedSequence);
    }

    public bool TryConsumeDialogueEvent(int sequence)
    {
        if (sequence <= _dialogueEventConsumedSequence ||
            !_dialogueEvents.Any(entry => entry != null && entry.Sequence == sequence))
            return false;

        _dialogueEventConsumedSequence = sequence;
        return true;
    }

    private GameObject _spawnedExit;
    private bool _isExitSpawned = false;
    
    private bool _objectiveCompleted;
    
    private int _aliveTrees;

    public MoonData CurrentMoon { get; set; }
    
    public VillageNpcRuntime SelectedNpc { get; set; }
    
    private List<VillageNpcRuntime> _spawnedNpcsThisRun = new();

    [Header("Nythera night")] [SerializeField]
    private GameObject mimicChestPrefab;
    
    public int NightCycleStep { get; private set; } = 1;
    
    public VillageNpcRuntime CurrentHeroNpc { get; private set; }
    
    public int CurrentObjectiveProgress { get; private set; }
    
    private List<NightReward> _preparedRewards = new();

    public IReadOnlyList<NightReward> PreparedRewards => _preparedRewards;
    public NightStartType NightStartType => _nightStartType;
    
    public int CurrentObjectiveTarget =>
        CurrentMoon != null
            ? CurrentMoon.RequiredAmount
            : 0;
    
    private NightLocationSO _lastNightLocation;
    
    public static Action OnHordeStarted;
    public static Action<int> OnHordeFinished;
    public Action<int, int> OnObjectiveProgressChanged;
    public static Action<Transform> OnExitSpawned;
    public static Action OnExitRemoved;
    public static Action OnEndlessStarted;

    private void Start()
    {
        if (InventoryController.Instance != null)
        {
            InventoryController.Instance.OnInventoryChanged += RefreshObjective;
        }
        
        CorruptedVillager.OnCorruptedVillagerKilled += RefreshObjective;
    }

    private void OnEnable() => EnemyEvents.EnemyKilled += RemoveLivingEnemy;

    private void RemoveLivingEnemy(EnemyStatistics enemy) => _livingEnemies.Remove(enemy);

    private bool HasRoomForEnemies(int limit)
    {
        if (_livingEnemies.Count >= limit && Time.time >= _nextPopulationCleanup)
        {
            // Some scene objects can be destroyed without a kill event.
            _livingEnemies.RemoveWhere(enemy => enemy == null);
            _nextPopulationCleanup = Time.time + 1f;
        }
        return _livingEnemies.Count < limit;
    }

    private void OnDisable()
    {
        EnemyEvents.EnemyKilled -= RemoveLivingEnemy;
        if (InventoryController.Instance != null)
        {
            InventoryController.Instance.OnInventoryChanged -= RefreshObjective;
        }
        
        CorruptedVillager.OnCorruptedVillagerKilled -= RefreshObjective;
    }
    
    private void SavePreviousScene()
    {
        _previousScene = SceneManager.GetActiveScene().name;
    }
    
    private IEnumerator HordeWaveRoutine(
        EnemySpawner[] spawners,
        HordeData data)
    {
        _isNightRunning = true;
        if (mimicChestPrefab != null &&
            (CurrentMoon.ObjectiveType == MoonObjectiveType.FindMimics ||
             CurrentEnemyPool.NormalEnemies.Contains(mimicChestPrefab) ||
             CurrentEnemyPool.EliteEnemies.Contains(mimicChestPrefab)))
            _mimicRoutine = StartCoroutine(MaintainMimics(spawners, data));
        _currentWave = 1;
        _endlessStarted = false;

        while (_isNightRunning && _currentWave <= wavesCount)
        {
            if (_currentWave < wavesCount)
            {
                _timeToNextWave = timeBetweenWaves;

                _waveSpawnRoutine =
                    StartCoroutine(SpawnWave(spawners, data));
                
                yield return WaveTimer();

                if (_waveSpawnRoutine != null)
                {
                    StopCoroutine(_waveSpawnRoutine);
                    _waveSpawnRoutine = null;
                }
                
                _currentWave++;

                continue;
            }

            yield return SpawnBossWave(spawners, data);

            yield return BossToEndlessTimer(spawners);

            yield break;
        }
    }
    private IEnumerator SpawnBossWave(
        EnemySpawner[] spawners,
        HordeData data)
    {
        Debug.Log("BOSS WAVE STARTED");

        SpawnBoss(data);

        yield return SpawnWave(spawners, data, bossEscort: true);
    }
    
    private IEnumerator BossToEndlessTimer(EnemySpawner[] spawners)
    {
        _bossToEndlessTimer = bossToEndlessTime;

        Debug.Log(
            $"Boss spawned. Endless mode starts in {_bossToEndlessTimer} seconds."
        );

        while (_isNightRunning && _bossToEndlessTimer > 0f && !_endlessStarted)
        {
            _bossToEndlessTimer -= Time.deltaTime;

            yield return null;
        }

        if (!_isNightRunning || _endlessStarted)
            yield break;

        _bossToEndlessTimer = 0f;

        StartEndlessMode(spawners);
    }
    
    private List<NightReward> GetRandomRewards(NightLocationSO location)
    {
        const int minCrystalReward = 3;
        const int maxCrystalReward = 8;
        var rewards = new List<NightReward>();

        if (location != null &&
            location.Rewards != null &&
            location.Rewards.Count > 0)
        {
            var rewardCount = GetRewardCount(currentHorde);

            var availableRewards = location.Rewards
                .Where(reward => reward != null && reward.Item != null && reward.Amount > 0)
                // Crystal rewards are handled separately below so later-game
                // crystals left in location lists cannot appear in the demo.
                .Where(reward => !IsCrystalReward(reward.Item))
                .OrderBy(_ => Random.value)
                .ToList();

            for (var i = 0;
                 i < rewardCount && i < availableRewards.Count;
                 i++)
            {
                rewards.Add(availableRewards[i]);
            }
        }

        // Keep the configured Aulla/Udros amount when the selected location has
        // one; otherwise offer one of those two demo currencies as a bonus.
        var configuredDemoCrystalReward = location != null && location.Rewards != null
            ? location.Rewards.FirstOrDefault(reward =>
                reward != null && reward.Item != null && reward.Amount > 0 &&
                IsDemoCrystalReward(reward.Item))
            : null;

        if (configuredDemoCrystalReward != null)
        {
            rewards.Add(new NightReward
            {
                Item = configuredDemoCrystalReward.Item,
                Amount = Random.Range(minCrystalReward, maxCrystalReward + 1)
            });
        }
        else
        {
            var crystalOptions = GetDemoCrystalRewardItems();
            if (crystalOptions.Count > 0)
            {
                rewards.Add(new NightReward
                {
                    Item = crystalOptions[Random.Range(0, crystalOptions.Count)],
                    Amount = Random.Range(minCrystalReward, maxCrystalReward + 1)
                });
            }
        }

        return rewards;
    }

    private List<ItemSO> GetDemoCrystalRewardItems()
    {
        var items = new List<ItemSO>();
        var inventory = InventoryController.Instance;
        if (inventory != null)
        {
            if (inventory.AullaCrystalItem != null)
                items.Add(inventory.AullaCrystalItem);
            if (inventory.UdrosCrystalItem != null)
                items.Add(inventory.UdrosCrystalItem);
        }

        if (_nightDatabase != null && _nightDatabase.NormalNights != null)
        {
            items.AddRange(_nightDatabase.NormalNights
                .Where(night => night != null && night.Rewards != null)
                .SelectMany(night => night.Rewards)
                .Where(reward => reward != null && reward.Item != null &&
                                 IsDemoCrystalReward(reward.Item))
                .Select(reward => reward.Item));
        }

        // Also cover scenes/database assets where the InventoryController
        // currency fields are not assigned yet. The night database normally
        // references these assets, but this fallback keeps reward previews safe.
        items.AddRange(Resources.FindObjectsOfTypeAll<ItemSO>()
            .Where(IsDemoCrystalReward));

        return items.Distinct().ToList();
    }

    public ItemSO GetRandomDemoCrystalRewardItem()
    {
        var items = GetDemoCrystalRewardItems();
        return items.Count > 0
            ? items[Random.Range(0, items.Count)]
            : null;
    }

    private static bool IsDemoCrystalReward(ItemSO item)
    {
        if (item == null || string.IsNullOrEmpty(item.Name))
            return false;

        return item.Name.Equals("Aulla crystal", StringComparison.OrdinalIgnoreCase) ||
               item.Name.Equals("Udros crystal", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsCrystalReward(ItemSO item)
    {
        return item != null &&
               (item.ItemType == ItemType.Crystal ||
                (!string.IsNullOrEmpty(item.Name) &&
                 item.Name.IndexOf("crystal", StringComparison.OrdinalIgnoreCase) >= 0));
    }
    
    public void SelectNightOption(int index)
    {
        if (index < 0 || index >= _preparedNightOptions.Count)
        {
            Debug.LogWarning($"Invalid night option index: {index}");
            return;
        }

        var option = _preparedNightOptions[index];

        CurrentNightLocation = option.Location;
        CurrentMoon = option.Moon;
        PreparedMutation = option.Mutation;

        _preparedRewards.Clear();
        _preparedRewards.AddRange(option.Rewards);

        _lastNightLocation = CurrentNightLocation;

        Debug.Log(
            $"Selected night: {CurrentNightLocation.name}"
        );
    }
    
    private int GetRewardCount(int night)
    {
        return Mathf.CeilToInt(night / 5f);
    }
    
    private void StartEndlessMode(EnemySpawner[] spawners)
    {
        if (!_isNightRunning || _endlessStarted)
            return;

        _endlessStarted = true;
        
        OnEndlessStarted?.Invoke();

        Debug.Log("BOSS TIMER ENDED - ENDLESS MODE STARTED!");

        _isNightRunning = true;
        _endlessStage = 0;
        _endlessTime = 0f;

        _endlessRoutine = StartCoroutine(EndlessRoutine(spawners));
    }
    
    private IEnumerator WaveTimer()
    {
        while (_timeToNextWave > 0f)
        {
            _timeToNextWave -= Time.deltaTime;

            yield return null;
        }

        _timeToNextWave = 0f;
    }
    
    private IEnumerator SpawnWave(
        EnemySpawner[] spawners,
        HordeData data,
        bool bossEscort = false)
    {
        var enemiesToSpawn =
            baseEnemiesPerWave +
            (_currentWave - 1) * additionalEnemiesPerWave;

        if (bossEscort)
            enemiesToSpawn = Mathf.RoundToInt(enemiesToSpawn * 0.5f);
        float spawnWindow = enemiesToSpawn * spawnDelay;
        enemiesToSpawn = _mapPopulation.WaveSize(enemiesToSpawn);
        if (enemiesToSpawn <= 0)
            yield break;
        var delay = new WaitForSeconds(spawnWindow / enemiesToSpawn);

        var validSpawners = (spawners ?? Array.Empty<EnemySpawner>())
            .Where(x => x != null && x.spawnPoint != null).ToArray();
        if (validSpawners.Length == 0 && !_tutorialRun && !bossEscort)
            yield break;

        for (var i = 0; i < enemiesToSpawn; i++)
        {
            if (!_isNightRunning)
                yield break;

            if (HasRoomForEnemies(_mapPopulation.AliveLimit))
                SpawnEnemyNearPlayer(validSpawners, data);

            yield return delay;
        }
    }
    
    private IEnumerator WaitForNextWave()
    {
        _isWaitingForNextWave = true;

        var timer = timeBetweenWaves;

        while (timer > 0f)
        {
            timer -= Time.deltaTime;

            // Później:
            // HordeTimerUI.Instance.SetTime(timer);

            yield return null;
        }

        _isWaitingForNextWave = false;
    }
    
    public void PrepareHorde()
    {
        if (_hordePrepared)
        {
            Debug.Log("Horde is prepared");
            return;
        }

        PreparedData = hordeConfig.GetHorde(currentHorde - 1);

        GenerateNightOptions();

        _hordePrepared = true;
        _nightStartType = NightStartType.Horde;
    }
    
    private void GenerateNightOptions()
    {
        _preparedNightOptions.Clear();

        var pool = _nightDatabase.NormalNights;

        if (pool == null || pool.Count == 0)
        {
            Debug.LogWarning("No night locations available.");
            return;
        }

        var availableLocations = pool
            .Where(x => x != _lastNightLocation)
            .OrderBy(_ => Random.value)
            .ToList();

        if (availableLocations.Count == 0)
        {
            availableLocations = pool
                .OrderBy(_ => Random.value)
                .ToList();
        }
        
        var moonOptions = MoonManager.Instance.GetRandomMoons(3);

        var count = Mathf.Min(3, availableLocations.Count);

        for (var i = 0; i < count; i++)
        {
            var location = availableLocations[i];

            var option = new PreparedNightOption
            {
                Location = location,
                Moon = moonOptions[i],
                Mutation = GetRandomMutation()
            };

            option.Rewards.AddRange(
                GetRandomRewards(location)
            );

            _preparedNightOptions.Add(option);

            Debug.Log(
                $"Night option {i + 1}: {location.name}"
            );
        }
    }
    
    public void PrepareBossFight(NightLocationSO bossLocation)
    {
        StopNight();

        CurrentMoon = bossLocation.BossMoon;
        CurrentNightLocation = bossLocation;

        PreparedData = hordeConfig.GetHorde(currentHorde - 1);

        _preparedRewards.Clear();
        _hordePrepared = true;

        _nightStartType = NightStartType.Boss;
    }
    
    private void GrantRewards()
    {
        foreach (var reward in _preparedRewards)
        {
            GiveReward(reward);
        }
    }
    
    private void GiveReward(NightReward reward)
    {
        InventoryController.Instance.AddItem( new InventoryItem()
        {
            item = reward.Item,
            quantity = reward.Amount
        });
    }
    
    private void GenerateNightLocation()
    {
        var pool = NightCycleStep == 3
            ? _nightDatabase.HeroNights
            : _nightDatabase.NormalNights;
            
        if (pool == null || pool.Count == 0)
        {
            CurrentNightLocation = null;
            return;
        }
        
        var availableLocations = pool
            .Where(x => x != _lastNightLocation)
            .ToList();

        if (availableLocations.Count == 0)
        {
            availableLocations = pool.ToList();
        }

        // CurrentNightLocation = availableLocations[Random.Range(0, availableLocations.Count)];
        CurrentNightLocation = availableLocations[0];
        
        _lastNightLocation = CurrentNightLocation;

        Debug.Log($"SELECTED NIGHT: {CurrentNightLocation.name}");
        Debug.Log($"SCENE TO LOAD: {CurrentNightLocation.SceneName}");
    }
    
    private bool ShouldSpawnElite()
    {
        var baseChance = Mathf.Max(
            0f,
            eliteChanceStart +
            (_currentWave - 1) * eliteChanceIncreasePerWave);
        var moonBonus = CurrentMoon != null
            ? Mathf.Max(0f, CurrentMoon.EliteChanceBonus)
            : 0f;
        var chance = baseChance * (1f + moonBonus);
        chance = Mathf.Clamp(chance, 0f, eliteChanceMax);

        return Random.value < chance;
    }

    public void StartHorde()
    {
        _tutorialRun = false;
        StopNight();
        
        SavePreviousScene();

        Debug.Log($"Starting Horde {currentHorde}");
        
        _isExitSpawned = false;
        _endlessStarted = false;
        _currentWave = 1;
        _timeToNextWave = 0f;

        if (CurrentNightLocation == null)
        {
            Debug.LogError("No night location selected!");
            return;
        }

        _lastDialogueLocation = CurrentNightLocation.SceneName;
        _lastDialogueHordeNumber = currentHorde;

        var sceneName = CurrentNightLocation.RollSceneName();
        Debug.Log($"Starting {CurrentNightLocation.Title} in scene {sceneName}");

        LoadingSceneManager.Instance.LoadScene(
            sceneName,
            true
        );

        _sceneSpawnRoutine = StartCoroutine(WaitForSceneAndSpawn());
        SoundManager.Instance.PlayCombatMusic();
    }
    
    public void StartBossFight()
    {
        StopNight();

        SavePreviousScene();
        
        _isExitSpawned = false;
        _spawnedExit = null;

        if (CurrentNightLocation == null)
        {
            Debug.LogError("No night location selected!");
            return;
        }

        _lastDialogueLocation = CurrentNightLocation.SceneName;
        _lastDialogueHordeNumber = currentHorde;

        Debug.Log($"Starting Boss Fight: {CurrentNightLocation.SceneName}");

        LoadingSceneManager.Instance.LoadScene(
            CurrentNightLocation.SceneName,
            true
        );

        _sceneSpawnRoutine = StartCoroutine(WaitForBossScene());
    
        SoundManager.Instance.PlayCombatMusic();
    }
    
    private IEnumerator WaitForBossScene()
    {
        yield return null;

        yield return new WaitUntil(() =>
            FindObjectsOfType<BossSpawner>().Length > 0
        );

        ApplySelectedHeroAppearance();
        
        yield return new WaitForSeconds(0.2f);
        
        LootSpawnManager.Instance.SpawnAll(
            CurrentNightLocation,
            currentHorde
        );

        StartBossFightRoutine();
        
        var cycle = FindFirstObjectByType<DayNightCycle>();

        if (cycle != null)
        {
            cycle.SetNightLighting();
        }
    }
    
    private void StartBossFightRoutine()
    {
        _isNightRunning = true;

        _bossAlive = false;

        CurrentObjectiveProgress = 0;
        
        SpawnBoss(PreparedData);
    }

    private IEnumerator WaitForSceneAndSpawn()
    {
        yield return null;

        if (_tutorialRun)
            yield return null;
        else
            yield return new WaitUntil(() =>
                FindObjectsOfType<EnemySpawner>().Length > 0 ||
                FindObjectsOfType<EnemyObjectiveSpawner>().Length > 0
            );

        ApplySelectedHeroAppearance();

        yield return new WaitForSeconds(0.2f);

        if (_tutorialRun)
        {
            if (MarkTutorialObjectiveSpawners())
                SpawnObjectiveItems();
            else
                SpawnTutorialCrystalsNearPlayer();
        }

        LootSpawnManager.Instance.SpawnAll(CurrentNightLocation, currentHorde);
        if (!_tutorialRun)
            SpawnObjectiveItems();
        if (!_tutorialRun)
            SpawnSpecialChests();
        if (!_tutorialRun)
            SpawnNPC();
        SpawnHorde();
        
        var cycle = FindFirstObjectByType<DayNightCycle>();

        if (cycle != null && !_tutorialRun)
        {
            cycle.SetNightLighting();
        }
    }

    public void StartTutorialMap()
    {
        if (SceneManager.GetActiveScene().name != "START_MAP")
            return;

        if (MoonManager.Instance == null ||
            MoonManager.Instance.SetCurrentMoon(MoonType.Azure) == null)
        {
            Debug.LogError("Tutorial map needs the Aulla moon data (MoonType.Azure).");
            return;
        }

        var normalLocations = _nightDatabase != null ? _nightDatabase.NormalNights : null;
        var availableLocations = normalLocations != null
            ? normalLocations
                .Where(location => location != null && !location.IsBossArena &&
                                   location.ItemPool != null)
                .ToList()
            : new List<NightLocationSO>();

        if (availableLocations.Count == 0)
        {
            Debug.LogError("Tutorial map needs at least one normal night with an item pool.");
            return;
        }

        if (tutorialEnemyPool == null)
        {
            Debug.LogError("Assign EnemyPool_Forest to HordeManager's Tutorial Map > Tutorial Enemy Pool field.");
            return;
        }

        if (hordeConfig == null)
        {
            Debug.LogError("Tutorial map needs HordeConfig assigned to HordeManager.");
            return;
        }

        CurrentMoon = MoonManager.Instance.CurrentMoon;
        CurrentNightLocation = availableLocations[Random.Range(0, availableLocations.Count)];
        PreparedData = hordeConfig.GetHorde(Mathf.Max(0, currentHorde - 1));
        PreparedMutation = _mutationDatabase != null &&
                           _mutationDatabase.Mutations != null &&
                           _mutationDatabase.Mutations.Count > 0
            ? _mutationDatabase.Mutations[Random.Range(0, _mutationDatabase.Mutations.Count)]
            : new MutationData { Mutation = HordeMutation.None };
        _previousScene = "Base_Demo";
        _tutorialRun = true;
        _hordePrepared = true;
        _nightStartType = NightStartType.Horde;
        _isExitSpawned = false;
        _spawnedExit = null;
        _endlessStarted = false;
        StopNight();

        Debug.Log("Starting the START_MAP tutorial run. The horde/night counter will not advance.");
        _sceneSpawnRoutine = StartCoroutine(WaitForSceneAndSpawn());
        SoundManager.Instance?.PlayCombatMusic();
    }

    private bool MarkTutorialObjectiveSpawners()
    {
        var spawners = FindObjectsOfType<ObjectsSpawner>();
        var objectiveSpawners = spawners
            .Where(spawner => HasAncestorNamed(spawner.transform, "ItemsToGet"))
            .ToList();

        if (objectiveSpawners.Count == 0)
            objectiveSpawners = spawners.ToList();

        foreach (var spawner in objectiveSpawners)
            spawner.isObjectiveSpawner = true;

        return objectiveSpawners.Count > 0;
    }

    private void SpawnTutorialCrystalsNearPlayer()
    {
        var item = CurrentMoon != null ? CurrentMoon.RequiredItem.item : null;
        var prefab = item != null ? item.ItemToDrop : null;
        if (prefab == null || Player.Instance == null)
        {
            Debug.LogError("Could not spawn tutorial crystals: Aulla's item prefab or player is missing.");
            return;
        }

        var playerPosition = Player.Instance.transform.position;
        var offsets = new[]
        {
            new Vector3(-4f, 1f, 0f),
            new Vector3(4f, 1f, 0f),
            new Vector3(0f, -4f, 0f)
        };

        for (var i = 0; i < CurrentObjectiveTarget; i++)
        {
            var offset = offsets[i % offsets.Length];
            var position = playerPosition + offset;
            if (NavMesh.SamplePosition(position, out var hit, 3f, NavMesh.AllAreas))
                position = hit.position;

            Instantiate(prefab, position, Quaternion.identity);
        }
    }

    private static bool HasAncestorNamed(Transform current, string objectName)
    {
        while (current != null)
        {
            if (current.name == objectName)
                return true;
            current = current.parent;
        }

        return false;
    }

    private void ApplySelectedHeroAppearance()
    {
        var selectedHero = SelectedNpc != null
            ? SelectedNpc.Data as NPCHero
            : null;

        if (selectedHero == null)
            return;

        OutfitManager.ApplyHeroOutfit(selectedHero.Outfit);
    }
    
    public void CleanupEnemies()
    {
        var enemies = FindObjectsOfType<EnemyStatistics>();

        foreach (var enemy in enemies)
        {
            Destroy(enemy.gameObject);
        }
    }
    
    public void OnPlayerExit()
    {
        SoundManager.Instance.StopCombatMusic();

        StopNight();

        CleanupEnemies();
        
        NPCInfoManager.Instance.HideNpcInfo();

        if (_tutorialRun)
        {
            _tutorialRun = false;
            _hordePrepared = false;
            _isExitSpawned = false;
            _spawnedExit = null;
            CurrentMoon = null;
            CurrentNightLocation = null;
            CurrentObjectiveProgress = 0;
            _objectiveCompleted = false;
            _currentObjective = default;
            OnExitRemoved?.Invoke();
            LoadingSceneManager.Instance.ReturnFromTutorialToVillage(showArrivalIntro: true);
            return;
        }

        
        if (_nightStartType == NightStartType.Boss)
        {
            ShowBossWinScreen();
            return;
        }
        
        CompleteHorde();
    }
    
    private void SpawnHorde()
    {
        var spawners = FindObjectsOfType<EnemySpawner>();

        if (spawners.Length == 0)
        {
            Debug.LogWarning("No EnemySpawners found!");
        }

        _objectiveCompleted = false;
        CurrentObjectiveProgress = 0;

        OnObjectiveProgressChanged?.Invoke(
            CurrentObjectiveProgress,
            CurrentObjectiveTarget
        );

        _rescuedNpcCount = 0;
        
        var data = PreparedData;
        // _currentObjective = data.objective;
        _currentObjective = CurrentNightLocation.IsBossArena
            ? HordeObjective.BossArena
            : HordeObjective.NightExploration;
        
        _currentMutationType = PreparedMutation.Mutation;

        _mapPopulation = CurrentNightLocation.IsBossArena
            ? HordeMapPopulation.Standard
            : HordeMapPopulation.Measure();
        if (_mapPopulation.AliveLimit != int.MaxValue)
        {
            foreach (var enemy in FindObjectsByType<EnemyStatistics>(FindObjectsSortMode.None))
                if (enemy.CharacterType == CharacterType.Enemy)
                    _livingEnemies.Add(enemy);
        }
        
        Debug.Log($"Objective: {_currentObjective.ToString()}");

        switch (_currentObjective)
        {
            case HordeObjective.DefendObject:
                StartCoroutine(StartDefendObject(spawners, data));
                break;
            
            case HordeObjective.EliteHunt:
                StartCoroutine(StartEliteHunt(spawners, data));
                break;
            
            case HordeObjective.NightExploration:
                _nightRoutine = StartCoroutine(StartNightExploration(spawners, data));
                break;
            
            case HordeObjective.BossArena:
                _nightRoutine = StartCoroutine(StartBossArena(spawners, data));
                break;
            
            case HordeObjective.KillAll:
            default:
                StartCoroutine(SpawnHordeRoutine(spawners, data));
                break;
        }
        
        OnHordeStarted?.Invoke();
    }

    private IEnumerator StartBossArena(
        EnemySpawner[] spawners,
        HordeData data)
    {
        _isNightRunning = true;
        _bossAlive = false;

        Debug.Log("Boss Arena Started");

        SpawnBoss(data);

        var spawnTimer = 0f;
        var spawnInterval = 4f;

        while (_isNightRunning)
        {
            spawnTimer += Time.deltaTime;

            if (spawnTimer >= spawnInterval)
            {
                if (HasRoomForEnemies(20))
                {
                    SpawnEnemyNearPlayer(spawners, data);
                }

                spawnTimer = 0f;
            }

            yield return null;
        }
    }
    
    private void SpawnObjectiveItems()
    {
        if (CurrentNightLocation != null && CurrentNightLocation.IsBossArena)
            return;
        
        if (CurrentMoon == null)
            return;

        switch (CurrentMoon.ObjectiveType)
        {
            case MoonObjectiveType.CollectKnowledge:
            {
                if (CurrentMoon.RequiredItem.item == null)
                    return;

                LootSpawnManager.Instance.SpawnObjectiveItems(
                    CurrentMoon.RequiredItem.item.ItemToDrop,
                    CurrentObjectiveTarget
                );

                break;
            }

            case MoonObjectiveType.DestroyCorruptedTrees:
                SpawnCorruptedVillagers();
                break;
            
            case MoonObjectiveType.ActivateObelisks:
                SpawnObelisks();
                break;
            
        }
    }

    private IEnumerator MaintainMimics(EnemySpawner[] enemies, HordeData data)
    {
        var points = FindObjectsOfType<EnemyObjectiveSpawner>()
            .Select(point => point.spawnPoint)
            .Concat(enemies.Select(point => point.spawnPoint))
            .Where(point => point != null).Distinct().ToList();
        var slots = new GameObject[2];
        var existing = FindObjectsOfType<EnemyMimicDisguise>();
        for (var i = 0; i < Mathf.Min(existing.Length, slots.Length); i++)
            slots[i] = existing[i].gameObject;
        var retry = new WaitForSeconds(8f);
        while (_isNightRunning)
        {
            for (var slot = 0; slot < slots.Length; slot++)
            {
                if (slots[slot] != null) continue;

                Shuffle(points);
                foreach (var point in points)
                {
                    if (point == null || !NavMesh.SamplePosition(point.position, out var hit, 2f, NavMesh.AllAreas))
                        continue;
                    var other = slots[1 - slot];
                    if (other != null && Vector2.Distance(hit.position, other.transform.position) < 2f)
                        continue;
                    if (Player.Instance != null && Vector2.Distance(hit.position, Player.Instance.transform.position) < 4f)
                        continue;
                    slots[slot] = Instantiate(mimicChestPrefab, hit.position, Quaternion.identity);
                    SetupEnemy(slots[slot], data, CurrentEnemyPool.NormalEnemies);
                    break;
                }
            }
            yield return retry;
        }
    }

    private void GenerateHeroNight()
    {
        var rescued = WorldManager.Instance.RescuedNpcs;

        var available = _npcDatabase.NpcDatas
            .Where(npcData =>
                rescued.All(r => r.Data != npcData))
            .ToList();

        if (available.Count == 0)
        {
            CurrentHeroNpc = null;
            return;
        }

        var randomNpc = available[Random.Range(0, available.Count)];

        CurrentHeroNpc = new VillageNpcRuntime(randomNpc);
    }
    
    private void AdvanceNightCycle()
    {
        NightCycleStep++;

        if (NightCycleStep > 3)
        {
            NightCycleStep = 1;
            CurrentHeroNpc = null;
        }

        if (NightCycleStep == 3)
        {
            GenerateHeroNight();
        }
    }

    #region NightExploration STARE
    private IEnumerator StartNightExploration(
        EnemySpawner[] spawners,
        HordeData data)
    {
        // Keep the wave timers in this coroutine so StopNight cancels them too.
        yield return HordeWaveRoutine(spawners, data);

        Debug.Log("Night Exploration Stopped");
    }
    private IEnumerator StartNightExplorationOLD(EnemySpawner[] spawners, HordeData data)
    {
        _isNightRunning = true;

        var spawnTimer = 0f;
        var spawnInterval = 3f;

        var elapsed = 0f;
        var speedIncreaseTimer = 0f;

        // SpawnExit();
        while (_isNightRunning)
        {
            elapsed += Time.deltaTime;
            spawnTimer += Time.deltaTime;

            if (spawnTimer >= spawnInterval)
            {
                if (HasRoomForEnemies(50))
                {
                    SpawnEnemyNearPlayer(spawners, data);
                }

                spawnTimer = 0f;
            }

            if (elapsed >= 120f)
            {
                speedIncreaseTimer += Time.deltaTime;

                if (speedIncreaseTimer >= 5f)
                {
                    IncreaseEnemiesSpeed();
                    speedIncreaseTimer = 0f;
                }
            }

            yield return null;
        }

        Debug.Log("Night Exploration Stopped");
    }
    
    public void StopNight()
    {
        if (_mimicRoutine != null)
        {
            StopCoroutine(_mimicRoutine);
            _mimicRoutine = null;
        }
        _isNightRunning = false;
        _mapPopulation = HordeMapPopulation.Standard;
        _livingEnemies.Clear();
        _nextPopulationCleanup = 0f;

        if (_sceneSpawnRoutine != null)
        {
            StopCoroutine(_sceneSpawnRoutine);
            _sceneSpawnRoutine = null;
        }

        if (_nightRoutine != null)
        {
            StopCoroutine(_nightRoutine);
            _nightRoutine = null;
        }

        if (_waveSpawnRoutine != null)
        {
            StopCoroutine(_waveSpawnRoutine);
            _waveSpawnRoutine = null;
        }

        if (_endlessRoutine != null)
        {
            StopCoroutine(_endlessRoutine);
            _endlessRoutine = null;
        }

        _currentWave = 1;
        _timeToNextWave = 0f;
        _endlessStarted = false;
        _endlessStage = 0;
        _endlessTime = 0f;
        _bossToEndlessTimer = 0f;
    }
    
    private void IncreaseEnemiesSpeed()
    {
        Debug.Log("Enemies speed increased!");
        var enemies = FindObjectsOfType<EnemyStatistics>();

        foreach (var e in enemies)
        {
            e.Speed *= 1.1f;
            e.ChaseSpeed *= 1.1f;
        }
    }
    
    private void SpawnExit()
    {
        var exitSpawners = FindObjectsOfType<ExitSpawner>();

        if (exitSpawners.Length == 0)
        {
            if (!_tutorialRun)
            {
                Debug.LogWarning("No ExitSpawners found!");
                return;
            }
        }

        if (_spawnedExit != null) return;

        var spawnPosition = exitSpawners.Length > 0
            ? exitSpawners[Random.Range(0, exitSpawners.Length)].transform.position
            : Player.Instance != null
                ? Player.Instance.transform.position + Vector3.right * 3f
                : Vector3.zero;

        if (exitPrefab == null)
        {
            Debug.LogError("Exit prefab is not assigned.");
            return;
        }

        _spawnedExit = Instantiate(exitPrefab, spawnPosition, Quaternion.identity);

        OnExitSpawned?.Invoke(_spawnedExit.transform);
        _isExitSpawned = true;
        Debug.Log("Exit spawned!");
    }

    private void RemoveExit()
    {
        if (_spawnedExit == null) return;

        OnExitRemoved?.Invoke();
        
        Destroy(_spawnedExit);

        _spawnedExit = null;

        Debug.Log("Exit removed!");
    }
    
    private void SpawnBoss(HordeData data)
    {
        if (_bossAlive)
            return;

        var spawners = FindObjectsOfType<BossSpawner>();

        if (spawners == null || spawners.Length == 0)
        {
            Debug.LogWarning("No BossSpawner found in scene!");
            return;
        }

        var randomSpawner = spawners[Random.Range(0, spawners.Length)];

        var prefab = GetRandomEnemy(CurrentEnemyPool.BossEnemies);
        if (prefab == null) return;

        var bossGO = Instantiate(
            prefab,
            randomSpawner.transform.position,
            randomSpawner.transform.rotation
        );

        SetupEnemy(bossGO, data, CurrentEnemyPool.BossEnemies);

        _bossAlive = true;

        var stats = bossGO.GetComponent<EnemyStatistics>();

        if (stats != null)
        {
            NPCInfoManager.Instance.ShowNpcInfo(stats);
        }
    }
    
    public void SpawnMimicEnemy(Vector3 position)
    {
        var pool = GetEnemyPool();

        var prefab = GetRandomEnemy(pool);
        if (prefab == null) return;

        var enemyGO = Instantiate(
            prefab,
            position,
            Quaternion.identity
        );

        SetupEnemy(
            enemyGO,
            PreparedData,
            pool
        );
    }
    
    private void SpawnEnemyNearPlayer(
        EnemySpawner[] spawners,
        HordeData data)
    {
        if (!_isNightRunning)
            return;

        if (spawners != null && spawners.Length > 0)
        {
            var validSpawners = spawners
                .Where(x => x != null && x.spawnPoint != null)
                .ToArray();

            if (validSpawners.Length > 0)
            {
                var spawner =
                    validSpawners[Random.Range(
                        0,
                        validSpawners.Length)];

                var pool = GetEnemyPool();
                var prefab = GetRandomEnemy(pool);
                if (prefab == null) return;

                var enemyGO = Instantiate(
                    prefab,
                    spawner.spawnPoint.position,
                    Quaternion.identity);

                SetupEnemy(enemyGO, data, pool);

                return;
            }
        }

        if (Player.Instance == null)
            return;

        var playerPos = Player.Instance.transform.position;
        var minDistance = 12f;
        var maxDistance = 20f;
        var maxAttempts = 10;

        for (var i = 0; i < maxAttempts; i++)
        {
            if (!_isNightRunning)
                return;

            var rawPos =
                GetRandomSpawnPosition(
                    playerPos,
                    minDistance,
                    maxDistance);

            if (IsValidSpawnPosition(
                    rawPos,
                    playerPos,
                    out var finalPos))
            {
                var pool = GetEnemyPool();
                var prefab = GetRandomEnemy(pool);
                if (prefab == null) return;

                var enemyGO = Instantiate(
                    prefab,
                    finalPos,
                    Quaternion.identity);

                SetupEnemy(
                    enemyGO,
                    data,
                    pool);

                return;
            }
        }

        Debug.LogWarning(
            "Nie znaleziono dobrej pozycji spawnu");
    }
    
    private RescueNpc SpawnHeroNpc()
    {
        var spawners = FindObjectsOfType<NpcSpawner>();

        if (spawners.Length == 0)
        {
            Debug.LogWarning("No NPC spawners found!");
            return null;
        }

        if (SelectedNpc == null)
        {
            Debug.LogWarning("No hero selected!");
            return null;
        }

        var chosenSpawner = spawners[Random.Range(0, spawners.Length)];

        var npcGO = Instantiate(
            SelectedNpc.Data.Character,
            chosenSpawner.spawnPoint.position,
            Quaternion.identity
        );

        var rescue = npcGO.GetComponent<RescueNpc>();

        if (rescue != null)
        {
            rescue.SetRuntime(SelectedNpc);
        }

        Debug.Log($"Boss reward hero spawned: {SelectedNpc.Name}");

        return rescue;
    }
    
    private void SpawnExitNear(Vector3 position)
    {
        var offset = Random.insideUnitSphere * 3f;

        offset.y = 0f;

        var spawnPos = position + offset;

        if (NavMesh.SamplePosition(
                spawnPos,
                out NavMeshHit hit,
                5f,
                NavMesh.AllAreas))
        {
            Instantiate(
                exitPrefab,
                hit.position,
                Quaternion.identity
            );

            Debug.Log("Exit spawned near hero NPC");
        }
        else
        {
            Instantiate(
                exitPrefab,
                position,
                Quaternion.identity
            );

            Debug.LogWarning("Fallback exit spawn used");
        }
    }
    
    private Vector3 GetRandomSpawnPosition(Vector3 center, float minDist, float maxDist)
    {
        var distance = Random.Range(minDist, maxDist);
        var dir = Random.insideUnitCircle.normalized;

        return center + new Vector3(dir.x, 0, dir.y) * distance;
    }
    
    private bool IsValidSpawnPosition(Vector3 pos, Vector3 playerPos, out Vector3 finalPos)
    {
        finalPos = pos;

        if (Vector3.Distance(pos, playerPos) < 10f)
            return false;

        if (Physics.CheckSphere(pos, 0.5f, LayerMask.GetMask("Obstacle")))
            return false;

        if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 3f, NavMesh.AllAreas))
        {
            finalPos = hit.position;
            return true;
        }

        return false;
    }
    
    private void SetupEnemy(GameObject enemyGO, HordeData data, List<GameObject> pool)
    {
        var stats = enemyGO.GetComponent<EnemyStatistics>();

        if (stats != null)
        {
            stats.DetectRange = 9999999;
            stats.Initialize();

            var isBoss = pool == CurrentEnemyPool.BossEnemies;
            var hordeMultiplier = isBoss ? 1f : GetHordeMultiplier();
            
            stats.ApplyHordeScaling(
                isBoss
                    ? 1f
                    : data.hpMultiplier * hordeMultiplier * CurrentMoon.EnemyHealthMultiplier,
                data.damageMultiplier * hordeMultiplier * CurrentMoon.EnemyDamageMultiplier,
                1f * hordeMultiplier * CurrentMoon.EnemySpeedMultiplier,
                pool == CurrentEnemyPool.EliteEnemies,
                isBoss
            );

            ApplySharedDamageProfile(stats);
            
            ApplyMutation(stats);
            ApplyMoonObjectiveEffects(stats);
            ApplyMoonHitEffects(stats);
            ApplyMoonAttackEffects(stats);
            _livingEnemies.Add(stats);
        }
    }
    
    private void SpawnSpecialChests()
    {
        var points = FindObjectsOfType<ChestSpawner>().Where(p => p.spawnPoint != null).ToList();
        var choices = specialChestPrefabs.Where(p => p != null).Distinct().ToList();
        Shuffle(points);
        Shuffle(choices);
        int count = Mathf.Min(2, Mathf.Min(points.Count, choices.Count));
        for (int i = 0; i < count; i++)
            Instantiate(choices[i], points[i].spawnPoint.position, Quaternion.identity);
    }

    public void SpawnChestGuard(EnemySpawner[] spawners)
    {
        if (!_isNightRunning || CurrentEnemyPool == null || Player.Instance == null ||
            !HasRoomForEnemies(_mapPopulation.AliveLimit))
            return;

        var center = (Vector2)Player.Instance.transform.position;
        var pool = CurrentEnemyPool.NormalEnemies;
        var prefab = GetRandomEnemy(pool);
        if (prefab == null) return;

        for (int i = 0; i < 12; i++)
        {
            var candidate = center + Random.insideUnitCircle.normalized * Random.Range(6f, 9f);
            if (!NavMesh.SamplePosition(candidate, out var hit, 2f, NavMesh.AllAreas) ||
                Vector2.Distance(center, hit.position) < 4f)
                continue;

            SetupEnemy(Instantiate(prefab, hit.position, Quaternion.identity), PreparedData, pool);
            return;
        }
        SpawnEnemyNearPlayer(spawners, PreparedData);
    }

    private DeathEffectProfileSO GetRandomDeathProfile(
        IReadOnlyList<DeathEffectProfileSO> profiles)
    {
        var totalWeight = profiles.Sum(x => x.Weight);

        var roll = RNGManager.Instance.GetRandomInt(0, totalWeight);

        var current = 0;

        foreach (var profile in profiles)
        {
            current += profile.Weight;

            if (roll < current)
                return profile;
        }

        return profiles[^1];
    }

    private void ApplyMoonObjectiveEffects(
        EnemyStatistics stats)
    {
        if (CurrentMoon == null)
            return;

        var profiles = CurrentMoon.EnemyDeathProfiles;

        if (profiles == null || profiles.Count == 0)
            return;

        var profile = GetRandomDeathProfile(profiles);

        stats.SetDeathEffects(
            profile.Effects,
            profile.DamageMultiplier);
    }
    
    private AttackReactionProfileSO GetRandomAttackReactionProfile(
        IReadOnlyList<AttackReactionProfileSO> profiles)
    {
        var totalWeight = profiles.Sum(x => x.Weight);

        var roll = RNGManager.Instance.GetRandomInt(0, totalWeight);

        var current = 0;

        foreach (var profile in profiles)
        {
            current += profile.Weight;

            if (roll < current)
                return profile;
        }

        return profiles[^1];
    }

    private List<GameObject> GetEnemyPool()
    {
        return ShouldSpawnElite()
            ? CurrentEnemyPool.EliteEnemies
            : CurrentEnemyPool.NormalEnemies;
    }
    #endregion

    #region EliteHunt
    private IEnumerator StartEliteHunt(EnemySpawner[] spawners, HordeData data)
    {
        Debug.Log("Elite Hunt Started");

        data.normalEnemies = 0;
        data.eliteEnemies = Mathf.Max(5, data.eliteEnemies * 2);

        yield return StartCoroutine(SpawnHordeRoutine(spawners, data));
    }
    #endregion
    
    #region DefendObjective 
    
    private IEnumerator StartDefendObject(EnemySpawner[] spawners, HordeData data)
    {
        Debug.Log("Defend Objective Started");

        var defendTargetPosition = FindObjectOfType<DefendTargetSpawner>();
        
        _defendTarget = Instantiate(defendPrefab, defendTargetPosition.spawnPoint.position, Quaternion.identity);
        DefendTarget = _defendTarget.transform;

        _defendActive = true;

        var timer = 0f;
        var spawnTimer = 0f;
        var nextSpawnTime = RNGManager.Instance.GetRandomInt(1, 3);

        while (_defendActive)
        {
            timer += Time.deltaTime;
            spawnTimer += Time.deltaTime;

            Debug.Log($"Zostało: {_defendDuration - timer}");

            if (timer >= _defendDuration)
            {
                Debug.Log("Defend Success!");
                _defendActive = false;
                CompleteHorde();
                yield break;
            }

            if (spawnTimer >= nextSpawnTime)
            {
                if (HasRoomForEnemies(_maxAliveEnemies))
                {
                    SpawnOneEnemy(spawners, data);
                }

                spawnTimer = 0f;
                nextSpawnTime = RNGManager.Instance.GetRandomInt(3, 6);
            }

            yield return null;
        }
    }
    
    public void SetRescuedNPC(VillageNpcRuntime npc)
    {
        _rescuedNpcCount++;
        
        PointsManager.Instance.AddScore(100);
        WorldManager.Instance.AddNpc(npc);
        RecordDialogueEvent("NpcRescued", npc != null ? npc.Name : string.Empty);
    }

    public void RecordQuestCompleted(string questTitle, string giverName)
    {
        RecordDialogueEvent("QuestCompleted", questTitle, giverName);
    }

    private void RecordDialogueEvent(string eventName, string subject = "", string detail = "")
    {
        _lastDialogueEvent = eventName ?? string.Empty;
        _lastDialogueEventSubject = subject ?? string.Empty;
        _lastDialogueEventDetail = detail ?? string.Empty;
        _dialogueEventSequence++;
        _dialogueEvents.Add(new NpcDialogueHistoryEntry
        {
            Sequence = _dialogueEventSequence,
            EventName = _lastDialogueEvent,
            Subject = _lastDialogueEventSubject,
            Detail = _lastDialogueEventDetail
        });

        if (_dialogueEvents.Count > 20)
            _dialogueEvents.RemoveAt(0);
    }
    
    private void SpawnOneEnemy(EnemySpawner[] spawners, HordeData data)
    {
        var spawner = spawners[Random.Range(0, spawners.Length)];

        List<GameObject> pool;

        var roll = Random.value;

        if (roll < 0.7f)
            pool = CurrentEnemyPool.NormalEnemies;
        else if (roll < 0.95f)
            pool = CurrentEnemyPool.EliteEnemies;
        else
            pool = CurrentEnemyPool.BossEnemies;

        var prefab = GetRandomEnemy(pool);
        if (prefab == null) return;

        var enemyGO = Instantiate(prefab, spawner.spawnPoint.position, Quaternion.identity);

        var brain = enemyGO.GetComponent<EnemyBrain>();

        if (brain != null)
        {
            if (_currentObjective == HordeObjective.DefendObject && DefendTarget != null)
            {
                brain.SetTarget(DefendTarget);
            }
        }
        
        var stats = enemyGO.GetComponent<EnemyStatistics>();

        if (stats != null)
        {
            stats.DetectRange = 9999999;

            var finalHpMultiplier = data.hpMultiplier;
            if (_currentObjective == HordeObjective.DefendObject)
            {
                finalHpMultiplier *= defendMultiplier;
            }

            stats.Initialize();

            stats.ApplyHordeScaling(
                finalHpMultiplier,
                data.damageMultiplier,
                1f,
                pool == CurrentEnemyPool.EliteEnemies,
                pool == CurrentEnemyPool.BossEnemies
            );

            ApplySharedDamageProfile(stats);
            ApplyMutation(stats);
            _livingEnemies.Add(stats);
        }
    }
    
    public void FailDefendObjective()
    {
        if (!_defendActive) return;

        Debug.Log("Defend Failed!");

        _defendActive = false;

        FailHorde();
    }
    
    #endregion
    
    #region SpawnHordeRoutine
    private System.Collections.IEnumerator SpawnHordeRoutine(EnemySpawner[] spawners, HordeData data)
    {
        // NORMAL
        yield return StartCoroutine(SpawnGroupRoutine(data.normalEnemies, spawners, false, false, data, CurrentEnemyPool.NormalEnemies));

        // ELITE
        yield return StartCoroutine(SpawnGroupRoutine(data.eliteEnemies, spawners, true, false, data, CurrentEnemyPool.EliteEnemies));

        // BOSS
        yield return StartCoroutine(SpawnGroupRoutine(data.bossEnemies, spawners, false, true, data, CurrentEnemyPool.BossEnemies));

        Debug.Log("All enemies spawned");
    }
    
    #endregion

    #region SpawnGroupRoutine
    private System.Collections.IEnumerator SpawnGroupRoutine(
        int count,
        EnemySpawner[] spawners,
        bool isElite,
        bool isBoss,
        HordeData data,
        List<GameObject> enemies)
    {
        for (var i = 0; i < count; i++)
        {
            var spawner = spawners[Random.Range(0, spawners.Length)];
            var prefab = GetRandomEnemy(enemies);
            if (prefab == null) continue;

            var enemyGO = Instantiate(prefab, spawner.spawnPoint.position, Quaternion.identity);

            var stats = enemyGO.GetComponent<EnemyStatistics>();

            if (stats != null)
            {
                stats.DetectRange = 9999999;

                stats.Initialize();
                
                stats.ApplyHordeScaling(
                    data.hpMultiplier,
                    data.damageMultiplier,
                    1f,
                    isElite,
                    isBoss
                );

                ApplySharedDamageProfile(stats);

                if (isBoss)
                {
                    NPCInfoManager.Instance.ShowNpcInfo(stats);
                }
                
                ApplyMutation(stats);
                _livingEnemies.Add(stats);
            }

            yield return new WaitForSeconds(1f);
        }
    }
    
    #endregion
    
    private IEnumerator EndlessRoutine(EnemySpawner[] spawners)
    {
        while (_isNightRunning)
        {
            _endlessTime += Time.deltaTime;

            _endlessStage = Mathf.FloorToInt(
                _endlessTime / endlessDifficultyIncreaseTime
            );

            var spawnInterval = Mathf.Max(
                endlessMinSpawnInterval,
                endlessSpawnInterval -
                _endlessStage * endlessSpawnIntervalDecrease
            );

            if (HasRoomForEnemies(Mathf.Min(endlessMaxAliveEnemies, _mapPopulation.AliveLimit)))
            {
                SpawnEndlessEnemy(spawners);

                yield return new WaitForSeconds(spawnInterval);
            }
            else
            {
                yield return null;
            }
        }
    }
    
    private List<GameObject> GetEndlessEnemyPool()
    {
        var chance = eliteChanceStart +
                     _endlessStage * endlessEliteChanceIncrease;

        chance = Mathf.Min(
            chance,
            endlessEliteChanceMax
        );

        if (CurrentMoon != null)
        {
            chance += CurrentMoon.EliteChanceBonus;
        }

        return Random.value < chance
            ? CurrentEnemyPool.EliteEnemies
            : CurrentEnemyPool.NormalEnemies;
    }
    
    private void SpawnEndlessEnemy(EnemySpawner[] spawners)
    {
        if (spawners == null || spawners.Length == 0)
        {
            Debug.LogWarning("No EnemySpawners available for endless mode!");
            return;
        }

        var pool = GetEndlessEnemyPool();
        var prefab = GetRandomEnemy(pool);
        if (prefab == null) return;

        var spawner = spawners[
            Random.Range(0, spawners.Length)
        ];

        var enemyGO = Instantiate(
            prefab,
            spawner.spawnPoint.position,
            Quaternion.identity
        );

        var stats = enemyGO.GetComponent<EnemyStatistics>();

        if (stats != null)
        {
            stats.DetectRange = 9999999;
            stats.Initialize();

            var difficultyMultiplier =
                1f + _endlessStage * endlessDifficultyIncrease;

            var speedMultiplier =
                1f + _endlessStage * endlessSpeedIncrease;

            stats.ApplyHordeScaling(
                PreparedData.hpMultiplier *
                GetHordeMultiplier() *
                difficultyMultiplier,

                PreparedData.damageMultiplier *
                GetHordeMultiplier() *
                difficultyMultiplier,

                GetHordeMultiplier() *
                speedMultiplier,

                pool == CurrentEnemyPool.EliteEnemies,
                false
            );

            ApplySharedDamageProfile(
                stats,
                1f + _endlessStage * endlessDifficultyIncrease);

            ApplyMutation(stats);
            ApplyMoonObjectiveEffects(stats);
            ApplyMoonHitEffects(stats);
            ApplyMoonAttackEffects(stats);
            _livingEnemies.Add(stats);
        }
    }
    
    private void ShowBossWinScreen()
    {
        var points = PointsManager.Instance.GetCurrentScore();
        DeathScreenManager.Instance.ShowWinScreen(points);
    }
    
    public void OnEnemyKilled(bool isElite, bool isBoss)
    {
        var goldForEnemy = GetGoldForEnemy(isBoss, isElite);

        if (isBoss)
        {
            _bossAlive = false;
            
            CombatStatsManager.Instance.BossEnemiesKilled++;
            CombatStatsManager.Instance.Run.BossKills++;

            PointsManager.Instance.AddScore(1000);

            Debug.Log("Boss defeated!");

            StartCoroutine(FinalKillSlowMo());

            if (!_isExitSpawned)
            {
                SpawnExit();
            }
            
            return;
        }

        if (_currentObjective != HordeObjective.BossArena &&
            CurrentMoon.ObjectiveType == MoonObjectiveType.KilledEnemies)
        {
            AddObjectiveProgress(1);
        }

        if (isElite)
        {
            CombatStatsManager.Instance.EliteEnemiesKilled++;
            CombatStatsManager.Instance.Run.EliteKills++;
            PointsManager.Instance.AddScore(100);
        }
        else
        {
            CombatStatsManager.Instance.NormalEnemiesKilled++;
            CombatStatsManager.Instance.Run.NormalKills++;
            PointsManager.Instance.AddScore(50);
        }

        CombatStatsManager.Instance.GoldEarned += goldForEnemy;
        CombatStatsManager.Instance.Run.Gold += goldForEnemy;

        FloatingTextManager.Instance.ShowGoldText(
            goldForEnemy,
            Player.Instance.transform
        );

        if (_currentObjective == HordeObjective.DefendObject)
            return;

        Debug.Log($"Enemy killed. Remaining: {_livingEnemies.Count}");

        if (_livingEnemies.Count == 0)
        {
            StartCoroutine(FinalKillSequence());

            Debug.Log("All enemies defeated!");
        }
    }

    private int GetGoldForEnemy(bool isBoss, bool isElite)
    {
        if (isBoss)
            return (int)Mathf.Ceil(RNGManager.Instance.GetRandomInt(50, 100) * CurrentMoon.GoldMultiplier);
        if (isElite)
            return (int)Mathf.Ceil(RNGManager.Instance.GetRandomInt(10, 20) * CurrentMoon.GoldMultiplier);
            
        return (int)Mathf.Ceil(RNGManager.Instance.GetRandomInt(4, 8) * CurrentMoon.GoldMultiplier);
    }
    
    private GameObject GetRandomEnemy(List<GameObject> enemyList)
    {
        // Mimics have their own population and never consume a wave spawn.
        if (enemyList == null || enemyList.Count == 0) return null;
        var choice = enemyList[Random.Range(0, enemyList.Count)];
        if (choice != null && choice != mimicChestPrefab) return choice;
        var others = enemyList.Where(p => p != null && p != mimicChestPrefab).ToList();
        return others.Count == 0 ? null : others[Random.Range(0, others.Count)];
    }

    private void CompleteHorde()
    {
        SoundManager.Instance.PlayWinMusic();

        RecordDialogueEvent("HordeWon", _lastDialogueLocation, _lastDialogueHordeNumber.ToString());
        
        Debug.Log($"Horde {currentHorde} completed");
        AdvanceNightCycle();
        _hordePrepared = false;

        if (NightCycleStep == 1)
        {
            CurrentHeroNpc = null;
        }
        
        InventoryController.Instance.ClaimNightGold(hordeConfig.GetHorde(currentHorde - 1).goldReward, CombatStatsManager.Instance.GoldEarned);
        currentHorde++;
        enemiesPerHorde += enemiesIncreasePerHorde;
        PointsManager.Instance.AddScore(100);
        
        GrantRewards();
        OnHordeFinished?.Invoke(currentHorde - 1);
    }

    private void FailHorde()
    {
        Debug.Log("Player died - Game Over");
        RecordDialogueEvent("HordeLost", _lastDialogueLocation, _lastDialogueHordeNumber.ToString());
        StopNight();
        _hordePrepared = false;

        if (_tutorialRun)
        {
            _tutorialRun = false;
            _hordePrepared = false;
            CurrentMoon = null;
            CurrentNightLocation = null;
            CurrentObjectiveProgress = 0;
            _objectiveCompleted = false;
            _currentObjective = default;
            OnExitRemoved?.Invoke();
            LoadingSceneManager.Instance.ReturnFromTutorialToVillage();
            return;
        }

        // TODO: Game Over screen
        // SceneManager.LoadScene("MainMenu");
        ReturnToPreviousScene();
    }

    public async void ReturnToPreviousScene()
    {
        StopNight();
        SoundManager.Instance.StopCombatMusic();

        NPCInfoManager.Instance.HideNpcInfo();

        if (string.IsNullOrEmpty(_previousScene))
        {
            Debug.LogWarning("No previous scene saved!");
            return;
        }

        await LoadingSceneManager.Instance.LoadScene(_previousScene, true);

        var cycle = FindFirstObjectByType<DayNightCycle>();

        if (cycle != null)
        {
            cycle.ResetCycle();
        }

        ToastrPanelManager.Instance.Show("SAVING");
        SaveLoadManager.Instance.Save();
    }

    public int GetRemainEnemies() => _livingEnemies.Count;

    private MutationData GetRandomMutation() => _mutationDatabase.Mutations[Random.Range(0, _mutationDatabase.Mutations.Count)];

    private void ApplySharedDamageProfile(
        EnemyStatistics stats,
        float additionalDamageMultiplier = 1f)
    {
        if (stats == null || stats.IsBoss)
            return;

        var minDamage = stats.IsElite
            ? eliteEnemyDamageMin
            : normalEnemyDamageMin;
        var maxDamage = stats.IsElite
            ? eliteEnemyDamageMax
            : normalEnemyDamageMax;

        if (maxDamage < minDamage)
            (minDamage, maxDamage) = (maxDamage, minDamage);

        var nightMultiplier = 1f +
                              Mathf.Max(0, currentHorde - 1) *
                              enemyDamageIncreasePerNight;
        var multiplierCap = Mathf.Max(1f, enemyDamageMultiplierCap);
        var finalMultiplier = Mathf.Min(
            nightMultiplier * Mathf.Max(1f, additionalDamageMultiplier),
            multiplierCap);

        // Centralize base damage for normal enemies and elites. Their existing
        // attacks and effects keep their own behavior and are not reconfigured here.
        stats.Damage = Random.Range(minDamage, maxDamage) * finalMultiplier;
    }

    private void ApplyMutation(EnemyStatistics stats)
    {
        switch (_currentMutationType)
        {
            case HordeMutation.StrongEnemies:
                if (!stats.IsBoss)
                {
                    stats.MaxHP *= 1.25f;
                    stats.RestoreHealthForEliteEnemy(stats.MaxHP);
                }
                break;

            case HordeMutation.FastEnemies:
                stats.Speed *= 1.1f;
                stats.ChaseSpeed *= 1.1f;
                break;

            case HordeMutation.BrutalEnemies:
                stats.Damage *= 1.25f;
                break;
            case HordeMutation.None:
            default:
                break;
        }
    }
    
    private IEnumerator FinalKillSequence()
    {
        //TODO Slow motion zrobić dla pokonania objectivu którym jest pokonanie wszystkich przeciwników
        yield return StartCoroutine(FinalKillSlowMo());

        // CompleteHorde();
    }
    
    private IEnumerator FinalKillSlowMo()
    {
        var originalTimeScale = Time.timeScale;
        var originalFixedDelta = Time.fixedDeltaTime;

        Time.timeScale = 0.2f;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        yield return new WaitForSecondsRealtime(1f);

        Time.timeScale = originalTimeScale;
        Time.fixedDeltaTime = originalFixedDelta;
        
        yield return new WaitForSecondsRealtime(3f);
    }
    
    private void SpawnNPC()
    {
        var spawners = FindObjectsOfType<NpcSpawner>().ToList();

        var isBossArena = CurrentNightLocation != null &&
                          CurrentNightLocation.IsBossArena;
        
        if (spawners.Count == 0)
        {
            Debug.LogWarning("No NpcSpawners found!");
        }

        Shuffle(spawners);

        var npcsToSpawn = new List<VillageNpcRuntime>();

        if (!isBossArena && SelectedNpc != null)
        {
            Debug.LogError("NPC SPAWNED");
            //npcsToSpawn.Add(SelectedNpc);
        }
        else
        {
            Debug.LogWarning("No hero selected or is in boss arena!");
        }

        var workerCount = isBossArena
            ? 0
            : Random.Range(1, 3);
        
        var availableWorkers = workerPool
            .Where(w => !WorldManager.Instance.RescuedNpcs.Any(r => r.Data == w))
            .ToList();

        Shuffle(availableWorkers);

        for (var i = 0; i < workerCount && i < availableWorkers.Count; i++)
        {
            npcsToSpawn.Add(new VillageNpcRuntime(availableWorkers[i]));
        }

        for (var i = 0; i < npcsToSpawn.Count; i++)
        {
            if (i >= spawners.Count)
            {
                Debug.LogWarning("Not enough NPC spawners!");
                break;
            }

            var npc = npcsToSpawn[i];
            var chosen = spawners[i];

            var npcGO = Instantiate(
                npc.Data.Character,
                chosen.spawnPoint.position,
                Quaternion.identity
            );

            var rescue = npcGO.GetComponent<RescueNpc>();

            if (rescue != null)
            {
                rescue.SetRuntime(npc);
                
                var cage = Instantiate(
                    rescueCagePrefab,
                    npcGO.transform.position,
                    Quaternion.identity);

                cage.GetComponent<RescueCage>().Initialize(rescue);
            }

            Debug.Log($"Spawned NPC: {npc.Name} | Type: {npc.Data.Type}");
        }

        _spawnedNpcsThisRun = npcsToSpawn;
    }
    
    public int NpcRescuedCount() => _rescuedNpcCount;
    
    public float CurrentHordeMultiplier { get; private set; }
    
    private float GetHordeMultiplier()
    {
        var multiplier = 1f + (currentHorde - 1) * 0.08f;

        CurrentHordeMultiplier = multiplier;

        return multiplier;
    }

    public void AddObjectiveProgress(int amount = 1)
    {
        var oldProgress = CurrentObjectiveProgress;
        
        CurrentObjectiveProgress += amount;

        CheckObjectiveComplete(oldProgress);
    }
    
    private void RefreshObjective()
    {
        if (CurrentMoon == null) return;
        if (_currentObjective == HordeObjective.BossArena) return;
        
        CheckObjectiveComplete();
    }
    
    private void CheckObjectiveComplete(int oldProgress = -1)
    {
        if (CurrentMoon == null)
            return;

        // SPRAWDZIĆ CZY JAK SIE ZBUDUJE, ODPALI, POGRA, KUPI RZECZY W SKLEPIE, zarobi kase i zrestartuje, to czy zawsze zostaje to samo
            // i dołożyć losowanie startowej broni
        
        switch (CurrentMoon.ObjectiveType)
        {
            case MoonObjectiveType.KilledEnemies:
            {
                CurrentObjectiveProgress = Mathf.Clamp(
                    CurrentObjectiveProgress,
                    0,
                    CurrentObjectiveTarget
                );

                break;
            }

            case MoonObjectiveType.CollectKnowledge:
            {
                // Collection objectives are counted from pickups in this run.
                // The player's persistent crystal balances must not complete a
                // later map's objective automatically.
                CurrentObjectiveProgress = Mathf.Clamp(
                    CurrentObjectiveProgress,
                    0,
                    CurrentObjectiveTarget);

                break;
            }
            
            case MoonObjectiveType.DestroyCorruptedTrees:
            {
                CurrentObjectiveProgress = _aliveTrees - FindObjectsOfType<CorruptedVillager>().Length;
                break;
            }
            case MoonObjectiveType.ActivateObelisks:
                CurrentObjectiveProgress = _activatedObelisks;
                break;
            
            
            case MoonObjectiveType.FindMimics:
                //Nic nie dajemy bo progres jest robiony w MimicChest.cs
            default:
                break;
        }

        if (oldProgress != CurrentObjectiveProgress)
        {
            OnObjectiveProgressChanged?.Invoke(
                CurrentObjectiveProgress,
                CurrentObjectiveTarget
            );
        }

        var completed =
            CurrentObjectiveProgress >= CurrentObjectiveTarget;

        if (completed && !_objectiveCompleted)
        {
            _objectiveCompleted = true;
            if (!_isExitSpawned)
            {
                SpawnExit();
            }
        }
        else if (!completed && _objectiveCompleted)
        {
            _objectiveCompleted = false;
            RemoveExit();
            CurrentObjectiveProgress = 0;
        }
    }

    public void RecordObjectiveItemCollected(ItemSO item, int amount = 1)
    {
        if (!_isNightRunning || _objectiveCompleted || amount <= 0 || CurrentMoon == null ||
            CurrentMoon.ObjectiveType != MoonObjectiveType.CollectKnowledge ||
            CurrentMoon.RequiredItem.item == null || CurrentMoon.RequiredItem.item != item)
            return;

        AddObjectiveProgress(amount);
    }
    
    private void SpawnCorruptedVillagers()
    {
        var spawners = FindObjectsOfType<EnemyObjectiveSpawner>().ToList();
        
        Shuffle(spawners);

        var count = Mathf.Min(3, spawners.Count);

        _aliveTrees = count;

        for (var i = 0; i < count; i++)
        {
            var enemy = Instantiate(
                corruptedVillager,
                spawners[i].transform.position,
                Quaternion.identity
            );
            
            enemy.GetComponent<EnemyStatistics>()?.Initialize();
        }
    }
    
    private void Shuffle<T>(List<T> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var randomIndex = Random.Range(i, list.Count);
            (list[i], list[randomIndex]) = (list[randomIndex], list[i]);
        }
    }
    
    private void SpawnObelisks()
    {
        var spawners = FindObjectsOfType<EnemyObjectiveSpawner>().ToList();

        Shuffle(spawners);

        var count = Mathf.Min(3, spawners.Count);

        _spawnedObelisks = count;
        _activatedObelisks = 0;

        for (var i = 0; i < count; i++)
        {
            Instantiate(
                obeliskPrefab,
                spawners[i].transform.position,
                Quaternion.identity
            );
        }
    }
    
    public void OnObeliskActivated()
    {
        _activatedObelisks++;

        AddObjectiveProgress(1);

        Debug.Log($"Activated obelisks: {_activatedObelisks}/{_spawnedObelisks}");
    }
    
    private HitReactionProfileSO GetRandomHitReactionProfile(
        IReadOnlyList<HitReactionProfileSO> profiles)
    {
        var totalWeight = profiles.Sum(x => x.Weight);

        var roll = RNGManager.Instance.GetRandomInt(0, totalWeight);

        var current = 0;

        foreach (var profile in profiles)
        {
            current += profile.Weight;

            if (roll < current)
                return profile;
        }

        return profiles[^1];
    }
    
    private void ApplyMoonHitEffects(
        EnemyStatistics stats)
    {
        if (CurrentMoon == null)
            return;

        var profiles = CurrentMoon.EnemyHitProfiles;

        if (profiles == null || profiles.Count == 0)
            return;

        var profile = GetRandomHitReactionProfile(profiles);

        stats.SetHitReactions(profile.Effects);
    }
    
    private void ApplyMoonAttackEffects(
        EnemyStatistics stats)
    {
        if (CurrentMoon == null)
            return;

        var profiles = CurrentMoon.EnemyAttackProfiles;

        if (profiles == null || profiles.Count == 0)
            return;

        var profile = GetRandomAttackReactionProfile(profiles);

        stats.SetAttackReactions(profile.Effects);
    }

    public bool IsBossAlive() => _bossAlive;

    public int GetCurrentHordeNumber() => currentHorde;
    
    #region Save/Load

    public void Save()
    {
        var settings = SaveLoadManager.Instance.GetSettings();
        
        ES3.Save("currentHorde", currentHorde, settings);
        ES3.Save("nightCycleStep", NightCycleStep, settings);
        ES3.Save("enemiesPerHorde", enemiesPerHorde, settings);
        ES3.Save("npcDialogueLastLocation", _lastDialogueLocation, settings);
        ES3.Save("npcDialogueLastHorde", _lastDialogueHordeNumber, settings);
        ES3.Save("npcDialogueLastEvent", _lastDialogueEvent, settings);
        ES3.Save("npcDialogueLastEventSubject", _lastDialogueEventSubject, settings);
        ES3.Save("npcDialogueLastEventDetail", _lastDialogueEventDetail, settings);
        ES3.Save("npcDialogueEventSequence", _dialogueEventSequence, settings);
        ES3.Save("npcDialogueEventConsumedSequence", _dialogueEventConsumedSequence, settings);
        ES3.Save("npcDialogueEvents", _dialogueEvents, settings);
    }

    public void Load()
    {
        var settings = SaveLoadManager.Instance != null
            ? SaveLoadManager.Instance.GetSettings()
            : null;
        if (settings == null)
            return;

        if (ES3.KeyExists("currentHorde", settings))
            currentHorde = ES3.Load<int>("currentHorde", settings);
        if (ES3.KeyExists("nightCycleStep", settings))
            NightCycleStep = ES3.Load<int>("nightCycleStep", settings);
        if (ES3.KeyExists("enemiesPerHorde", settings))
            enemiesPerHorde = ES3.Load<int>("enemiesPerHorde", settings);
        if (ES3.KeyExists("npcDialogueLastLocation", settings))
            _lastDialogueLocation = ES3.Load<string>("npcDialogueLastLocation", settings);
        if (ES3.KeyExists("npcDialogueLastHorde", settings))
            _lastDialogueHordeNumber = ES3.Load<int>("npcDialogueLastHorde", settings);
        if (ES3.KeyExists("npcDialogueLastEvent", settings))
            _lastDialogueEvent = ES3.Load<string>("npcDialogueLastEvent", settings);
        if (ES3.KeyExists("npcDialogueLastEventSubject", settings))
            _lastDialogueEventSubject = ES3.Load<string>("npcDialogueLastEventSubject", settings);
        if (ES3.KeyExists("npcDialogueLastEventDetail", settings))
            _lastDialogueEventDetail = ES3.Load<string>("npcDialogueLastEventDetail", settings);
        if (ES3.KeyExists("npcDialogueEventSequence", settings))
            _dialogueEventSequence = ES3.Load<int>("npcDialogueEventSequence", settings);
        if (ES3.KeyExists("npcDialogueEventConsumedSequence", settings))
            _dialogueEventConsumedSequence = ES3.Load<int>("npcDialogueEventConsumedSequence", settings);
        if (ES3.KeyExists("npcDialogueEvents", settings))
            _dialogueEvents = ES3.Load<List<NpcDialogueHistoryEntry>>("npcDialogueEvents", settings);
        _dialogueEvents ??= new List<NpcDialogueHistoryEntry>();
        
        if (NightCycleStep == 3)
        {
            GenerateHeroNight();
        }
    }
    
    #endregion

    public float GetTimeToNextWave() => _timeToNextWave;
    
    public bool IsEndlessStarted => _endlessStarted;
    public bool IsLastWave => _currentWave >= wavesCount;

    public string GetCurrentWave() => _currentWave.ToString();

    public void SpawnEnemyFromBoss(Vector3 position)
    {
        var pool = CurrentEnemyPool;
        if (pool == null || !HasRoomForEnemies(_mapPopulation.AliveLimit))
            return;

        if (pool == null || pool.NormalEnemies == null || pool.NormalEnemies.Count == 0)
        {
            Debug.LogWarning("No normal enemies configured for current night location.");
            return;
        }

        var prefab = GetRandomEnemy(pool.NormalEnemies);
        if (prefab == null) return;

        var enemyGO = Instantiate(
            prefab,
            position,
            Quaternion.identity
        );

        SetupEnemy(
            enemyGO,
            PreparedData,
            pool.NormalEnemies
        );
    }

    public void SpawnBossElite(Vector3 position)
    {
        var enemyPool = CurrentEnemyPool;
        if (enemyPool == null || !HasRoomForEnemies(_mapPopulation.AliveLimit))
            return;

        var pool = enemyPool.EliteEnemies;

        if (pool == null || pool.Count == 0)
            return;

        var prefab = pool[0] == mimicChestPrefab ? GetRandomEnemy(pool) : pool[0];
        if (prefab == null) return;
        var enemyGO = Instantiate(
            prefab,
            position,
            Quaternion.identity
        );

        SetupEnemy(
            enemyGO,
            PreparedData,
            pool
        );
    }
}
