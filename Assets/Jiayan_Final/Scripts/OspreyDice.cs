using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class OspreyDice : MonoBehaviour
{
    // Connect the dice buttons.
    public Button diceButton;
    public Button resultButton;

    public Sprite[] resultPictures = new Sprite[6];

    public float computerDelay = 0.7f;

    // Connect the upgrade popup.
    public GameObject upgradePopup;
    public Image beforeImage;
    public Image afterImage;
    public Button upgradeButton;

    // Connect the upgrade pictures.
    public Sprite playerBeforePicture;
    public Sprite playerAfterPicture;
    public Sprite computerBeforePicture;
    public Sprite computerAfterPicture;

    public float upgradeHoldTime = 0.8f;
    public float upgradeFadeTime = 0.6f;

    // Connect the nest selection popup.
    public GameObject nestPopup;
    public Button leftButton;
    public Button rightButton;

    // Connect the scoreboard images.
    public Image roundNumber;
    public Image playerScoreNumber;
    public Image computerScoreNumber;

    public Sprite[] numberPictures = new Sprite[7];

    // Connect the round result popup.
    public Button roundResultButton;
    public Sprite roundWinPicture;
    public Sprite roundLostPicture;

    // Connect the final game interfaces.
    public GameObject scoreUI;
    public GameObject gameCompletePopup;
    public Button revealStoryButton;

    public GameObject artifactStoryPopup;
    public Button exploreLiuboButton;
    public Button backToMenuButton;

    // Set the menu scene after project integration.
    public string menuSceneName = "";

    // Connect the game rules interface.
    public Button rulesButton;
    public GameObject rulesPopup;
    public Button closeRulesButton;

    const string liuboStoryURL =
        "https://www.babelstone.co.uk/Blog/2011/01/lost-game-of-liubo-part-4-game-boards.html";

    [HideInInspector] public int lastRoll;

    OspreyMovement movement;

    int currentRound = 1;
    int playerScore;
    int computerScore;

    bool ready;
    bool playerTurn;
    bool resultOpen;
    bool moving;

    bool upgradeOpen;
    bool upgradeConfirmed;

    bool nestOpen;
    bool nestSelected;

    bool roundOver;
    bool gameOver;
    bool storyOpen;
    bool rulesOpen;

    void Start()
    {
        if (diceButton != null)
            diceButton.interactable = false;

        if (rulesButton != null)
            rulesButton.interactable = false;

        // Check all UI references.
        if (!CheckUI())
            return;

        // Prepare the dice result popup.
        resultButton.transition = Selectable.Transition.None;
        resultButton.image.preserveAspect = true;
        resultButton.gameObject.SetActive(false);

        // Prepare the upgrade popup.
        beforeImage.preserveAspect = true;
        afterImage.preserveAspect = true;

        beforeImage.raycastTarget = false;
        afterImage.raycastTarget = true;

        upgradeButton.transition = Selectable.Transition.None;
        upgradeButton.targetGraphic = afterImage;
        upgradeButton.interactable = false;

        upgradePopup.SetActive(false);

        // Prepare the nest selection popup.
        leftButton.transition = Selectable.Transition.None;
        rightButton.transition = Selectable.Transition.None;

        leftButton.interactable = false;
        rightButton.interactable = false;

        nestPopup.SetActive(false);

        // Prepare the scoreboard.
        roundNumber.preserveAspect = true;
        playerScoreNumber.preserveAspect = true;
        computerScoreNumber.preserveAspect = true;

        roundNumber.raycastTarget = false;
        playerScoreNumber.raycastTarget = false;
        computerScoreNumber.raycastTarget = false;

        scoreUI.SetActive(true);

        // Prepare the round result popup.
        roundResultButton.transition = Selectable.Transition.None;
        roundResultButton.image.preserveAspect = true;
        roundResultButton.interactable = false;
        roundResultButton.gameObject.SetActive(false);

        // Prepare the final game interfaces.
        revealStoryButton.transition = Selectable.Transition.None;
        exploreLiuboButton.transition = Selectable.Transition.None;
        backToMenuButton.transition = Selectable.Transition.None;

        revealStoryButton.interactable = true;
        exploreLiuboButton.interactable = true;
        backToMenuButton.interactable = true;

        gameCompletePopup.SetActive(false);
        artifactStoryPopup.SetActive(false);

        // Prepare the rules interface.
        rulesButton.transition = Selectable.Transition.None;
        closeRulesButton.transition = Selectable.Transition.None;

        rulesButton.image.preserveAspect = true;
        closeRulesButton.image.preserveAspect = true;

        rulesButton.image.raycastTarget = true;
        closeRulesButton.image.raycastTarget = true;

        rulesButton.gameObject.SetActive(true);
        closeRulesButton.gameObject.SetActive(true);

        rulesButton.interactable = false;
        closeRulesButton.interactable = false;

        rulesPopup.SetActive(false);

        diceButton.gameObject.SetActive(true);

        // Initialize the movement system.
        movement = GetComponent<OspreyMovement>();

        if (movement == null || !movement.Initialize())
        {
            Debug.LogError("Check the movement component.", this);
            return;
        }

        // Connect the button clicks.
        diceButton.onClick.AddListener(RollDice);
        resultButton.onClick.AddListener(CloseResult);
        upgradeButton.onClick.AddListener(CloseUpgrade);

        leftButton.onClick.AddListener(ChooseLeftNest);
        rightButton.onClick.AddListener(ChooseRightNest);

        roundResultButton.onClick.AddListener(CloseRoundResult);

        revealStoryButton.onClick.AddListener(RevealStory);
        exploreLiuboButton.onClick.AddListener(ExploreLiubo);
        backToMenuButton.onClick.AddListener(BackToMenu);

        rulesButton.onClick.AddListener(OpenRules);
        closeRulesButton.onClick.AddListener(CloseRules);

        // Start a new six-round game.
        currentRound = 1;
        playerScore = 0;
        computerScore = 0;

        gameOver = false;
        storyOpen = false;
        rulesOpen = false;
        ready = true;

        StartRound();
    }

    bool CheckUI()
    {
        // Check the dice buttons and pictures.
        if (diceButton == null ||
            resultButton == null ||
            diceButton == resultButton ||
            resultButton.image == null ||
            resultPictures == null ||
            resultPictures.Length != 6)
        {
            Debug.LogError("Check the dice buttons and pictures.", this);
            return false;
        }

        foreach (Sprite picture in resultPictures)
        {
            if (picture == null)
            {
                Debug.LogError("A dice picture is missing.", this);
                return false;
            }
        }

        // Check the upgrade popup.
        if (upgradePopup == null ||
            beforeImage == null ||
            afterImage == null ||
            upgradeButton == null ||
            beforeImage == afterImage ||
            upgradeButton.gameObject != afterImage.gameObject ||
            playerBeforePicture == null ||
            playerAfterPicture == null ||
            computerBeforePicture == null ||
            computerAfterPicture == null)
        {
            Debug.LogError("Check the upgrade popup.", this);
            return false;
        }

        // Check the nest selection popup.
        if (nestPopup == null ||
            leftButton == null ||
            rightButton == null ||
            leftButton == rightButton ||
            nestPopup == upgradePopup)
        {
            Debug.LogError("Check the nest popup.", this);
            return false;
        }

        // Check the scoreboard.
        if (scoreUI == null ||
            roundNumber == null ||
            playerScoreNumber == null ||
            computerScoreNumber == null ||
            roundNumber == playerScoreNumber ||
            roundNumber == computerScoreNumber ||
            playerScoreNumber == computerScoreNumber ||
            numberPictures == null ||
            numberPictures.Length != 7)
        {
            Debug.LogError("Check the scoreboard images.", this);
            return false;
        }

        foreach (Sprite picture in numberPictures)
        {
            if (picture == null)
            {
                Debug.LogError("A number picture is missing.", this);
                return false;
            }
        }

        // Check the round result popup.
        if (roundResultButton == null ||
            roundResultButton.image == null ||
            roundWinPicture == null ||
            roundLostPicture == null ||
            roundResultButton == diceButton ||
            roundResultButton == resultButton ||
            roundResultButton == upgradeButton ||
            roundResultButton == leftButton ||
            roundResultButton == rightButton)
        {
            Debug.LogError("Check the round result popup.", this);
            return false;
        }

        // Check the final game interfaces.
        if (gameCompletePopup == null ||
            revealStoryButton == null ||
            artifactStoryPopup == null ||
            exploreLiuboButton == null ||
            backToMenuButton == null ||
            gameCompletePopup == artifactStoryPopup ||
            exploreLiuboButton == backToMenuButton)
        {
            Debug.LogError("Check the final game interfaces.", this);
            return false;
        }

        // Check the rules interface.
        if (rulesButton == null ||
            rulesPopup == null ||
            closeRulesButton == null ||
            rulesButton.image == null ||
            closeRulesButton.image == null ||
            rulesButton == closeRulesButton ||
            rulesButton == diceButton ||
            rulesPopup == upgradePopup ||
            rulesPopup == nestPopup ||
            rulesPopup == gameCompletePopup ||
            rulesPopup == artifactStoryPopup ||
            rulesPopup == scoreUI)
        {
            Debug.LogError("Check the game rules interface.", this);
            return false;
        }

        // Check the original popup hierarchy.
        if (transform.IsChildOf(resultButton.transform) ||
            transform.IsChildOf(upgradePopup.transform) ||
            transform.IsChildOf(nestPopup.transform) ||
            transform.IsChildOf(roundResultButton.transform) ||
            diceButton.transform.IsChildOf(resultButton.transform) ||
            diceButton.transform.IsChildOf(upgradePopup.transform) ||
            diceButton.transform.IsChildOf(nestPopup.transform) ||
            diceButton.transform.IsChildOf(roundResultButton.transform) ||
            !beforeImage.transform.IsChildOf(upgradePopup.transform) ||
            !afterImage.transform.IsChildOf(upgradePopup.transform) ||
            !leftButton.transform.IsChildOf(nestPopup.transform) ||
            !rightButton.transform.IsChildOf(nestPopup.transform))
        {
            Debug.LogError("Check the popup hierarchy.", this);
            return false;
        }

        // Check the final interface hierarchy.
        if (transform.IsChildOf(gameCompletePopup.transform) ||
            transform.IsChildOf(artifactStoryPopup.transform) ||
            transform.IsChildOf(scoreUI.transform) ||
            transform.IsChildOf(diceButton.transform) ||
            gameCompletePopup.transform.IsChildOf(artifactStoryPopup.transform) ||
            artifactStoryPopup.transform.IsChildOf(gameCompletePopup.transform) ||
            gameCompletePopup.transform.IsChildOf(scoreUI.transform) ||
            artifactStoryPopup.transform.IsChildOf(scoreUI.transform) ||
            !revealStoryButton.transform.IsChildOf(gameCompletePopup.transform) ||
            !exploreLiuboButton.transform.IsChildOf(artifactStoryPopup.transform) ||
            !backToMenuButton.transform.IsChildOf(artifactStoryPopup.transform) ||
            !roundNumber.transform.IsChildOf(scoreUI.transform) ||
            !playerScoreNumber.transform.IsChildOf(scoreUI.transform) ||
            !computerScoreNumber.transform.IsChildOf(scoreUI.transform))
        {
            Debug.LogError("Check the final interface hierarchy.", this);
            return false;
        }

        // Check the rules hierarchy.
        if (transform.IsChildOf(rulesPopup.transform) ||
            diceButton.transform.IsChildOf(rulesPopup.transform) ||
            rulesButton.transform.IsChildOf(rulesPopup.transform) ||
            rulesPopup.transform.IsChildOf(rulesButton.transform) ||
            !closeRulesButton.transform.IsChildOf(rulesPopup.transform))
        {
            Debug.LogError("Check the rules popup hierarchy.", this);
            return false;
        }

        return true;
    }

    void StartRound()
    {
        diceButton.interactable = false;
        rulesButton.interactable = false;

        // Reset the round states.
        roundOver = false;
        resultOpen = false;
        moving = false;
        playerTurn = false;

        upgradeOpen = false;
        upgradeConfirmed = false;

        nestOpen = false;
        nestSelected = false;

        rulesOpen = false;
        rulesPopup.SetActive(false);
        closeRulesButton.interactable = false;

        lastRoll = 0;

        // Place the next pair of pieces.
        if (!movement.BeginRound(currentRound))
        {
            Debug.LogError("Could not start the round.", this);
            ready = false;
            return;
        }

        UpdateScoreboard();

        Debug.Log("Round " + currentRound + " started.");

        // Alternate the first turn.
        if (currentRound % 2 == 1)
        {
            BeginPlayerTurn();
        }
        else
        {
            moving = true;
            StartCoroutine(ComputerMove());
        }
    }

    void BeginPlayerTurn()
    {
        if (!ready || roundOver || gameOver)
            return;

        moving = false;
        playerTurn = true;

        diceButton.interactable = movement.CanMove(true);
        rulesButton.interactable = diceButton.interactable;

        Debug.Log("Player's turn.");
    }

    public void RollDice()
    {
        if (!ready || gameOver || roundOver ||
            !playerTurn || resultOpen || moving ||
            upgradeOpen || nestOpen || rulesOpen)
        {
            return;
        }

        if (!movement.CanMove(true))
            return;

        // Roll the player's dice.
        lastRoll = Random.Range(1, 7);

        resultButton.image.sprite =
            resultPictures[lastRoll - 1];

        resultOpen = true;

        diceButton.interactable = false;
        rulesButton.interactable = false;

        resultButton.interactable = true;

        resultButton.transform.SetAsLastSibling();
        resultButton.gameObject.SetActive(true);

        Debug.Log("Player rolled: " + lastRoll);
    }

    public void CloseResult()
    {
        if (!ready || gameOver || roundOver || !resultOpen)
            return;

        resultButton.gameObject.SetActive(false);

        resultOpen = false;
        moving = true;

        StartCoroutine(PlayerMove());
    }

    IEnumerator PlayerMove()
    {
        // Complete the player movement.
        yield return StartCoroutine(
            movement.MovePiece(true, lastRoll));

        // End the round if the player reaches a nest.
        if (movement.HasReachedNest(true))
        {
            EndRound(true);
            yield break;
        }

        // Upgrade and select a nest if needed.
        yield return StartCoroutine(CheckUpgrade(true));

        // Give the computer exactly one turn.
        yield return StartCoroutine(ComputerMove());
    }

    IEnumerator ComputerMove()
    {
        playerTurn = false;
        moving = true;

        diceButton.interactable = false;
        rulesButton.interactable = false;

        Debug.Log("Computer's turn.");

        yield return new WaitForSeconds(computerDelay);

        int computerRoll = Random.Range(1, 7);

        Debug.Log("Computer rolled: " + computerRoll);

        yield return StartCoroutine(
            movement.MovePiece(false, computerRoll));

        // End the round if the computer reaches a nest.
        if (movement.HasReachedNest(false))
        {
            EndRound(false);
            yield break;
        }

        // Upgrade and select a nest if needed.
        yield return StartCoroutine(CheckUpgrade(false));

        BeginPlayerTurn();
    }

    IEnumerator CheckUpgrade(bool isPlayer)
    {
        if (!movement.HasReachedPond(isPlayer) ||
            movement.IsUpgraded(isPlayer))
        {
            yield break;
        }

        yield return StartCoroutine(ShowUpgrade(isPlayer));

        movement.UpgradePiece(isPlayer);

        if (isPlayer)
        {
            yield return StartCoroutine(ShowNestSelection());
        }
        else
        {
            // Give both computer nests an equal chance.
            int selectedNest = Random.Range(0, 2) == 0
                ? 16 : 17;

            movement.SelectNest(false, selectedNest);
        }
    }

    IEnumerator ShowUpgrade(bool isPlayer)
    {
        upgradeOpen = true;
        upgradeConfirmed = false;

        diceButton.interactable = false;
        upgradeButton.interactable = false;

        // Select the correct upgrade pictures.
        beforeImage.sprite = isPlayer
            ? playerBeforePicture : computerBeforePicture;

        afterImage.sprite = isPlayer
            ? playerAfterPicture : computerAfterPicture;

        SetAlpha(beforeImage, 1f);
        SetAlpha(afterImage, 0f);

        upgradePopup.transform.SetAsLastSibling();
        upgradePopup.SetActive(true);

        Debug.Log("Upgrade popup opened.");

        yield return new WaitForSeconds(upgradeHoldTime);

        // Fade the upgraded picture over the normal picture.
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, upgradeFadeTime);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);

            SetAlpha(afterImage, progress);

            yield return null;
        }

        SetAlpha(afterImage, 1f);
        SetAlpha(beforeImage, 0f);

        upgradeButton.interactable = true;

        // Wait for the player to confirm the upgrade.
        while (!upgradeConfirmed)
            yield return null;

        upgradeButton.interactable = false;
        upgradePopup.SetActive(false);

        upgradeOpen = false;

        Debug.Log("Upgrade popup closed.");
    }

    public void CloseUpgrade()
    {
        if (!upgradeOpen || !upgradeButton.interactable)
            return;

        upgradeConfirmed = true;
        upgradeButton.interactable = false;
    }

    IEnumerator ShowNestSelection()
    {
        nestOpen = true;
        nestSelected = false;

        diceButton.interactable = false;

        leftButton.interactable = true;
        rightButton.interactable = true;

        nestPopup.transform.SetAsLastSibling();
        nestPopup.SetActive(true);

        Debug.Log("Choose your nest.");

        while (!nestSelected)
            yield return null;

        leftButton.interactable = false;
        rightButton.interactable = false;

        nestPopup.SetActive(false);
        nestOpen = false;
    }

    public void ChooseLeftNest()
    {
        ChooseNest(18);
    }

    public void ChooseRightNest()
    {
        ChooseNest(19);
    }

    void ChooseNest(int nest)
    {
        if (!nestOpen || nestSelected)
            return;

        if (!movement.SelectNest(true, nest))
            return;

        nestSelected = true;

        leftButton.interactable = false;
        rightButton.interactable = false;
    }

    void UpdateScoreboard()
    {
        // Update the three number sprites.
        roundNumber.sprite = numberPictures[currentRound];
        playerScoreNumber.sprite = numberPictures[playerScore];
        computerScoreNumber.sprite = numberPictures[computerScore];

        Debug.Log("Score: " + playerScore +
                  " : " + computerScore);
    }

    void EndRound(bool playerWon)
    {
        if (roundOver || gameOver)
            return;

        roundOver = true;
        playerTurn = false;
        moving = false;

        diceButton.interactable = false;
        rulesButton.interactable = false;

        // Award one point to the round winner.
        if (playerWon)
        {
            playerScore++;
            Debug.Log("Player wins Round " + currentRound);
        }
        else
        {
            computerScore++;
            Debug.Log("Computer wins Round " + currentRound);
        }

        UpdateScoreboard();

        // Display the round result.
        roundResultButton.image.sprite = playerWon
            ? roundWinPicture : roundLostPicture;

        roundResultButton.transform.SetAsLastSibling();
        roundResultButton.gameObject.SetActive(true);
        roundResultButton.interactable = true;
    }

    public void CloseRoundResult()
    {
        if (!ready || gameOver || !roundOver ||
            !roundResultButton.interactable)
        {
            return;
        }

        // Close the result popup.
        roundResultButton.interactable = false;
        roundResultButton.gameObject.SetActive(false);

        // Remove the pieces used in this round.
        movement.FinishRound();

        // Finish the game after six rounds.
        if (currentRound == 6)
        {
            EndGame();
            return;
        }

        // Start the next round.
        currentRound++;

        StartRound();
    }

    void EndGame()
    {
        if (gameOver)
            return;

        gameOver = true;
        playerTurn = false;
        moving = false;

        diceButton.interactable = false;

        // Hide the rules interface after the game.
        rulesOpen = false;
        rulesButton.interactable = false;
        closeRulesButton.interactable = false;

        rulesPopup.SetActive(false);
        rulesButton.gameObject.SetActive(false);

        Debug.Log("Game finished.");

        Debug.Log("Final score: " + playerScore +
                  " : " + computerScore);

        // Unlock the story regardless of the final score.
        gameCompletePopup.transform.SetAsLastSibling();
        gameCompletePopup.SetActive(true);

        Debug.Log("Game Complete popup opened.");
    }

    public void RevealStory()
    {
        if (!ready || !gameOver || storyOpen ||
            !gameCompletePopup.activeInHierarchy)
        {
            return;
        }

        // Close the game completion popup.
        gameCompletePopup.SetActive(false);

        // Hide the gameplay interface.
        scoreUI.SetActive(false);
        diceButton.gameObject.SetActive(false);

        // Open the artifact story.
        artifactStoryPopup.transform.SetAsLastSibling();
        artifactStoryPopup.SetActive(true);

        storyOpen = true;

        Debug.Log("Artifact story revealed.");
    }

    public void ExploreLiubo()
    {
        if (!storyOpen)
            return;

        // Open the Liubo article in the default browser.
        Application.OpenURL(liuboStoryURL);

        Debug.Log("Opening the Liubo article.");
    }

    public void BackToMenu()
    {
        if (!storyOpen)
            return;

        // Check whether the menu scene is available.
        if (string.IsNullOrWhiteSpace(menuSceneName))
        {
            SceneManager.LoadScene("MainMenu");;
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(menuSceneName))
        {
            Debug.LogWarning(
                "Menu scene is not available: " + menuSceneName);
            return;
        }

        // Return to the shared main menu.
        Debug.Log("Returning to the main menu.");

        SceneManager.LoadScene(menuSceneName);
    }

    public void OpenRules()
    {
        // Open rules only while waiting for the player's roll.
        if (!ready || gameOver || roundOver ||
            !playerTurn || moving || resultOpen ||
            upgradeOpen || nestOpen || rulesOpen ||
            !diceButton.interactable)
        {
            return;
        }

        rulesOpen = true;

        // Lock the gameplay buttons.
        diceButton.interactable = false;
        rulesButton.interactable = false;

        // Display the rules above the other UI.
        rulesPopup.transform.SetAsLastSibling();
        rulesPopup.SetActive(true);

        closeRulesButton.interactable = true;

        Debug.Log("Game rules opened.");
    }

    public void CloseRules()
    {
        if (!ready || !rulesOpen)
            return;

        // Close the rules without changing game progress.
        closeRulesButton.interactable = false;
        rulesPopup.SetActive(false);

        rulesOpen = false;

        // Restore the player's controls.
        if (playerTurn && !gameOver && !roundOver &&
            !moving && !resultOpen &&
            !upgradeOpen && !nestOpen)
        {
            diceButton.interactable = movement.CanMove(true);
            rulesButton.interactable = diceButton.interactable;
        }

        Debug.Log("Game rules closed.");
    }

    void SetAlpha(Image image, float alpha)
    {
        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }

    void OnDestroy()
    {
        if (diceButton != null)
            diceButton.onClick.RemoveListener(RollDice);

        if (resultButton != null)
            resultButton.onClick.RemoveListener(CloseResult);

        if (upgradeButton != null)
            upgradeButton.onClick.RemoveListener(CloseUpgrade);

        if (leftButton != null)
            leftButton.onClick.RemoveListener(ChooseLeftNest);

        if (rightButton != null)
            rightButton.onClick.RemoveListener(ChooseRightNest);

        if (roundResultButton != null)
            roundResultButton.onClick.RemoveListener(CloseRoundResult);

        if (revealStoryButton != null)
            revealStoryButton.onClick.RemoveListener(RevealStory);

        if (exploreLiuboButton != null)
            exploreLiuboButton.onClick.RemoveListener(ExploreLiubo);

        if (backToMenuButton != null)
            backToMenuButton.onClick.RemoveListener(BackToMenu);

        if (rulesButton != null)
            rulesButton.onClick.RemoveListener(OpenRules);

        if (closeRulesButton != null)
            closeRulesButton.onClick.RemoveListener(CloseRules);
    }
}
