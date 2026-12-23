
using UnityEngine;

public class AIController : MonoBehaviour
{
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

    [Header("Bounce Prediction")]
    [SerializeField] private float tableHeight = 0.785f;
    [SerializeField] private float bounceRestitution = 0.85f;

    [Header("Recovery Position")]
    [SerializeField] private float homeX = 0f;
    [SerializeField] private float homeY = 0.95f;
    [SerializeField] private float recoverySpeed = 2.5f;
    private float predictionTime;

    private float reactionTimer = 0f;
    private float reactionDelay;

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

            Vector3 homePosition = new Vector3(
                homeX,
                homeY,
                transform.position.z
            );

            transform.position = Vector3.MoveTowards(
                transform.position,
                homePosition,
                recoverySpeed * Time.deltaTime
            );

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
        Vector3 predictedPosition = PredictBallPosition();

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
        ConfigureDifficulty();

        if (ball != null)
        {
            ballRb = ball.GetComponent<Rigidbody>();
        }
    }


    private Vector3 PredictBallPosition()
    {
        Vector3 predictedPosition = ball.position;
        Vector3 predictedVelocity = ballRb.linearVelocity;

        // Altura do centro da bola quando toca na mesa
        float bounceHeight = tableHeight + 0.02f;

        // Dimensões da mesa
        float tableHalfWidth = 0.7625f;
        float tableHalfLength = 1.37f;

        // Pequenos intervalos de simulação
        float simulationStep = 0.01f;
        float elapsedTime = 0f;

        while (elapsedTime < predictionTime)
        {
            float delta = Mathf.Min(
                simulationStep,
                predictionTime - elapsedTime
            );

            Vector3 previousPosition = predictedPosition;

            // Aplicar gravidade
            predictedVelocity.y += Physics.gravity.y * delta;

            // Actualizar posição
            predictedPosition += predictedVelocity * delta;

            elapsedTime += delta;

            // Verificar se a bola tocou na superfície da mesa
            bool touchedTable =
                previousPosition.y > bounceHeight &&
                predictedPosition.y <= bounceHeight &&
                predictedVelocity.y < 0f;

            if (touchedTable)
            {
                bool insideTable =
                    Mathf.Abs(predictedPosition.x) <= tableHalfWidth &&
                    Mathf.Abs(predictedPosition.z) <= tableHalfLength;

                if (insideTable)
                {
                    // Corrigir a posição e simular o ressalto
                    predictedPosition.y = bounceHeight;

                    predictedVelocity.y =
                        -predictedVelocity.y * bounceRestitution;
                }
            }

            // Parar quando a bola chegar à zona da raquete
            if (predictedPosition.z >= transform.position.z)
            {
                break;
            }
        }

        return predictedPosition;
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
        }
    }


}
