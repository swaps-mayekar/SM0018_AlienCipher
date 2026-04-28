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
        UpdateScoreText();
        SetCellsInteractable(false);
        ResetCellVisuals();

        while (true)
        {
            round += 1;
            SetPhase("Transmission incoming");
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
            SetPhase("Decode input");

            var timeoutAt = Time.time + 4.0f;
            while (Time.time < timeoutAt && isAwaitingInput)
            {
                yield return null;
            }

            SetCellsInteractable(false);
            isAwaitingInput = false;

            if (inputWasCorrect)
            {
                combo += 1;
                score += 100 + combo * 10;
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
            yield return new WaitForSeconds(0.8f);
            ResetCellVisuals();
        }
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
            abilityButton.onClick.AddListener(() =>
            {
                promptText.text = "Ability placeholder: coming soon";
            });
        }

        if (pauseButton != null)
        {
            pauseButton.onClick.RemoveAllListeners();
            pauseButton.onClick.AddListener(() =>
            {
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
