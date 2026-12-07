using UnityEngine;

public class MoveLeft : MonoBehaviour
{
    [SerializeField] int speed = 5;
    [SerializeField] float range = 1.5f;

    private Rigidbody2D rb;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        UpdateSpeed();

        float randomY = Random.Range(-range, range);

        transform.position = new Vector3(
            transform.position.x,
            transform.position.y + randomY,
            transform.position.z
        );
    }

    void FixedUpdate()
    {
        // Do not restart obstacles stopped by Game Over.
        if (rb.linearVelocity.x == 0f)
            return;

        UpdateSpeed();
    }

    private void UpdateSpeed()
    {
        rb.linearVelocity = Vector2.left
            * speed
            * TimeFlapController.WorldSpeedMultiplier;
    }

    public void DestroyPipes()
    {
        Destroy(gameObject);
    }
}