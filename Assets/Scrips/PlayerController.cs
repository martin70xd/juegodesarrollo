using System.Collections;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Velocidades de Movimiento")]
    [SerializeField] private float walkSpeed = 7f;
    [SerializeField] private float sprintSpeed = 12f;

    [Header("Salto y Gravedad")]
    [SerializeField] private float jumpForce = 16f;
    [SerializeField] private float baseGravity = 3f;
    [SerializeField] private float fallMultiplier = 2.5f;
    [SerializeField] private float lowJumpMultiplier = 2f;
    [SerializeField] private float jumpCooldown = 0.2f;

    [Header("Detección de Suelo")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float checkRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Salud y Respawn")]
    [SerializeField] private int maxHealth = 3;
    private int currentHealth;
    private Vector3 respawnPoint;
    private VidaUI vidaUI;

    [Header("Efecto Knockback (Retroceso)")]
    [SerializeField] private Vector2 knockbackForce = new Vector2(7f, 9f);
    [SerializeField] private float knockbackDuration = 0.25f;
    private bool isKnocked;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator anim;
    private float horizontalInput;
    private bool isGrounded;
    private bool canJump = true;
    private bool isSprinting;
    private bool jumpRequested;
    private float nextJumpTime;

    void Awake()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 240;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        vidaUI = FindFirstObjectByType<VidaUI>();

        rb.gravityScale = baseGravity;
        respawnPoint = transform.position;
        currentHealth = maxHealth;

        vidaUI?.ActualizarVida(currentHealth);
    }

    void Update()
    {
        if (isKnocked) return;

        horizontalInput = Input.GetAxisRaw("Horizontal");
        isSprinting = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        if (spriteRenderer != null)
        {
            if (horizontalInput > 0.01f)
            {
                spriteRenderer.flipX = false;
            }
            else if (horizontalInput < -0.01f)
            {
                spriteRenderer.flipX = true;
            }
        }

        if (Input.GetButtonDown("Jump") && canJump && Time.time >= nextJumpTime)
        {
            jumpRequested = true;
        }

        AjustarGravedad();
    }

    void FixedUpdate()
    {
        if (isKnocked) return;

        if (groundCheck != null)
        {
            isGrounded = Physics2D.OverlapCircle(groundCheck.position, checkRadius, groundLayer);
        }

        // Solo habilita volver a saltar si está en el suelo, no está subiendo y pasó el cooldown
        if (isGrounded && rb.linearVelocity.y <= 0.05f && Time.time >= nextJumpTime)
        {
            canJump = true;
        }
        else if (!isGrounded)
        {
            canJump = false;
        }

        float currentSpeed = isSprinting ? sprintSpeed : walkSpeed;
        rb.linearVelocity = new Vector2(horizontalInput * currentSpeed, rb.linearVelocity.y);

        if (jumpRequested)
        {
            if (canJump)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                canJump = false;
                isGrounded = false;
                nextJumpTime = Time.time + jumpCooldown;
            }
            jumpRequested = false;
        }

        if (anim != null)
        {
            anim.SetFloat("Speed", Mathf.Abs(rb.linearVelocity.x));
            anim.SetBool("IsGrounded", isGrounded);
        }
    }

    private void AjustarGravedad()
    {
        if (rb.linearVelocity.y < -0.1f)
        {
            rb.gravityScale = baseGravity * fallMultiplier;
        }
        else if (rb.linearVelocity.y > 0.1f && !Input.GetButton("Jump"))
        {
            rb.gravityScale = baseGravity * lowJumpMultiplier;
        }
        else
        {
            rb.gravityScale = baseGravity;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Hazard"))
        {
            if (collision.gameObject.name.Contains("DeathZone"))
            {
                Respawn();
            }
            else
            {
                float direccionX = transform.position.x < collision.transform.position.x ? -1f : 1f;
                RecibirDano(1, direccionX);
            }
        }
    }

    public void RecibirDano(int cantidad, float direccionX)
    {
        if (isKnocked) return;

        currentHealth -= cantidad;
        Debug.Log("Vida actual: " + currentHealth);
        vidaUI?.ActualizarVida(currentHealth);

        if (currentHealth <= 0)
        {
            Respawn();
        }
        else
        {
            StartCoroutine(AplicarKnockback(direccionX));
        }
    }

    private IEnumerator AplicarKnockback(float direccionX)
    {
        isKnocked = true;

        rb.linearVelocity = Vector2.zero;
        rb.linearVelocity = new Vector2(direccionX * knockbackForce.x, knockbackForce.y);

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.red;
        }

        yield return new WaitForSeconds(knockbackDuration);

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
        }

        isKnocked = false;
    }

    public void Respawn()
    {
        StopAllCoroutines();
        isKnocked = false;
        canJump = true;

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
        }

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        transform.position = respawnPoint;
        currentHealth = maxHealth;

        vidaUI?.ActualizarVida(currentHealth);
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, checkRadius);
        }
    }
}