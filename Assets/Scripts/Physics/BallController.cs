
using UnityEngine;

public class BallController : MonoBehaviour
{
    [Header("Ball Physics")]
    [SerializeField] private float initialSpeed = 5f;

    [Header("Reset Settings")]
    [SerializeField] private float resetHeight = 0.3f;

    private Rigidbody rb;
    private Vector3 initialPosition;
    private bool isLaunched = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        initialPosition = transform.position;

        rb.useGravity = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }

    private void Update()
    {
        if (!isLaunched && Input.GetKeyDown(KeyCode.Space))
        {
            Launch();
        }

        // Verificar se a bola caiu fora do campo.
        if (isLaunched && transform.position.y < resetHeight)
        {
            Debug.Log("Bola saiu do campo. A reiniciar...");
            ResetBall();
        }
    }

    public void Launch()
    {
        if (isLaunched)
            return;

        isLaunched = true;
        rb.useGravity = true;

        Vector3 direction = new Vector3(
            Random.Range(-0.3f, 0.3f),
            0.15f,
            1f
        ).normalized;

        rb.linearVelocity = direction * initialSpeed;
    }


    public void ResetBall()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.useGravity = false;

        rb.position = initialPosition;
        transform.position = initialPosition;

        rb.Sleep();

        isLaunched = false;

        Debug.Log("Bola reiniciada com sucesso!");
    }

}
