using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [SerializeField] private ScoreManager scoreManager;
    [SerializeField] private BallController ballController;
    [SerializeField] private AIController aiController;
    [SerializeField] private AndroidControllerReceiver controllerReceiver;
    [SerializeField] private MainMenuUI mainMenu;
    [SerializeField] private GameHUD gameHud;
    [SerializeField] private GameOverUI gameOverUI;
    [SerializeField] private PauseMenuUi pauseMenuUI;
    [SerializeField] private GameAudio gameAudio;
    [SerializeField] private ArenaEnvironment arenaEnvironment;

    private bool isPaused;
    private bool isGameOver;
    private bool menuShowing = true;
    private PaddleController playerPaddleController;
    private AIController playerSideAI;

    private void Awake()
    {
        if (scoreManager == null)
            scoreManager = FindAnyObjectByType<ScoreManager>();
        if (ballController == null)
            ballController = FindAnyObjectByType<BallController>();
        if (aiController == null)
            aiController = FindAnyObjectByType<AIController>();
        if (controllerReceiver == null)
            controllerReceiver = FindAnyObjectByType<AndroidControllerReceiver>();
        playerPaddleController = FindAnyObjectByType<PaddleController>();

        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null)
            canvas = CreateCanvas();

        if (mainMenu == null)
            mainMenu = FindAnyObjectByType<MainMenuUI>();
        if (mainMenu == null)
            mainMenu = new GameObject("Main Menu").AddComponent<MainMenuUI>();

        if (gameHud == null)
            gameHud = canvas.GetComponent<GameHUD>();
        if (gameHud == null)
            gameHud = canvas.gameObject.AddComponent<GameHUD>();
        gameHud.Initialize(scoreManager, ballController, controllerReceiver, aiController);

        if (gameAudio == null)
            gameAudio = FindAnyObjectByType<GameAudio>();
        if (gameAudio == null)
            gameAudio = gameObject.AddComponent<GameAudio>();
        gameAudio.Initialize(ballController, scoreManager);

        if (arenaEnvironment == null)
            arenaEnvironment = FindAnyObjectByType<ArenaEnvironment>();
        if (arenaEnvironment == null)
            arenaEnvironment = gameObject.AddComponent<ArenaEnvironment>();

        if (gameOverUI == null)
            gameOverUI = canvas.GetComponent<GameOverUI>();
        if (gameOverUI == null)
            gameOverUI = canvas.gameObject.AddComponent<GameOverUI>();
        gameOverUI.Initialize(RestartMatch, ReturnToMenu, QuitGame);

        if (pauseMenuUI == null)
            pauseMenuUI = canvas.GetComponent<PauseMenuUi>();
        if (pauseMenuUI == null)
            pauseMenuUI = canvas.gameObject.AddComponent<PauseMenuUi>();
        pauseMenuUI.Initialize(ResumeGame, RestartMatch, ReturnToMenu, QuitGame);

        mainMenu.StartRequested += StartMatch;
        mainMenu.StartAIVsAIRequested += StartAIVsAIMatch;
        mainMenu.QuitRequested += QuitGame;
        gameHud.PauseRequested += PauseGame;
        if (scoreManager != null)
            scoreManager.MatchFinished += HandleMatchFinished;
    }

    private void Start()
    {
        Time.timeScale = 0f;
        SetBallSimulation(false);
        isPaused = false;
        isGameOver = false;
        menuShowing = true;

        gameHud.Hide();
        gameOverUI.Hide();
        pauseMenuUI.Hide();
        mainMenu.Show();
    }

    private void OnDestroy()
    {
        if (mainMenu != null)
        {
            mainMenu.StartRequested -= StartMatch;
            mainMenu.StartAIVsAIRequested -= StartAIVsAIMatch;
            mainMenu.QuitRequested -= QuitGame;
        }
        if (gameHud != null)
            gameHud.PauseRequested -= PauseGame;
        if (scoreManager != null)
            scoreManager.MatchFinished -= HandleMatchFinished;

        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (isPaused || menuShowing || isGameOver)
            DiscardPendingServeRequest();

        if (menuShowing || isGameOver)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        bool pausePressed = keyboard != null &&
                            (keyboard.escapeKey.wasPressedThisFrame ||
                             keyboard.pKey.wasPressedThisFrame);

        Gamepad gamepad = Gamepad.current;
        pausePressed |= gamepad != null &&
                        gamepad.startButton.wasPressedThisFrame;

        if (!pausePressed)
            return;

        if (isPaused)
            ResumeGame();
        else
            PauseGame();
    }

    private void StartMatch()
    {
        DiscardPendingServeRequest();
        ConfigurePlayerSideAI(false);

        if (aiController != null && mainMenu != null)
            aiController.SetDifficulty(mainMenu.SelectedDifficulty);
        if (ballController != null && mainMenu != null)
            ballController.SetDifficulty(mainMenu.SelectedDifficulty);

        BeginMatchCommon();
    }

    private void StartAIVsAIMatch()
    {
        DiscardPendingServeRequest();
        ConfigurePlayerSideAI(true);

        if (aiController != null)
            aiController.SetDifficulty(AIDifficulty.Adaptive);
        if (ballController != null)
            ballController.SetDifficulty(AIDifficulty.Adaptive);

        BeginMatchCommon();
    }

    private void BeginMatchCommon()
    {
        if (scoreManager != null)
            scoreManager.ResetMatch();

        gameOverUI.Hide();
        pauseMenuUI.Hide();
        mainMenu.Hide();
        gameHud.Show();

        isGameOver = false;
        isPaused = false;
        menuShowing = false;
        Time.timeScale = 1f;
        SetBallSimulation(true);
        if (ballController != null)
            ballController.ResetBall();
    }

    private void ConfigurePlayerSideAI(bool enableAIVsAI)
    {
        if (playerPaddleController == null)
            playerPaddleController = FindAnyObjectByType<PaddleController>();

        if (enableAIVsAI && playerPaddleController != null)
        {
            playerPaddleController.enabled = false;
            if (playerSideAI == null)
                playerSideAI = playerPaddleController.GetComponent<AIController>();
            if (playerSideAI == null)
                playerSideAI = playerPaddleController.gameObject.AddComponent<AIController>();

            playerSideAI.ConfigureForSide(
                ballController != null ? ballController.transform : null,
                aiController != null ? aiController.transform : null,
                -1f
            );
            playerSideAI.enabled = true;
            playerSideAI.SetDifficulty(AIDifficulty.Adaptive);
        }
        else
        {
            if (playerSideAI != null)
                playerSideAI.enabled = false;
            if (playerPaddleController != null)
                playerPaddleController.enabled = true;
        }

        if (ballController != null)
            ballController.SetAIVsAIMode(enableAIVsAI, enableAIVsAI ? playerSideAI : null);
        if (gameHud != null)
            gameHud.SetAIVsAIMode(enableAIVsAI, enableAIVsAI ? playerSideAI : null);
    }

    private void PauseGame()
    {
        if (menuShowing || isPaused || isGameOver)
            return;

        isPaused = true;
        Time.timeScale = 0f;
        SetBallSimulation(false);
        pauseMenuUI.Show();
    }

    private void ResumeGame()
    {
        if (!isPaused || isGameOver || menuShowing)
            return;

        pauseMenuUI.Hide();
        isPaused = false;
        Time.timeScale = 1f;
        SetBallSimulation(true);
    }

    private void RestartMatch()
    {
        if (playerSideAI != null && playerSideAI.enabled)
            StartAIVsAIMatch();
        else
            StartMatch();
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ReturnToMenu()
    {
        ConfigurePlayerSideAI(false);
        if (scoreManager != null)
            scoreManager.ResetMatch();

        Time.timeScale = 0f;
        SetBallSimulation(false);
        isPaused = false;
        isGameOver = false;
        menuShowing = true;

        gameHud.Hide();
        gameOverUI.Hide();
        pauseMenuUI.Hide();
        mainMenu.Show();
    }

    private void HandleMatchFinished(bool playerWon)
    {
        isGameOver = true;
        isPaused = false;
        menuShowing = false;
        Time.timeScale = 0f;
        SetBallSimulation(false);
        pauseMenuUI.Hide();
        gameOverUI.Show(playerWon);
    }

    private void SetBallSimulation(bool enabled)
    {
        if (ballController != null)
            ballController.enabled = enabled;
    }

    private void DiscardPendingServeRequest()
    {
        if (controllerReceiver != null)
            controllerReceiver.ConsumeServeRequest();
    }

    private static Canvas CreateCanvas()
    {
        GameObject canvasObject = new GameObject("Gameplay UI");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<CanvasScaler>();
        canvasObject.AddComponent<GraphicRaycaster>();
        return canvas;
    }
}
