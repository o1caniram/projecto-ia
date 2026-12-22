using UnityEngine;

public class PaddleController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 4f;

    [Header("Horizontal Limits")]
    [SerializeField] private float minX = -0.68f;
    [SerializeField] private float maxX = 0.68f;

    [Header("Vertical Limits")]
    [SerializeField] private float minY = 0.86f;
    [SerializeField] private float maxY = 1.25f;

    private void Update()
    {
        float horizontalInput = 0f;
        float verticalInput = 0f;

        // Movimento horizontal
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            horizontalInput = -1f;

        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            horizontalInput = 1f;

        // Movimento vertical
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
            verticalInput = 1f;

        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
            verticalInput = -1f;

        Vector2 movement = new Vector2(
            horizontalInput,
            verticalInput
        ).normalized;

        Vector3 newPosition = transform.position;

        newPosition.x += movement.x * moveSpeed * Time.deltaTime;
        newPosition.y += movement.y * moveSpeed * Time.deltaTime;

        // Respeitar os limites
        newPosition.x = Mathf.Clamp(newPosition.x, minX, maxX);
        newPosition.y = Mathf.Clamp(newPosition.y, minY, maxY);

        transform.position = newPosition;
    }
}
