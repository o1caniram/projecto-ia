
using UnityEngine;
using UnityEngine.InputSystem;

public class BallController : MonoBehaviour
{
    [Header("Ball Physics")]
    [SerializeField] private float initialSpeed = 5f;

    [Header("Player Shot Power")]
    [Min(0f)]
    [SerializeField] private float maxPlayerShotPowerBonus = 0.25f;

    [Header("Serve")]
    [SerializeField] private float serveSpeed = 3f;
    [SerializeField] private float serveDistanceFromCenter = 0.9f;
    [SerializeField] private float aiServeDelay = 0.8f;

    [Header("Difficulty Speed Multipliers")]
    [SerializeField] private float easySpeedMultiplier = 0.75f;
    [SerializeField] private float mediumSpeedMultiplier = 0.85f;
    [SerializeField] private float hardSpeedMultiplier = 1f;

    [Header("Reset Settings")]
    [SerializeField] private float resetHeight = 0.3f;

    private Rigidbody rb;
    private float difficultySpeedMultiplier = 1f;
    private Vector3 initialPosition;
    private bool isLaunched = false;
    private bool lastHitByPlayer = false;
    private ScoreManager scoreManager;
    private bool bouncedOnReceiverSide = false;
    private bool hitNet = false;
    private bool isServe = true;
    private bool serveBouncedOnServerSide = false;
    private bool pointAlreadyAwarded = false;
    private AndroidControllerReceiver controllerReceiver;
    private PaddleController playerPaddleController;

    public void SetDifficulty(AIDifficulty difficulty)
    {
        switch (difficulty)
        {
            case AIDifficulty.Easy:
                difficultySpeedMultiplier = easySpeedMultiplier;
                break;
            case AIDifficulty.Hard:
                difficultySpeedMultiplier = hardSpeedMultiplier;
                break;
            default:
                difficultySpeedMultiplier = mediumSpeedMultiplier;
                break;
        }
    }

    private void Awake()
    {
        scoreManager = FindAnyObjectByType<ScoreManager>();
        controllerReceiver = FindAnyObjectByType<AndroidControllerReceiver>();
        playerPaddleController = FindAnyObjectByType<PaddleController>();

        rb = GetComponent<Rigidbody>();

        initialPosition = transform.position;
        if (scoreManager != null)
        {
            initialPosition.z = scoreManager.IsPlayerServing
                ? -serveDistanceFromCenter
                : serveDistanceFromCenter;
            rb.position = initialPosition;
            transform.position = initialPosition;
        }

        rb.useGravity = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        if (scoreManager == null)
        {
            Debug.LogError("ScoreManager não encontrado na cena!");
        }
        else
        {
            Debug.Log("ScoreManager ligado com sucesso!");
        }
    }

    private void Update()
    {
        bool remoteServeRequested =
            controllerReceiver != null &&
            controllerReceiver.ConsumeServeRequest();

        if (!isLaunched &&
            !scoreManager.IsGameFinished &&
            scoreManager.IsPlayerServing &&
            (remoteServeRequested || IsLaunchInputPressed()))
        {
            Launch();
        }

        // Verificar se a bola caiu fora do campo.
        if (isLaunched && !pointAlreadyAwarded && transform.position.y < resetHeight)
        {
            bool playerScored = lastHitByPlayer == bouncedOnReceiverSide;
            AwardPoint(playerScored, "Bola saiu do campo!");
        }
    }

    private bool IsLaunchInputPressed()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            return true;

        Gamepad gamepad = Gamepad.current;
        return gamepad != null && gamepad.buttonSouth.wasPressedThisFrame;
    }

    public void Launch()
    {
        if (isLaunched ||
            scoreManager.IsGameFinished ||
            !scoreManager.IsPlayerServing)
            return;

        LaunchServe(true);
    }

    private void LaunchAIServe()
    {
        if (isLaunched ||
            scoreManager.IsGameFinished ||
            scoreManager.IsPlayerServing)
            return;

        LaunchServe(false);
    }

    private void LaunchServe(bool playerServing)
    {
        if (playerPaddleController != null)
            playerPaddleController.BeginNextPoint();

        isLaunched = true;
        lastHitByPlayer = playerServing;
        isServe = true;
        hitNet = false;
        bouncedOnReceiverSide = false;
        serveBouncedOnServerSide = false;
        rb.useGravity = true;

        Vector3 direction = new Vector3(
            Random.Range(-0.2f, 0.2f),
            -0.6f,
            playerServing ? 0.8f : -0.8f
        ).normalized;

        rb.linearVelocity = direction * (serveSpeed * difficultySpeedMultiplier);
    }


    public void ResetBall()
    {
        CancelInvoke(nameof(LaunchAIServe));

        pointAlreadyAwarded = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.useGravity = false;

        Vector3 servePosition = initialPosition;
        servePosition.z = scoreManager.IsPlayerServing
            ? -serveDistanceFromCenter
            : serveDistanceFromCenter;

        rb.position = servePosition;
        transform.position = servePosition;

        rb.Sleep();

        isServe = true;
        hitNet = false;
        bouncedOnReceiverSide = false;
        serveBouncedOnServerSide = false;
        isLaunched = false;

        Debug.Log("Bola reiniciada com sucesso!");

        if (!scoreManager.IsGameFinished && !scoreManager.IsPlayerServing)
            Invoke(nameof(LaunchAIServe), aiServeDelay);
    }


    private void AwardPoint(bool playerScored, string reason)
    {
        if (pointAlreadyAwarded)
            return;

        pointAlreadyAwarded = true;
        Debug.Log(reason);

        if (playerPaddleController != null)
            playerPaddleController.ResetForNextPoint();

        if (playerScored)
            scoreManager.AddPlayerPoint();
        else
            scoreManager.AddAIPoint();

        ResetBall();
    }

    private void HandleServeBounce(float ballZ)
    {
        bool landedOnServerSide = lastHitByPlayer ? ballZ < 0f : ballZ > 0f;
        bool landedOnReceiverSide = lastHitByPlayer ? ballZ > 0f : ballZ < 0f;

        if (landedOnServerSide)
        {
            if (serveBouncedOnServerSide)
            {
                AwardPoint(!lastHitByPlayer, "Falta de serviço: segundo ressalto no campo do servidor.");
                return;
            }

            serveBouncedOnServerSide = true;
            Debug.Log("Serviço: primeiro ressalto no campo do servidor.");
            return;
        }

        if (!landedOnReceiverSide || !serveBouncedOnServerSide)
        {
            AwardPoint(!lastHitByPlayer, "Falta de serviço: a bola não ressaltou corretamente nos dois campos.");
            return;
        }

        if (hitNet)
        {
            Debug.Log("LET! Serviço válido tocou na rede. Repetir serviço.");
            ResetBall();
            return;
        }

        isServe = false;
        bouncedOnReceiverSide = true;
        Debug.Log("Serviço válido: a bola chegou ao campo do receptor.");
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!isLaunched || pointAlreadyAwarded)
            return;

        Vector3 direction = Vector3.zero;
        bool validHit = false;

        if (collision.gameObject.CompareTag("Net"))
        {
            hitNet = true;
            Debug.Log("A bola tocou na rede!");
        }

        if (collision.gameObject.CompareTag("TableSurface"))
        {
            float ballZ = collision.contacts[0].point.z;

            if (isServe)
            {
                HandleServeBounce(ballZ);
                return;
            }

            bool landedOnReceiverSide = lastHitByPlayer
                ? ballZ > 0f
                : ballZ < 0f;

            if (landedOnReceiverSide)
            {
                if (bouncedOnReceiverSide)
                {
                    AwardPoint(lastHitByPlayer, "A bola ressaltou duas vezes no campo do recetor.");
                    return;
                }

                bouncedOnReceiverSide = true;
                Debug.Log("A bola ressaltou no campo do receptor.");
            }
            else
            {
                AwardPoint(!lastHitByPlayer, "A bola ressaltou no campo de quem a bateu.");
                return;
            }
        }

        bool hitPlayerPaddle = collision.gameObject.CompareTag("PlayerPaddle");
        bool hitAIPaddle = collision.gameObject.CompareTag("AIPaddle");

        if (isServe && (hitPlayerPaddle || hitAIPaddle))
        {
            bool hitServerPaddle =
                (lastHitByPlayer && hitPlayerPaddle) ||
                (!lastHitByPlayer && hitAIPaddle);

            AwardPoint(
                hitServerPaddle ? !lastHitByPlayer : lastHitByPlayer,
                hitServerPaddle
                    ? "Falta: o servidor voltou a tocar na bola antes do ressalto do receptor."
                    : "Falta: o receptor atingiu a bola antes do ressalto."
            );
            return;
        }

        if (hitPlayerPaddle)
        {
            bouncedOnReceiverSide = false;
            lastHitByPlayer = true;
            hitNet = false;
            isServe = false;

            direction = CalculateReturnDirection(collision, 1f);
            validHit = true;

            Debug.Log("Jogador devolveu a bola!");
        }
        else if (hitAIPaddle)
        {
            bouncedOnReceiverSide = false;
            lastHitByPlayer = false;
            hitNet = false;
            isServe = false;

            direction = CalculateReturnDirection(collision, -1f);
            validHit = true;

            Debug.Log("IA devolveu a bola!");
        }

        if (validHit)
        {
            float shotPower = hitPlayerPaddle &&
                controllerReceiver != null &&
                controllerReceiver.Latest != null
                    ? Mathf.Clamp01(controllerReceiver.Latest.power)
                    : 0f;
            float shotPowerMultiplier =
                1f + shotPower * Mathf.Max(0f, maxPlayerShotPowerBonus);

            rb.linearVelocity = direction *
                (initialSpeed * difficultySpeedMultiplier * shotPowerMultiplier);
        }
    }
    

    private Vector3 CalculateReturnDirection(Collision collision, float zDirection)
    {
        // Identificar onde a bola atingiu a raquete
        float hitPosition = transform.position.x -
                            collision.transform.position.x;

        // Definir a trajectória da bola
        float hitHeight = transform.position.y -
                  collision.transform.position.y;

        Vector3 direction = new Vector3(
            hitPosition * 1.5f,
            0.45f + Mathf.Clamp(hitHeight * 0.6f, -0.15f, 0.15f),
            zDirection
        );

        return direction.normalized;
    }

    public void StartNewMatch()
    {
        scoreManager.ResetMatch();
        if (playerPaddleController != null)
            playerPaddleController.ResetForNextPoint();
        ResetBall();

        Debug.Log("Nova partida iniciada!");
    }

}
