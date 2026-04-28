using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameScenePrototypeLoop : MonoBehaviour
{
    private const string GameSceneName = "2_GameScene";
    private const int TotalRounds = 10;

    private readonly List<Button> cellButtons = new List<Button>();
    private readonly List<UnityAction> cellHandlers = new List<UnityAction>();

    private TMP_Text phaseText;
    private TMP_Text promptText;
    private TMP_Text scoreText;
    private Button abilityButton;
    private Button pauseButton;

    private bool isAwaitingInput;
    private bool inputWasCorrect;
    private int expectedCellIndex;
    private int score;
    private int combo;
    private int bestCombo;
    private int correctRounds;
    private bool runCompleted;
    private Color promptDefaultColor;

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
            Debug.LogError("Game scene UI not found. Expected PhaseText/PromptText/ScoreText and Cell_1..Cell_9.");
            return;
        }

        WireCellButtons();
        WireUtilityButtons();
        promptDefaultColor = promptText.color;
        StartCoroutine(RunPrototypeLoop());
    }

    private void OnDestroy()
    {
        for (var i = 0; i < cellButtons.Count && i < cellHandlers.Count; i++)
        {
            cellButtons[i].onClick.RemoveListener(cellHandlers[i]);
        }
    }

    private bool BindSceneUi()
    {
        phaseText = FindTextByName("PhaseText");
        promptText = FindTextByName("PromptText");
        scoreText = FindTextByName("ScoreText");
        abilityButton = FindButtonByName("AbilityButton");
        pauseButton = FindButtonByName("PauseButton");

        var allButtons = FindObjectsByType<Button>(FindObjectsSortMode.None);
        for (var i = 0; i < allButtons.Length; i++)
        {
            var button = allButtons[i];
            if (button.gameObject.name.StartsWith("Cell_"))
            {
                cellButtons.Add(button);
            }
        }

        cellButtons.Sort((a, b) => ExtractCellNumber(a.name).CompareTo(ExtractCellNumber(b.name)));
        return phaseText != null && promptText != null && scoreText != null && cellButtons.Count == 9;
    }

    private IEnumerator RunPrototypeLoop()
    {
        var round = 0;
        score = 0;
        combo = 0;
        bestCombo = 0;
        correctRounds = 0;
        runCompleted = false;
        UpdateScoreText();
        SetCellsInteractable(false);
        ResetCellVisuals();

        while (round < TotalRounds)
        {
            round += 1;
            SetPhase($"Round {round}/{TotalRounds} - Transmission incoming");
            promptText.text = "Observe the active signal tile";
            yield return new WaitForSeconds(0.45f);

            expectedCellIndex = Random.Range(0, cellButtons.Count);
            yield return StartCoroutine(FlickerSignalCell(expectedCellIndex));

            SetPhase("Signal collapse");
            promptText.text = "Tap the tile you just observed";
            yield return new WaitForSeconds(0.25f);

            isAwaitingInput = true;
            inputWasCorrect = false;
            SetCellsInteractable(true);
            SetPhase($"Round {round}/{TotalRounds} - Decode input");

            var timeoutAt = Time.time + 4.0f;
            while (Time.time < timeoutAt && isAwaitingInput)
            {
                yield return null;
            }

            SetCellsInteractable(false);
            isAwaitingInput = false;

            var roundPoints = 0;
            if (inputWasCorrect)
            {
                combo += 1;
                if (combo > bestCombo)
                {
                    bestCombo = combo;
                }

                correctRounds += 1;
                roundPoints = 100 + combo * 10;
                score += roundPoints;
                SetPhase("Signal stabilized");
                promptText.text = "Correct decode";
            }
            else
            {
                combo = 0;
                SetPhase("Signal lost");
                promptText.text = "Wrong tile or timeout";
            }

            UpdateScoreText();
            yield return StartCoroutine(ShowRoundResultFlash(inputWasCorrect, roundPoints));
            yield return new WaitForSeconds(0.8f);
            ResetCellVisuals();
        }

        runCompleted = true;
        SetCellsInteractable(false);
        ShowRunSummary();
        WireEndButtons();
    }

    private IEnumerator FlickerSignalCell(int cellIndex)
    {
        ResetCellVisuals();
        var cellImage = cellButtons[cellIndex].GetComponent<Image>();
        if (cellImage == null)
        {
            yield break;
        }

        for (var i = 0; i < 3; i++)
        {
            cellImage.color = new Color(0.20f, 0.66f, 0.88f, 1f);
            yield return new WaitForSeconds(0.12f);
            cellImage.color = new Color(0.09f, 0.2f, 0.3f, 0.95f);
            yield return new WaitForSeconds(0.10f);
        }

        cellImage.color = new Color(0.20f, 0.66f, 0.88f, 1f);
        yield return new WaitForSeconds(0.35f);
        cellImage.color = new Color(0.09f, 0.2f, 0.3f, 0.95f);
    }

    private void WireCellButtons()
    {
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
        if (abilityButton != null)
        {
            abilityButton.onClick.RemoveAllListeners();
            SetButtonLabel(abilityButton, "Ability");
            abilityButton.onClick.AddListener(() =>
            {
                if (runCompleted)
                {
                    return;
                }

                promptText.text = "Ability placeholder: coming soon";
            });
        }

        if (pauseButton != null)
        {
            pauseButton.onClick.RemoveAllListeners();
            SetButtonLabel(pauseButton, "Pause");
            pauseButton.onClick.AddListener(() =>
            {
                if (runCompleted)
                {
                    return;
                }

                promptText.text = "Pause placeholder: coming soon";
            });
        }
    }

    private void HandleCellTapped(int tappedIndex)
    {
        if (!isAwaitingInput)
        {
            return;
        }

        inputWasCorrect = tappedIndex == expectedCellIndex;
        isAwaitingInput = false;
        HighlightTapFeedback(tappedIndex, inputWasCorrect);
    }

    private void HighlightTapFeedback(int tappedIndex, bool wasCorrect)
    {
        var cellImage = cellButtons[tappedIndex].GetComponent<Image>();
        if (cellImage == null)
        {
            return;
        }

        cellImage.color = wasCorrect
            ? new Color(0.2f, 0.75f, 0.35f, 1f)
            : new Color(0.82f, 0.28f, 0.26f, 1f);
    }

    private void SetCellsInteractable(bool isInteractable)
    {
        for (var i = 0; i < cellButtons.Count; i++)
        {
            cellButtons[i].interactable = isInteractable;
        }
    }

    private void ResetCellVisuals()
    {
        for (var i = 0; i < cellButtons.Count; i++)
        {
            var image = cellButtons[i].GetComponent<Image>();
            if (image != null)
            {
                image.color = new Color(0.09f, 0.2f, 0.3f, 0.95f);
            }
        }
    }

    private void SetPhase(string value)
    {
        phaseText.text = value;
    }

    private void UpdateScoreText()
    {
        scoreText.text = $"Score: {score}    Combo: x{combo}";
    }

    private void ShowRunSummary()
    {
        var accuracy = (correctRounds / (float)TotalRounds) * 100f;
        SetPhase("Run complete");
        promptText.color = promptDefaultColor;
        promptText.text =
            $"Correct: {correctRounds}/{TotalRounds}\n" +
            $"Accuracy: {accuracy:0}%\n" +
            $"Best Combo: x{bestCombo}";
        scoreText.text = $"Final Score: {score}";
    }

    private void WireEndButtons()
    {
        if (abilityButton != null)
        {
            abilityButton.onClick.RemoveAllListeners();
            SetButtonLabel(abilityButton, "Replay");
            abilityButton.onClick.AddListener(() =>
            {
                SceneManager.LoadScene(GameSceneName);
            });
        }

        if (pauseButton != null)
        {
            pauseButton.onClick.RemoveAllListeners();
            SetButtonLabel(pauseButton, "Back To Menu");
            pauseButton.onClick.AddListener(() =>
            {
                SceneManager.LoadScene("1_MenuScene");
            });
        }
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

    private static void SetButtonLabel(Button button, string label)
    {
        var labelText = button.GetComponentInChildren<TMP_Text>(true);
        if (labelText != null)
        {
            labelText.text = label;
        }
    }

    private IEnumerator ShowRoundResultFlash(bool success, int pointsEarned)
    {
        promptText.color = success
            ? new Color(0.36f, 0.95f, 0.55f, 1f)
            : new Color(1f, 0.42f, 0.42f, 1f);

        promptText.text = success
            ? $"+{pointsEarned} signal integrity"
            : "Signal lost";

        yield return new WaitForSeconds(0.4f);
        promptText.color = promptDefaultColor;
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
}
