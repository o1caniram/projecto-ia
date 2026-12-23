using UnityEngine;
using UnityEngine.InputSystem;
using Gyroscope = UnityEngine.InputSystem.Gyroscope;

/// <summary>
/// Classe responsável por rastrear o movimento do dispositivo móvel e disponibilizar a posição e rotação
/// para o resto do jogo.
/// </summary>
public class MotionTracker : MonoBehaviour
{
    [Header("Integração do movimento")]
    [Tooltip("Amortecimento da velocidade (1/s). Quanto maior, mais rápido o movimento se ajusta à posição real.")]
    [SerializeField] private float velocityDamping = 1.0f;

    [Tooltip("Deslocamento máximo (metros) a partir da posição calibrada.")]
    [SerializeField] private float maxDisplacement = 0.6f;

    [Header("Detenção de repouso")]
    [Tooltip("Abaixo desta aceleração (m/s²) o dispositivo é considerado em repouso.")]
    [SerializeField] private float stillAccelerationThreshold = 0.12f;

    [Tooltip("Abaixo desta velocidade angular (rad/s) o dispositivo é considerado em repouso.")]
    [SerializeField] private float stillAngularThreshold = 0.25f;

    [Tooltip("Tempo (s) em repouso antes de zerar a velocidade")]
    [SerializeField] private float stillDuration = 0.12f;

    private LinearAccelerationSensor linearAcceleration;
    private Gyroscope gyroscope;

    private Vector2 position;
    private Vector2 velocity;
    private float angularSpeed;
    private float stillTimer;

    public Vector2 Position => position;
    public float AngularSpeed => angularSpeed;
    public bool SensorsAvailable => linearAcceleration != null;

    private void Awake()
    {
        TryEnableSensors();
    }

    private void Update()
    {
        if (linearAcceleration == null)
        {
            TryEnableSensors();
            if (linearAcceleration == null)
                return;
        }

        Vector3 acceleration = linearAcceleration.acceleration.ReadValue();
        angularSpeed = gyroscope != null ? gyroscope.angularVelocity.ReadValue().magnitude : 0f;

        float dt = Mathf.Min(Time.deltaTime, 0.05f); // limitar grandes
        if (dt <= 0f)
            return;

        Vector2 planarAcceleration = new Vector2(acceleration.x, acceleration.y);

        bool still = planarAcceleration.magnitude < stillAccelerationThreshold && angularSpeed < stillAngularThreshold;

        if (still)
            stillTimer += dt;
        else
            stillTimer = 0f;

        if (stillTimer >= stillDuration)
        {
            // Em repouso a velocidade é zerada
            velocity = Vector2.zero;
            return;
        }

        velocity += planarAcceleration * dt;
        velocity *= Mathf.Exp(-velocityDamping * dt);
        position += velocity * dt;

        if (position.magnitude > maxDisplacement)
        {
            position = position.normalized * maxDisplacement;
            velocity = Vector2.zero;
        }
    }

    public void Calibrate()
    {
        position = Vector2.zero;
        velocity = Vector2.zero;
        stillTimer = 0f;
    }

    private void TryEnableSensors()
    {
        linearAcceleration = LinearAccelerationSensor.current;
        gyroscope = Gyroscope.current;

        if (linearAcceleration != null)
        {
            InputSystem.EnableDevice(linearAcceleration);
            linearAcceleration.samplingFrequency = 60f;
        }

        if (gyroscope != null)
        {
            InputSystem.EnableDevice(gyroscope);
            gyroscope.samplingFrequency = 60f;
        }
    }
}
