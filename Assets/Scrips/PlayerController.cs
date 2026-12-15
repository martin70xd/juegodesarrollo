using System.Collections;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Modo de control")]
    [Tooltip("Control estilo Rayman: aceleración, coyote time, buffer de salto, pared y planeo.")]
    [SerializeField] private bool feelAvanzado = false;

    [Header("Velocidades de Movimiento")]
    [SerializeField] private float walkSpeed = 7f;
    [SerializeField] private float sprintSpeed = 12f;

    [Header("Deslizamiento")]
    [Tooltip("Velocidad del envión al deslizarse")]
    [SerializeField] private float velocidadDeslizamiento = 11f;
    [Tooltip("Cuánto dura el deslizamiento (segundos): no dura mientras se tiene apretada la tecla")]
    [SerializeField] private float duracionDeslizamiento = 0.6f;
    [Tooltip("Espera mínima entre un deslizamiento y el siguiente (segundos)")]
    [SerializeField] private float enfriamientoDeslizamiento = 0.25f;
    [Tooltip("Alto del colisionador cuando va agachado (0.55 deja pasar por huecos de 1 bloque)")]
    [SerializeField] private float alturaAgachado = 0.55f;

    [Header("Deslizamiento - efecto visual")]
    [Range(0f, 0.6f)]
    [Tooltip("Cuánto se achica de alto el sprite mientras se desliza")]
    [SerializeField] private float aplastadoDeslizamiento = 0.35f;
    [Range(0f, 0.5f)]
    [Tooltip("Cuánto se estira de ancho el sprite mientras se desliza")]
    [SerializeField] private float estiradoDeslizamiento = 0.2f;
    [Tooltip("Grados de inclinación hacia atrás")]
    [SerializeField] private float inclinacionDeslizamiento = 18f;
    [Tooltip("Levantar chispas del piso al arrancar el deslizamiento")]
    [SerializeField] private bool chispasDeslizamiento = true;
    [SerializeField] private Color colorChispas = new Color(0.45f, 1f, 0.85f, 0.9f);

    [Header("Feel (solo modo avanzado)")]
    [SerializeField] private float aceleracion = 85f;
    [SerializeField] private float frenado = 110f;
    [SerializeField] private float controlAereo = 0.65f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBuffer = 0.12f;
    [SerializeField] private float multiplicadorApex = 0.75f;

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

    [Header("Pared y Planeo (solo modo avanzado)")]
    [SerializeField] private float distanciaPared = 0.38f;
    [SerializeField] private float velocidadDeslizar = 2.5f;
    [SerializeField] private Vector2 fuerzaSaltoPared = new Vector2(9f, 14f);
    [SerializeField] private float velocidadPlaneo = 2.2f;
    [SerializeField] private float duracionPlaneo = 2.5f;

    [Header("Salud y Respawn")]
    [SerializeField] private int maxHealth = 3;
    private int currentHealth;
    private Vector3 respawnPoint;
    private VidaUI vidaUI;

    [Header("Daño")]
    [SerializeField] private Vector2 knockbackForce = new Vector2(7f, 9f);
    [SerializeField] private float knockbackDuration = 0.25f;
    [SerializeField] private float invulnerabilidad = 1.2f;
    [SerializeField] private float congeladoImpacto = 0.06f;
    private bool isKnocked;
    private float invulnerableHasta;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator anim;
    private float horizontalInput;
    private bool isGrounded;
    private bool canJump = true;
    private bool isSprinting;
    private bool jumpRequested;
    private float nextJumpTime;

    // Estado del feel avanzado
    private float ultimoEnSuelo = -10f;
    private float ultimoSaltoPulsado = -10f;
    private int direccionPared;
    private bool deslizandoPared;
    private bool planeando;
    private float planeoTiempo;
    private bool estabaEnSuelo;
    private float mitadAncho = 0.5f;
    private bool tieneParamPared;
    private bool tieneParamCaida;
    private bool tieneParamAgachado;
    private bool tieneParamDano;
    private bool deslizandoSuelo;
    private bool agachadoPorTecho;
    private CapsuleCollider2D capsula;
    private Vector2 tamanoNormal;
    private Vector2 offsetNormal;
    private DeslizamientoFX efectoDeslizamiento;
    private float deslizamientoHasta;
    private float proximoDeslizamiento;
    private float direccionDeslizamiento;

    void Awake()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 240;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        // El sprite vive en un hijo "Visual" (así se puede animar sin tocar el collider)
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        anim = GetComponent<Animator>();
        vidaUI = FindFirstObjectByType<VidaUI>();
        tieneParamPared = TieneParametro("IsWallSliding");
        tieneParamCaida = TieneParametro("Falling");
        tieneParamAgachado = TieneParametro("Crouch");
        tieneParamDano = TieneParametro("Hurt");

        // Ancho real del collider, para medir bien la distancia a las paredes
        if (TryGetComponent(out Collider2D collider)) mitadAncho = collider.bounds.extents.x;

        rb.gravityScale = baseGravity;
        respawnPoint = transform.position;
        currentHealth = maxHealth;

        vidaUI?.ActualizarVida(currentHealth);

        // Colisionador: se guarda el tamaño de pie para poder achicarlo al deslizarse
        if (TryGetComponent(out CapsuleCollider2D capsulaJugador))
        {
            capsula = capsulaJugador;
            tamanoNormal = capsula.size;
            offsetNormal = capsula.offset;
        }

        // Efecto visual del deslizamiento: aplastado del sprite y chispas.
        efectoDeslizamiento = GetComponent<DeslizamientoFX>();
        if (efectoDeslizamiento == null) efectoDeslizamiento = gameObject.AddComponent<DeslizamientoFX>();

        efectoDeslizamiento.visual = spriteRenderer;
        efectoDeslizamiento.aplastado = aplastadoDeslizamiento;
        efectoDeslizamiento.estirado = estiradoDeslizamiento;
        efectoDeslizamiento.inclinacion = inclinacionDeslizamiento;
        efectoDeslizamiento.chispas = chispasDeslizamiento;
        efectoDeslizamiento.colorChispas = colorChispas;
    }

    void Update()
    {
        if (isKnocked) return;

        horizontalInput = KeyBinds.Horizontal();
        isSprinting = KeyBinds.Corriendo;

        ActualizarDeslizamiento();
        ActualizarAltura();

        if (efectoDeslizamiento != null)
            efectoDeslizamiento.Actualizar(deslizandoSuelo || agachadoPorTecho, direccionDeslizamiento);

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

        bool saltoPulsado = KeyBinds.SaltarPulsado;

        if (feelAvanzado)
        {
            // Buffer de salto: se recuerda el toque para perdonar el timing
            if (saltoPulsado) ultimoSaltoPulsado = Time.time;
            if (saltoPulsado) jumpRequested = true;

            // Planeo: mantener el salto mientras cae (pelo helicóptero de Rayman)
            bool mantieneSalto = KeyBinds.SaltarMantenido;
            ActualizarPlaneo(mantieneSalto);
        }
        else if (saltoPulsado && canJump && Time.time >= nextJumpTime)
        {
            jumpRequested = true;
        }

        AjustarGravedad();
    }

    void FixedUpdate()
    {
        if (isKnocked) return;

        DetectarSuelo();

        if (isGrounded && !estabaEnSuelo) AudioManager.Instancia?.SonarAterrizaje();
        estabaEnSuelo = isGrounded;

        if (isGrounded && Mathf.Abs(rb.linearVelocity.x) > 1f)
            AudioManager.Instancia?.SonarPaso(Mathf.Abs(rb.linearVelocity.x));

        if (feelAvanzado)
        {
            DetectarPared();
            MoverAvanzado();
            ResolverSaltoAvanzado();
        }
        else
        {
            MoverClasico();
            ResolverSaltoClasico();
        }

        if (anim != null)
        {
            anim.SetFloat("Speed", Mathf.Abs(rb.linearVelocity.x));
            anim.SetBool("IsGrounded", isGrounded);
            if (tieneParamPared) anim.SetBool("IsWallSliding", deslizandoPared);
            if (tieneParamCaida) anim.SetBool("Falling", rb.linearVelocity.y < -0.5f);
            if (tieneParamAgachado) anim.SetBool("Crouch", deslizandoSuelo);
        }
    }

    private bool TieneParametro(string nombre)
    {
        if (anim == null) return false;

        foreach (AnimatorControllerParameter parametro in anim.parameters)
            if (parametro.name == nombre) return true;

        return false;
    }

    // ------------------------------------------------------------- clásico

    private void MoverClasico()
    {
        // Solo habilita volver a saltar si está en el suelo, no está subiendo y pasó el cooldown
        if (isGrounded && rb.linearVelocity.y <= 0.05f && Time.time >= nextJumpTime)
        {
            canJump = true;
        }
        else if (!isGrounded)
        {
            canJump = false;
        }

        if (deslizandoSuelo)
        {
            // Durante el envión manda la dirección con la que arrancó el deslizamiento
            rb.linearVelocity = new Vector2(direccionDeslizamiento * velocidadDeslizamiento, rb.linearVelocity.y);
            return;
        }

        float currentSpeed = isSprinting ? sprintSpeed : walkSpeed;
        rb.linearVelocity = new Vector2(horizontalInput * currentSpeed, rb.linearVelocity.y);
    }

    /// Deslizarse: un envión corto, no un estado que dure mientras se aprieta.
    /// Arranca con su tecla (C) solo si está en el piso y viene en movimiento,
    /// y se corta solo: al terminar la duración, al saltar o al dejar el piso.
    private void ActualizarDeslizamiento()
    {
        // Un frame sin tocar el piso no corta el envión: el chequeo puede parpadear
        // al achicar el colisionador. Se da un margen chico.
        if (!isGrounded && Time.time > ultimoEnSuelo + 0.12f)
        {
            deslizandoSuelo = false;
            return;
        }

        if (deslizandoSuelo && Time.time >= deslizamientoHasta)
            deslizandoSuelo = false;

        if (deslizandoSuelo) return;
        if (!KeyBinds.DeslizarsePulsado) return;
        if (Mathf.Abs(horizontalInput) < 0.1f) return;   // quieto no se desliza
        if (Time.time < proximoDeslizamiento) return;    // todavía en enfriamiento

        deslizandoSuelo = true;
        direccionDeslizamiento = Mathf.Sign(horizontalInput);
        deslizamientoHasta = Time.time + duracionDeslizamiento;
        proximoDeslizamiento = deslizamientoHasta + enfriamientoDeslizamiento;

        // Arranca con el envión ya puesto: así se siente inmediato y no depende
        // de la aceleración del modo de control
        if (rb != null)
            rb.linearVelocity = new Vector2(direccionDeslizamiento * velocidadDeslizamiento, rb.linearVelocity.y);

        AudioManager.Instancia?.SonarDeslizamiento();
    }

    /// Achica el colisionador al deslizarse y lo mantiene achicado mientras no
    /// haya espacio para pararse: así se pasa por huecos de un bloque.
    private void ActualizarAltura()
    {
        if (capsula == null) return;

        bool bajoAhora = deslizandoSuelo || (agachadoPorTecho && !CabeDePie());
        if (bajoAhora == agachadoPorTecho) return;

        agachadoPorTecho = bajoAhora;

        if (agachadoPorTecho)
        {
            float fondo = offsetNormal.y - tamanoNormal.y * 0.5f;   // el borde inferior no se mueve
            float alto = Mathf.Min(tamanoNormal.y, alturaAgachado);

            capsula.size = new Vector2(tamanoNormal.x, alto);
            capsula.offset = new Vector2(offsetNormal.x, fondo + alto * 0.5f);
        }
        else
        {
            capsula.size = tamanoNormal;
            capsula.offset = offsetNormal;
        }
    }

    /// ¿Hay lugar para ponerse de pie? Revisa solo el espacio que ocupa la
    /// cabeza de pie y no el cuerpo agachado.
    private bool CabeDePie()
    {
        if (capsula == null) return true;

        Vector3 escala = transform.lossyScale;
        float escalaX = Mathf.Abs(escala.x);
        float escalaY = Mathf.Abs(escala.y);

        float centroY = transform.position.y + offsetNormal.y * escala.y;
        float fondo = centroY - tamanoNormal.y * 0.5f * escalaY;
        float techoDePie = centroY + tamanoNormal.y * 0.5f * escalaY;
        float techoAgachado = fondo + Mathf.Min(tamanoNormal.y, alturaAgachado) * escalaY;

        float alto = techoDePie - techoAgachado;
        if (alto <= 0.02f) return true;

        var centro = new Vector2(transform.position.x + offsetNormal.x * escala.x,
            (techoAgachado + techoDePie) * 0.5f);
        var tamano = new Vector2(tamanoNormal.x * escalaX * 0.9f, alto * 0.95f);

        return Physics2D.OverlapBox(centro, tamano, 0f, groundLayer) == null;
    }

    private void ResolverSaltoClasico()
    {
        if (!jumpRequested) return;

        if (canJump)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            canJump = false;
            isGrounded = false;
            nextJumpTime = Time.time + jumpCooldown;
            AudioManager.Instancia?.SonarSalto();
        }

        jumpRequested = false;
    }

    // ------------------------------------------------------------ avanzado

    private void DetectarSuelo()
    {
        if (groundCheck != null)
            isGrounded = Physics2D.OverlapCircle(groundCheck.position, checkRadius, groundLayer);

        if (isGrounded)
        {
            ultimoEnSuelo = Time.time;
            planeoTiempo = 0f;
        }
    }

    private void DetectarPared()
    {
        direccionPared = 0;
        if (isGrounded) return;

        float signo = horizontalInput != 0f ? Mathf.Sign(horizontalInput) : 0f;
        if (signo == 0f) return;

        // El rayo arranca en el centro del jugador: hay que sumarle su propio ancho,
        // si no nunca alcanza la pared (el jugador mide 1 de ancho).
        float alcance = mitadAncho + distanciaPared;
        RaycastHit2D choque = Physics2D.Raycast(transform.position, Vector2.right * signo, alcance, groundLayer);

        if (choque.collider != null && !choque.collider.isTrigger)
            direccionPared = (int)signo;
    }

    private void MoverAvanzado()
    {
        float velocidadBase = isSprinting ? sprintSpeed : walkSpeed;
        float velocidadObjetivo = deslizandoSuelo
            ? direccionDeslizamiento * velocidadDeslizamiento
            : velocidadBase * horizontalInput;
        float actual = rb.linearVelocity.x;

        // En el aire se corrige más suave que en el suelo
        float factor = isGrounded ? 1f : controlAereo;
        float tasa = (Mathf.Abs(velocidadObjetivo) > 0.01f ? aceleracion : frenado) * factor;
        float nuevaX = Mathf.MoveTowards(actual, velocidadObjetivo, tasa * Time.fixedDeltaTime);

        float nuevaY = rb.linearVelocity.y;

        // Deslizarse por la pared
        deslizandoPared = direccionPared != 0 && rb.linearVelocity.y < 0f;
        if (deslizandoPared && nuevaY < -velocidadDeslizar)
            nuevaY = -velocidadDeslizar;

        // Planeo suave
        if (planeando && nuevaY < -velocidadPlaneo)
            nuevaY = -velocidadPlaneo;

        rb.linearVelocity = new Vector2(nuevaX, nuevaY);
    }

    private void ResolverSaltoAvanzado()
    {
        bool enCoyote = Time.time - ultimoEnSuelo <= coyoteTime;
        bool conBuffer = jumpRequested && Time.time - ultimoSaltoPulsado <= jumpBuffer;

        if (conBuffer)
        {
            if ((isGrounded || enCoyote) && Time.time >= nextJumpTime)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                isGrounded = false;
                ultimoEnSuelo = -10f;
                nextJumpTime = Time.time + jumpCooldown;
                jumpRequested = false;
                AudioManager.Instancia?.SonarSalto();
            }
            else if (direccionPared != 0)
            {
                // Salto de pared: te impulsa hacia el lado contrario
                rb.linearVelocity = new Vector2(-direccionPared * fuerzaSaltoPared.x, fuerzaSaltoPared.y);
                direccionPared = 0;
                jumpRequested = false;
                AudioManager.Instancia?.SonarSalto();
            }
        }

        // El flag se limpia solo para no quedar pegado
        if (jumpRequested && Time.time - ultimoSaltoPulsado > jumpBuffer)
            jumpRequested = false;
    }

    private void ActualizarPlaneo(bool mantieneSalto)
    {
        if (!mantieneSalto || isGrounded || rb.linearVelocity.y > 0f)
        {
            planeando = false;
            if (isGrounded) planeoTiempo = 0f;
            return;
        }

        planeoTiempo += Time.deltaTime;
        planeando = planeoTiempo <= duracionPlaneo;
    }

    private void AjustarGravedad()
    {
        if (rb.linearVelocity.y < -0.1f)
        {
            rb.gravityScale = baseGravity * fallMultiplier;
        }
        else if (rb.linearVelocity.y > 0.1f && !KeyBinds.SaltarMantenido)
        {
            rb.gravityScale = baseGravity * lowJumpMultiplier;
        }
        else
        {
            // Cerca del punto más alto cae un poco más suave: da tiempo a corregir
            rb.gravityScale = feelAvanzado && Mathf.Abs(rb.linearVelocity.y) < 2f
                ? baseGravity * multiplicadorApex
                : baseGravity;
        }
    }

    // --------------------------------------------------------------- daño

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
        if (isKnocked || Time.time < invulnerableHasta) return;

        currentHealth -= cantidad;
        vidaUI?.ActualizarVida(currentHealth);
        if (tieneParamDano) anim?.SetTrigger("Hurt");

        if (currentHealth <= 0)
        {
            AudioManager.Instancia?.SonarMuerte();
            Respawn();
        }
        else
        {
            AudioManager.Instancia?.SonarDano();
            StartCoroutine(AplicarKnockback(direccionX));
        }
    }

    private IEnumerator AplicarKnockback(float direccionX)
    {
        isKnocked = true;
        invulnerableHasta = Time.time + invulnerabilidad;

        // Un golpe corta el deslizamiento
        deslizandoSuelo = false;
        agachadoPorTecho = false;

        if (capsula != null)
        {
            capsula.size = tamanoNormal;
            capsula.offset = offsetNormal;
        }

        if (efectoDeslizamiento != null) efectoDeslizamiento.Restablecer();

        rb.linearVelocity = Vector2.zero;
        rb.linearVelocity = new Vector2(direccionX * knockbackForce.x, knockbackForce.y);

        // Congelado de impacto (hitstop) + sacudida de cámara
        CameraTracker.Sacudir(0.18f, 0.18f);
        if (congeladoImpacto > 0f)
        {
            float anterior = Time.timeScale;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(congeladoImpacto);
            Time.timeScale = anterior;
        }

        // Parpadeo mientras es invulnerable
        float fin = Time.time + knockbackDuration;
        while (Time.time < fin)
        {
            if (spriteRenderer != null)
                spriteRenderer.color = new Color(1f, 0.35f, 0.35f, 0.65f);
            yield return new WaitForSeconds(0.06f);
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
            yield return new WaitForSeconds(0.06f);
        }

        // Sigue parpadeando suave hasta que termina la invulnerabilidad
        while (Time.time < invulnerableHasta)
        {
            if (spriteRenderer != null)
                spriteRenderer.color = new Color(1f, 1f, 1f, 0.45f);
            yield return new WaitForSeconds(0.1f);
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
            yield return new WaitForSeconds(0.1f);
        }

        if (spriteRenderer != null) spriteRenderer.color = Color.white;
        isKnocked = false;
    }

    /// Lo llama un punto de control para que el jugador reaparezca ahí.
    public void EstablecerCheckpoint(Vector3 posicion)
    {
        respawnPoint = posicion;
    }

    public void Respawn()
    {
        // Si se muere durante el congelado de impacto, el tiempo podría quedar en 0
        Time.timeScale = 1f;
        StopAllCoroutines();
        isKnocked = false;
        canJump = true;
        jumpRequested = false;
        planeando = false;
        planeoTiempo = 0f;
        deslizandoPared = false;
        deslizandoSuelo = false;
        if (efectoDeslizamiento != null) efectoDeslizamiento.Restablecer();
        invulnerableHasta = 0f;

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
