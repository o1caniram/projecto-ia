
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
    private bool lastHitByPlayer = false;
    private ScoreManager scoreManager;
    private bool touchedOpponentSide = false;
    private bool hitNet = false;
    private bool isServe = true;
    private bool touchedOwnSide = false;
    private bool serveBouncedOnOwnSide = false;
    private bool pointAlreadyAwarded = false;

    private void Awake()
    {
        scoreManager = FindFirstObjectByType<ScoreManager>();

        rb = GetComponent<Rigidbody>();

        initialPosition = transform.position;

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
        if (!isLaunched &&
            !scoreManager.IsGameFinished &&
            Input.GetKeyDown(KeyCode.Space))
        {
            Launch();
        }

        // Verificar se a bola caiu fora do campo.
        if (isLaunched && !pointAlreadyAwarded && transform.position.y < resetHeight)
        {
            Debug.Log("Bola saiu do campo!");

            if (touchedOpponentSide)
            {
                if (lastHitByPlayer)
                {
                    pointAlreadyAwarded = true;
                    scoreManager.AddPlayerPoint();
                }
                else
                {
                    pointAlreadyAwarded = true;
                    scoreManager.AddAIPoint();
                }
            }
            else
            {
                if (lastHitByPlayer)
                {
                    pointAlreadyAwarded = true;
                    scoreManager.AddAIPoint();
                }
                else
                {
                    pointAlreadyAwarded = true;
                    scoreManager.AddPlayerPoint();
                }
            }

            ResetBall();
        }
    }

    public void Launch()
    {
        if (isLaunched || scoreManager.IsGameFinished)
            return;

        isLaunched = true;
        lastHitByPlayer = true;
        isServe = true;
        hitNet = false;
        touchedOpponentSide = false;
        touchedOwnSide = false;
        serveBouncedOnOwnSide = false;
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
        pointAlreadyAwarded = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.useGravity = false;

        rb.position = initialPosition;
        transform.position = initialPosition;

        rb.Sleep();

        isServe = true;
        hitNet = false;
        touchedOpponentSide = false;
        touchedOwnSide = false;
        serveBouncedOnOwnSide = false;
        isLaunched = false;

        Debug.Log("Bola reiniciada com sucesso!");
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

            // A bola foi rebatida pelo jogador
            if (lastHitByPlayer)
            {
                if (ballZ < 0 && isServe)
                {
                    serveBouncedOnOwnSide = true;
                    Debug.Log("Serviço: a bola tocou no campo do jogador!");
                }
                else if (ballZ > 0)
                {
                    if (isServe)
                    {
                        if (hitNet)
                        {
                            Debug.Log("LET! Serviço tocou na rede. Repetir serviço.");
                            ResetBall();
                            return;
                        }

                        isServe = false;
                    }

                    touchedOpponentSide = true;
                    Debug.Log("A bola tocou no campo da IA!");
                }
                else
                {
                    touchedOwnSide = true;
                    Debug.Log("A bola voltou ao campo do jogador!");

                    pointAlreadyAwarded = true;
                    scoreManager.AddAIPoint();
                    ResetBall();
                    return;
                }
            }
            // A bola foi rebatida pela IA
            else
            {
                if (ballZ < 0)
                {
                    touchedOpponentSide = true;
                    Debug.Log("A bola tocou no campo do jogador!");
                }
                else
                {
                    touchedOwnSide = true;
                    Debug.Log("A bola voltou ao campo do jogador!");

                    pointAlreadyAwarded = true;
                    scoreManager.AddPlayerPoint();
                    ResetBall();
                    return;
                }
            }
        }

        // A bola atingiu a raquete do jogador
        if (collision.gameObject.CompareTag("PlayerPaddle"))
        {
            touchedOpponentSide = false;
            lastHitByPlayer = true;
            hitNet = false;
            isServe = false;

            direction = CalculateReturnDirection(collision, 1f);
            validHit = true;

            Debug.Log("Jogador devolveu a bola!");
        }

        // A bola atingiu a raquete da IA
        else if (collision.gameObject.CompareTag("AIPaddle"))
        {
            touchedOpponentSide = false;
            lastHitByPlayer = false;
            hitNet = false;
            isServe = false;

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

    public void StartNewMatch()
    {
        scoreManager.ResetMatch();
        ResetBall();

        Debug.Log("Nova partida iniciada!");
    }

}
