using UnityEngine;

/// <summary>
/// Algoritmo de pesquisa heurística para planeamento de jogadas da IA:
/// avalia uma grelha de alvos candidatos no campo do jogador, valida a passagem pela rede
/// e escolhe a jogada com maior pontuação heurística (+ Q-Learning no modo Adaptativo).
/// </summary>
public static class ShotPlanner
{
    private const float TableHeight = 0.785f;
    private const float NetTopHeight = 0.945f;
    private const float NetClearanceMargin = 0.04f;

    private static readonly float[] CandidateX = { -0.50f, -0.25f, 0f, 0.25f, 0.50f };
    private static readonly float[] CandidateZ = { -1.05f, -0.78f, -0.52f };

    public static bool TryPlanBestShot(
        Vector3 origin,
        float speed,
        float opponentX,
        AdaptiveAILearner learner,
        out Vector3 plannedVelocity,
        out int chosenZone,
        float targetSideSign = -1f)
    {
        plannedVelocity = Vector3.zero;
        chosenZone = 1;

        bool exploreRandomly = learner != null && learner.ShouldExplore();
        int feasibleCount = 0;

        Vector3 bestVelocity = Vector3.zero;
        float bestScore = float.NegativeInfinity;
        int bestZone = 1;

        // Reservoir sampling caso esteja em modo de exploração Epsilon-Greedy
        Vector3 exploredVelocity = Vector3.zero;
        int exploredZone = 1;

        for (int xi = 0; xi < CandidateX.Length; xi++)
        {
            float tx = CandidateX[xi];
            int zone = AdaptiveAILearner.PositionToZone(tx);

            for (int zi = 0; zi < CandidateZ.Length; zi++)
            {
                float tz = Mathf.Abs(CandidateZ[zi]) * targetSideSign;
                Vector3 target = new Vector3(tx, TableHeight + 0.02f, tz);

                if (!TryComputeShotVelocity(origin, target, speed, targetSideSign, out Vector3 candidateVel))
                    continue;

                feasibleCount++;
                if (exploreRandomly && Random.Range(0, feasibleCount) == 0)
                {
                    exploredVelocity = candidateVel;
                    exploredZone = zone;
                }

                float distanceFromOpponent = Mathf.Abs(tx - opponentX);
                float edgeRisk = Mathf.Max(0f, Mathf.Abs(tx) - 0.35f) * 0.55f;
                float depthBonus = Mathf.InverseLerp(0.52f, 1.05f, Mathf.Abs(tz)) * 0.15f;
                float qBonus = learner != null ? learner.GetZoneQValue(zone) * 0.85f : 0f;

                float score = distanceFromOpponent + depthBonus + qBonus - edgeRisk;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestVelocity = candidateVel;
                    bestZone = zone;
                }
            }
        }

        if (feasibleCount == 0)
            return false;

        if (exploreRandomly)
        {
            plannedVelocity = exploredVelocity;
            chosenZone = exploredZone;
            return true;
        }

        plannedVelocity = bestVelocity;
        chosenZone = bestZone;
        return true;
    }

    private static bool TryComputeShotVelocity(
        Vector3 origin,
        Vector3 target,
        float speed,
        float targetSideSign,
        out Vector3 velocity)
    {
        velocity = Vector3.zero;
        Vector3 delta = target - origin;
        float horizontalDist = new Vector2(delta.x, delta.z).magnitude;
        if (horizontalDist < 0.25f || speed < 1f)
            return false;

        // Estimativa inicial do tempo de voo e ajuste iterativo de arco para manter módulo = speed
        float flightTime = horizontalDist / (speed * 0.88f);
        float gravity = -Physics.gravity.y;

        float vx = delta.x / flightTime;
        float vz = delta.z / flightTime;
        float vy = (delta.y + 0.5f * gravity * flightTime * flightTime) / flightTime;

        // Re-normalizar para o módulo pedido (mantendo o arco positivo suficiente)
        Vector3 dir = new Vector3(vx, vy, vz);
        if (dir.y < 0.25f)
            dir.y = 0.25f;

        velocity = dir.normalized * speed;

        // Verificar se a bola passa acima da rede em z = 0
        if (velocity.z * targetSideSign <= 0.05f || origin.z * targetSideSign >= 0f)
            return false;

        float timeToNet = -origin.z / velocity.z;
        float yAtNet = origin.y + velocity.y * timeToNet - 0.5f * gravity * timeToNet * timeToNet;
        return yAtNet >= NetTopHeight + NetClearanceMargin;
    }
}
