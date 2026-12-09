using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Movimiento y ataque del jugador. Es el mismo en los 3 niveles.
// Los controles los lee Controles.cs: teclado (A/D andar, W saltar, J o clic izquierdo atacar,
// se pueden cambiar en Opciones > Controles), mando y, en Android, los botones táctiles (ControlesMovil).
[RequireComponent(typeof(Rigidbody2D), typeof(Animator), typeof(BoxCollider2D))]
public class PlayerMov : MonoBehaviour
{
    // Parámetros ajustables de movimiento, suelo y ataque.
    [SerializeField] private float movementSpeed = 5f;
    [SerializeField] private float jumpForce = 10f;
    [SerializeField] private LayerMask groundLayers = ~0;
    [SerializeField] private float groundCheckDistance = 0.12f;
    [SerializeField] private float attackDamage = 20f;
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private float attackHeight = 2.6f;
    [SerializeField] private float attackCooldown = 0.7f;
    // Los esqueletos del nivel 2 tienen la vida en puntos, así que les quitamos puntos y no vida
    [SerializeField] private int damageNivel2 = 1;
    // Daño que suma cada daga (DamageItem); sirve para saber cuántas dagas lleva el jugador
    [SerializeField] private float danoPorDaga = 5f;
    // Sonido del espadazo. Solo está puesto en el nivel 2; si se deja vacío no suena nada.
    [SerializeField] private AudioClip sonidoAtaque;
    [SerializeField, Range(0f, 1f)] private float volumenAtaque = 0.7f;
    // Sonido al saltar (si se deja vacío se usa Resources/Sonidos/salto)
    [SerializeField] private AudioClip sonidoSalto;
    [SerializeField, Range(0f, 1f)] private float volumenSalto = 0.35f;

    // Ayudas al salto para que el control se sienta mejor:
    // - "coyote time": se puede saltar un instante después de salir de una plataforma
    // - "buffer": si pulsas W justo antes de tocar el suelo, el salto se hace al aterrizar
    // - salto variable: si sueltas W pronto, el salto es más bajo
    [SerializeField, Min(0f)] private float tiempoCoyote = 0.1f;
    [SerializeField, Min(0f)] private float tiempoBufferSalto = 0.12f;
    [SerializeField, Range(0.1f, 1f)] private float cortarSaltoAlSoltar = 0.5f;

    // Daño extra de las dagas. Es "static" para que no se borre al cambiar de escena
    // y así las mejoras del nivel 1 sigan en los niveles 2 y 3.
    public static float danoExtra = 0f;
    // Daño extra que tenía al empezar este nivel (para devolverlo si muere y no duplicar dagas)
    private float danoExtraAlEmpezar;

    // Nombres de los parámetros usados por el Animator del jugador.
    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private Rigidbody2D rb;
    private Animator anim;
    private Collider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    // Altavoz para los efectos del jugador (se crea solo si hay algún sonido asignado)
    private AudioSource efectos;
    // Enemigos ya golpeados en el ataque actual, para no dañar dos veces al mismo con un golpe
    private readonly HashSet<GameObject> enemiesHitThisAttack = new HashSet<GameObject>();
    private float horizontalInput;
    private float nextAttackTime;
    private bool isGrounded = true;
    private bool jumpRequested;
    private bool jumpReleased;
    private float lastGroundedTime = -10f;
    private float lastJumpPressTime = -10f;

    // Se ejecuta cada vez que empieza el juego (también al darle a Play en el editor).
    // Hace falta porque el proyecto no recarga los scripts al darle a Play,
    // y sin esto las dagas de una prueba se sumarían a la siguiente.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void EmpezarPartida()
    {
        danoExtra = 0f;
    }

    // Al empezar el nivel suma al daño las dagas que trae de los niveles anteriores.
    private void Start()
    {
        danoExtraAlEmpezar = danoExtra;
        attackDamage = attackDamage + danoExtra;
    }

    // Se llama al morir o al reiniciar el nivel: quita las dagas cogidas en este intento,
    // porque los enemigos las vuelven a soltar al reiniciar.
    public void QuitarMejorasDelNivel()
    {
        danoExtra = danoExtraAlEmpezar;
    }

    // Obtiene una vez los componentes que necesita el jugador.
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        bodyCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        // Las partículas (polvo, chispas...) se dibujan en la misma capa que el jugador
        Particulas.UsarCapaDe(spriteRenderer);

        // Si en este nivel no se puso sonido, se usan los sonidos comunes de Resources/Sonidos
        if (sonidoAtaque == null)
        {
            sonidoAtaque = Resources.Load<AudioClip>("Sonidos/ataque_jugador");
        }
        if (sonidoSalto == null)
        {
            sonidoSalto = Resources.Load<AudioClip>("Sonidos/salto");
        }

        if (sonidoAtaque != null || sonidoSalto != null)
        {
            efectos = gameObject.AddComponent<AudioSource>();
            efectos.playOnAwake = false;
            // 0 = sonido 2D: se oye igual esté donde esté la cámara
            efectos.spatialBlend = 0f;
        }
    }

    // Lee los controles y actualiza la orientación y las animaciones.
    private void Update()
    {
        // -1 izquierda, +1 derecha (si se pulsan las dos se queda quieto)
        horizontalInput = Controles.Horizontal();

        // Se guarda cuándo se pulsó; FixedUpdate decide si se puede saltar (suelo, coyote, buffer)
        if (Controles.Pulsada(Accion.Saltar))
        {
            lastJumpPressTime = Time.time;
            jumpRequested = true;
        }
        if (Controles.Soltada(Accion.Saltar))
        {
            jumpReleased = true;
        }

        // Ataque: en el suelo, cuando ha pasado el tiempo de espera,
        // y sin estar haciendo clic en la "E" de un objeto del nivel 1
        Mouse mouse = Mouse.current;
        bool clicEnObjeto = mouse != null && mouse.leftButton.wasPressedThisFrame
            && ItemPickup.IsPointerOverPrompt(mouse.position.ReadValue());
        if (Controles.Pulsada(Accion.Atacar) && !clicEnObjeto
            && isGrounded && Time.time >= nextAttackTime)
        {
            enemiesHitThisAttack.Clear();
            // La animación de ataque llama a OnAnimationAttackHit en el momento del golpe
            anim.SetTrigger(AttackHash);
            nextAttackTime = Time.time + attackCooldown;

            if (efectos != null && sonidoAtaque != null)
            {
                efectos.pitch = Random.Range(0.92f, 1.08f);
                efectos.PlayOneShot(sonidoAtaque, volumenAtaque);
            }
        }

        // Gira el sprite hacia donde anda
        if (spriteRenderer != null && horizontalInput != 0f)
        {
            spriteRenderer.flipX = horizontalInput < 0f;
        }

        anim.SetBool(IsMovingHash, horizontalInput != 0f);
        anim.SetBool(IsGroundedHash, isGrounded);
    }

    // Aplica el movimiento y comprueba el contacto con el suelo en cada paso físico.
    private void FixedUpdate()
    {
        // Caja fina justo debajo de los pies: si toca algo sólido, está en el suelo.
        // (Con un rayo no se detectaban las plataformas del nivel 1.)
        Vector2 feet = new Vector2(bodyCollider.bounds.center.x, bodyCollider.bounds.min.y);
        Vector2 feetSize = new Vector2(bodyCollider.bounds.size.x * 0.9f, groundCheckDistance);
        bool estabaEnElSuelo = isGrounded;
        float velocidadCaida = rb.linearVelocity.y;
        isGrounded = false;
        foreach (Collider2D ground in Physics2D.OverlapBoxAll(feet, feetSize, 0f, groundLayers))
        {
            // No cuentan ni el propio jugador ni las zonas trigger
            if (ground != bodyCollider && !ground.isTrigger)
            {
                isGrounded = true;
            }
        }

        // Polvo al aterrizar tras una caída
        if (isGrounded && !estabaEnElSuelo && velocidadCaida < -4f)
        {
            Particulas.Polvo(feet, 7);
        }

        // La velocidad horizontal la ponemos nosotros; la vertical la deja la gravedad
        Vector2 velocity = rb.linearVelocity;
        velocity.x = horizontalInput * movementSpeed;

        if (isGrounded)
        {
            lastGroundedTime = Time.time;
        }

        // Salta si pulsó hace poco (buffer) y está en el suelo o acaba de dejarlo (coyote)
        bool pulsoHacePoco = jumpRequested || Time.time - lastJumpPressTime <= tiempoBufferSalto;
        bool puedeSaltar = Time.time - lastGroundedTime <= tiempoCoyote && velocity.y <= 0.1f;
        if (pulsoHacePoco && puedeSaltar)
        {
            velocity.y = jumpForce;
            isGrounded = false;
            lastGroundedTime = -10f;
            lastJumpPressTime = -10f;
            jumpReleased = false;
            Particulas.Polvo(feet, 5);
            if (efectos != null && sonidoSalto != null)
            {
                efectos.pitch = Random.Range(0.95f, 1.05f);
                efectos.PlayOneShot(sonidoSalto, volumenSalto);
            }
        }

        // Si suelta W mientras sube, el salto se corta (salto más bajo)
        if (jumpReleased && velocity.y > 0f)
        {
            velocity.y *= cortarSaltoAlSoltar;
        }

        rb.linearVelocity = velocity;
        jumpRequested = false;
        jumpReleased = false;
    }

    // true si el jugador ya ha cogido una daga (en este nivel o en uno anterior)
    public static bool TieneDaga
    {
        get { return danoExtra > 0f; }
    }

    // La daga del nivel 1 (DamageItem) sube el daño y lo guarda para los siguientes niveles.
    // El bufo no se acumula: solo cuenta la primera daga; las demás no hacen nada.
    public void AddDamage(float amount)
    {
        if (TieneDaga)
        {
            return;
        }

        attackDamage += amount;
        danoExtra = amount;
    }

    // Evento del clip de ataque: daña una vez por golpe a lo que haya delante del jugador:
    // el jefe y las setas (nivel 3), los enemigos del nivel 1 y los esqueletos del nivel 2.
    public void OnAnimationAttackHit()
    {
        // Caja de ataque delante del jugador, hacia el lado al que mira
        float facingDirection = spriteRenderer != null && spriteRenderer.flipX ? -1f : 1f;
        Vector2 attackCenter = new Vector2(bodyCollider.bounds.center.x, bodyCollider.bounds.center.y)
            + Vector2.right * facingDirection * (attackRange * 0.5f);
        Vector2 attackSize = new Vector2(attackRange, attackHeight);
        int golpeadosAntes = enemiesHitThisAttack.Count;

        foreach (Collider2D hit in Physics2D.OverlapBoxAll(attackCenter, attackSize, 0f))
        {
            // Jefe del nivel 3
            BossComportamiento boss = hit.GetComponentInParent<BossComportamiento>();
            if (boss != null && enemiesHitThisAttack.Add(boss.gameObject))
            {
                boss.TakeDamage(attackDamage);
            }

            // Setas del bosque del nivel 3
            EnemigoBosque seta = hit.GetComponentInParent<EnemigoBosque>();
            if (seta != null && enemiesHitThisAttack.Add(seta.gameObject))
            {
                seta.TakeDamage(attackDamage);
            }

            // Enemigos del nivel 1 (vida con decimales)
            EnemyLevel1 enemyNivel1 = hit.GetComponentInParent<EnemyLevel1>();
            if (enemyNivel1 != null && enemiesHitThisAttack.Add(enemyNivel1.gameObject))
            {
                enemyNivel1.TakeDamage(attackDamage);
            }

            // Esqueletos del nivel 2 (vida en puntos): 1 punto + 1 más por cada daga
            Enemigo enemigoNivel2 = hit.GetComponentInParent<Enemigo>();
            if (enemigoNivel2 != null && enemiesHitThisAttack.Add(enemigoNivel2.gameObject))
            {
                enemigoNivel2.RecibirDano(damageNivel2 + Mathf.FloorToInt(danoExtra / danoPorDaga));
            }
        }

        // Golpe que acierta: suena un impacto seco (en los 3 niveles)
        if (enemiesHitThisAttack.Count > golpeadosAntes)
        {
            Sonido.Play("Sonidos/golpe_acierto", 0.6f, 0.08f);
        }
    }
}
