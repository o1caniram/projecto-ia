
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class BallController : MonoBehaviour
{
    public event Action BallHitPaddle;
    public event Action BallHitTable;
    public event Action BallHitNet;
    public event Action<string> StatusMessage;
    [Header("Ball Physics")]
    [SerializeField] private float initialSpeed = 5f;

    [Header("Player Shot Power")]
    [Min(0f)]
    [SerializeField] private float maxPlayerShotPowerBonus = 0.25f;
    [SerializeField] private float paddlePowerVelocityScale = 3.5f;

    [Header("Serve")]
    [SerializeField] private float serveSpeed = 3f;
    [SerializeField] private float serveDistanceFromCenter = 0.9f;
    [SerializeField] private float aiServeDelay = 0.8f;

    [Header("Difficulty Speed Multipliers")]
    [SerializeField] private float easySpeedMultiplier = 0.88f;
    [SerializeField] private float mediumSpeedMultiplier = 0.94f;
    [SerializeField] private float hardSpeedMultiplier = 1f;

    [Header("Reset Settings")]
    [SerializeField] private float resetHeight = 0.1f;
    [SerializeField] private float pointResetDelay = 0.55f;

    private const float TableBounceCooldown = 0.06f;
    private const float PaddleHitCooldown = 0.15f;
    private const float TableHalfWidth = 0.7625f;
    private const float TableHalfLength = 1.37f;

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
    private float lastTableBounceTime = -1f;
    private float lastPaddleHitTime = -1f;
    private float lastPlayerHitPaddleX = 0f;
    private float lastAIHitPaddleX = 0f;
    private int rallyHitCount = 0;
    private TrailRenderer ballTrail;
    private AndroidControllerReceiver controllerReceiver;
    private PaddleController playerPaddleController;
    private AIController aiController;
    private AIController playerSideAI;
    private bool isAIVsAI;

    public bool HasBouncedOnReceiverSide => bouncedOnReceiverSide;
    public bool IsServe => isServe;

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
            case AIDifficulty.Adaptive:
                difficultySpeedMultiplier = easySpeedMultiplier;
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
        aiController = FindAnyObjectByType<AIController>();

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

        SetupTrail();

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
        if (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame)
            return true;

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            bool pointerOverUi = EventSystem.current != null &&
                                 EventSystem.current.IsPointerOverGameObject();
            if (!pointerOverUi)
                return true;
        }

        return false;
    }

    public void SetAIVsAIMode(bool enabled, AIController nearAI)
    {
        isAIVsAI = enabled;
        playerSideAI = nearAI;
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

    private void LaunchPlayerSideAIServe()
    {
        if (isLaunched ||
            scoreManager.IsGameFinished ||
            !scoreManager.IsPlayerServing)
            return;

        LaunchServe(true);
    }

    private void LaunchServe(bool playerServing)
    {
        CancelInvoke(nameof(ResetBall));

        if (playerPaddleController != null)
            playerPaddleController.BeginNextPoint();

        isLaunched = true;
        lastHitByPlayer = playerServing;
        isServe = true;
        hitNet = false;
        bouncedOnReceiverSide = false;
        serveBouncedOnServerSide = false;
        rb.useGravity = true;

        float serveX = playerServing && isAIVsAI
            ? UnityEngine.Random.Range(-0.28f, 0.28f)
            : (playerServing && playerPaddleController != null
                ? Mathf.Clamp(playerPaddleController.transform.position.x * 0.45f, -0.32f, 0.32f) +
                  UnityEngine.Random.Range(-0.04f, 0.04f)
                : UnityEngine.Random.Range(-0.2f, 0.2f));

        Vector3 direction = new Vector3(
            serveX,
            -0.6f,
            playerServing ? 0.8f : -0.8f
        ).normalized;

        float effectiveServeMultiplier = Mathf.Max(0.92f, difficultySpeedMultiplier);
        rb.linearVelocity = direction * (serveSpeed * effectiveServeMultiplier);
    }


    public void ResetBall()
    {
        CancelInvoke(nameof(LaunchAIServe));
        CancelInvoke(nameof(LaunchPlayerSideAIServe));
        CancelInvoke(nameof(ResetBall));

        if (playerPaddleController != null)
            playerPaddleController.ResetForNextPoint();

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
        if (ballTrail != null)
            ballTrail.Clear();
        SetTrailPower(0f);

        isServe = true;
        hitNet = false;
        bouncedOnReceiverSide = false;
        serveBouncedOnServerSide = false;
        lastTableBounceTime = -1f;
        lastPaddleHitTime = -1f;
        rallyHitCount = 0;
        isLaunched = false;

        Debug.Log("Bola reiniciada com sucesso!");

        if (!scoreManager.IsGameFinished && !scoreManager.IsPlayerServing)
            Invoke(nameof(LaunchAIServe), aiServeDelay);
        else if (!scoreManager.IsGameFinished && isAIVsAI && scoreManager.IsPlayerServing)
            Invoke(nameof(LaunchPlayerSideAIServe), aiServeDelay);
    }


    private void AwardPoint(bool playerScored, string reason)
    {
        if (pointAlreadyAwarded)
            return;

        pointAlreadyAwarded = true;
        Debug.Log(reason);
        StatusMessage?.Invoke(reason);

        if (aiController != null && aiController.Difficulty == AIDifficulty.Adaptive)
        {
            aiController.Learner.ApplyOutcomeReward(playerScored ? -0.8f : 1.0f);
            aiController.AdvanceAdaptiveChallenge();
            difficultySpeedMultiplier = Mathf.Lerp(
                easySpeedMultiplier,
                hardSpeedMultiplier,
                aiController.AdaptiveChallengeProgress
            );
        }

        if (isAIVsAI && playerSideAI != null && playerSideAI.Difficulty == AIDifficulty.Adaptive)
        {
            playerSideAI.Learner.ApplyOutcomeReward(playerScored ? 1.0f : -0.8f);
            playerSideAI.AdvanceAdaptiveChallenge();
        }

        if (playerScored)
            scoreManager.AddPlayerPoint();
        else
            scoreManager.AddAIPoint();

        if (scoreManager != null && !scoreManager.IsGameFinished)
            Invoke(nameof(ResetBall), pointResetDelay);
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
            StatusMessage?.Invoke("LET! Serviço tocou na rede — repetir.");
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
            BallHitNet?.Invoke();
            Debug.Log("A bola tocou na rede!");
        }

        if (collision.gameObject.CompareTag("TableSurface"))
        {
            // Ignorar choques laterais na borda da mesa (apenas o tampo superior conta como ressalto válido)
            if (collision.contacts.Length == 0 || collision.contacts[0].normal.y < 0.5f)
                return;

            if (Time.time - lastTableBounceTime < TableBounceCooldown)
                return;

            lastTableBounceTime = Time.time;
            BallHitTable?.Invoke();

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
                if (lastHitByPlayer &&
                    aiController != null &&
                    aiController.Difficulty == AIDifficulty.Adaptive)
                {
                    aiController.Learner.ObservePlayerShot(
                        lastPlayerHitPaddleX,
                        collision.contacts[0].point.x
                    );
                }
                else if (!lastHitByPlayer &&
                    isAIVsAI &&
                    playerSideAI != null &&
                    playerSideAI.Difficulty == AIDifficulty.Adaptive)
                {
                    playerSideAI.Learner.ObservePlayerShot(
                        lastAIHitPaddleX,
                        collision.contacts[0].point.x
                    );
                }
                Debug.Log("A bola ressaltou no campo do receptor.");
            }
            else
            {
                if (Time.time - lastPaddleHitTime < 0.08f)
                    return;

                string faultMessage = hitNet
                    ? "A bola bateu na rede e não passou."
                    : "A bola ressaltou no campo de quem a bateu.";
                Debug.Log($"[BallController] {faultMessage} (lastHitByPlayer={lastHitByPlayer}, ballZ={ballZ:F3}, hitNet={hitNet})");
                AwardPoint(!lastHitByPlayer, faultMessage);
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

        if (!isServe && (hitPlayerPaddle || hitAIPaddle))
        {
            bool hitOwnPaddle =
                (lastHitByPlayer && hitPlayerPaddle) ||
                (!lastHitByPlayer && hitAIPaddle);

            if (hitOwnPaddle)
            {
                // Ignorar contactos repetidos na mesma batida (raquete em movimento/rotação)
                if (!hitNet && Time.time - lastPaddleHitTime < PaddleHitCooldown)
                    return;

                AwardPoint(
                    !lastHitByPlayer,
                    "Falta: tocou na bola duas vezes seguidas."
                );
                return;
            }

            Vector3 contactPosition = collision.contacts.Length > 0
                ? collision.contacts[0].point
                : transform.position;
            bool contactOverTable =
                Mathf.Abs(contactPosition.x) <= TableHalfWidth &&
                Mathf.Abs(contactPosition.z) <= TableHalfLength;

            if (!bouncedOnReceiverSide && contactOverTable)
            {
                AwardPoint(
                    lastHitByPlayer,
                    "Falta de obstrução: o recetor tocou na bola antes do ressalto no seu campo."
                );
                return;
            }
        }

        Vector3 paddleVelocity = Vector3.zero;

        if (hitPlayerPaddle)
        {
            bouncedOnReceiverSide = false;
            lastHitByPlayer = true;
            lastPaddleHitTime = Time.time;
            lastPlayerHitPaddleX = collision.transform.position.x;
            rallyHitCount++;
            hitNet = false;
            isServe = false;

            if (playerPaddleController != null)
            {
                playerPaddleController.TriggerHitPulse();
                paddleVelocity = playerPaddleController.CurrentVelocity;
            }

            if (aiController != null && aiController.Difficulty == AIDifficulty.Adaptive)
                aiController.Learner.NotifyPlayerReturned(lastPlayerHitPaddleX);

            if (isAIVsAI && playerSideAI != null)
            {
                float rallyBoost = 1f + Mathf.Min(rallyHitCount * 0.035f, 0.75f);
                float nearAISpeed = initialSpeed * difficultySpeedMultiplier * rallyBoost;
                Vector3 nearPlannedVelocity = Vector3.zero;
                int nearChosenZone = 1;
                if (ShotPlanner.TryPlanBestShot(
                        transform.position,
                        nearAISpeed,
                        playerSideAI.PlayerPaddleX,
                        playerSideAI.Learner,
                        out nearPlannedVelocity,
                        out nearChosenZone,
                        1f))
                {
                    BallHitPaddle?.Invoke();
                    SetTrailPower(Mathf.Clamp01((rallyBoost - 1f) / 0.5f));
                    rb.linearVelocity = nearPlannedVelocity;
                    playerSideAI.Learner.RecordAIShot(nearChosenZone, playerSideAI.PlayerPaddleX);
                    Debug.Log("IA 1 (Base) planeou e devolveu a bola!");
                    return;
                }
            }

            direction = CalculateReturnDirection(collision, 1f, paddleVelocity);
            validHit = true;

            Debug.Log("Jogador devolveu a bola!");
        }
        else if (hitAIPaddle)
        {
            bouncedOnReceiverSide = false;
            lastHitByPlayer = false;
            lastPaddleHitTime = Time.time;
            lastAIHitPaddleX = collision.transform.position.x;
            rallyHitCount++;
            hitNet = false;
            isServe = false;

            if (isAIVsAI && playerSideAI != null && playerSideAI.Difficulty == AIDifficulty.Adaptive)
                playerSideAI.Learner.NotifyPlayerReturned(lastAIHitPaddleX);

            float rallyBoost = 1f + Mathf.Min(rallyHitCount * 0.035f, 0.75f);
            float aiSpeed = initialSpeed * difficultySpeedMultiplier * rallyBoost;
            Vector3 plannedVelocity = Vector3.zero;
            int chosenZone = 1;
            bool usedPlanner = aiController != null &&
                (aiController.Difficulty == AIDifficulty.Hard ||
                 aiController.Difficulty == AIDifficulty.Adaptive) &&
                ShotPlanner.TryPlanBestShot(
                    transform.position,
                    aiSpeed,
                    aiController.PlayerPaddleX,
                    aiController.Difficulty == AIDifficulty.Adaptive ? aiController.Learner : null,
                    out plannedVelocity,
                    out chosenZone);

            if (usedPlanner)
            {
                BallHitPaddle?.Invoke();
                SetTrailPower(Mathf.Clamp01((rallyBoost - 1f) / 0.5f));
                rb.linearVelocity = plannedVelocity;
                if (aiController.Difficulty == AIDifficulty.Adaptive)
                    aiController.Learner.RecordAIShot(chosenZone, aiController.PlayerPaddleX);
                Debug.Log("IA planeou e devolveu a bola!");
                return;
            }

            direction = CalculateReturnDirection(collision, -1f, Vector3.zero);
            validHit = true;

            Debug.Log("IA devolveu a bola!");
        }

        if (validHit)
        {
            BallHitPaddle?.Invoke();
            float androidPower = hitPlayerPaddle &&
                controllerReceiver != null &&
                controllerReceiver.Latest != null
                    ? Mathf.Clamp01(controllerReceiver.Latest.power)
                    : 0f;
            float pcPower = hitPlayerPaddle
                ? Mathf.Clamp01(
                    (Mathf.Max(0f, paddleVelocity.z) + Mathf.Abs(paddleVelocity.x) * 0.6f) /
                    Mathf.Max(0.5f, paddlePowerVelocityScale)
                )
                : 0f;
            float shotPower = hitPlayerPaddle ? Mathf.Max(androidPower, pcPower) : 0f;
            float rallyBoost = 1f + Mathf.Min(rallyHitCount * 0.03f, 0.55f);
            SetTrailPower(Mathf.Max(shotPower, Mathf.Clamp01((rallyBoost - 1f) / 0.5f)));

            float shotPowerMultiplier =
                (1f + shotPower * Mathf.Max(0f, maxPlayerShotPowerBonus)) * rallyBoost;

            rb.linearVelocity = direction *
                (initialSpeed * difficultySpeedMultiplier * shotPowerMultiplier);
        }
    }
    

    private Vector3 CalculateReturnDirection(
        Collision collision,
        float zDirection,
        Vector3 paddleVelocity)
    {
        // Identificar onde a bola atingiu a raquete
        float hitPosition = transform.position.x -
                            collision.transform.position.x;

        // Definir a trajectória da bola
        float hitHeight = transform.position.y -
                  collision.transform.position.y;

        // Compensar arcos mais baixos em velocidades menores para a bola cruzar sempre a rede
        float arcLift = Mathf.Lerp(0.55f, 0.45f, Mathf.InverseLerp(0.88f, 1f, difficultySpeedMultiplier));
        float lateralSpin = Mathf.Clamp(paddleVelocity.x * 0.10f, -0.35f, 0.35f);

        Vector3 direction = new Vector3(
            hitPosition * 1.5f + lateralSpin,
            arcLift + Mathf.Clamp(hitHeight * 0.5f, -0.04f, 0.15f),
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

    private void SetupTrail()
    {
        ballTrail = GetComponent<TrailRenderer>();
        if (ballTrail == null)
            ballTrail = gameObject.AddComponent<TrailRenderer>();

        ballTrail.time = 0.22f;
        ballTrail.startWidth = 0.035f;
        ballTrail.endWidth = 0.004f;
        ballTrail.minVertexDistance = 0.02f;
        ballTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ballTrail.receiveShadows = false;

        Shader trailShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (trailShader == null)
            trailShader = Shader.Find("Sprites/Default");
        if (trailShader != null)
            ballTrail.material = new Material(trailShader);

        ballTrail.colorGradient = BuildTrailGradient(0f);
    }

    private void SetTrailPower(float power)
    {
        if (ballTrail == null)
            return;

        float clamped = Mathf.Clamp01(power);
        ballTrail.startWidth = Mathf.Lerp(0.032f, 0.052f, clamped);
        ballTrail.colorGradient = BuildTrailGradient(clamped);
    }

    private static Gradient BuildTrailGradient(float power)
    {
        Color startColor = Color.Lerp(
            new Color(1f, 0.96f, 0.8f),
            new Color(1f, 0.45f, 0.12f),
            power
        );
        Color endColor = Color.Lerp(
            new Color(1f, 0.72f, 0.25f),
            new Color(0.95f, 0.18f, 0.08f),
            power
        );

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(startColor, 0f),
                new GradientColorKey(endColor, 1f)
            },
            new[]
            {
                new GradientAlphaKey(Mathf.Lerp(0.60f, 0.88f, power), 0f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        return gradient;
    }

}
