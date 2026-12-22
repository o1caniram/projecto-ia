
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



    private void OnCollisionEnter(Collision collision)
    {
        Vector3 direction = Vector3.zero;
        bool validHit = false;

        // A bola atingiu a raquete do jogador
        if (collision.gameObject.CompareTag("PlayerPaddle"))
        {
            direction = CalculateReturnDirection(collision, 1f);
            validHit = true;

            Debug.Log("Jogador devolveu a bola!");
        }

        // A bola atingiu a raquete da IA
        else if (collision.gameObject.CompareTag("AIPaddle"))
        {
            direction = CalculateReturnDirection(collision, -1f);
            validHit = true;

            Debug.Log("IA devolveu a bola!");
        }

        if (validHit)
        {
            rb.linearVelocity = direction * initialSpeed;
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

}
