
using UnityEngine;

public class AIController : MonoBehaviour
{
    private const float AdaptiveProgressPerRally = 0.1f;

    [Header("AI Settings")]
    [SerializeField] private Transform ball;
    [SerializeField] private float moveSpeed = 5.5f;

    [Header("Horizontal Limits")]
    [SerializeField] private float minX = -0.68f;
    [SerializeField] private float maxX = 0.68f;

    [Header("Vertical Limits")]
    [SerializeField] private float minY = 0.86f;
    [SerializeField] private float maxY = 1.25f;

    [Header("AI Behaviour")]
    [SerializeField] private float errorMargin = 0.08f;
    private float errorX;
    private float errorY;
    private bool wasBallComingToAI = false;
    private Rigidbody ballRb;

    [Header("Difficulty")]
    [SerializeField] private AIDifficulty difficulty = AIDifficulty.Medium;
    private BallLandingIndicator landingIndicator;
    private PaddleController playerPaddle;

    public AIDifficulty Difficulty => difficulty;
    public AdaptiveAILearner Learner { get; } = new AdaptiveAILearner();
    public float AdaptiveChallengeProgress => adaptiveChallengeProgress;
    public float PlayerPaddleX => playerPaddle != null ? playerPaddle.transform.position.x : 0f;

    [Header("Bounce Prediction")]
    [SerializeField] private float tableHeight = 0.785f;
    [SerializeField] private float bounceRestitution = 0.85f;
    [SerializeField] private float tableHalfWidth = 0.7625f;
    [SerializeField] private float tableHalfLength = 1.37f;
    [SerializeField] private float paddleHalfWidth = 0.075f;
    [SerializeField] private float paddleHalfHeight = 0.125f;

    [Header("Recovery Position")]
    [SerializeField] private float homeX = 0f;
    [SerializeField] private float homeY = 0.95f;
    [SerializeField] private float recoverySpeed = 2.5f;
    private float predictionTime;

    private float reactionTimer = 0f;
    private float reactionDelay;
    private float adaptiveChallengeProgress;

    private void Update()
    {
        if (ball == null || ballRb == null)
            return;

        // Verificar se a bola está a aproximar-se da IA
        bool ballComingToAI = ball.position.z > 0f &&
                             ballRb.linearVelocity.z > 0f;

        if (!ballComingToAI)
        {
            wasBallComingToAI = false;

            MoveToHomePosition();
            return;
        }

        // Gerar uma margem de erro para cada aproximação
        if (!wasBallComingToAI)
        {
            errorX = Random.Range(-errorMargin, errorMargin);
            errorY = Random.Range(-errorMargin, errorMargin);

            reactionTimer = 0f;
            wasBallComingToAI = true;
        }

        reactionTimer += Time.deltaTime;

        if (reactionTimer < reactionDelay)
        {
            return;
        }

        // Prever onde a bola estará
        Vector3 predictedPosition;
        if (!TryPredictBallPosition(out predictedPosition))
        {
            MoveToHomePosition();
            return;
        }

        float targetX = predictedPosition.x + errorX;
        float targetY = predictedPosition.y + errorY;

        // Movimentar a raquete em X
        float newX = Mathf.MoveTowards(
            transform.position.x,
            targetX,
            moveSpeed * Time.deltaTime
        );

        // Movimentar a raquete em Y
        float newY = Mathf.MoveTowards(
            transform.position.y,
            targetY,
            moveSpeed * Time.deltaTime
        );

        // Respeitar os limites da mesa
        newX = Mathf.Clamp(newX, minX, maxX);
        newY = Mathf.Clamp(newY, minY, maxY);

        transform.position = new Vector3(
            newX,
            newY,
            transform.position.z
        );
    }
    private void Awake()
    {
        SetDifficulty(difficulty);

        if (ball != null)
        {
            ballRb = ball.GetComponent<Rigidbody>();
        }

        playerPaddle = FindAnyObjectByType<PaddleController>();

        landingIndicator = GetComponent<BallLandingIndicator>();
        if (landingIndicator == null)
            landingIndicator = gameObject.AddComponent<BallLandingIndicator>();

        landingIndicator.Initialize(ball, difficulty, tableHeight, bounceRestitution);
    }

    public void SetDifficulty(AIDifficulty newDifficulty)
    {
        difficulty = System.Enum.IsDefined(typeof(AIDifficulty), newDifficulty)
            ? newDifficulty
            : AIDifficulty.Medium;
        adaptiveChallengeProgress = 0f;
        if (difficulty == AIDifficulty.Adaptive)
            Learner.Reset();

        ConfigureDifficulty();

        if (landingIndicator != null)
            landingIndicator.SetDifficulty(difficulty);
    }

    public void AdvanceAdaptiveChallenge()
    {
        if (difficulty != AIDifficulty.Adaptive)
            return;

        adaptiveChallengeProgress = Mathf.Clamp01(
            adaptiveChallengeProgress + AdaptiveProgressPerRally
        );
        ConfigureDifficulty();
    }


    private bool TryPredictBallPosition(out Vector3 predictedPosition)
    {
        // Start from the live rigidbody state each frame so Unity-resolved
        // net or paddle deflections are reflected without guessing future hits.
        predictedPosition = ball.position;
        Vector3 predictedVelocity = ballRb.linearVelocity;

        float bounceHeight = tableHeight + 0.02f;
        float simulationStep = 0.01f;
        float elapsedTime = 0f;
        float paddleReach = Mathf.Max(Mathf.Abs(minX), Mathf.Abs(maxX)) +
                            paddleHalfWidth;

        while (elapsedTime < predictionTime)
        {
            float delta = Mathf.Min(
                simulationStep,
                predictionTime - elapsedTime
            );

            SimulateTrajectoryStep(
                ref predictedPosition,
                ref predictedVelocity,
                delta,
                bounceHeight,
                bounceRestitution,
                tableHalfWidth,
                tableHalfLength
            );

            elapsedTime += delta;

            if (predictedPosition.y < minY - paddleHalfHeight)
                return false;

            if (Mathf.Abs(predictedPosition.x) > paddleReach)
                return false;

            if (predictedPosition.z >= transform.position.z)
            {
                return predictedPosition.y >= minY - paddleHalfHeight &&
                       predictedPosition.y <= maxY + paddleHalfHeight;
            }
        }

        return true;
    }

    private void MoveToHomePosition()
    {
        float targetHomeX = homeX;
        if (difficulty == AIDifficulty.Adaptive && Learner.TotalObservations >= 2)
        {
            float predictedX = Learner.PredictPlayerTargetX(PlayerPaddleX);
            targetHomeX = Mathf.Clamp(predictedX, minX * 0.7f, maxX * 0.7f);
        }

        Vector3 homePosition = new Vector3(
            targetHomeX,
            homeY,
            transform.position.z
        );

        transform.position = Vector3.MoveTowards(
            transform.position,
            homePosition,
            recoverySpeed * Time.deltaTime
        );
    }

    internal static bool SimulateTrajectoryStep(
        ref Vector3 position,
        ref Vector3 velocity,
        float deltaTime,
        float bounceHeight,
        float bounceRestitution,
        float tableHalfWidth,
        float tableHalfLength
    )
    {
        Vector3 previousPosition = position;
        velocity.y += Physics.gravity.y * deltaTime;
        position += velocity * deltaTime;

        bool touchedTable =
            previousPosition.y > bounceHeight &&
            position.y <= bounceHeight &&
            velocity.y < 0f;

        if (!touchedTable)
            return false;

        bool insideTable =
            Mathf.Abs(position.x) <= tableHalfWidth &&
            Mathf.Abs(position.z) <= tableHalfLength;

        if (insideTable)
        {
            position.y = bounceHeight;
            velocity.y = -velocity.y * bounceRestitution;
        }

        return true;
    }


    private void ConfigureDifficulty()
    {

        switch (difficulty)
        {
            case AIDifficulty.Easy:
                moveSpeed = 3f;
                errorMargin = 0.20f;
                predictionTime = 0.15f;
                reactionDelay = 0.45f;
                break;

            case AIDifficulty.Medium:
                moveSpeed = 4.5f;
                errorMargin = 0.10f;
                predictionTime = 0.25f;
                reactionDelay = 0.25f;
                break;

            case AIDifficulty.Hard:
                moveSpeed = 5.5f;
                errorMargin = 0.04f;
                predictionTime = 0.35f;
                reactionDelay = 0.10f;
                break;

            case AIDifficulty.Adaptive:
                moveSpeed = Mathf.Lerp(3f, 5.8f, adaptiveChallengeProgress);
                errorMargin = Mathf.Lerp(0.20f, 0.02f, adaptiveChallengeProgress);
                predictionTime = Mathf.Lerp(0.15f, 0.38f, adaptiveChallengeProgress);
                reactionDelay = Mathf.Lerp(0.45f, 0.08f, adaptiveChallengeProgress);
                break;
        }
    }


}
