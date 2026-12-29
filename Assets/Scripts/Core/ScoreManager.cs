
using UnityEngine;
using TMPro;
using System;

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
    public int PlayerScore => playerScore;
    public int AIScore => aiScore;
    public bool IsPlayerWinner => playerScore > aiScore;

    public event Action<bool> MatchFinished;
    public bool IsPlayerServing
    {
        get
        {
            int pointsPlayed = playerScore + aiScore;

            if (playerScore >= 10 && aiScore >= 10)
                return (pointsPlayed - 20) % 2 == 0;

            return (pointsPlayed / 2) % 2 == 0;
        }
    }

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
            MatchFinished?.Invoke(true);
        }
        else if (aiScore >= PointsToWin &&
                 aiScore - playerScore >= 2)
        {
            gameFinished = true;
            Debug.Log("FIM DE JOGO! A IA VENCEU!");
            MatchFinished?.Invoke(false);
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
        if (playerScoreText != null)
            playerScoreText.text = playerScore.ToString();
        if (aiScoreText != null)
            aiScoreText.text = aiScore.ToString();
    }

    private void Start()
    {
        UpdateScoreUI();
    }

}
