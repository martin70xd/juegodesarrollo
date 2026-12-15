using System.Collections;
using UnityEngine;

/// <summary>
/// Jugador en modo cenital para la pelea del jefe: se mueve en 8 direcciones,
/// sin gravedad, y recibe daño de las balas.
/// </summary>
public class TopDownPlayer : MonoBehaviour
{
    [Header("Movimiento")]
    public float velocidad = 7f;
    public float aceleracion = 110f;
    public float frenado = 130f;

    [Header("Vida")]
    public int vidaMaxima = 3;
    public float invulnerabilidad = 1f;

    [Header("Referencias")]
    public SpriteRenderer sprite;
    public Animator anim;
    public BossArena arena;

    private Rigidbody2D rb;
    private int vida;
    private float invulnerableHasta;
    private Vector2 movimiento;

    public int Vida => vida;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        if (anim == null) anim = GetComponent<Animator>();
        if (arena == null) arena = FindFirstObjectByType<BossArena>();

        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        vida = vidaMaxima;
        if (arena != null) arena.ActualizarVida(vida, vidaMaxima);
    }

    private void Update()
    {
        movimiento = new Vector2(KeyBinds.Horizontal(), KeyBinds.Vertical());
        if (movimiento.sqrMagnitude > 1f) movimiento.Normalize();

        if (sprite != null)
        {
            if (movimiento.x > 0.1f) sprite.flipX = false;
            else if (movimiento.x < -0.1f) sprite.flipX = true;
        }

        if (anim != null && rb != null)
        {
            anim.SetFloat("Speed", rb.linearVelocity.magnitude);
            anim.SetBool("IsGrounded", true);   // en cenital nunca está en el aire
        }
    }

    private void FixedUpdate()
    {
        Vector2 objetivo = movimiento * velocidad;
        float tasa = movimiento.sqrMagnitude > 0.01f ? aceleracion : frenado;
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, objetivo, tasa * Time.fixedDeltaTime);
    }

    public void RecibirDano(int cantidad)
    {
        if (Time.time < invulnerableHasta) return;

        invulnerableHasta = Time.time + invulnerabilidad;
        vida = Mathf.Max(0, vida - cantidad);

        if (arena != null) arena.ActualizarVida(vida, vidaMaxima);
        AudioManager.Instancia?.SonarDano();
        CameraTracker.Sacudir(0.16f, 0.16f);

        if (vida <= 0)
        {
            if (arena != null) arena.JugadorMuerto();
            return;
        }

        StartCoroutine(Parpadear());
    }

    private IEnumerator Parpadear()
    {
        float fin = Time.time + invulnerabilidad;
        while (Time.time < fin)
        {
            if (sprite != null) sprite.color = new Color(1f, 0.4f, 0.4f, 0.6f);
            yield return new WaitForSeconds(0.08f);
            if (sprite != null) sprite.color = Color.white;
            yield return new WaitForSeconds(0.08f);
        }

        if (sprite != null) sprite.color = Color.white;
    }
}
