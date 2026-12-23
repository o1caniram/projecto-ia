using UnityEngine;
using System;

public class PaddleController : MonoBehaviour
{
    [Header("Definições de movimento")]
    [SerializeField] private float moveSpeed = 4f;

    [Header("Limites de movimento")]
    [SerializeField] private float minX = -0.68f;
    [SerializeField] private float maxX = 0.68f;
    [SerializeField] private float minY = 0.86f;
    [SerializeField] private float maxY = 1.25f;

    [Header("Controlador Android")]
    [SerializeField] private AndroidControllerReceiver controllerReceiver;

    [Tooltip("Inverter o movimento horizontal.")]
    [SerializeField] private bool invertX = false;

    [Tooltip("Inverter o movimento vertical.")]
    [SerializeField] private bool invertY = true;

    [Tooltip("Zona morta para evitar pequenos movimentos involuntários.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float deadZone = 0.05f;

    [Tooltip("Velocidade de resposta da raquete. Maior = mais rápido.")]
    [SerializeField] private float followSmoothing = 18f;

    [Header("Diagnóstico")]
    [SerializeField] private bool logDiagnostics = true;

    private float logTimer;

    private void Awake()
    {
        if (controllerReceiver == null)
        {
            controllerReceiver =
                FindFirstObjectByType<AndroidControllerReceiver>();
        }
    }

    private void Update()
    {
        if (controllerReceiver != null &&
            controllerReceiver.IsConnected)
        {
            FollowController();
        }
        else
        {
            KeyboardMovement();
        }
    }

    private void FollowController()
    {
        ControllerPacket packet = controllerReceiver.Latest;

        // Aplicar zona morta
        float inputX = ApplyDeadZone(packet.x);
        float inputY = ApplyDeadZone(packet.y);

        // Inverter eixos, se necessário
        if (invertX)
            inputX = -inputX;

        if (invertY)
            inputY = -inputY;

        // Converter valores normalizados em posições do jogo
        float targetX = Mathf.Lerp(
            minX,
            maxX,
            (inputX + 1f) * 0.5f
        );

        float targetY = Mathf.Lerp(
            minY,
            maxY,
            (inputY + 1f) * 0.5f
        );

        // Suavizar o movimento
        float smoothing = 1f -
            Mathf.Exp(-followSmoothing * Time.deltaTime);

        Vector3 newPosition = transform.position;

        newPosition.x = Mathf.Lerp(
            newPosition.x,
            targetX,
            smoothing
        );

        newPosition.y = Mathf.Lerp(
            newPosition.y,
            targetY,
            smoothing
        );

        transform.position = newPosition;

        LogSample(packet, targetX, targetY);
    }

    private float ApplyDeadZone(float value)
    {
        value = Mathf.Clamp(value, -1f, 1f);

        if (Mathf.Abs(value) < deadZone)
            return 0f;

        return Mathf.Sign(value) *
            (Mathf.Abs(value) - deadZone) /
            (1f - deadZone);
    }

    private void KeyboardMovement()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector2 movement = new Vector2(
            horizontal,
            vertical
        ).normalized;

        Vector3 newPosition = transform.position;

        newPosition.x += movement.x * moveSpeed * Time.deltaTime;
        newPosition.y += movement.y * moveSpeed * Time.deltaTime;

        newPosition.x = Mathf.Clamp(newPosition.x, minX, maxX);
        newPosition.y = Mathf.Clamp(newPosition.y, minY, maxY);

        transform.position = newPosition;
    }

    private void LogSample(
        ControllerPacket packet,
        float targetX,
        float targetY)
    {
        if (!logDiagnostics)
            return;

        logTimer += Time.deltaTime;

        if (logTimer < 0.2f)
            return;

        logTimer = 0f;

        Debug.Log(
            $"[Paddle] seq={packet.seq} " +
            $"input=({packet.x:F3},{packet.y:F3}) " +
            $"target=({targetX:F2},{targetY:F2}) " +
            $"position=({transform.position.x:F2}," +
            $"{transform.position.y:F2})"
        );
    }
}
