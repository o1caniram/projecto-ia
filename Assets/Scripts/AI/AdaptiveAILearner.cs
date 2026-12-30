using UnityEngine;

/// <summary>
/// Aprendizagem automática online para o modo Desafio Final (Adaptativo):
/// 1) Aprende a tendência de devolução do jogador por zona (aprendizagem online).
/// 2) Aprende via Q-Learning (Epsilon-Greedy) qual a melhor zona para atacar.
/// </summary>
public class AdaptiveAILearner
{
    public const int ZoneCount = 3;

    private const float TableHalfWidth = 0.7625f;
    private const float LearningRatePattern = 0.25f;
    private const float LearningRateQ = 0.30f;
    private const float InitialEpsilon = 0.35f;
    private const float MinEpsilon = 0.10f;

    // P(zonaDeDestinoNaIA | zonaDoJogador)
    private readonly float[,] transitionWeights = new float[ZoneCount, ZoneCount];

    // Q-values para atacar cada zona do campo do jogador (0=Esquerda, 1=Centro, 2=Direita)
    private readonly float[] zoneQValues = new float[ZoneCount];

    private int totalObservations;
    private int totalShotsEvaluated;
    private int lastChosenAttackZone = -1;
    private float playerXAtLastAIShot;

    public int TotalObservations => totalObservations;
    public int LastChosenAttackZone => lastChosenAttackZone;

    public AdaptiveAILearner()
    {
        Reset();
    }

    public void Reset()
    {
        totalObservations = 0;
        totalShotsEvaluated = 0;
        lastChosenAttackZone = -1;
        playerXAtLastAIShot = 0f;

        for (int i = 0; i < ZoneCount; i++)
        {
            zoneQValues[i] = 0f;
            for (int j = 0; j < ZoneCount; j++)
                transitionWeights[i, j] = 1f / ZoneCount;
        }
    }

    /// <summary>
    /// Regista onde o jogador estava e para que zona da IA enviou a bola.
    /// </summary>
    public void ObservePlayerShot(float playerPaddleX, float targetXOnAISide)
    {
        int playerZone = PositionToZone(playerPaddleX);
        int targetZone = PositionToZone(targetXOnAISide);

        for (int z = 0; z < ZoneCount; z++)
        {
            float target = (z == targetZone) ? 1f : 0f;
            transitionWeights[playerZone, z] = Mathf.Lerp(
                transitionWeights[playerZone, z],
                target,
                LearningRatePattern
            );
        }

        totalObservations++;
    }

    /// <summary>
    /// Prevê a coordenada X provável para onde este jogador costuma devolver a partir da sua posição atual.
    /// </summary>
    public float PredictPlayerTargetX(float currentPlayerX)
    {
        int playerZone = PositionToZone(currentPlayerX);
        float weightedX = 0f;
        float weightSum = 0f;

        for (int z = 0; z < ZoneCount; z++)
        {
            float w = transitionWeights[playerZone, z];
            weightedX += ZoneToCenterX(z) * w;
            weightSum += w;
        }

        return weightSum > 0.0001f ? weightedX / weightSum : 0f;
    }

    /// <summary>
    /// Regista que a IA atacou uma determinada zona, para avaliar recompensa depois.
    /// </summary>
    public void RecordAIShot(int targetZone, float currentPlayerX)
    {
        lastChosenAttackZone = Mathf.Clamp(targetZone, 0, ZoneCount - 1);
        playerXAtLastAIShot = currentPlayerX;
    }

    /// <summary>
    /// Atualiza o Q-value da última zona atacada com base na recompensa observada.
    /// </summary>
    public void ApplyOutcomeReward(float reward)
    {
        if (lastChosenAttackZone < 0)
            return;

        float currentQ = zoneQValues[lastChosenAttackZone];
        zoneQValues[lastChosenAttackZone] = currentQ + LearningRateQ * (reward - currentQ);
        totalShotsEvaluated++;
        lastChosenAttackZone = -1;
    }

    /// <summary>
    /// Quando o jogador consegue devolver uma tacada da IA, avalia o esforço de deslocamento.
    /// </summary>
    public void NotifyPlayerReturned(float newPlayerX)
    {
        if (lastChosenAttackZone < 0)
            return;

        float movementRequired = Mathf.Abs(newPlayerX - playerXAtLastAIShot);
        float reward = movementRequired > 0.35f ? 0.25f : -0.35f;
        ApplyOutcomeReward(reward);
    }

    public float GetZoneQValue(int zone)
    {
        if (zone < 0 || zone >= ZoneCount)
            return 0f;
        return zoneQValues[zone];
    }

    public float GetCurrentEpsilon()
    {
        return Mathf.Max(MinEpsilon, InitialEpsilon - totalShotsEvaluated * 0.015f);
    }

    public bool ShouldExplore()
    {
        return Random.value < GetCurrentEpsilon();
    }

    public float GetZoneTendency(int targetZone)
    {
        if (targetZone < 0 || targetZone >= ZoneCount)
            return 1f / ZoneCount;

        float sum = 0f;
        for (int p = 0; p < ZoneCount; p++)
            sum += transitionWeights[p, targetZone];

        return sum / ZoneCount;
    }

    public static int PositionToZone(float x)
    {
        float third = TableHalfWidth * 0.33f;
        if (x < -third)
            return 0;
        if (x > third)
            return 2;
        return 1;
    }

    public static float ZoneToCenterX(int zone)
    {
        switch (zone)
        {
            case 0: return -0.45f;
            case 2: return 0.45f;
            default: return 0f;
        }
    }

    public static string ZoneName(int zone)
    {
        switch (zone)
        {
            case 0: return "Esq";
            case 2: return "Dir";
            default: return "Ctr";
        }
    }
}
