using UnityEngine;

public class FallingRespawnPlatform : MonoBehaviour
{
    Rigidbody2D rb;
    Collider2D col;
    SpriteRenderer sr;

    Vector3 startPos;
    bool triggered = false;

    public float fallDelay = 0.15f;
    public float destroyDelay = 1.2f;
    public float respawnTime = 7f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();

        startPos = transform.position;

        ResetPlatform();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (triggered) return;
        if (!collision.gameObject.CompareTag("Player")) return;

        if (collision.relativeVelocity.y <= 0)
        {
            triggered = true;
            Invoke(nameof(StartFalling), fallDelay);
        }
    }

    void StartFalling()
    {
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 3f;

        Invoke(nameof(HidePlatform), destroyDelay);
    }

    void HidePlatform()
    {
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;

        col.enabled = false;
        sr.enabled = false;

        Invoke(nameof(RespawnPlatform), respawnTime);
    }

    void RespawnPlatform()
    {
        transform.position = startPos;
        ResetPlatform();
    }

    void ResetPlatform()
    {
        triggered = false;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0;
        rb.bodyType = RigidbodyType2D.Kinematic;

        col.enabled = true;
        sr.enabled = true;
    }
}
