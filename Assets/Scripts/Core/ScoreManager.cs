
using UnityEngine;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    private int playerScore = 0;
    private int aiScore = 0;
    [Header("Score UI")]
    [SerializeField] private TextMeshProUGUI playerScoreText;
    [SerializeField] private TextMeshProUGUI aiScoreText;
    private const int PointsToWin = 11;
    private bool gameFinished = false;
    public bool IsGameFinished => gameFinished;

    public void AddPlayerPoint()
    {
        if (gameFinished)
            return;

        playerScore++;
        UpdateScoreUI();

        Debug.Log("Jogador: " + playerScore + " | IA: " + aiScore);

        CheckWinner();
    }

    public void AddAIPoint()
    {
        if (gameFinished)
            return;

        aiScore++;
        UpdateScoreUI();
        Debug.Log("Jogador: " + playerScore + " | IA: " + aiScore);

        CheckWinner();
    }

    private void CheckWinner()
    {
        if (playerScore >= PointsToWin &&
            playerScore - aiScore >= 2)
        {
            gameFinished = true;
            Debug.Log("FIM DE JOGO! O JOGADOR VENCEU!");
        }
        else if (aiScore >= PointsToWin &&
                 aiScore - playerScore >= 2)
        {
            gameFinished = true;
            Debug.Log("FIM DE JOGO! A IA VENCEU!");
        }
    }

    public void ResetMatch()
    {
        playerScore = 0;
        aiScore = 0;
        gameFinished = false;
        UpdateScoreUI();

        Debug.Log("Nova partida iniciada!");
    }

    private void UpdateScoreUI()
    {
        playerScoreText.text = playerScore.ToString();
        aiScoreText.text = aiScore.ToString();
    }

    private void Start()
    {
        UpdateScoreUI();
    }
}
