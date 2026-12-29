using UnityEngine;
using UnityEngine.InputSystem;

public class PaddleController : MonoBehaviour
{
    [Header("Definições de movimento")]
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float depthMoveSpeed = 1.5f;

    [Header("Limites de movimento")]
    [SerializeField] private float minX = -0.68f;
    [SerializeField] private float maxX = 0.68f;
    [SerializeField] private float minY = 0.86f;
    [SerializeField] private float maxY = 1.25f;

    [Header("Limites de profundidade")]
    [SerializeField] private float minZ = -1.34f;
    [SerializeField] private float maxZ = -0.08f;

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

    private Vector3 initialPosition;
    private bool waitingForNextPoint;
    private float logTimer;

    private void Awake()
    {
        initialPosition = transform.position;

        if (controllerReceiver == null)
        {
            controllerReceiver =
                FindAnyObjectByType<AndroidControllerReceiver>();
        }
    }

    private void Update()
    {
        if (waitingForNextPoint)
            return;

        if (controllerReceiver != null &&
            controllerReceiver.IsConnected)
        {
            FollowController();
        }
        else
        {
            LocalInputMovement();
        }
    }

    public void ResetForNextPoint()
    {
        waitingForNextPoint = true;
        transform.position = initialPosition;
    }

    public void BeginNextPoint()
    {
        waitingForNextPoint = false;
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
        float targetZ = Mathf.Lerp(
            minZ,
            maxZ,
            (Mathf.Clamp(packet.z, -1f, 1f) + 1f) * 0.5f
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

        newPosition.z = Mathf.Lerp(
            newPosition.z,
            targetZ,
            smoothing
        );

        transform.position = newPosition;

        LogSample(packet, targetX, targetY, targetZ);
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

    private void LocalInputMovement()
    {
        Vector2 movement = ReadMovementInput();
        float depthMovement = ReadDepthInput();

        Vector3 newPosition = transform.position;

        newPosition.x += movement.x * moveSpeed * Time.deltaTime;
        newPosition.y += movement.y * moveSpeed * Time.deltaTime;
        newPosition.z += depthMovement * depthMoveSpeed * Time.deltaTime;

        newPosition.x = Mathf.Clamp(newPosition.x, minX, maxX);
        newPosition.y = Mathf.Clamp(newPosition.y, minY, maxY);
        newPosition.z = Mathf.Clamp(newPosition.z, minZ, maxZ);

        transform.position = newPosition;
    }

    private float ReadDepthInput()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            float keyboardDepth =
                (keyboard.eKey.isPressed ? 1f : 0f) -
                (keyboard.qKey.isPressed ? 1f : 0f);

            if (keyboardDepth != 0f)
                return keyboardDepth;
        }

        Gamepad gamepad = Gamepad.current;
        return gamepad != null
            ? Mathf.Clamp(gamepad.rightStick.ReadValue().y, -1f, 1f)
            : 0f;
    }

    private Vector2 ReadMovementInput()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            Vector2 keyboardMovement = new Vector2(
                (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) -
                (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f),
                (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f) -
                (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f)
            );

            if (keyboardMovement != Vector2.zero)
                return Vector2.ClampMagnitude(keyboardMovement, 1f);
        }

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
            return Vector2.ClampMagnitude(gamepad.leftStick.ReadValue(), 1f);

        Joystick joystick = Joystick.current;
        if (joystick != null)
            return Vector2.ClampMagnitude(joystick.stick.ReadValue(), 1f);

        return Vector2.zero;
    }

    private void LogSample(
        ControllerPacket packet,
        float targetX,
        float targetY,
        float targetZ)
    {
        if (!logDiagnostics)
            return;

        logTimer += Time.deltaTime;

        if (logTimer < 0.2f)
            return;

        logTimer = 0f;

        Debug.Log(
            $"[Paddle] seq={packet.seq} " +
            $"input=({packet.x:F3},{packet.y:F3},{packet.z:F3}) " +
            $"power={packet.power:F2} " +
            $"target=({targetX:F2},{targetY:F2},{targetZ:F2}) " +
            $"position=({transform.position.x:F2}," +
            $"{transform.position.y:F2},{transform.position.z:F2})"
        );
    }
}
