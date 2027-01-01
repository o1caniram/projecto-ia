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
    [SerializeField] private float minY = 0.82f;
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

    [Header("Controlo por Rato")]
    [SerializeField] private bool enableMouseControl = true;
    [SerializeField] private float mouseDepthStep = 0.08f;
    [SerializeField] private float attackDepthZ = -0.45f;

    [Header("Feedback Visual")]
    [SerializeField] private float basePitchX = 16f;
    [SerializeField] private float positionRollAngle = 22f;
    [SerializeField] private float positionYawAngle = 10f;
    [SerializeField] private float maxTiltAngle = 35f;
    [SerializeField] private float tiltResponsiveness = 12f;
    [SerializeField] private float hitPulseScale = 1.12f;
    [SerializeField] private float hitPulseDuration = 0.10f;

    [Header("Diagnóstico")]
    [SerializeField] private bool logDiagnostics = false;

    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private Vector3 initialScale;
    private Vector3 previousPosition;
    private Vector3 currentVelocity;
    private float mouseTargetZ;
    private bool usingMouseControl;
    private float hitPulseTimer;
    private float logTimer;

    public Vector3 CurrentVelocity => currentVelocity;

    private void Awake()
    {
        initialPosition = transform.position;
        initialRotation = transform.rotation;
        initialScale = transform.localScale;
        previousPosition = initialPosition;
        mouseTargetZ = initialPosition.z;

        if (controllerReceiver == null)
        {
            controllerReceiver =
                FindAnyObjectByType<AndroidControllerReceiver>();
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
            return;

        if (controllerReceiver != null &&
            controllerReceiver.IsConnected)
        {
            usingMouseControl = false;
            FollowController();
        }
        else
        {
            LocalInputMovement();
        }

        UpdatePaddleTilt();
        UpdateHitPulse();
    }

    public void TriggerHitPulse()
    {
        hitPulseTimer = hitPulseDuration;
    }

    public void ResetForNextPoint()
    {
        transform.position = initialPosition;
        transform.rotation = initialRotation;
        transform.localScale = initialScale;
        previousPosition = initialPosition;
        currentVelocity = Vector3.zero;
        hitPulseTimer = 0f;
        mouseTargetZ = initialPosition.z;
    }

    public void BeginNextPoint()
    {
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

    private void UpdatePaddleTilt()
    {
        if (Time.deltaTime <= 0f)
            return;

        currentVelocity = Vector3.ClampMagnitude(
            (transform.position - previousPosition) / Time.deltaTime,
            12f
        );
        float horizontalVelocity = currentVelocity.x;
        previousPosition = transform.position;

        // Direita (+X) inclina o topo para a direita e o cabo para a esquerda (Z negativo)
        float halfWidth = Mathf.Max(0.01f, (maxX - minX) * 0.5f);
        float centerX = (minX + maxX) * 0.5f;
        float normalizedX = Mathf.Clamp((transform.position.x - centerX) / halfWidth, -1f, 1f);

        float targetRollZ = Mathf.Clamp(
            -normalizedX * positionRollAngle - horizontalVelocity * 2.0f,
            -maxTiltAngle,
            maxTiltAngle
        );
        float targetYawY = -normalizedX * positionYawAngle;

        Quaternion targetRotation = initialRotation * Quaternion.Euler(basePitchX, targetYawY, targetRollZ);
        float blend = 1f - Mathf.Exp(-tiltResponsiveness * Time.deltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, blend);
    }

    private void UpdateHitPulse()
    {
        if (hitPulseTimer <= 0f)
        {
            transform.localScale = initialScale;
            return;
        }

        hitPulseTimer = Mathf.Max(0f, hitPulseTimer - Time.deltaTime);
        float progress = hitPulseDuration > 0f ? hitPulseTimer / hitPulseDuration : 0f;
        float scaleFactor = Mathf.Lerp(1f, hitPulseScale, progress);
        transform.localScale = initialScale * scaleFactor;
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

        if (movement != Vector2.zero || Mathf.Abs(depthMovement) > 0.001f)
        {
            usingMouseControl = false;

            Vector3 newPosition = transform.position;
            newPosition.x += movement.x * moveSpeed * Time.deltaTime;
            newPosition.y += movement.y * moveSpeed * Time.deltaTime;
            newPosition.z += depthMovement * depthMoveSpeed * Time.deltaTime;

            newPosition.x = Mathf.Clamp(newPosition.x, minX, maxX);
            newPosition.y = Mathf.Clamp(newPosition.y, minY, maxY);
            newPosition.z = Mathf.Clamp(newPosition.z, minZ, maxZ);

            transform.position = newPosition;
            mouseTargetZ = newPosition.z;
            return;
        }

        if (!enableMouseControl)
            return;

        Mouse mouse = Mouse.current;
        if (mouse == null || Screen.width <= 0 || Screen.height <= 0)
            return;

        Vector2 delta = mouse.delta.ReadValue();
        float scrollY = mouse.scroll.ReadValue().y;

        if (delta.sqrMagnitude > 0.01f || Mathf.Abs(scrollY) > 0.01f)
            usingMouseControl = true;

        if (!usingMouseControl)
            return;

        if (Mathf.Abs(scrollY) > 0.01f)
        {
            mouseTargetZ = Mathf.Clamp(
                mouseTargetZ + Mathf.Sign(scrollY) * mouseDepthStep,
                minZ,
                maxZ
            );
        }

        Vector2 mousePos = mouse.position.ReadValue();
        float normX = Mathf.Clamp01(mousePos.x / Screen.width);
        float normY = Mathf.Clamp01(mousePos.y / Screen.height);

        float targetX = Mathf.Lerp(minX, maxX, normX);
        float targetY = Mathf.Lerp(minY, maxY, normY);

        float smoothing = 1f - Mathf.Exp(-followSmoothing * Time.deltaTime);
        float desiredZ = mouse.rightButton.isPressed
            ? Mathf.Clamp(attackDepthZ, minZ, maxZ)
            : mouseTargetZ;

        Vector3 smoothed = transform.position;
        smoothed.x = Mathf.Lerp(smoothed.x, targetX, smoothing);
        smoothed.y = Mathf.Lerp(smoothed.y, targetY, smoothing);
        smoothed.z = Mathf.Lerp(smoothed.z, desiredZ, smoothing);
        transform.position = smoothed;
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
