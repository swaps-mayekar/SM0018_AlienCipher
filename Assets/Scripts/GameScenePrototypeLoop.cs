using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class GameScenePrototypeLoop : MonoBehaviour
{
    private const string GameSceneName = "2_GameScene";
    private const string GlyphSpriteAssetPath = "Assets/UI/Glyphs.png";

    [SerializeField] private bool useGlyphSpritesForCells = true;
    [SerializeField] private List<Sprite> glyphSprites = new List<Sprite>();

    private readonly List<Button> cellButtons = new List<Button>();
    private readonly List<UnityAction> cellHandlers = new List<UnityAction>();
    private readonly List<int> currentSequence = new List<int>();
    private readonly List<int> inputSequence = new List<int>();
    private readonly HashSet<int> targetSet = new HashSet<int>();
    private readonly HashSet<int> tappedSet = new HashSet<int>();
    private readonly List<int> fakeTiles = new List<int>();
    private readonly Dictionary<RectTransform, Vector2> driftOriginalPositions = new Dictionary<RectTransform, Vector2>();
    private readonly HashSet<string> unlockedAbilities = new HashSet<string>();
    private readonly HashSet<string> shownTutorialKeys = new HashSet<string>();

    private TMP_Text phaseText;
    private TMP_Text promptText;
    private TMP_Text scoreText;
    private TMP_Text comboText;
    private TMP_Text designationText;
    private Button revealEchoButton;
    private Button stabilizeSignalButton;
    private Button purgeNoiseButton;
    private Button freezeDriftButton;
    private RectTransform gridRoot;
    private RectTransform boardPanelRoot;
    private GridLayoutGroup gridLayout;

    private bool isAwaitingInput;
    private bool runCompleted;
    private bool inputWasCorrect;
    private readonly HashSet<AbilityType> usedAbilitiesThisSignal = new HashSet<AbilityType>();
    private bool freezeDriftNextSignal;
    private bool isInputTimeLimited;
    private bool awaitingDesignationChoice;
    private bool retryCurrentDesignationRequested;
    private bool tutorialNextRequested;
    private bool tutorialSkipRequested;
    private float inputDeadline;
    private float inputStartedAt;
    private float currentInputWindowDuration;

    private int score;
    private int combo;
    private int bestCombo;
    private int correctSignals;
    private int totalSignalsSeen;
    private int playerLevel;
    private int playerXp;
    private int nextLevelXp;
    private int currentDesignationStars;
    private int currentDesignationNumber;
    private string currentRunLabel = "Designation 1";
    private bool designationResultChoiceMade;
    private DesignationResultChoice designationResultChoice;

    private Color promptDefaultColor;
    private PromptChallenge activeChallenge;

    private readonly Color idleColor = new Color(0.09f, 0.2f, 0.3f, 0.95f);
    private readonly Color activeSignalColor = new Color(0.2f, 0.66f, 0.88f, 1f);
    private readonly Color anomalyColor = new Color(0.88f, 0.48f, 0.95f, 1f);
    private readonly Color fakeSignalColor = new Color(0.48f, 0.36f, 0.88f, 1f);

    private static readonly DesignationConfig[] StoryDesignations =
    {
        new DesignationConfig(1, "Intern Initiate", 2, 2, 6, 2.5f, false, false, false, false, false, false, false, false, 1),
        new DesignationConfig(2, "Signal Trainee", 2, 3, 6, 2.2f, true, false, false, false, false, false, false, false, 2),
        new DesignationConfig(3, "Junior Decoder", 3, 3, 8, 2.0f, true, false, false, false, false, false, false, false, 2),
        new DesignationConfig(4, "Certified Decoder", 3, 3, 8, 1.8f, true, false, false, false, false, false, false, false, 2),
        new DesignationConfig(5, "Signal Specialist", 3, 4, 10, 1.7f, false, true, false, false, false, false, false, false, 1),
        new DesignationConfig(6, "Relay Operator", 4, 4, 10, 1.6f, true, true, false, true, false, false, false, false, 2),
        new DesignationConfig(7, "Senior Operator", 4, 4, 10, 1.5f, true, true, false, true, true, false, false, false, 2),
        new DesignationConfig(8, "Signal Analyst", 4, 5, 10, 1.4f, true, true, false, true, true, true, false, false, 2),
        new DesignationConfig(9, "Deep Space Analyst", 5, 5, 10, 1.3f, true, true, true, true, true, true, false, false, 3),
        new DesignationConfig(10, "Signal Architect", 5, 5, 10, 1.2f, true, true, true, true, true, true, true, true, 3),
        new DesignationConfig(11, "Neural Decoder", 5, 6, 12, 1.1f, true, true, true, true, true, true, true, true, 3),
        new DesignationConfig(12, "Master Relay Engineer", 6, 6, 12, 1.0f, true, true, true, true, true, true, true, true, 4)
    };

    private static readonly PuzzleDefinition[] PuzzleChallenges =
    {
        new PuzzleDefinition(
            "Primer Lock",
            new DesignationConfig(1, "Puzzle 1", 2, 2, 1, 2.4f, false, false, false, false, false, false, false, false, 1),
            PromptKind.Single,
            "Observe the primary node pattern.",
            "Tap the primary signal node.",
            false,
            0),
        new PuzzleDefinition(
            "Relay Pair",
            new DesignationConfig(2, "Puzzle 2", 2, 3, 1, 2.2f, true, false, false, false, false, false, false, false, 2),
            PromptKind.Sequence,
            "Observe the two-node relay sequence.",
            "Replay sequence: 2 -> 5",
            false,
            1, 4),
        new PuzzleDefinition(
            "Diagonal Ladder",
            new DesignationConfig(3, "Puzzle 3", 3, 3, 1, 2.0f, true, false, false, false, false, false, false, false, 3),
            PromptKind.Sequence,
            "Track the diagonal signal rise.",
            "Replay sequence: 1 -> 5 -> 9",
            true,
            0, 4, 8),
        new PuzzleDefinition(
            "Anomaly Spike",
            new DesignationConfig(4, "Puzzle 4", 3, 3, 1, 1.9f, false, true, false, false, false, false, false, false, 1),
            PromptKind.Anomaly,
            "One glyph uses an anomalous frequency.",
            "Tap the anomalous glyph.",
            true,
            5),
        new PuzzleDefinition(
            "Triad Filter",
            new DesignationConfig(5, "Puzzle 5", 3, 4, 1, 1.8f, false, false, true, false, true, false, false, false, 1),
            PromptKind.MultiSelect,
            "Ghost noise is present. Lock onto linked nodes only.",
            "Select all linked nodes (3).",
            true,
            2, 5, 6),
        new PuzzleDefinition(
            "Drift Channel",
            new DesignationConfig(6, "Puzzle 6", 4, 4, 1, 1.6f, true, false, false, false, true, true, false, false, 4),
            PromptKind.Sequence,
            "Position drift active. Follow identity, not location.",
            "Replay sequence: 1 -> 6 -> 11 -> 16",
            true,
            0, 5, 10, 15),
        new PuzzleDefinition(
            "Mask Sweep",
            new DesignationConfig(7, "Puzzle 7", 4, 4, 1, 1.4f, false, false, true, false, true, true, true, false, 1),
            PromptKind.MultiSelect,
            "Frequency mask is active. Ignore color deception.",
            "Select all linked nodes (4).",
            true,
            1, 4, 11, 14),
        new PuzzleDefinition(
            "Desync Gauntlet",
            new DesignationConfig(8, "Puzzle 8", 5, 5, 1, 1.2f, true, true, false, false, true, true, true, true, 5),
            PromptKind.Sequence,
            "Final exam: flicker desync with full interference.",
            "Replay sequence: 7 -> 13 -> 19 -> 25 -> 21",
            true,
            6, 12, 18, 24, 20)
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (SceneManager.GetActiveScene().name != GameSceneName)
        {
            return;
        }

        if (FindFirstObjectByType<GameScenePrototypeLoop>() != null)
        {
            return;
        }

        var host = new GameObject(nameof(GameScenePrototypeLoop));
        host.AddComponent<GameScenePrototypeLoop>();
    }

    private void Start()
    {
        if (!BindSceneUi())
        {
            Debug.LogError("Game scene UI not found. Expected PhaseText, PromptText, ScoreText, GridRoot, ability buttons and FreezeDriftButton(PauseButton).");
            return;
        }

        if (!EnsureCellPoolSize(36))
        {
            Debug.LogError("Story mode needs at least one template cell under GridRoot.");
            return;
        }

        WireCellButtons();
        WireUtilityButtons();
        promptDefaultColor = promptText.color;
        if (GameModeState.CurrentMode == GameModeState.Mode.Survival)
        {
            StartCoroutine(RunSurvivalModeLoop());
            return;
        }

        if (GameModeState.CurrentMode == GameModeState.Mode.Puzzle)
        {
            StartCoroutine(RunPuzzleModeLoop());
            return;
        }

        if (GameModeState.CurrentMode == GameModeState.Mode.Daily)
        {
            StartCoroutine(RunDailyChallengeLoop());
            return;
        }

        StartCoroutine(RunStoryModeLoop());
    }

    private void OnDestroy()
    {
        for (var i = 0; i < cellButtons.Count && i < cellHandlers.Count; i++)
        {
            cellButtons[i].onClick.RemoveListener(cellHandlers[i]);
        }
    }

    private IEnumerator RunStoryModeLoop()
    {
        runCompleted = false;
        score = 0;
        combo = 0;
        bestCombo = 0;
        correctSignals = 0;
        totalSignalsSeen = 0;
        shownTutorialKeys.Clear();
        LoadPersistentProgress();
        var unlockedDesignation = MetaProgressionService.GetNextUnlockedDesignation(StoryDesignations.Length);
        var designationIndex = Mathf.Clamp(unlockedDesignation - 1, 0, StoryDesignations.Length - 1);
        currentRunLabel = StoryDesignations[designationIndex].DisplayName;
        UpdateScoreText();
        SetCellsInteractable(false);
        ResetCellVisuals();
        yield return StartCoroutine(ShowRecruitmentTutorial());

        while (designationIndex < StoryDesignations.Length)
        {
            var config = StoryDesignations[designationIndex];
            currentDesignationNumber = config.DesignationNumber;
            currentRunLabel = config.DisplayName;
            combo = 0;
            usedAbilitiesThisSignal.Clear();
            UpdateAbilityButtonState();
            ConfigureGrid(config.Rows, config.Columns);
            var designationXpEarned = 0;
            var designationXpAvailable = 0;
            var designationCorrectSignals = 0;
            var designationSignalCount = config.SignalCount;
            var levelBeforeDesignation = playerLevel;

            SetPhase($"Designation {config.DesignationNumber}: {config.DisplayName}");
            promptText.text = $"Signals: {config.SignalCount}    Reveal: {config.RevealSeconds:0.0}s";
            yield return new WaitForSeconds(0.9f);
            yield return StartCoroutine(ShowDesignationTutorial(config.DesignationNumber));

            for (var signal = 1; signal <= config.SignalCount; signal++)
            {
                totalSignalsSeen += 1;
                activeChallenge = BuildChallenge(config, signal);
                SetPhase($"Signal {signal}/{config.SignalCount}");
                promptText.text = activeChallenge.PromptText;
                yield return new WaitForSeconds(0.25f);

                yield return StartCoroutine(ObserveChallenge(config, activeChallenge));

                SetPhase("Signal collapse");
                promptText.text = activeChallenge.InputPromptText;
                yield return new WaitForSeconds(0.18f);

                var hasTimeLimit = config.DesignationNumber > 2;
                BeginInputWindow(activeChallenge, hasTimeLimit);
                if (isInputTimeLimited)
                {
                    while (Time.time < inputDeadline && isAwaitingInput)
                    {
                        yield return null;
                    }
                }
                else
                {
                    while (isAwaitingInput)
                    {
                        yield return null;
                    }
                }

                if (isAwaitingInput && isInputTimeLimited)
                {
                    inputWasCorrect = false;
                    isAwaitingInput = false;
                }

                SetCellsInteractable(false);
                var responseSeconds = Mathf.Max(0f, Time.time - inputStartedAt);

                var pointsEarned = 0;
                var xpEarned = 0;
                var signalMaxXp = CalculateSignalXp(activeChallenge) + GetMaxSpeedXpBonus(isInputTimeLimited);
                designationXpAvailable += signalMaxXp;
                if (inputWasCorrect)
                {
                    correctSignals += 1;
                    designationCorrectSignals += 1;
                    combo += 1;
                    if (combo > bestCombo)
                    {
                        bestCombo = combo;
                    }

                    pointsEarned = CalculateSignalScore(activeChallenge);
                    score += pointsEarned;
                    xpEarned = CalculateSignalXp(activeChallenge);
                    xpEarned += CalculateSpeedXpBonus(responseSeconds, currentInputWindowDuration, isInputTimeLimited);
                    var progressionDelta = MetaProgressionService.AddXp(xpEarned);
                    designationXpEarned += xpEarned;
                    LoadPersistentProgress();
                    if (progressionDelta.LeveledUp)
                    {
                        promptText.text = $"Level Up! {progressionDelta.PreviousLevel} -> {progressionDelta.NewLevel}";
                    }

                    if (progressionDelta.NewlyUnlockedAbilities.Count > 0)
                    {
                        promptText.text = $"Unlocked: {FormatAbilityName(progressionDelta.NewlyUnlockedAbilities[progressionDelta.NewlyUnlockedAbilities.Count - 1])}";
                    }

                    SetPhase("Signal stabilized");
                }
                else
                {
                    combo = 0;
                    SetPhase("Signal lost");
                }

                UpdateScoreText();
                yield return StartCoroutine(ShowRoundResultFlash(inputWasCorrect, pointsEarned, xpEarned, responseSeconds));
                ResetCellVisuals();
                ResetDrift();
                yield return new WaitForSeconds(0.25f);
            }

            currentDesignationStars = CalculateStars(
                designationXpEarned,
                designationXpAvailable,
                designationCorrectSignals,
                designationSignalCount,
                config.DesignationNumber);
            var savedStars = MetaProgressionService.GetDesignationStars(config.DesignationNumber);
            if (currentDesignationStars > savedStars)
            {
                MetaProgressionService.SetDesignationStars(config.DesignationNumber, currentDesignationStars);
                savedStars = currentDesignationStars;
            }
            LoadPersistentProgress();
            var levelAfterDesignation = playerLevel;

            yield return StartCoroutine(ShowDesignationResultPanel(
                config,
                currentDesignationStars,
                savedStars,
                levelBeforeDesignation,
                levelAfterDesignation,
                designationCorrectSignals,
                designationSignalCount,
                designationIndex >= StoryDesignations.Length - 1
            ));

            if (designationResultChoice == DesignationResultChoice.BackToMenu)
            {
                SceneManager.LoadScene("1_MenuScene");
                yield break;
            }

            if (designationResultChoice == DesignationResultChoice.Retry)
            {
                continue;
            }

            if (designationIndex >= StoryDesignations.Length - 1)
            {
                designationIndex += 1;
                continue;
            }

            if (savedStars >= 3)
            {
                designationIndex += 1;
                continue;
            }
        }

        runCompleted = true;
        SetCellsInteractable(false);
        ShowRunSummary();
        WireEndButtons();
    }

    private IEnumerator WaitForDesignationGateChoice(int currentDesignation, int nextDesignation, int starsEarned)
    {
        SetCellsInteractable(false);
        awaitingDesignationChoice = true;
        retryCurrentDesignationRequested = false;

        SetPhase($"Designation {nextDesignation} locked");
        promptText.text =
            "Need 3 stars to continue.\n" +
            "Retry this designation or return to menu.";

        revealEchoButton.onClick.RemoveAllListeners();
        stabilizeSignalButton.onClick.RemoveAllListeners();
        purgeNoiseButton.onClick.RemoveAllListeners();
        freezeDriftButton.onClick.RemoveAllListeners();
        SetAbilityButtonsVisible(true, false, false, true);
        SetButtonLabel(revealEchoButton, "Retry Designation");
        SetButtonLabel(stabilizeSignalButton, "Stabilize Signal");
        SetButtonLabel(purgeNoiseButton, "Purge Noise");
        stabilizeSignalButton.interactable = false;
        purgeNoiseButton.interactable = false;
        SetButtonLabel(freezeDriftButton, "Back To Menu");

        revealEchoButton.onClick.AddListener(() =>
        {
            retryCurrentDesignationRequested = true;
            awaitingDesignationChoice = false;
        });

        freezeDriftButton.onClick.AddListener(() =>
        {
            awaitingDesignationChoice = false;
        });

        while (awaitingDesignationChoice)
        {
            yield return null;
        }

        if (retryCurrentDesignationRequested)
        {
            SetPhase($"Designation {currentDesignation} retry");
            promptText.text = "Re-running current designation...";
            yield return new WaitForSeconds(0.45f);
        }

        WireUtilityButtons();
    }

    private IEnumerator RunSurvivalModeLoop()
    {
        runCompleted = false;
        score = 0;
        combo = 0;
        bestCombo = 0;
        correctSignals = 0;
        totalSignalsSeen = 0;
        currentDesignationStars = 0;
        shownTutorialKeys.Clear();
        LoadPersistentProgress();
        currentRunLabel = "Survival W1";
        UpdateScoreText();
        SetCellsInteractable(false);
        ResetCellVisuals();

        yield return StartCoroutine(ShowTutorialDialog(
            "survival_intro",
            "Survival Mode",
            "Relay stream is now endless. Decode signals until one collapses.",
            "Interference increases in waves.\nSurvive as long as possible."
        ));

        var wave = 1;
        var running = true;
        while (running)
        {
            var config = BuildSurvivalConfig(wave);
            currentDesignationNumber = wave;
            currentRunLabel = $"Survival W{wave}";
            usedAbilitiesThisSignal.Clear();
            UpdateAbilityButtonState();
            ConfigureGrid(config.Rows, config.Columns);
            SetPhase($"Survival Wave {wave}");
            promptText.text = $"Grid {config.Rows}x{config.Columns}  |  Interference Tier {Mathf.Clamp((wave + 1) / 2, 1, 6)}";
            yield return new WaitForSeconds(0.6f);

            for (var signal = 1; signal <= config.SignalCount; signal++)
            {
                totalSignalsSeen += 1;
                activeChallenge = BuildChallenge(config, signal);
                SetPhase($"Survival Wave {wave} - Signal {signal}/{config.SignalCount}");
                promptText.text = activeChallenge.PromptText;
                yield return new WaitForSeconds(0.22f);

                yield return StartCoroutine(ObserveChallenge(config, activeChallenge));

                SetPhase("Signal collapse");
                promptText.text = activeChallenge.InputPromptText;
                yield return new WaitForSeconds(0.16f);

                BeginInputWindow(activeChallenge, true);
                while (Time.time < inputDeadline && isAwaitingInput)
                {
                    yield return null;
                }

                if (isAwaitingInput)
                {
                    inputWasCorrect = false;
                    isAwaitingInput = false;
                }

                SetCellsInteractable(false);
                var responseSeconds = Mathf.Max(0f, Time.time - inputStartedAt);
                var pointsEarned = 0;
                var xpEarned = 0;
                if (inputWasCorrect)
                {
                    correctSignals += 1;
                    combo += 1;
                    if (combo > bestCombo)
                    {
                        bestCombo = combo;
                    }

                    pointsEarned = CalculateSignalScore(activeChallenge);
                    var baseXp = CalculateSignalXp(activeChallenge);
                    var speedXp = CalculateSpeedXpBonus(responseSeconds, currentInputWindowDuration, true);
                    xpEarned = baseXp + speedXp;
                    score += pointsEarned;

                    var delta = MetaProgressionService.AddXp(xpEarned);
                    LoadPersistentProgress();
                    if (delta.LeveledUp)
                    {
                        promptText.text = $"Level Up! {delta.PreviousLevel} -> {delta.NewLevel}";
                    }
                }
                else
                {
                    combo = 0;
                }

                UpdateAbilityButtonState();
                UpdateScoreText();
                yield return StartCoroutine(ShowRoundResultFlash(inputWasCorrect, pointsEarned, xpEarned, responseSeconds));
                usedAbilitiesThisSignal.Clear();
                UpdateAbilityButtonState();
                yield return new WaitForSeconds(0.18f);

                if (!inputWasCorrect)
                {
                    running = false;
                    break;
                }
            }

            if (running)
            {
                wave += 1;
            }
        }

        runCompleted = true;
        SetCellsInteractable(false);
        ShowSurvivalSummary(currentDesignationNumber, totalSignalsSeen);
        WireEndButtons();
    }

    private IEnumerator RunPuzzleModeLoop()
    {
        runCompleted = false;
        score = 0;
        combo = 0;
        bestCombo = 0;
        correctSignals = 0;
        totalSignalsSeen = 0;
        currentDesignationStars = 0;
        shownTutorialKeys.Clear();
        LoadPersistentProgress();
        currentRunLabel = "Puzzle 1";
        UpdateScoreText();
        SetCellsInteractable(false);
        ResetCellVisuals();

        yield return StartCoroutine(ShowTutorialDialog(
            "puzzle_intro",
            "Puzzle Mode",
            "Puzzle mode has fixed challenges with specific solutions.",
            "Every puzzle is handcrafted and deterministic.\nSolve all puzzles in order."
        ));

        var solvedCount = 0;
        var failedAtPuzzle = 0;
        for (var puzzleIndex = 0; puzzleIndex < PuzzleChallenges.Length; puzzleIndex++)
        {
            var puzzle = PuzzleChallenges[puzzleIndex];
            var config = puzzle.Config;
            currentDesignationNumber = puzzleIndex + 1;
            currentRunLabel = $"Puzzle {currentDesignationNumber}/{PuzzleChallenges.Length}";
            usedAbilitiesThisSignal.Clear();
            UpdateAbilityButtonState();
            ConfigureGrid(config.Rows, config.Columns);

            SetPhase($"Puzzle {currentDesignationNumber}: {puzzle.Title}");
            promptText.text = puzzle.ObservePrompt;
            yield return new WaitForSeconds(0.75f);

            totalSignalsSeen += 1;
            activeChallenge = BuildPuzzleChallenge(puzzle, config.Rows * config.Columns);
            yield return StartCoroutine(ObserveChallenge(config, activeChallenge));

            SetPhase("Solve puzzle");
            promptText.text = activeChallenge.InputPromptText;
            yield return new WaitForSeconds(0.2f);

            BeginInputWindow(activeChallenge, puzzle.HasTimeLimit);
            if (isInputTimeLimited)
            {
                while (Time.time < inputDeadline && isAwaitingInput)
                {
                    yield return null;
                }
            }
            else
            {
                while (isAwaitingInput)
                {
                    yield return null;
                }
            }

            if (isAwaitingInput && isInputTimeLimited)
            {
                inputWasCorrect = false;
                isAwaitingInput = false;
            }

            SetCellsInteractable(false);
            var responseSeconds = Mathf.Max(0f, Time.time - inputStartedAt);
            var pointsEarned = 0;
            var xpEarned = 0;
            if (inputWasCorrect)
            {
                correctSignals += 1;
                combo += 1;
                if (combo > bestCombo)
                {
                    bestCombo = combo;
                }

                pointsEarned = CalculateSignalScore(activeChallenge) + 35;
                xpEarned = CalculateSignalXp(activeChallenge) + CalculateSpeedXpBonus(responseSeconds, currentInputWindowDuration, isInputTimeLimited);
                score += pointsEarned;
                var progressionDelta = MetaProgressionService.AddXp(xpEarned);
                LoadPersistentProgress();
                if (progressionDelta.LeveledUp)
                {
                    promptText.text = $"Level Up! {progressionDelta.PreviousLevel} -> {progressionDelta.NewLevel}";
                }

                solvedCount += 1;
            }
            else
            {
                combo = 0;
                failedAtPuzzle = currentDesignationNumber;
            }

            UpdateAbilityButtonState();
            UpdateScoreText();
            yield return StartCoroutine(ShowRoundResultFlash(inputWasCorrect, pointsEarned, xpEarned, responseSeconds));
            usedAbilitiesThisSignal.Clear();
            UpdateAbilityButtonState();
            yield return new WaitForSeconds(0.22f);

            if (!inputWasCorrect)
            {
                break;
            }
        }

        runCompleted = true;
        SetCellsInteractable(false);
        ShowPuzzleSummary(solvedCount, PuzzleChallenges.Length, failedAtPuzzle);
        WireEndButtons();
    }

    private IEnumerator RunDailyChallengeLoop()
    {
        runCompleted = false;
        score = 0;
        combo = 0;
        bestCombo = 0;
        correctSignals = 0;
        totalSignalsSeen = 0;
        shownTutorialKeys.Clear();
        LoadPersistentProgress();

        var today = System.DateTime.Now;
        var dailySeed = today.Year * 1000 + today.DayOfYear;
        var dailyRandom = new System.Random(dailySeed);
        var dailyConfig = BuildDailyConfig();
        currentDesignationNumber = 1;
        currentRunLabel = $"Daily {today:MM-dd}";
        UpdateScoreText();
        SetCellsInteractable(false);
        ResetCellVisuals();
        ConfigureGrid(dailyConfig.Rows, dailyConfig.Columns);
        UpdateAbilityButtonState();

        yield return StartCoroutine(ShowTutorialDialog(
            "daily_intro",
            "Daily Challenge",
            "One fixed relay profile per day for all operators.",
            "You get a single run. Survive all daily signals to clear it."
        ));

        var completed = true;
        for (var signal = 1; signal <= dailyConfig.SignalCount; signal++)
        {
            totalSignalsSeen += 1;
            activeChallenge = BuildDailyChallenge(dailyConfig, signal, dailyRandom);
            SetPhase($"Daily Challenge - Signal {signal}/{dailyConfig.SignalCount}");
            promptText.text = activeChallenge.PromptText;
            yield return new WaitForSeconds(0.2f);

            yield return StartCoroutine(ObserveChallenge(dailyConfig, activeChallenge));

            SetPhase("Signal collapse");
            promptText.text = activeChallenge.InputPromptText;
            yield return new WaitForSeconds(0.16f);

            BeginInputWindow(activeChallenge, true);
            while (Time.time < inputDeadline && isAwaitingInput)
            {
                yield return null;
            }

            if (isAwaitingInput)
            {
                inputWasCorrect = false;
                isAwaitingInput = false;
            }

            SetCellsInteractable(false);
            var responseSeconds = Mathf.Max(0f, Time.time - inputStartedAt);
            var pointsEarned = 0;
            var xpEarned = 0;
            if (inputWasCorrect)
            {
                correctSignals += 1;
                combo += 1;
                if (combo > bestCombo)
                {
                    bestCombo = combo;
                }

                pointsEarned = CalculateSignalScore(activeChallenge) + 25;
                var baseXp = CalculateSignalXp(activeChallenge) + 4;
                var speedXp = CalculateSpeedXpBonus(responseSeconds, currentInputWindowDuration, true);
                xpEarned = baseXp + speedXp;
                score += pointsEarned;

                var progressionDelta = MetaProgressionService.AddXp(xpEarned);
                LoadPersistentProgress();
                if (progressionDelta.LeveledUp)
                {
                    promptText.text = $"Level Up! {progressionDelta.PreviousLevel} -> {progressionDelta.NewLevel}";
                }
            }
            else
            {
                combo = 0;
                completed = false;
            }

            usedAbilitiesThisSignal.Clear();
            UpdateAbilityButtonState();
            UpdateScoreText();
            yield return StartCoroutine(ShowRoundResultFlash(inputWasCorrect, pointsEarned, xpEarned, responseSeconds));
            yield return new WaitForSeconds(0.2f);

            if (!inputWasCorrect)
            {
                break;
            }
        }

        runCompleted = true;
        SetCellsInteractable(false);
        ShowDailySummary(completed, dailyConfig.SignalCount);
        WireEndButtons();
    }

    private IEnumerator ShowRecruitmentTutorial()
    {
        yield return StartCoroutine(ShowTutorialDialog(
            "recruitment_intro",
            "Welcome to Relay Station Aster",
            "Recruitment Notice: Earth cannot decode raw alien transmissions directly.\nYour station acts as the relay bridge.",
            "You are joining as an Intern Signal Corps Operator.\nDecode unstable signals and relay them before collapse.",
            "Promotion Path: Intern -> Specialist -> Engineer.\nEach designation proves faster decoding under interference."
        ));
    }

    private IEnumerator ShowDesignationTutorial(int designationNumber)
    {
        if (designationNumber == 1)
        {
            yield return StartCoroutine(ShowTutorialDialog(
                "tutorial_core_loop",
                "Core Procedure",
                "Observe highlighted glyphs during transmission.",
                "When signal collapses, reproduce the correct input quickly.",
                "Consistent successful relays build combo and boost rewards."
            ));
        }
        else if (designationNumber == 2)
        {
            yield return StartCoroutine(ShowTutorialDialog(
                "tutorial_sequence_intro",
                "Sequence Protocol",
                "Sequence decoding unlocked.\nSignals now appear in ordered steps.",
                "Replay the exact order.\nExample: 2 -> 4 -> 1"
            ));
        }
        else if (designationNumber == 5)
        {
            yield return StartCoroutine(ShowTutorialDialog(
                "tutorial_anomaly_intro",
                "Anomalous Glyph Detection",
                "Not all prompts are positional now.",
                "Identify the anomalous glyph signature and isolate it."
            ));
        }
        else if (designationNumber == 6)
        {
            yield return StartCoroutine(ShowTutorialDialog(
                "tutorial_mixed_prompts",
                "Mixed Prompt Rotation",
                "Single, Sequence, and Anomaly prompts now rotate.",
                "Read each prompt before tapping. Adapt quickly."
            ));
        }
        else if (designationNumber == 7)
        {
            yield return StartCoroutine(ShowTutorialDialog(
                "tutorial_fake_signals",
                "Interference: Ghost Signals",
                "Fake glyphs may appear after collapse.",
                "Do not trust every highlighted tile."
            ));
        }
        else if (designationNumber == 8)
        {
            yield return StartCoroutine(ShowTutorialDialog(
                "tutorial_drift_intro",
                "Interference: Position Drift",
                "Glyphs may shift slightly during observation.",
                "Track identity, not location."
            ));
        }
        else if (designationNumber == 9)
        {
            yield return StartCoroutine(ShowTutorialDialog(
                "tutorial_multi_select",
                "Multi-Select Decode",
                "Some prompts require selecting multiple valid nodes.",
                "Complete all required nodes without mistakes."
            ));
        }
        else if (designationNumber == 10)
        {
            yield return StartCoroutine(ShowTutorialDialog(
                "tutorial_masking_desync",
                "Interference: Frequency Mask + Desync",
                "Colors can mask true identity.",
                "Flicker timing is desynced.\nStay focused on signal behavior."
            ));
        }
    }

    private IEnumerator ShowTutorialDialog(string tutorialKey, string title, params string[] pages)
    {
        if (shownTutorialKeys.Contains(tutorialKey))
        {
            yield break;
        }

        shownTutorialKeys.Add(tutorialKey);
        SetCellsInteractable(false);
        SetGridVisible(false);
        tutorialSkipRequested = false;

        for (var i = 0; i < pages.Length; i++)
        {
            tutorialNextRequested = false;
            SetPhase(title);
            promptText.text = pages[i] + $"\n\n({i + 1}/{pages.Length})";

            revealEchoButton.onClick.RemoveAllListeners();
            stabilizeSignalButton.onClick.RemoveAllListeners();
            purgeNoiseButton.onClick.RemoveAllListeners();
            freezeDriftButton.onClick.RemoveAllListeners();

            SetAbilityButtonsVisible(true, false, false, true);
            SetButtonLabel(revealEchoButton, i == pages.Length - 1 ? "Start" : "Next");
            SetButtonLabel(freezeDriftButton, "Skip");
            revealEchoButton.interactable = true;
            freezeDriftButton.interactable = true;

            revealEchoButton.onClick.AddListener(() => tutorialNextRequested = true);
            freezeDriftButton.onClick.AddListener(() =>
            {
                tutorialSkipRequested = true;
                tutorialNextRequested = true;
            });

            while (!tutorialNextRequested)
            {
                yield return null;
            }

            if (tutorialSkipRequested)
            {
                break;
            }
        }

        SetGridVisible(true);
        WireUtilityButtons();
    }

    private IEnumerator ShowDesignationResultPanel(
        DesignationConfig config,
        int starsThisRun,
        int bestStars,
        int levelBeforeDesignation,
        int levelAfterDesignation,
        int designationCorrectSignals,
        int designationSignalCount,
        bool isFinalDesignation)
    {
        SetCellsInteractable(false);
        designationResultChoice = DesignationResultChoice.Continue;
        designationResultChoiceMade = false;

        var promotedText = isFinalDesignation
            ? "Final designation complete."
            : bestStars >= 3
                ? "Promotion confirmed: next designation unlocked."
                : "No promotion this designation.";

        SetPhase($"{config.DisplayName} Result");
        promptText.text =
            $"{config.DisplayName}\n" +
            $"Performance: {designationCorrectSignals}/{designationSignalCount} successful relays\n" +
            promotedText;
        scoreText.text = FormatScoreText(score);
        comboText.text = FormatComboText(combo);
        designationText.text = config.DisplayName;

        revealEchoButton.onClick.RemoveAllListeners();
        stabilizeSignalButton.onClick.RemoveAllListeners();
        purgeNoiseButton.onClick.RemoveAllListeners();
        freezeDriftButton.onClick.RemoveAllListeners();

        if (isFinalDesignation)
        {
            SetAbilityButtonsVisible(true, false, false, true);
            SetButtonLabel(revealEchoButton, "Finish");
            SetButtonLabel(freezeDriftButton, "Back To Menu");
            revealEchoButton.interactable = true;
            freezeDriftButton.interactable = true;
            revealEchoButton.onClick.AddListener(() =>
            {
                designationResultChoice = DesignationResultChoice.Continue;
                designationResultChoiceMade = true;
            });
            freezeDriftButton.onClick.AddListener(() =>
            {
                designationResultChoice = DesignationResultChoice.BackToMenu;
                designationResultChoiceMade = true;
            });
        }
        else if (bestStars >= 3)
        {
            SetAbilityButtonsVisible(true, false, false, true);
            SetButtonLabel(revealEchoButton, "Continue");
            SetButtonLabel(freezeDriftButton, "Back To Menu");
            revealEchoButton.interactable = true;
            freezeDriftButton.interactable = true;
            revealEchoButton.onClick.AddListener(() =>
            {
                designationResultChoice = DesignationResultChoice.Continue;
                designationResultChoiceMade = true;
            });
            freezeDriftButton.onClick.AddListener(() =>
            {
                designationResultChoice = DesignationResultChoice.BackToMenu;
                designationResultChoiceMade = true;
            });
        }
        else
        {
            SetAbilityButtonsVisible(true, false, false, true);
            SetButtonLabel(revealEchoButton, "Retry Designation");
            SetButtonLabel(freezeDriftButton, "Back To Menu");
            revealEchoButton.interactable = true;
            freezeDriftButton.interactable = true;
            revealEchoButton.onClick.AddListener(() =>
            {
                designationResultChoice = DesignationResultChoice.Retry;
                designationResultChoiceMade = true;
            });
            freezeDriftButton.onClick.AddListener(() =>
            {
                designationResultChoice = DesignationResultChoice.BackToMenu;
                designationResultChoiceMade = true;
            });
        }

        while (!designationResultChoiceMade)
        {
            yield return null;
        }

        WireUtilityButtons();
    }

    private bool BindSceneUi()
    {
        phaseText = FindTextByName("PhaseText");
        promptText = FindTextByName("PromptText");
        scoreText = FindTextByName("ScoreText");
        comboText = FindTextByName("ComboText");
        designationText = FindTextByName("DesignationText");
        freezeDriftButton = FindButtonByName("PauseButton");
        gridRoot = FindRectByName("GridRoot");
        boardPanelRoot = FindRectByName("BoardPanel");
        if (gridRoot != null)
        {
            gridLayout = gridRoot.GetComponent<GridLayoutGroup>();
            if (boardPanelRoot == null)
            {
                boardPanelRoot = gridRoot.parent as RectTransform;
            }
        }
        EnsureAbilityButtons();
        revealEchoButton = FindButtonByName("RevealEchoButton");
        stabilizeSignalButton = FindButtonByName("StabilizeSignalButton");
        purgeNoiseButton = FindButtonByName("PurgeNoiseButton");

        var allButtons = FindObjectsByType<Button>(FindObjectsSortMode.None);
        for (var i = 0; i < allButtons.Length; i++)
        {
            if (allButtons[i].gameObject.name.StartsWith("Cell_"))
            {
                cellButtons.Add(allButtons[i]);
            }
        }

        cellButtons.Sort((a, b) => ExtractCellNumber(a.name).CompareTo(ExtractCellNumber(b.name)));
        ApplyGlyphSpritesToCells();
        return phaseText != null
            && promptText != null
            && scoreText != null
            && comboText != null
            && designationText != null
            && revealEchoButton != null
            && stabilizeSignalButton != null
            && purgeNoiseButton != null
            && freezeDriftButton != null
            && gridRoot != null
            && cellButtons.Count > 0;
    }

    private void EnsureAbilityButtons()
    {
        var template = FindButtonByName("RevealEchoButton");
        if (template == null)
        {
            template = FindButtonByName("AbilityButton");
            if (template != null)
            {
                template.gameObject.name = "RevealEchoButton";
            }
        }

        if (template == null)
        {
            return;
        }

        SetButtonLabel(template, "Reveal Echo");
        EnsureAbilityButtonFromTemplate(template, "StabilizeSignalButton", "Stabilize Signal");
        EnsureAbilityButtonFromTemplate(template, "PurgeNoiseButton", "Purge Noise");
    }

    private static void EnsureAbilityButtonFromTemplate(Button template, string buttonName, string label)
    {
        var existing = FindButtonByName(buttonName);
        if (existing != null)
        {
            SetButtonLabel(existing, label);
            return;
        }

        var clone = Instantiate(template.gameObject, template.transform.parent);
        clone.name = buttonName;
        var cloneButton = clone.GetComponent<Button>();
        if (cloneButton != null)
        {
            SetButtonLabel(cloneButton, label);
        }
    }

    private bool EnsureCellPoolSize(int requiredCount)
    {
        if (cellButtons.Count == 0)
        {
            return false;
        }

        var template = cellButtons[0];
        var createdCount = cellButtons.Count;
        while (createdCount < requiredCount)
        {
            var clone = Instantiate(template.gameObject, template.transform.parent);
            createdCount += 1;
            clone.name = $"Cell_{createdCount}";
        }

        cellButtons.Clear();
        var buttons = FindObjectsByType<Button>(FindObjectsSortMode.None);
        for (var i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].gameObject.name.StartsWith("Cell_"))
            {
                cellButtons.Add(buttons[i]);
            }
        }

        cellButtons.Sort((a, b) => ExtractCellNumber(a.name).CompareTo(ExtractCellNumber(b.name)));
        for (var i = 0; i < cellButtons.Count; i++)
        {
            SetButtonLabel(cellButtons[i], useGlyphSpritesForCells ? string.Empty : (i + 1).ToString());
        }

        ApplyGlyphSpritesToCells();
        return cellButtons.Count >= requiredCount;
    }

    private void ConfigureGrid(int rows, int columns)
    {
        RefreshCellButtonsFromGridRoot();
        var activeCellCount = rows * columns;
        EnsureCellPoolSize(activeCellCount);
        RefreshCellButtonsFromGridRoot();

        for (var i = 0; i < cellButtons.Count; i++)
        {
            cellButtons[i].gameObject.SetActive(i < activeCellCount);
        }

        if (gridLayout == null)
        {
            return;
        }

        gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gridLayout.constraintCount = columns;

        var width = gridRoot.rect.width > 1f ? gridRoot.rect.width : 560f;
        var height = gridRoot.rect.height > 1f ? gridRoot.rect.height : 560f;
        var horizontalPadding = gridLayout.padding.left + gridLayout.padding.right + gridLayout.spacing.x * (columns - 1);
        var verticalPadding = gridLayout.padding.top + gridLayout.padding.bottom + gridLayout.spacing.y * (rows - 1);
        var sizeX = (width - horizontalPadding) / columns;
        var sizeY = (height - verticalPadding) / rows;
        var cellSize = Mathf.Clamp(Mathf.Min(sizeX, sizeY), 66f, 170f);
        gridLayout.cellSize = new Vector2(cellSize, cellSize);
        LayoutRebuilder.ForceRebuildLayoutImmediate(gridRoot);
        ApplyGlyphSpritesToCells();
    }

    private void ApplyGlyphSpritesToCells()
    {
        if (!useGlyphSpritesForCells || glyphSprites == null || glyphSprites.Count == 0)
        {
            return;
        }

        for (var i = 0; i < cellButtons.Count; i++)
        {
            var button = cellButtons[i];
            if (button == null)
            {
                continue;
            }

            var image = button.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = glyphSprites[i % glyphSprites.Count];
                image.preserveAspect = true;
            }

            SetButtonLabel(button, string.Empty);
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Load Glyph Sprites From Assets/UI/Glyphs.png")]
    private void LoadGlyphSpritesFromAsset()
    {
        var loaded = AssetDatabase.LoadAllAssetsAtPath(GlyphSpriteAssetPath);
        glyphSprites.Clear();
        for (var i = 0; i < loaded.Length; i++)
        {
            if (loaded[i] is Sprite sprite)
            {
                glyphSprites.Add(sprite);
            }
        }

        glyphSprites.Sort((a, b) => CompareGlyphSpriteNames(a.name, b.name));
        EditorUtility.SetDirty(this);
    }

    private static int CompareGlyphSpriteNames(string left, string right)
    {
        var leftNumber = ExtractTrailingNumber(left);
        var rightNumber = ExtractTrailingNumber(right);
        if (leftNumber >= 0 && rightNumber >= 0)
        {
            return leftNumber.CompareTo(rightNumber);
        }

        return string.Compare(left, right, System.StringComparison.Ordinal);
    }

    private static int ExtractTrailingNumber(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return -1;
        }

        var underscore = value.LastIndexOf('_');
        if (underscore < 0 || underscore >= value.Length - 1)
        {
            return -1;
        }

        return int.TryParse(value.Substring(underscore + 1), out var parsed) ? parsed : -1;
    }
#endif

    private PromptChallenge BuildChallenge(DesignationConfig config, int signalNumber)
    {
        var stage = signalNumber <= 3 ? 0 : (signalNumber <= 7 ? 1 : 2);
        var activeCells = Mathf.Min(config.Rows * config.Columns, cellButtons.Count);
        var challenge = new PromptChallenge();

        var promptKind = ResolvePromptKind(config, stage);
        challenge.Kind = promptKind;

        if (promptKind == PromptKind.Sequence)
        {
            var sequenceLength = config.BaseSequenceLength + stage;
            sequenceLength = Mathf.Clamp(sequenceLength, 2, 7);
            challenge.Targets = BuildUniqueIndices(sequenceLength, activeCells);
            challenge.PromptText = $"Observe sequence ({challenge.Targets.Count})";
            challenge.InputPromptText = $"Replay sequence in order ({challenge.Targets.Count})";
            return challenge;
        }

        if (promptKind == PromptKind.MultiSelect)
        {
            var count = Mathf.Clamp(3 + stage, 3, 6);
            challenge.Targets = BuildUniqueIndices(count, activeCells);
            challenge.TargetSet = new HashSet<int>(challenge.Targets);
            challenge.PromptText = $"Observe {count} linked signals";
            challenge.InputPromptText = $"Select all {count} linked signals";
            return challenge;
        }

        if (promptKind == PromptKind.Anomaly)
        {
            challenge.Targets = BuildUniqueIndices(1, activeCells);
            challenge.PromptText = "Observe and locate anomalous glyph";
            challenge.InputPromptText = "Tap the anomalous glyph";
            return challenge;
        }

        challenge.Targets = BuildUniqueIndices(1, activeCells);
        challenge.PromptText = "Observe primary signal node";
        challenge.InputPromptText = "Tap primary signal node";
        return challenge;
    }

    private PromptKind ResolvePromptKind(DesignationConfig config, int stage)
    {
        if (config.DesignationNumber == 2)
        {
            return PromptKind.Sequence;
        }

        var available = new List<PromptKind>();
        if (config.AllowSingle)
        {
            available.Add(PromptKind.Single);
        }

        if (config.AllowSequence)
        {
            available.Add(PromptKind.Sequence);
        }

        if (config.AllowAnomaly)
        {
            available.Add(PromptKind.Anomaly);
        }

        if (config.AllowMultiSelect)
        {
            available.Add(PromptKind.MultiSelect);
        }

        if (available.Count == 0)
        {
            return PromptKind.Single;
        }

        if (!config.MixedPrompts)
        {
            return available[0];
        }

        if (stage == 0)
        {
            return available.Contains(PromptKind.Single) ? PromptKind.Single : available[0];
        }

        if (stage == 1)
        {
            return available.Contains(PromptKind.Sequence) ? PromptKind.Sequence : available[Random.Range(0, available.Count)];
        }

        return available[Random.Range(0, available.Count)];
    }

    private static DesignationConfig BuildSurvivalConfig(int wave)
    {
        wave = Mathf.Max(1, wave);
        var rows = Mathf.Clamp(2 + (wave - 1) / 4, 2, 6);
        var columns = Mathf.Clamp(2 + (wave - 1) / 3, 2, 6);
        var revealSeconds = Mathf.Clamp(2.35f - (wave - 1) * 0.08f, 0.7f, 2.35f);
        var signalCount = 5 + Mathf.Clamp(wave / 3, 0, 3);
        var allowSequence = wave >= 2;
        var allowAnomaly = wave >= 4;
        var allowMultiSelect = wave >= 6;
        var mixedPrompts = wave >= 5;
        var enableFakeTiles = wave >= 3;
        var enableDrift = wave >= 5;
        var enableColorMask = wave >= 7;
        var enableFlicker = wave >= 9;
        var baseSequenceLength = Mathf.Clamp(2 + wave / 5, 2, 4);

        return new DesignationConfig(
            wave,
            $"Survival Wave {wave}",
            rows,
            columns,
            signalCount,
            revealSeconds,
            allowSequence,
            allowAnomaly,
            allowMultiSelect,
            mixedPrompts,
            enableFakeTiles,
            enableDrift,
            enableColorMask,
            enableFlicker,
            baseSequenceLength
        );
    }

    private static DesignationConfig BuildDailyConfig()
    {
        return new DesignationConfig(
            1,
            "Daily Challenge",
            4,
            4,
            7,
            1.45f,
            true,
            true,
            true,
            true,
            true,
            true,
            false,
            true,
            3
        );
    }

    private static PromptChallenge BuildDailyChallenge(DesignationConfig config, int signalNumber, System.Random random)
    {
        var challenge = new PromptChallenge();
        var activeCells = config.Rows * config.Columns;
        var rotation = signalNumber % 4;
        if (rotation == 0)
        {
            challenge.Kind = PromptKind.MultiSelect;
            challenge.Targets = BuildUniqueIndicesDeterministic(3, activeCells, random);
            challenge.TargetSet = new HashSet<int>(challenge.Targets);
            challenge.PromptText = "Daily profile: track linked nodes";
            challenge.InputPromptText = "Select all linked nodes";
            return challenge;
        }

        if (rotation == 1)
        {
            challenge.Kind = PromptKind.Sequence;
            challenge.Targets = BuildUniqueIndicesDeterministic(3, activeCells, random);
            challenge.PromptText = "Daily profile: observe ordered relay";
            challenge.InputPromptText = "Replay sequence in order";
            return challenge;
        }

        if (rotation == 2)
        {
            challenge.Kind = PromptKind.Anomaly;
            challenge.Targets = BuildUniqueIndicesDeterministic(1, activeCells, random);
            challenge.PromptText = "Daily profile: isolate anomalous glyph";
            challenge.InputPromptText = "Tap the anomalous glyph";
            return challenge;
        }

        challenge.Kind = PromptKind.Single;
        challenge.Targets = BuildUniqueIndicesDeterministic(1, activeCells, random);
        challenge.PromptText = "Daily profile: lock the primary node";
        challenge.InputPromptText = "Tap primary signal node";
        return challenge;
    }

    private static List<int> BuildUniqueIndicesDeterministic(int count, int maxExclusive, System.Random random)
    {
        maxExclusive = Mathf.Max(0, maxExclusive);
        count = Mathf.Clamp(count, 0, maxExclusive);
        var result = new List<int>(count);
        while (result.Count < count)
        {
            var candidate = random.Next(0, maxExclusive);
            if (!result.Contains(candidate))
            {
                result.Add(candidate);
            }
        }

        return result;
    }

    private static PromptChallenge BuildPuzzleChallenge(PuzzleDefinition puzzle, int activeCellCount)
    {
        var challenge = new PromptChallenge
        {
            Kind = puzzle.Kind,
            PromptText = puzzle.ObservePrompt,
            InputPromptText = puzzle.InputPrompt
        };

        for (var i = 0; i < puzzle.Targets.Length; i++)
        {
            var index = puzzle.Targets[i];
            if (index >= 0 && index < activeCellCount && !challenge.Targets.Contains(index))
            {
                challenge.Targets.Add(index);
            }
        }

        if (challenge.Targets.Count == 0)
        {
            challenge.Targets.Add(0);
        }

        if (challenge.Kind == PromptKind.MultiSelect)
        {
            challenge.TargetSet = new HashSet<int>(challenge.Targets);
        }

        return challenge;
    }

    private IEnumerator ObserveChallenge(DesignationConfig config, PromptChallenge challenge)
    {
        ResetCellVisuals();
        fakeTiles.Clear();
        var activeCellCount = Mathf.Min(config.Rows * config.Columns, cellButtons.Count);

        var freezeDriftForThisSignal = freezeDriftNextSignal;
        freezeDriftNextSignal = false;

        if (config.EnableColorMask)
        {
            ApplyColorMask(activeCellCount);
        }

        if (config.EnableDrift && !freezeDriftForThisSignal && challenge.Kind != PromptKind.Anomaly)
        {
            ApplyDrift(activeCellCount, 4f + config.DesignationNumber);
        }

        if (config.EnableFakeTiles && challenge.Kind != PromptKind.Anomaly)
        {
            BuildFakeTiles(activeCellCount, config.FakeTileCount, challenge.Targets);
            HighlightTiles(fakeTiles, fakeSignalColor);
        }

        if (challenge.Kind == PromptKind.Sequence)
        {
            yield return StartCoroutine(RevealSequenceOrdered(config, challenge));
        }
        else if (challenge.Kind == PromptKind.Anomaly)
        {
            HighlightTiles(challenge.Targets, anomalyColor);
            yield return new WaitForSeconds(config.RevealSeconds);
        }
        else
        {
            HighlightTiles(challenge.Targets, activeSignalColor);

            if (config.EnableFlicker)
            {
                yield return StartCoroutine(FlickerWithDesync(config.RevealSeconds, challenge.Targets));
            }
            else
            {
                yield return new WaitForSeconds(config.RevealSeconds);
            }
        }

        ResetCellVisuals();
        ResetDrift();
    }

    private IEnumerator RevealSequenceOrdered(DesignationConfig config, PromptChallenge challenge)
    {
        var stepDuration = Mathf.Clamp(config.RevealSeconds / Mathf.Max(1, challenge.Targets.Count), 0.2f, 0.7f);
        for (var i = 0; i < challenge.Targets.Count; i++)
        {
            ResetTargetTiles(challenge.Targets);
            var targetIndex = challenge.Targets[i];
            if (!IsValidCellIndex(targetIndex))
            {
                continue;
            }

            var image = cellButtons[targetIndex].GetComponent<Image>();
            if (image == null)
            {
                continue;
            }

            if (config.EnableFlicker)
            {
                var end = Time.time + stepDuration;
                while (Time.time < end)
                {
                    image.color = Random.value > 0.3f ? activeSignalColor : idleColor;
                    yield return new WaitForSeconds(0.05f);
                }

                image.color = activeSignalColor;
                yield return new WaitForSeconds(0.03f);
            }
            else
            {
                image.color = activeSignalColor;
                yield return new WaitForSeconds(stepDuration);
            }
        }
    }

    private IEnumerator FlickerWithDesync(float duration, IReadOnlyList<int> targets)
    {
        var endTime = Time.time + duration;
        while (Time.time < endTime)
        {
            for (var i = 0; i < targets.Count; i++)
            {
                var index = targets[i];
                if (!IsValidCellIndex(index))
                {
                    continue;
                }

                var image = cellButtons[index].GetComponent<Image>();
                if (image == null)
                {
                    continue;
                }

                image.color = Random.value > 0.35f ? activeSignalColor : idleColor;
            }

            yield return new WaitForSeconds(0.07f + Random.Range(0f, 0.05f));
        }
    }

    private void BeginInputWindow(PromptChallenge challenge, bool hasTimeLimit)
    {
        inputWasCorrect = false;
        isAwaitingInput = true;
        inputSequence.Clear();
        tappedSet.Clear();
        activeChallenge = challenge;
        isInputTimeLimited = hasTimeLimit;
        SetCellsInteractable(true);

        var expectedTaps = Mathf.Max(1, challenge.Targets.Count);
        currentInputWindowDuration = 2.7f + expectedTaps * 0.9f;
        inputStartedAt = Time.time;
        inputDeadline = hasTimeLimit
            ? Time.time + currentInputWindowDuration
            : float.PositiveInfinity;
    }

    private void HandleCellTapped(int tappedIndex)
    {
        if (!isAwaitingInput)
        {
            return;
        }

        if (!IsValidCellIndex(tappedIndex))
        {
            inputWasCorrect = false;
            isAwaitingInput = false;
            return;
        }

        if (activeChallenge.Kind == PromptKind.MultiSelect)
        {
            HandleMultiSelectTap(tappedIndex);
            return;
        }

        if (activeChallenge.Kind == PromptKind.Sequence)
        {
            HandleSequenceTap(tappedIndex);
            return;
        }

        var expected = activeChallenge.Targets[0];
        inputWasCorrect = tappedIndex == expected;
        isAwaitingInput = false;
        HighlightTapFeedback(tappedIndex, inputWasCorrect ? TapFeedbackState.CorrectCompleted : TapFeedbackState.Incorrect);
    }

    private void HandleSequenceTap(int tappedIndex)
    {
        inputSequence.Add(tappedIndex);
        var sequencePos = inputSequence.Count - 1;
        if (sequencePos >= activeChallenge.Targets.Count)
        {
            inputWasCorrect = false;
            isAwaitingInput = false;
            HighlightTapFeedback(tappedIndex, TapFeedbackState.Incorrect);
            return;
        }

        var expected = activeChallenge.Targets[sequencePos];
        if (tappedIndex != expected)
        {
            inputWasCorrect = false;
            isAwaitingInput = false;
            HighlightTapFeedback(tappedIndex, TapFeedbackState.Incorrect);
            return;
        }

        if (inputSequence.Count == activeChallenge.Targets.Count)
        {
            inputWasCorrect = true;
            isAwaitingInput = false;
            HighlightTapFeedback(tappedIndex, TapFeedbackState.CorrectCompleted);
            return;
        }

        HighlightTapFeedback(tappedIndex, TapFeedbackState.CorrectProgress);
        promptText.text = $"Good. Step {inputSequence.Count + 1}/{activeChallenge.Targets.Count}";
    }

    private void HandleMultiSelectTap(int tappedIndex)
    {
        if (tappedSet.Contains(tappedIndex))
        {
            return;
        }

        if (!activeChallenge.TargetSet.Contains(tappedIndex))
        {
            inputWasCorrect = false;
            isAwaitingInput = false;
            HighlightTapFeedback(tappedIndex, TapFeedbackState.Incorrect);
            return;
        }

        tappedSet.Add(tappedIndex);
        HighlightTapFeedback(tappedIndex, TapFeedbackState.CorrectProgress);
        if (tappedSet.Count == activeChallenge.TargetSet.Count)
        {
            inputWasCorrect = true;
            isAwaitingInput = false;
            var finalIndex = tappedIndex;
            HighlightTapFeedback(finalIndex, TapFeedbackState.CorrectCompleted);
        }
    }

    private void HighlightTapFeedback(int tappedIndex, TapFeedbackState state)
    {
        if (!IsValidCellIndex(tappedIndex))
        {
            return;
        }

        var cellImage = cellButtons[tappedIndex].GetComponent<Image>();
        if (cellImage == null)
        {
            return;
        }

        switch (state)
        {
            case TapFeedbackState.CorrectProgress:
                cellImage.color = new Color(0.2f, 0.66f, 0.88f, 1f);
                break;
            case TapFeedbackState.CorrectCompleted:
                cellImage.color = new Color(0.2f, 0.75f, 0.35f, 1f);
                break;
            default:
                cellImage.color = new Color(0.82f, 0.28f, 0.26f, 1f);
                break;
        }
    }

    private void WireCellButtons()
    {
        cellHandlers.Clear();
        for (var i = 0; i < cellButtons.Count; i++)
        {
            var capture = i;
            UnityAction handler = () => HandleCellTapped(capture);
            cellButtons[i].onClick.RemoveListener(handler);
            cellButtons[i].onClick.AddListener(handler);
            cellHandlers.Add(handler);
        }
    }

    private void WireUtilityButtons()
    {
        revealEchoButton.onClick.RemoveAllListeners();
        stabilizeSignalButton.onClick.RemoveAllListeners();
        purgeNoiseButton.onClick.RemoveAllListeners();
        freezeDriftButton.onClick.RemoveAllListeners();

        revealEchoButton.onClick.AddListener(() => HandleAbilityPressed(AbilityType.RevealEcho));
        stabilizeSignalButton.onClick.AddListener(() => HandleAbilityPressed(AbilityType.StabilizeSignal));
        purgeNoiseButton.onClick.AddListener(() => HandleAbilityPressed(AbilityType.PurgeNoise));
        freezeDriftButton.onClick.AddListener(() => HandleAbilityPressed(AbilityType.FreezeDrift));

        SetButtonLabel(revealEchoButton, "Reveal Echo");
        SetButtonLabel(stabilizeSignalButton, "Stabilize Signal");
        SetButtonLabel(purgeNoiseButton, "Purge Noise");
        SetButtonLabel(freezeDriftButton, "Freeze Drift");
        UpdateAbilityButtonState();
    }

    private void HandleAbilityPressed(AbilityType selectedAbility)
    {
        if (runCompleted)
        {
            SceneManager.LoadScene(GameSceneName);
            return;
        }

        if (!IsAbilityUnlocked(selectedAbility))
        {
            promptText.text = $"{FormatAbilityName(GetAbilityId(selectedAbility))} is locked";
            return;
        }

        if (usedAbilitiesThisSignal.Contains(selectedAbility))
        {
            promptText.text = $"{FormatAbilityName(GetAbilityId(selectedAbility))} already used this round";
            return;
        }

        switch (selectedAbility)
        {
            case AbilityType.RevealEcho:
                if (!isAwaitingInput || activeChallenge == null || activeChallenge.Targets.Count == 0)
                {
                    promptText.text = "Reveal Echo works during input";
                    return;
                }

                usedAbilitiesThisSignal.Add(selectedAbility);
                StartCoroutine(FlashNextRequiredTarget());
                break;
            case AbilityType.StabilizeSignal:
                usedAbilitiesThisSignal.Add(selectedAbility);
                inputDeadline += 1.6f;
                promptText.text = "Signal stabilized: +1.6s input window";
                break;
            case AbilityType.PurgeNoise:
                if (fakeTiles.Count == 0)
                {
                    promptText.text = "No noise to purge right now";
                    return;
                }

                usedAbilitiesThisSignal.Add(selectedAbility);
                for (var i = 0; i < fakeTiles.Count; i++)
                {
                    var image = cellButtons[fakeTiles[i]].GetComponent<Image>();
                    if (image != null)
                    {
                        image.color = idleColor;
                    }
                }

                fakeTiles.Clear();
                promptText.text = "Noise purged";
                break;
            case AbilityType.FreezeDrift:
                usedAbilitiesThisSignal.Add(selectedAbility);
                freezeDriftNextSignal = true;
                promptText.text = "Freeze Drift armed for next signal";
                break;
        }

        UpdateAbilityButtonState();
    }

    private IEnumerator FlashNextRequiredTarget()
    {
        var index = 0;
        if (activeChallenge.Kind == PromptKind.Sequence)
        {
            index = Mathf.Clamp(inputSequence.Count, 0, activeChallenge.Targets.Count - 1);
        }

        var target = activeChallenge.Targets[index];
        if (!IsValidCellIndex(target))
        {
            yield break;
        }

        var image = cellButtons[target].GetComponent<Image>();
        if (image == null)
        {
            yield break;
        }

        var original = image.color;
        image.color = new Color(0.93f, 0.92f, 0.4f, 1f);
        yield return new WaitForSeconds(0.28f);
        image.color = original;
        promptText.text = "Reveal Echo used";
    }

    private void LoadPersistentProgress()
    {
        var progress = MetaProgressionService.GetProgress();
        playerLevel = progress.Level;
        playerXp = progress.Xp;
        nextLevelXp = progress.NextLevelXp;

        unlockedAbilities.Clear();
        foreach (var abilityId in progress.UnlockedAbilities)
        {
            unlockedAbilities.Add(abilityId);
        }

        UpdateAbilityButtonState();
    }

    private void UpdateAbilityButtonState()
    {
        var revealUnlocked = IsAbilityUnlocked(AbilityType.RevealEcho);
        var stabilizeUnlocked = IsAbilityUnlocked(AbilityType.StabilizeSignal);
        var purgeUnlocked = IsAbilityUnlocked(AbilityType.PurgeNoise);
        var freezeUnlocked = IsAbilityUnlocked(AbilityType.FreezeDrift);

        SetAbilityButtonsVisible(revealUnlocked, stabilizeUnlocked, purgeUnlocked, freezeUnlocked);

        var revealEnabled = revealUnlocked && !usedAbilitiesThisSignal.Contains(AbilityType.RevealEcho);
        var stabilizeEnabled = stabilizeUnlocked && !usedAbilitiesThisSignal.Contains(AbilityType.StabilizeSignal);
        var purgeEnabled = purgeUnlocked && !usedAbilitiesThisSignal.Contains(AbilityType.PurgeNoise);
        var freezeEnabled = freezeUnlocked && !usedAbilitiesThisSignal.Contains(AbilityType.FreezeDrift);

        ApplyButtonEnabledState(revealEchoButton, revealEnabled);
        ApplyButtonEnabledState(stabilizeSignalButton, stabilizeEnabled);
        ApplyButtonEnabledState(purgeNoiseButton, purgeEnabled);
        ApplyButtonEnabledState(freezeDriftButton, freezeEnabled);
    }

    private static void ApplyButtonEnabledState(Button button, bool isEnabled)
    {
        if (button == null)
        {
            return;
        }

        button.interactable = isEnabled;

        var buttonImage = button.GetComponent<Image>();
        if (buttonImage != null)
        {
            var color = buttonImage.color;
            color.a = isEnabled ? 1f : 0.45f;
            buttonImage.color = color;
        }

        var labels = button.GetComponentsInChildren<TMP_Text>(true);
        for (var i = 0; i < labels.Length; i++)
        {
            var labelColor = labels[i].color;
            labelColor.a = isEnabled ? 1f : 0.45f;
            labels[i].color = labelColor;
        }
    }

    private int CalculateSignalScore(PromptChallenge challenge)
    {
        var complexity = 1;
        if (challenge.Kind == PromptKind.Sequence)
        {
            complexity += challenge.Targets.Count;
        }
        else if (challenge.Kind == PromptKind.MultiSelect)
        {
            complexity += challenge.TargetSet.Count;
        }
        else if (challenge.Kind == PromptKind.Anomaly)
        {
            complexity += 2;
        }

        return 55 + complexity * 22 + combo * 9;
    }

    private int CalculateSignalXp(PromptChallenge challenge)
    {
        var complexity = 1;
        if (challenge.Kind == PromptKind.Sequence)
        {
            complexity += challenge.Targets.Count;
        }
        else if (challenge.Kind == PromptKind.MultiSelect)
        {
            complexity += challenge.TargetSet.Count;
        }
        else if (challenge.Kind == PromptKind.Anomaly)
        {
            complexity += 2;
        }

        return 12 + complexity * 3;
    }

    private IEnumerator ShowRoundResultFlash(bool success, int pointsEarned, int xpEarned, float responseSeconds)
    {
        promptText.color = success
            ? new Color(0.36f, 0.95f, 0.55f, 1f)
            : new Color(1f, 0.42f, 0.42f, 1f);

        promptText.text = success
            ? $"+{pointsEarned} score  |  +{xpEarned} XP  |  {responseSeconds:0.00}s"
            : "Signal lost";

        yield return new WaitForSeconds(0.4f);
        promptText.color = promptDefaultColor;
    }

    private static int CalculateSpeedXpBonus(float responseSeconds, float inputWindowDuration, bool isTimeLimited)
    {
        if (!isTimeLimited || inputWindowDuration <= 0f)
        {
            if (responseSeconds <= 0.9f)
            {
                return 8;
            }

            if (responseSeconds <= 1.6f)
            {
                return 4;
            }

            return 0;
        }

        var ratio = responseSeconds / inputWindowDuration;
        if (ratio <= 0.35f)
        {
            return 12;
        }

        if (ratio <= 0.6f)
        {
            return 6;
        }

        if (ratio <= 0.85f)
        {
            return 2;
        }

        return 0;
    }

    private static int GetMaxSpeedXpBonus(bool isTimeLimited)
    {
        return isTimeLimited ? 12 : 8;
    }

    private static int CalculateStars(
        int earnedXp,
        int availableXp,
        int correctSignalsInDesignation,
        int totalSignalsInDesignation,
        int designationNumber)
    {
        if (totalSignalsInDesignation > 0 && correctSignalsInDesignation >= totalSignalsInDesignation)
        {
            return 3;
        }

        if (availableXp <= 0)
        {
            return 0;
        }

        var ratio = earnedXp / (float)availableXp;
        if (ratio >= 0.9f)
        {
            return 3;
        }

        if (ratio >= 0.65f)
        {
            return 2;
        }

        if (ratio >= 0.35f)
        {
            return 1;
        }

        return 0;
    }

    private static string BuildStars(int stars)
    {
        var safeStars = Mathf.Clamp(stars, 0, 3);
        return $"{safeStars}/3";
    }

    private void SetCellsInteractable(bool isInteractable)
    {
        for (var i = 0; i < cellButtons.Count; i++)
        {
            if (cellButtons[i].gameObject.activeInHierarchy)
            {
                cellButtons[i].interactable = isInteractable;
            }
        }
    }

    private void ResetCellVisuals()
    {
        for (var i = 0; i < cellButtons.Count; i++)
        {
            var image = cellButtons[i].GetComponent<Image>();
            if (image != null)
            {
                image.color = idleColor;
            }
        }
    }

    private void ApplyColorMask(int activeCellCount)
    {
        var safeCount = Mathf.Min(activeCellCount, cellButtons.Count);
        for (var i = 0; i < safeCount; i++)
        {
            var image = cellButtons[i].GetComponent<Image>();
            if (image == null)
            {
                continue;
            }

            image.color = new Color(Random.Range(0.06f, 0.24f), Random.Range(0.08f, 0.3f), Random.Range(0.15f, 0.36f), 0.96f);
        }
    }

    private void ApplyDrift(int activeCellCount, float maxOffset)
    {
        driftOriginalPositions.Clear();
        var safeCount = Mathf.Min(activeCellCount, cellButtons.Count);
        for (var i = 0; i < safeCount; i++)
        {
            var rect = cellButtons[i].transform as RectTransform;
            if (rect == null)
            {
                continue;
            }

            driftOriginalPositions[rect] = rect.anchoredPosition;
            rect.anchoredPosition += new Vector2(Random.Range(-maxOffset, maxOffset), Random.Range(-maxOffset, maxOffset));
        }
    }

    private void ResetDrift()
    {
        foreach (var pair in driftOriginalPositions)
        {
            pair.Key.anchoredPosition = pair.Value;
        }

        driftOriginalPositions.Clear();
    }

    private void BuildFakeTiles(int activeCellCount, int fakeCount, IReadOnlyList<int> protectedTargets)
    {
        fakeTiles.Clear();
        var safeCellCount = Mathf.Min(activeCellCount, cellButtons.Count);
        if (safeCellCount <= 0)
        {
            return;
        }

        var protectedSet = new HashSet<int>(protectedTargets);
        while (fakeTiles.Count < fakeCount && fakeTiles.Count < safeCellCount)
        {
            var candidate = Random.Range(0, safeCellCount);
            if (protectedSet.Contains(candidate) || fakeTiles.Contains(candidate))
            {
                continue;
            }

            fakeTiles.Add(candidate);
        }
    }

    private void HighlightTiles(IReadOnlyList<int> indices, Color color)
    {
        for (var i = 0; i < indices.Count; i++)
        {
            var index = indices[i];
            if (!IsValidCellIndex(index))
            {
                continue;
            }

            var image = cellButtons[index].GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
        }
    }

    private void ResetTargetTiles(IReadOnlyList<int> indices)
    {
        for (var i = 0; i < indices.Count; i++)
        {
            var index = indices[i];
            if (!IsValidCellIndex(index))
            {
                continue;
            }

            var image = cellButtons[index].GetComponent<Image>();
            if (image != null)
            {
                image.color = idleColor;
            }
        }
    }

    private static List<int> BuildUniqueIndices(int count, int maxExclusive)
    {
        maxExclusive = Mathf.Max(0, maxExclusive);
        count = Mathf.Clamp(count, 0, maxExclusive);
        var result = new List<int>(count);
        while (result.Count < count)
        {
            var candidate = Random.Range(0, maxExclusive);
            if (!result.Contains(candidate))
            {
                result.Add(candidate);
            }
        }

        return result;
    }

    private bool IsValidCellIndex(int index)
    {
        return index >= 0 && index < cellButtons.Count && cellButtons[index] != null;
    }

    private void ShowRunSummary()
    {
        var accuracy = totalSignalsSeen == 0 ? 0f : (correctSignals / (float)totalSignalsSeen) * 100f;
        SetPhase("Story mode complete");
        promptText.color = promptDefaultColor;
        promptText.text =
            $"Designation chain complete\n" +
            $"Correct: {correctSignals}/{totalSignalsSeen}\n" +
            $"Accuracy: {accuracy:0}%";
        scoreText.text = FormatScoreText(score);
        comboText.text = FormatComboText(bestCombo);
        designationText.text = $"Level {playerLevel}";
    }

    private void ShowSurvivalSummary(int waveReached, int totalSignals)
    {
        var accuracy = totalSignals == 0 ? 0f : (correctSignals / (float)totalSignals) * 100f;
        SetPhase("Survival run ended");
        promptText.color = promptDefaultColor;
        promptText.text =
            $"Wave reached: {waveReached}\n" +
            $"Correct: {correctSignals}/{totalSignals}\n" +
            $"Accuracy: {accuracy:0}%";
        scoreText.text = FormatScoreText(score);
        comboText.text = FormatComboText(bestCombo);
        designationText.text = $"Wave {waveReached}";
    }

    private void ShowPuzzleSummary(int solvedCount, int totalPuzzles, int failedAtPuzzle)
    {
        var accuracy = totalPuzzles == 0 ? 0f : (solvedCount / (float)totalPuzzles) * 100f;
        SetPhase(solvedCount >= totalPuzzles ? "Puzzle mode complete" : "Puzzle mode failed");
        promptText.color = promptDefaultColor;
        if (solvedCount >= totalPuzzles)
        {
            promptText.text =
                "All puzzle locks cleared\n" +
                $"Solved: {solvedCount}/{totalPuzzles}\n" +
                $"Accuracy: {accuracy:0}%";
        }
        else
        {
            promptText.text =
                $"Relay lock failed at Puzzle {failedAtPuzzle}\n" +
                $"Solved: {solvedCount}/{totalPuzzles}\n" +
                $"Accuracy: {accuracy:0}%";
        }

        scoreText.text = FormatScoreText(score);
        comboText.text = FormatComboText(bestCombo);
        designationText.text = failedAtPuzzle > 0 ? $"Puzzle {failedAtPuzzle}" : "Puzzle Complete";
    }

    private void ShowDailySummary(bool completed, int totalSignals)
    {
        var accuracy = totalSignals == 0 ? 0f : (correctSignals / (float)totalSignals) * 100f;
        SetPhase(completed ? "Daily challenge cleared" : "Daily challenge failed");
        promptText.color = promptDefaultColor;
        promptText.text =
            (completed
                ? "Daily relay cleared\n"
                : "Daily relay lost\n") +
            $"Correct: {correctSignals}/{totalSignals}\n" +
            $"Accuracy: {accuracy:0}%";
        scoreText.text = FormatScoreText(score);
        comboText.text = FormatComboText(bestCombo);
        designationText.text = completed ? "Daily Clear" : "Daily Failed";
    }

    private void WireEndButtons()
    {
        revealEchoButton.onClick.RemoveAllListeners();
        stabilizeSignalButton.onClick.RemoveAllListeners();
        purgeNoiseButton.onClick.RemoveAllListeners();
        freezeDriftButton.onClick.RemoveAllListeners();
        SetAbilityButtonsVisible(true, false, false, true);

        SetButtonLabel(revealEchoButton, "Replay");
        revealEchoButton.onClick.AddListener(() => SceneManager.LoadScene(GameSceneName));
        SetButtonLabel(stabilizeSignalButton, "Stabilize Signal");
        SetButtonLabel(purgeNoiseButton, "Purge Noise");
        SetButtonLabel(freezeDriftButton, "Back To Menu");
        ApplyButtonEnabledState(revealEchoButton, true);
        ApplyButtonEnabledState(stabilizeSignalButton, false);
        ApplyButtonEnabledState(purgeNoiseButton, false);
        ApplyButtonEnabledState(freezeDriftButton, true);
        freezeDriftButton.onClick.AddListener(() => SceneManager.LoadScene("1_MenuScene"));

    }

    private void SetAbilityButtonsVisible(bool revealVisible, bool stabilizeVisible, bool purgeVisible, bool freezeVisible)
    {
        revealEchoButton.gameObject.SetActive(revealVisible);
        stabilizeSignalButton.gameObject.SetActive(stabilizeVisible);
        purgeNoiseButton.gameObject.SetActive(purgeVisible);
        freezeDriftButton.gameObject.SetActive(freezeVisible);
    }

    private void SetGridVisible(bool isVisible)
    {
        if (boardPanelRoot != null)
        {
            boardPanelRoot.gameObject.SetActive(isVisible);
            return;
        }

        if (gridRoot != null)
        {
            gridRoot.gameObject.SetActive(isVisible);
        }
    }

    private void SetPhase(string value)
    {
        phaseText.text = value;
    }

    private void UpdateScoreText()
    {
        scoreText.text = FormatScoreText(score);
        comboText.text = FormatComboText(combo);
        designationText.text = currentRunLabel;
    }

    private static string FormatScoreText(int value)
    {
        return $"Score:\n{value}";
    }

    private static string FormatComboText(int value)
    {
        return $"Combo:\n{value}x";
    }

    private static TMP_Text FindTextByName(string objectName)
    {
        var texts = FindObjectsByType<TMP_Text>(FindObjectsSortMode.None);
        for (var i = 0; i < texts.Length; i++)
        {
            if (texts[i].gameObject.name == objectName)
            {
                return texts[i];
            }
        }

        return null;
    }

    private static RectTransform FindRectByName(string objectName)
    {
        var transforms = FindObjectsByType<RectTransform>(FindObjectsSortMode.None);
        for (var i = 0; i < transforms.Length; i++)
        {
            if (transforms[i].gameObject.name == objectName)
            {
                return transforms[i];
            }
        }

        return null;
    }

    private static Button FindButtonByName(string objectName)
    {
        var buttons = FindObjectsByType<Button>(FindObjectsSortMode.None);
        for (var i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].gameObject.name == objectName)
            {
                return buttons[i];
            }
        }

        return null;
    }

    private void RefreshCellButtonsFromGridRoot()
    {
        if (gridRoot == null)
        {
            return;
        }

        cellButtons.Clear();
        var buttons = gridRoot.GetComponentsInChildren<Button>(true);
        for (var i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].gameObject.name.StartsWith("Cell_"))
            {
                cellButtons.Add(buttons[i]);
            }
        }

        cellButtons.Sort((a, b) => ExtractCellNumber(a.name).CompareTo(ExtractCellNumber(b.name)));
    }

    private static int ExtractCellNumber(string buttonName)
    {
        var parts = buttonName.Split('_');
        if (parts.Length < 2)
        {
            return int.MaxValue;
        }

        return int.TryParse(parts[1], out var number) ? number : int.MaxValue;
    }

    private static void SetButtonLabel(Button button, string label)
    {
        var labelText = button.GetComponentInChildren<TMP_Text>(true);
        if (labelText != null)
        {
            labelText.text = label;
        }
    }

    private bool IsAbilityUnlocked(AbilityType abilityType)
    {
        return unlockedAbilities.Contains(GetAbilityId(abilityType));
    }

    private static string GetAbilityId(AbilityType abilityType)
    {
        switch (abilityType)
        {
            case AbilityType.RevealEcho:
                return "RevealEcho";
            case AbilityType.StabilizeSignal:
                return "StabilizeSignal";
            case AbilityType.PurgeNoise:
                return "PurgeNoise";
            case AbilityType.FreezeDrift:
                return "FreezeDrift";
            default:
                return string.Empty;
        }
    }

    private static string FormatAbilityName(string abilityId)
    {
        switch (abilityId)
        {
            case "RevealEcho":
                return "Reveal Echo";
            case "StabilizeSignal":
                return "Stabilize Signal";
            case "PurgeNoise":
                return "Purge Noise";
            case "FreezeDrift":
                return "Freeze Drift";
            default:
                return "Signal Utility";
        }
    }

    private enum PromptKind
    {
        Single = 0,
        Sequence = 1,
        Anomaly = 2,
        MultiSelect = 3
    }

    private enum TapFeedbackState
    {
        CorrectProgress = 0,
        CorrectCompleted = 1,
        Incorrect = 2
    }

    private enum AbilityType
    {
        None = 0,
        RevealEcho = 1,
        StabilizeSignal = 2,
        PurgeNoise = 3,
        FreezeDrift = 4
    }

    private enum DesignationResultChoice
    {
        Continue = 0,
        Retry = 1,
        BackToMenu = 2
    }

    private class PromptChallenge
    {
        public PromptKind Kind;
        public List<int> Targets = new List<int>();
        public HashSet<int> TargetSet = new HashSet<int>();
        public string PromptText = string.Empty;
        public string InputPromptText = string.Empty;
    }

    private class PuzzleDefinition
    {
        public readonly string Title;
        public readonly DesignationConfig Config;
        public readonly PromptKind Kind;
        public readonly string ObservePrompt;
        public readonly string InputPrompt;
        public readonly bool HasTimeLimit;
        public readonly int[] Targets;

        public PuzzleDefinition(
            string title,
            DesignationConfig config,
            PromptKind kind,
            string observePrompt,
            string inputPrompt,
            bool hasTimeLimit,
            params int[] targets)
        {
            Title = title;
            Config = config;
            Kind = kind;
            ObservePrompt = observePrompt;
            InputPrompt = inputPrompt;
            HasTimeLimit = hasTimeLimit;
            Targets = targets ?? System.Array.Empty<int>();
        }
    }

    private class DesignationConfig
    {
        public readonly int DesignationNumber;
        public readonly string DisplayName;
        public readonly int Rows;
        public readonly int Columns;
        public readonly int SignalCount;
        public readonly float RevealSeconds;
        public readonly bool AllowSequence;
        public readonly bool AllowAnomaly;
        public readonly bool AllowMultiSelect;
        public readonly bool MixedPrompts;
        public readonly bool EnableFakeTiles;
        public readonly bool EnableDrift;
        public readonly bool EnableColorMask;
        public readonly bool EnableFlicker;
        public readonly int BaseSequenceLength;
        public readonly int FakeTileCount;
        public readonly bool AllowSingle;

        public DesignationConfig(
            int designationNumber,
            string displayName,
            int rows,
            int columns,
            int signalCount,
            float revealSeconds,
            bool allowSequence,
            bool allowAnomaly,
            bool allowMultiSelect,
            bool mixedPrompts,
            bool enableFakeTiles,
            bool enableDrift,
            bool enableColorMask,
            bool enableFlicker,
            int baseSequenceLength)
        {
            DesignationNumber = designationNumber;
            DisplayName = displayName;
            Rows = rows;
            Columns = columns;
            SignalCount = signalCount;
            RevealSeconds = revealSeconds;
            AllowSingle = true;
            AllowSequence = allowSequence;
            AllowAnomaly = allowAnomaly;
            AllowMultiSelect = allowMultiSelect;
            MixedPrompts = mixedPrompts;
            EnableFakeTiles = enableFakeTiles;
            EnableDrift = enableDrift;
            EnableColorMask = enableColorMask;
            EnableFlicker = enableFlicker;
            BaseSequenceLength = baseSequenceLength;
            FakeTileCount = designationNumber >= 12 ? 3 : (designationNumber >= 10 ? 2 : 1);
        }
    }
}
