using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHp = 5;
    [SerializeField] private string enemyTag = "Enemy";
    [SerializeField] private float hitCooldown = 0.5f;
    [SerializeField] private int respawnIndex = 0;

    [Header("Invincible After Respawn")]
    [SerializeField] private float respawnInvincibleTime = 1f;

    private bool      isInvincible;
    private Coroutine invincibleCo;

    private SpriteRenderer[] spriteRenderers;
    private Color[]          originalColors;

    private Transform[] respawnPoints;
    private HealthUI ui;
    private Rigidbody2D rb;
    private PlayerController controller;

    private CinemachineCamera vcam;

    private int   hp;
    private float lastHitTime;
    private bool  initialized;
    public  int   CurrentHp => hp;

    [Header("Invincible When Idle")]
    [SerializeField] private bool invincibleWhenIdle = true;
    [SerializeField] private float idleSpeedThreshold = 0f;
    [SerializeField] private float idleBlinkSpeed     = 2.5f;

    private bool      isIdleInvincible;
    private Coroutine idleInvincibleCo;

    private void Awake()
    {
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        originalColors  = new Color[spriteRenderers.Length];
        for (int i = 0; i < spriteRenderers.Length; i++)
            originalColors[i] = spriteRenderers[i] ? spriteRenderers[i].color : Color.white;

        ui         = Object.FindFirstObjectByType<HealthUI>();
        rb         = GetComponent<Rigidbody2D>();
        controller = GetComponent<PlayerController>();

        var rm = Object.FindFirstObjectByType<RespawnManager>();
        respawnPoints = rm ? rm.Points : null;

        vcam = Object.FindFirstObjectByType<CinemachineCamera>();
        RebindCamera();

        if (!initialized)
        {
            hp          = maxHp;
            initialized = true;
        }

        if (ui) ui.SetHearts(hp);

        ClampRespawnIndex();
    }

    private void Update()
    {
        if (!invincibleWhenIdle) return;

        if (isInvincible && invincibleCo != null) return;

        bool idle = IsPlayerIdle();

        if (idle && !isIdleInvincible)
        {
            StartIdleInvincible();
        }
        else if (!idle && isIdleInvincible)
        {
            StopIdleInvincible();
        }
    }

    private bool IsPlayerIdle()
    {
        float h = Input.GetAxisRaw("Horizontal");

        float speed = rb ? rb.linearVelocity.magnitude : 0f;

        return Mathf.Abs(h) < 0.01f && speed < idleSpeedThreshold;
    }

    private void StartIdleInvincible()
    {
        isIdleInvincible = true;
        isInvincible     = true;

        if (idleInvincibleCo != null) StopCoroutine(idleInvincibleCo);
        idleInvincibleCo = StartCoroutine(IdleInvincibleRoutine());
    }

    private void StopIdleInvincible()
    {
        isIdleInvincible = false;

        if (idleInvincibleCo != null)
        {
            StopCoroutine(idleInvincibleCo);
            idleInvincibleCo = null;
        }

        if (invincibleCo == null)
            isInvincible = false;

        RestoreOriginalColors();
    }

    private IEnumerator IdleInvincibleRoutine()
    {
        while (true)
        {
            Color c = Color.HSVToRGB(Mathf.Repeat(Time.time * idleBlinkSpeed, 1f), 1f, 1f);

            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] != null)
                    spriteRenderers[i].color = c;
            }

            yield return null;
        }
    }

    private void RestoreOriginalColors()
    {
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
                spriteRenderers[i].color = originalColors[i];
        }
    }


    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.collider.CompareTag(enemyTag)) Hit();
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag(enemyTag)) Hit();
    }

    private void Hit()
    {
        if (isInvincible) return;

        if (Time.time - lastHitTime < hitCooldown) return;
        lastHitTime = Time.time;

        if (hp <= 0) return;
        hp = Mathf.Max(0, hp - 1);
        if (ui) ui.SetHearts(hp);

        DamageFlashUI.I?.Play();
        AudioManager.I?.PlayHit();

        if (hp > 0) Respawn();
        else Lose();
    }

    private void Respawn()
    {
        RebindCamera();

        var p                     = GetNearestRespawnPoint();
        if (p) transform.position = p.position;

        if (rb) rb.linearVelocity = Vector2.zero;

        Physics2D.SyncTransforms();
        StartRespawnInvincible();

        RebindCamera();
    }


    public void ResetPlayer()
    {
        hp          = maxHp;
        lastHitTime = 0f;

        if (ui) ui.SetHearts(hp);

        if (controller)
        {
            controller.enabled = true;
            controller.Revive();
        }

        if (rb)
        {
            rb.linearVelocity  = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        var anim = GetComponentInChildren<Animator>();
        if (anim)
        {
            anim.Rebind();
            anim.Update(0f);
        }

        var p                     = GetNearestRespawnPoint();
        if (p) transform.position = p.position;

        Physics2D.SyncTransforms();
        StartRespawnInvincible();
    }

    public void StartRespawnInvincible()
    {
        if (invincibleCo != null) StopCoroutine(invincibleCo);
        invincibleCo = StartCoroutine(RespawnInvincibleRoutine(respawnInvincibleTime));
    }

    private IEnumerator RespawnInvincibleRoutine(float duration)
    {
        isInvincible = true;

        float start = Time.time;
        float end   = start + duration;

        // đổi màu liên tục (rainbow)
        while (Time.time < end)
        {
            float t = (Time.time - start) / duration; // 0..1
            // Hue chạy liên tục để đổi màu
            Color c = Color.HSVToRGB(Mathf.Repeat(Time.time * 2.5f, 1f), 1f, 1f);

            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] != null)
                    spriteRenderers[i].color = c;
            }

            yield return null; // mỗi frame
        }

        // trả màu gốc
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
                spriteRenderers[i].color = originalColors[i];
        }

        isInvincible = false;
        invincibleCo = null;
    }

    private void Lose()
    {
        if (ui) ui.ShowLose();
        if (controller) controller.Die();
        if (rb) rb.linearVelocity = Vector2.zero;
    }


    private void RebindCamera()
    {
        if (!vcam) vcam = Object.FindFirstObjectByType<CinemachineCamera>();
        if (vcam) vcam.Follow = transform;
    }

    public void SetRespawnIndex(int index)
    {
        respawnIndex = index;
        ClampRespawnIndex();
    }

    private Transform GetCurrentRespawnPoint()
    {
        if (respawnPoints == null || respawnPoints.Length == 0) return null;
        ClampRespawnIndex();
        return respawnPoints[respawnIndex];
    }

    private void ClampRespawnIndex()
    {
        if (respawnPoints == null || respawnPoints.Length == 0) { respawnIndex = 0; return; }
        respawnIndex = Mathf.Clamp(respawnIndex, 0, respawnPoints.Length - 1);
    }

    private Transform GetNearestRespawnPoint()
    {
        if (respawnPoints == null || respawnPoints.Length == 0)
            return null;

        Vector3 from = transform.position;
        Transform best = null;
        float bestDist = float.MaxValue;

        for (int i = 0; i < respawnPoints.Length; i++)
        {
            var t = respawnPoints[i];

            // Skip nếu transform đã bị destroy
            if (t == null) continue;

            float d = (t.position - from).sqrMagnitude;
            if (d < bestDist)
            {
                bestDist = d;
                best = t;
            }
        }

        return best;
    }



}