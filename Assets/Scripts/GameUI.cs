using UnityEngine;
using UnityEngine.UI;

public class GameUI: MonoBehaviour {
    [SerializeField] private Text stepText;
    [SerializeField] private Text speedText;
    [SerializeField] private Text pauseStatusText;
    [SerializeField] private Image player1Indicator;
    [SerializeField] private Image player2Indicator;
    [SerializeField] private Text player1Text;
    [SerializeField] private Text player2Text;
    [SerializeField] private GameBoard gameBoard;
    [SerializeField] private Text modeText;

    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Text gameOverTitleText;
    [SerializeField] private Text winnerText;
    [SerializeField] private Text finalScoreText;
    [SerializeField] private Button restartButton;

    private readonly Color player1Color = new Color(0.2f, 0.5f, 1f);
    private readonly Color player2Color = new Color(1f, 0.2f, 0.2f);
    private readonly Color inactiveColor = new Color(0.2f, 0.2f, 0.2f);

    private void Start() {
        gameOverPanel.SetActive(false);
        restartButton.onClick.AddListener(OnRestartButtonClicked);
    }

    private void Update() {
        if (gameBoard.IsGameOver()) {
            ShowGameOverScreen();
            return;
        }

        UpdateGameplayUI();
    }

    private void UpdateGameplayUI() {
        stepText.text = "Step: " + gameBoard.GetCurrentStep();
        speedText.text = "x" + gameBoard.GetCurrentSpeedMultiplier().ToString("F2");
        pauseStatusText.text = gameBoard.GetIsPaused() ? "PAUSED" : "RUNNING";
        pauseStatusText.color = gameBoard.GetIsPaused() ? Color.red : Color.green;
        modeText.text = gameBoard.IsSinglePlayerMode() ? "Single Player" : "Multi Player";

        UpdatePlayerIndicator(player1Indicator, player1Text, gameBoard.IsPlayer1Active(), gameBoard.GetPlayer1CellCount());

        UpdatePlayerIndicator(player2Indicator, player2Text, gameBoard.IsPlayer2Active(), gameBoard.GetPlayer2CellCount());

        bool isSinglePlayer = gameBoard.IsSinglePlayerMode();
        player2Indicator.gameObject.SetActive(!isSinglePlayer);
        player2Text.gameObject.SetActive(!isSinglePlayer);
    }

    private void UpdatePlayerIndicator(Image indicator, Text text, bool isActive, int cellCount) {
        indicator.color = isActive ?
            (ReferenceEquals(indicator, player1Indicator) ? player1Color : player2Color) :
            inactiveColor;
        text.color = Color.white;
        text.text = cellCount.ToString();
    }

    private void ShowGameOverScreen() {
        gameOverPanel.SetActive(true);
        Image panelImage = gameOverPanel.GetComponent<Image>();
        panelImage.raycastTarget = true;

        CanvasGroup canvasGroup = gameOverPanel.GetComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;

        string winner = gameBoard.GetWinner();
        int player1Count = gameBoard.GetPlayer1FinalCount();
        int player2Count = gameBoard.GetPlayer2FinalCount();

        gameOverTitleText.text = "GAME OVER";
        winnerText.text = winner switch {
            "Draw" => "Draw!",
            "Player1" => "Player 1 Wins!",
            "Player2" => "Player 2 Wins!",
            _ => ""
        };

        finalScoreText.text = $"Player 1: {player1Count} cells\nPlayer 2: {player2Count} cells";
    }

    private void OnRestartButtonClicked() {
        gameBoard.RestartGame();
        gameOverPanel.SetActive(false);
    }
}