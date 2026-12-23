
using UnityEngine;
using UnityEngine.InputSystem;
using Gyroscope = UnityEngine.InputSystem.Gyroscope;

public class MotionTracker : MonoBehaviour
{
    [Header("Orientation Settings")]
    [SerializeField] private float maxTiltAngle = 25f;
    [SerializeField] private float smoothing = 12f;
    [SerializeField] private float deadzone = 0.03f;

    private AttitudeSensor attitudeSensor;

    private Quaternion calibrationRotation;

    private Vector2 position;

    private bool calibrated;

    public Vector2 Position => position;

    private Accelerometer accelerometer;

    private Gyroscope gyroscope;

    public bool SensorsAvailable => attitudeSensor != null;

    public Vector3 Acceleration =>
    accelerometer != null
        ? accelerometer.acceleration.ReadValue()
        : Vector3.zero;

    public Vector3 AngularSpeed =>
        gyroscope != null
            ? gyroscope.angularVelocity.ReadValue()
            : Vector3.zero;

    private void Awake()
    {
        TryEnableSensor();
    }

    private void Start()
    {
        Calibrate();
    }

    private void Update()
    {
        if (attitudeSensor == null)
        {
            TryEnableSensor();
            return;
        }

        if (!calibrated)
            return;

        // 1. Obter a orientação actual.
        Quaternion currentRotation =
            attitudeSensor.attitude.ReadValue();

        // 2. Calcular a diferença relativamente à calibração.
        Quaternion relativeRotation =
            Quaternion.Inverse(calibrationRotation) * currentRotation;

        // 3. Extrair os ângulos de inclinação.
        Vector3 angles = relativeRotation.eulerAngles;

        float roll = Mathf.DeltaAngle(0f, angles.z);
        float pitch = Mathf.DeltaAngle(0f, angles.x);

        // 4. Converter os ângulos em valores normalizados.
        float targetX = Mathf.Clamp(
            -roll / maxTiltAngle, -1f, 1f
        );

        float targetY = Mathf.Clamp(
            -pitch / maxTiltAngle, -1f, 1f
        );

        // 5. Aplicar zona morta.
        targetX = ApplyDeadZone(targetX);
        targetY = ApplyDeadZone(targetY);

        Vector2 targetPosition = new Vector2(targetX, targetY);

        // 6. Suavizar o movimento.
        float factor = 1f - Mathf.Exp(-smoothing * Time.deltaTime);

        position = Vector2.Lerp(
            position,
            targetPosition,
            factor
        );
    }

    private float ApplyDeadZone(float value)
    {
        if (Mathf.Abs(value) < deadzone)
            return 0f;

        return Mathf.Sign(value) *
            (Mathf.Abs(value) - deadzone) / (1f - deadzone);
    }

    public void Calibrate()
    {
        if (attitudeSensor == null)
            TryEnableSensor();

        if (attitudeSensor == null)
        {
            Debug.LogWarning(
                "[MotionTracker] AttitudeSensor não disponível."
            );

            return;
        }

        calibrationRotation =
            attitudeSensor.attitude.ReadValue();

        position = Vector2.zero;
        calibrated = true;

        Debug.Log("[MotionTracker] Calibração concluída.");
    }

    private void TryEnableSensor()
    {
        attitudeSensor = AttitudeSensor.current;

        if (attitudeSensor == null)
            return;

        InputSystem.EnableDevice(attitudeSensor);

        attitudeSensor.samplingFrequency = 60;

        accelerometer = Accelerometer.current;
        if (accelerometer != null)
            InputSystem.EnableDevice(accelerometer);

        gyroscope = Gyroscope.current;
        if (gyroscope != null)
            InputSystem.EnableDevice(gyroscope);
    }
}
