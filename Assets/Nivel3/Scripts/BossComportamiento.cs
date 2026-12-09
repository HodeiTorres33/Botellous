using System.Collections;
using UnityEngine;

// Jefe del nivel 3.
// Fase 1 (100%-50% de vida): golpe cuerpo a cuerpo, nube de gas venenoso y lanzamiento de frascos.
// Fase 2 (menos del 50%): ruge, se enfada (rojo), va más rápido, el golpe suelta ondas de choque
//   que hay que saltar, lanza 3 frascos a la vez y hace embestidas de lado a lado.
//   Si la embestida termina contra la pared se queda aturdido y recibe más daño: ¡ese es el momento!
// Furia (menos del 25%): todavía más rápido y con menos descanso entre ataques.
[RequireComponent(typeof(Rigidbody2D), typeof(Animator), typeof(BoxCollider2D))]
public class BossComportamiento : MonoBehaviour
{
    // Valores del jefe; se pueden ajustar desde el Inspector.
    [Header("Estadísticas del Jefe")]
    [SerializeField, Min(1f)] private float maxHealth = 420f;
    [SerializeField] private float currentHealth;
    [SerializeField, Min(0.1f)] private float meleeRange = 2.5f;
    [SerializeField, Min(0.1f)] private float movementSpeed = 4f;
    [SerializeField] private float minX = 44f;
    [SerializeField] private float maxX = 66f;
    [SerializeField, Min(0.1f)] private float gasAttackRange = 7f;
    [SerializeField, Range(0f, 1f)] private float gasAttackChance = 0.4f;
    [SerializeField, Min(0.1f)] private float gasAttackCooldown = 3f;
    [SerializeField, Min(0f)] private float slamDamage = 22f;
    [SerializeField, Min(0f)] private float gasDamage = 15f;

    [Header("Nube de gas (queda en el suelo)")]
    [SerializeField, Min(0.1f)] private float radioNube = 3.2f;
    [SerializeField, Min(0.1f)] private float duracionNube = 4f;
    [SerializeField, Min(0f)] private float danoNubePorTick = 5f;

    [Header("Lanzar frascos (ataque a distancia)")]
    [SerializeField, Range(0f, 1f)] private float probabilidadLanzar = 0.55f;
    [SerializeField, Min(0.1f)] private float esperaLanzar = 2.6f;
    [SerializeField, Min(0f)] private float danoFrasco = 12f;

    [Header("Fase 2: ondas de choque y embestida")]
    [SerializeField, Min(0f)] private float danoOnda = 12f;
    [SerializeField, Min(0.1f)] private float velocidadOnda = 9f;
    [SerializeField, Min(0f)] private float danoEmbestida = 18f;
    [SerializeField, Min(0.1f)] private float velocidadEmbestida = 15f;
    [SerializeField, Min(0.1f)] private float esperaEmbestida = 6f;
    [SerializeField, Min(0f)] private float aturdimientoTrasEmbestida = 1.8f;
    [SerializeField, Min(1f)] private float multiplicadorDanoAturdido = 1.5f;

    [Header("Corazones que suelta")]
    [SerializeField, Min(0f)] private float curaCorazon = 25f;
    [SerializeField, Range(0f, 1f)] private float probabilidadCorazonAlAturdir = 0.5f;

    [Header("Contacto")]
    [SerializeField, Min(0f)] private float danoContacto = 8f;

    [Header("Referencias")]
    [SerializeField] private Transform player;
    [SerializeField] private GameObject toxicGasZone;
    // Barra de vida encima del jefe (prefab BarraVidaEnemigo). Si se deja vacía se busca entre sus hijos.
    [SerializeField] private BarraVida barraVida;

    [Header("Objetos Clave del Jugador")]
    [SerializeField] private bool playerHasSmokeFilter;

    // Identificadores de los parámetros del Animator.
    private static readonly int TriggerSlamHash = Animator.StringToHash("Trigger_Slam");
    private static readonly int TriggerGasHash = Animator.StringToHash("Trigger_Gas");
    private static readonly int TriggerHitHash = Animator.StringToHash("Trigger_Hit");
    private static readonly int TriggerThrowHash = Animator.StringToHash("Trigger_Throw");
    private static readonly int DieHash = Animator.StringToHash("Die");
    private static readonly int IsStunnedHash = Animator.StringToHash("IsStunned");
    private static readonly int IsPhase2Hash = Animator.StringToHash("IsPhase2");

    private static readonly Color ColorFase2 = new Color(1f, 0.72f, 0.72f);
    private static readonly Color ColorFuria = new Color(1f, 0.5f, 0.5f);

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer spriteRenderer;
    private Collider2D bossCollider;
    private Botellous.PlayerDamageReceiver playerHealth;
    private Collider2D playerCollider;

    private bool isDead;
    private bool isStunned;
    private bool isPhase2;
    private bool isEnraged;
    private bool isBusy;        // rugiendo, cargando la embestida o lanzando
    private bool isCharging;    // embistiendo
    private bool invulnerable;  // mientras ruge al entrar en fase 2
    private bool hasThrowAnim;

    private float nextActionTime;
    private float nextGasTime;
    private float nextThrowTime;
    private float nextChargeTime;
    private float nextContactTime;
    private float nextHurtSound;
    private float flashUntil;
    private float chargeDirection;
    private float chargeEndTime;
    private bool chargeHit;

    private Coroutine stunRoutine;
    private Coroutine gasRoutine;

    public bool IsDead => isDead;
    // Para la barra de vida en pantalla (BarraJefe)
    public float VidaActual => currentHealth;
    public float VidaMaxima => maxHealth;
    public bool EnFase2 => isPhase2;
    public bool EnFuria => isEnraged;

    // El jugador está protegido del gas si lleva el filtro de humo
    private bool TieneFiltro => playerHasSmokeFilter || ObjetoNivel3.TieneFiltroHumo;

    // Multiplicadores según la fase: más rápido y con menos descanso.
    private float SpeedMult => isEnraged ? 1.55f : isPhase2 ? 1.35f : 1f;
    private float CooldownMult => isEnraged ? 0.55f : isPhase2 ? 0.7f : 1f;
    private Color BaseColor => isEnraged ? ColorFuria : isPhase2 ? ColorFase2 : Color.white;

    // Guarda componentes y comprueba los límites iniciales del jefe.
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        bossCollider = GetComponent<Collider2D>();

        if (minX >= maxX)
        {
            Debug.LogError("El límite minX del jefe debe ser menor que maxX.", this);
            enabled = false;
            return;
        }

        rb.position = new Vector2(Mathf.Clamp(rb.position.x, minX, maxX), rb.position.y);
        // La dificultad elegida en el menú cambia la vida del jefe
        maxHealth = Mathf.Round(maxHealth * GameManager.MultVidaJefe);
        currentHealth = maxHealth;

        // La animación de lanzar solo se usa si el Animator tiene el parámetro Trigger_Throw
        foreach (AnimatorControllerParameter p in anim.parameters)
        {
            if (p.nameHash == TriggerThrowHash)
            {
                hasThrowAnim = true;
            }
        }

        if (barraVida == null)
        {
            barraVida = GetComponentInChildren<BarraVida>(true);
        }
        ActualizarBarraVida();

        if (toxicGasZone != null)
        {
            toxicGasZone.SetActive(false);
        }
    }

    // Busca al jugador por su etiqueta si no se asignó desde el Inspector.
    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
            }
        }

        if (player == null)
        {
            Debug.LogWarning("BossComportamiento necesita una referencia al jugador o un objeto con la etiqueta Player.", this);
            return;
        }

        playerHealth = player.GetComponentInParent<Botellous.PlayerDamageReceiver>();
        playerCollider = player.GetComponent<Collider2D>();
    }

    // Al despertar (lo activa el GameManager) da un momento al jugador antes del primer ataque.
    private void OnEnable()
    {
        float t = Time.time + 1.2f;
        nextActionTime = t;
        nextThrowTime = t + 1f;
        nextGasTime = t;
        nextChargeTime = t;
    }

    // Actualiza la orientación, la fase y el momento del siguiente ataque.
    private void Update()
    {
        if (isDead)
        {
            return;
        }

        ActualizarColor();

        if (player == null)
        {
            StopMovement();
            return;
        }

        if (isStunned || isBusy || isCharging)
        {
            return;
        }

        LookAtPlayer();

        if (!isPhase2 && currentHealth <= maxHealth * 0.5f)
        {
            EnterPhase2();
            return;
        }

        if (Time.time >= nextActionTime)
        {
            DecideNextAttack();
        }
    }

    // Persigue al jugador sin salir del tramo horizontal permitido.
    private void FixedUpdate()
    {
        if (isDead)
        {
            StopMovement();
            return;
        }

        if (isCharging)
        {
            Embestir();
            return;
        }

        ComprobarContacto(danoContacto);

        if (isStunned || isBusy || player == null || IsPlayingActionAnimation())
        {
            StopMovement();
            return;
        }

        float targetX = Mathf.Clamp(player.position.x, minX, maxX);
        float horizontalDistance = targetX - rb.position.x;
        if (Mathf.Abs(horizontalDistance) <= meleeRange * 0.8f)
        {
            StopMovement();
            return;
        }

        float nextX = Mathf.MoveTowards(rb.position.x, targetX, movementSpeed * SpeedMult * Time.fixedDeltaTime);
        float horizontalVelocity = (nextX - rb.position.x) / Time.fixedDeltaTime;
        rb.linearVelocity = new Vector2(horizontalVelocity, 0f);
    }

    // Evita que el jefe se desplace mientras ejecuta una acción.
    private bool IsPlayingActionAnimation()
    {
        AnimatorStateInfo currentState = anim.GetCurrentAnimatorStateInfo(0);
        if (IsActionState(currentState))
        {
            return true;
        }

        return anim.IsInTransition(0) && IsActionState(anim.GetNextAnimatorStateInfo(0));
    }

    // Reconoce las animaciones durante las que el jefe debe quedarse quieto.
    private static bool IsActionState(AnimatorStateInfo state)
    {
        return state.IsName("Boss_slam")
            || state.IsName("Boss_gasAttack")
            || state.IsName("Boss_throw")
            || state.IsName("Boss_hit")
            || state.IsName("Boss_stun")
            || state.IsName("Boss_death");
    }

    // Detiene al jefe de forma segura.
    private void StopMovement()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    // Gira el sprite hacia la posición actual del jugador.
    private void LookAtPlayer()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = player.position.x < transform.position.x;
        }
    }

    // Devuelve hacia qué lado debe salir el ataque.
    private float GetFacingDirection()
    {
        return player != null && player.position.x < transform.position.x ? -1f : 1f;
    }

    // Altura de los pies del jefe (donde nacen las ondas de choque).
    private float FeetY => bossCollider != null ? bossCollider.bounds.min.y : transform.position.y - 1f;

    // Elige un ataque según la distancia, la fase y los tiempos de espera.
    private void DecideNextAttack()
    {
        float distanceToPlayer = Mathf.Abs(player.position.x - transform.position.x);
        float now = Time.time;

        // 1) Cerca: golpe
        if (distanceToPlayer <= meleeRange)
        {
            anim.SetTrigger(TriggerSlamHash);
            nextActionTime = now + 1.8f * CooldownMult;
            return;
        }

        // 2) Fase 2, a media distancia: embestida
        if (isPhase2 && now >= nextChargeTime && distanceToPlayer > meleeRange + 1.5f && Random.value < 0.45f)
        {
            StartCoroutine(PrepararEmbestida());
            return;
        }

        // 3) Gas si está a tiro
        float currentGasAttackChance = isPhase2 ? Mathf.Min(gasAttackChance + 0.2f, 1f) : gasAttackChance;
        if (distanceToPlayer <= gasAttackRange && now >= nextGasTime && Random.value < currentGasAttackChance)
        {
            anim.SetTrigger(TriggerGasHash);
            nextGasTime = now + gasAttackCooldown * CooldownMult + 1.5f;
            nextActionTime = now + 1.6f * CooldownMult;
            return;
        }

        // 4) Lejos: lanza frascos (si el jugador se aleja ya no está a salvo)
        float throwChance = isPhase2 ? Mathf.Min(probabilidadLanzar + 0.2f, 1f) : probabilidadLanzar;
        if (distanceToPlayer > 3.5f && now >= nextThrowTime && Random.value < throwChance)
        {
            StartCoroutine(Lanzar());
            return;
        }

        nextActionTime = now + 0.3f;
    }

    // ------------------------------------------------------------------ Fases

    // Segunda fase: ruge (sin recibir daño un momento) y se vuelve más agresivo.
    private void EnterPhase2()
    {
        isPhase2 = true;
        anim.SetBool(IsPhase2Hash, true);
        StartCoroutine(Rugir());
        SoltarCorazon();
        if (MusicaNivel3.Instancia != null)
        {
            MusicaNivel3.Instancia.Fase2();
        }
    }

    private IEnumerator Rugir()
    {
        isBusy = true;
        invulnerable = true;
        StopMovement();
        Sonido.Play("Nivel3Audio/boss_rugido", 1f, 0f);
        CamaraTemblor.Temblar(0.3f, 1.2f);

        // Parpadea en rojo mientras ruge
        for (float t = 0f; t < 1.3f; t += Time.deltaTime)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Mathf.Repeat(t * 8f, 1f) < 0.5f ? Color.red : Color.white;
            }
            yield return null;
        }

        anim.speed = 1.2f;
        invulnerable = false;
        isBusy = false;
        nextActionTime = Time.time + 0.3f;
        nextChargeTime = Time.time + 1.5f;
    }

    private void EnterRage()
    {
        isEnraged = true;
        anim.speed = 1.35f;
        Sonido.Play("Nivel3Audio/boss_rugido", 0.8f, 0f, 1.15f);
        CamaraTemblor.Temblar(0.2f, 0.6f);
    }

    // ------------------------------------------------------------------ Ataques

    // Evento llamado por el clip de animación del golpe.
    public void OnAnimationTriggerSlam()
    {
        Vector2 attackCenter = (Vector2)transform.position + new Vector2(GetFacingDirection() * 1.5f, -1f);
        DamagePlayerInRange(attackCenter, 1.8f, slamDamage);

        Sonido.Play("Nivel3Audio/boss_golpe", 0.9f);
        CamaraTemblor.Temblar(isPhase2 ? 0.3f : 0.2f, 0.3f);
        Particulas.Estallido(new Vector3(attackCenter.x, FeetY, 0f), new Color(0.6f, 0.5f, 0.4f, 0.8f), 14, 5f, 0.35f, 0.6f, 0.5f, 10f, 170f);

        // En fase 2 el golpe suelta ondas de choque por el suelo hacia los dos lados
        if (isPhase2 && playerHealth != null)
        {
            Sonido.Play("Nivel3Audio/onda_choque", 0.7f);
            float speed = velocidadOnda * (isEnraged ? 1.25f : 1f);
            Vector2 pie = new Vector2(transform.position.x, FeetY);
            OndaChoque.Crear(pie + Vector2.left * 0.8f, -1f, speed, danoOnda, minX, maxX, playerHealth, spriteRenderer);
            OndaChoque.Crear(pie + Vector2.right * 0.8f, 1f, speed, danoOnda, minX, maxX, playerHealth, spriteRenderer);
        }
    }

    // Evento llamado por el clip de animación del gas.
    public void OnAnimationEmitGas()
    {
        Sonido.Play("Nivel3Audio/boss_gas", 0.8f);

        if (TieneFiltro)
        {
            // El gas sale igual (se ve), pero no hace daño
            NubeToxica.Crear(new Vector2(transform.position.x, FeetY + radioNube * 0.45f),
                radioNube, duracionNube, 0f, 0.6f, playerHealth, spriteRenderer);
            return;
        }

        DamagePlayerInRange(transform.position, gasAttackRange * 0.6f, gasDamage);

        // Deja una nube venenosa en el suelo que sigue haciendo daño
        if (playerHealth != null)
        {
            float duracion = isPhase2 ? duracionNube * 1.3f : duracionNube;
            NubeToxica.Crear(new Vector2(transform.position.x, FeetY + radioNube * 0.45f),
                radioNube, duracion, danoNubePorTick, 0.6f, playerHealth, spriteRenderer);
        }

        if (toxicGasZone != null)
        {
            if (gasRoutine != null)
            {
                StopCoroutine(gasRoutine);
            }

            gasRoutine = StartCoroutine(EmitGasRoutine(3.5f));
        }
    }

    // Lanza uno (fase 1) o tres (fase 2) frascos venenosos en parábola hacia el jugador.
    private IEnumerator Lanzar()
    {
        isBusy = true;
        StopMovement();
        if (hasThrowAnim)
        {
            anim.SetTrigger(TriggerThrowHash);
        }

        // Aviso: se ilumina en verde justo antes de lanzar
        flashUntil = Time.time + 0.35f;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = new Color(0.6f, 1f, 0.6f);
        }
        yield return new WaitForSeconds(0.45f / (isPhase2 ? 1.2f : 1f));

        if (!isDead && !isStunned && player != null && playerHealth != null)
        {
            Sonido.Play("Nivel3Audio/boss_lanzar", 0.8f);
            float dir = GetFacingDirection();
            Vector2 origen = (Vector2)transform.position + new Vector2(dir * 0.8f, 1f);
            Vector2 objetivo = playerCollider != null ? (Vector2)playerCollider.bounds.center : (Vector2)player.position;
            float suelo = FeetY;

            int cantidad = isEnraged ? 5 : isPhase2 ? 3 : 1;
            float separacion = 1.8f;
            for (int i = 0; i < cantidad; i++)
            {
                float offset = (i - (cantidad - 1) * 0.5f) * separacion;
                Vector2 destino = objetivo + new Vector2(offset, 0f);
                float tiempoVuelo = Mathf.Clamp(Mathf.Abs(destino.x - origen.x) / 9f, 0.55f, 1.2f);
                ProyectilJefe.Lanzar(origen, destino, tiempoVuelo, danoFrasco, playerHealth, transform, spriteRenderer, suelo);
            }
        }

        yield return new WaitForSeconds(0.35f);
        isBusy = false;
        nextThrowTime = Time.time + esperaLanzar * CooldownMult;
        nextActionTime = Time.time + 0.6f * CooldownMult;
    }

    // Embestida: avisa (tiembla y brilla), luego cruza la sala muy rápido.
    private IEnumerator PrepararEmbestida()
    {
        isBusy = true;
        StopMovement();
        chargeDirection = GetFacingDirection();
        Sonido.Play("Nivel3Audio/boss_carga", 0.9f, 0f);

        Vector3 basePos = transform.position;
        for (float t = 0f; t < 0.7f; t += Time.deltaTime)
        {
            if (isDead || isStunned)
            {
                isBusy = false;
                yield break;
            }
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Mathf.Repeat(t * 10f, 1f) < 0.5f ? new Color(1f, 0.35f, 0.2f) : Color.white;
            }
            rb.position = new Vector2(basePos.x + Random.Range(-0.06f, 0.06f), basePos.y);
            yield return null;
        }
        rb.position = new Vector2(basePos.x, basePos.y);

        isBusy = false;
        isCharging = true;
        chargeHit = false;
        chargeEndTime = Time.time + 1.6f;
        anim.speed = 2f;
        Sonido.Play("Nivel3Audio/boss_lanzar", 1f, 0f, 0.6f);
    }

    private void Embestir()
    {
        if (!chargeHit && ComprobarContacto(danoEmbestida))
        {
            chargeHit = true;
            CamaraTemblor.Temblar(0.25f, 0.25f);
        }

        float x = rb.position.x;
        bool llegoAlBorde = (chargeDirection < 0f && x <= minX + 0.05f) || (chargeDirection > 0f && x >= maxX - 0.05f);
        if (llegoAlBorde || Time.time >= chargeEndTime)
        {
            TerminarEmbestida(llegoAlBorde);
            return;
        }

        float nextX = Mathf.Clamp(x + chargeDirection * velocidadEmbestida * Time.fixedDeltaTime, minX, maxX);
        rb.linearVelocity = new Vector2((nextX - x) / Time.fixedDeltaTime, 0f);
    }

    private void TerminarEmbestida(bool contraLaPared)
    {
        isCharging = false;
        StopMovement();
        anim.speed = isEnraged ? 1.35f : 1.2f;
        nextChargeTime = Time.time + esperaEmbestida * CooldownMult;
        nextActionTime = Time.time + 0.8f;

        // Se estampa contra la pared y se queda aturdido: oportunidad para atacarle
        if (contraLaPared)
        {
            Sonido.Play("Nivel3Audio/boss_golpe", 1f, 0f, 0.8f);
            CamaraTemblor.Temblar(0.35f, 0.4f);
            Particulas.Estallido(new Vector3(chargeDirection > 0f ? bossCollider.bounds.max.x : bossCollider.bounds.min.x, transform.position.y, 0f),
                new Color(0.7f, 0.6f, 0.5f, 0.9f), 18, 6f, 0.3f, 0.7f, 1f, chargeDirection > 0f ? 100f : -80f, chargeDirection > 0f ? 260f : 80f);
            ApplyValveStun(aturdimientoTrasEmbestida);
            float prob = GameManager.Dificultad == Dificultad.Facil ? 1f : probabilidadCorazonAlAturdir;
            if (Random.value < prob)
            {
                SoltarCorazon();
            }
        }
    }

    // Suelta un corazón (solo uno a la vez) que el jugador puede coger para curarse
    private void SoltarCorazon()
    {
        if (HayCorazon())
        {
            return;
        }
        float cura = GameManager.Dificultad == Dificultad.Facil ? curaCorazon * 1.4f : curaCorazon;
        ObjetoNivel3.CrearCorazon(transform.position + Vector3.up * 1.5f, FeetY, cura, spriteRenderer);
    }

    private static bool HayCorazon()
    {
        foreach (ObjetoNivel3 o in FindObjectsByType<ObjetoNivel3>())
        {
            if (o.name == ObjetoNivel3.Tipo.Corazon.ToString())
            {
                return true;
            }
        }
        return false;
    }

    // Daña al jugador si toca el cuerpo del jefe (con un pequeño tiempo de espera).
    private bool ComprobarContacto(float dano)
    {
        if (dano <= 0f || playerHealth == null || bossCollider == null || Time.time < nextContactTime)
        {
            return false;
        }

        Bounds b = bossCollider.bounds;
        if (EfectosJefe.JugadorEnRect(playerCollider, b.center, (Vector2)b.size * 0.85f))
        {
            playerHealth.TakeDamage(dano);
            nextContactTime = Time.time + 1f;
            return true;
        }
        return false;
    }

    // Busca al jugador dentro del área del ataque y le aplica daño.
    private void DamagePlayerInRange(Vector2 center, float radius, float damage)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
        foreach (Collider2D hit in hits)
        {
            Botellous.PlayerDamageReceiver receiver = hit.GetComponentInParent<Botellous.PlayerDamageReceiver>();
            if (receiver != null)
            {
                receiver.TakeDamage(damage);
                return;
            }
        }
    }

    // Mantiene visible el efecto del gas durante un tiempo limitado.
    private IEnumerator EmitGasRoutine(float duration)
    {
        toxicGasZone.SetActive(true);
        yield return new WaitForSeconds(duration);

        if (toxicGasZone != null)
        {
            toxicGasZone.SetActive(false);
        }

        gasRoutine = null;
    }

    // ------------------------------------------------------------------ Aturdimiento y daño

    // Inicia el aturdimiento del jefe (tras estamparse o, por ejemplo, al activar una válvula).
    public void ApplyValveStun(float duration = 4f)
    {
        if (isStunned || isDead || duration <= 0f)
        {
            return;
        }

        stunRoutine = StartCoroutine(StunRoutine(duration));
    }

    // Pausa el movimiento y la IA hasta que termine el aturdimiento.
    private IEnumerator StunRoutine(float duration)
    {
        isStunned = true;
        anim.SetBool(IsStunnedHash, true);
        rb.linearVelocity = Vector2.zero;

        yield return new WaitForSeconds(duration);

        anim.SetBool(IsStunnedHash, false);
        isStunned = false;
        stunRoutine = null;
    }

    // Reduce la vida y activa el impacto, la segunda fase o la derrota.
    public void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f || invulnerable)
        {
            return;
        }

        // Aturdido recibe más daño
        if (isStunned)
        {
            amount *= multiplicadorDanoAturdido;
        }

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        ActualizarBarraVida();

        // Número de daño (amarillo si está aturdido = golpe crítico) y un parón muy corto
        Vector3 cabeza = bossCollider != null ? new Vector3(transform.position.x, bossCollider.bounds.max.y, 0f) : transform.position;
        DamagePopup.Show(cabeza, Mathf.Round(amount), isStunned ? new Color(1f, 0.85f, 0.2f) : Color.white);
        GameManager.Paron(isStunned ? 0.08f : 0.04f);
        Vector3 pecho = bossCollider != null ? bossCollider.bounds.center : transform.position;
        Particulas.Estallido(pecho, isStunned ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.95f, 0.8f), isStunned ? 14 : 8, 7f, 0.18f, 0.35f, 1.5f);
        Particulas.Estallido(pecho, new Color(0.45f, 0.9f, 0.3f, 0.8f), 5, 3f, 0.3f, 0.6f, 2f);

        flashUntil = Time.time + 0.1f;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = new Color(1f, 0.3f, 0.3f);
        }

        if (currentHealth <= 0f)
        {
            Die();
            return;
        }

        if (Time.time >= nextHurtSound)
        {
            Sonido.Play("Nivel3Audio/boss_herido", 0.7f, 0.12f);
            nextHurtSound = Time.time + 0.25f;
        }

        if (!isPhase2 && currentHealth <= maxHealth * 0.5f && !isBusy && !isCharging)
        {
            EnterPhase2();
            return;
        }

        if (isPhase2 && !isEnraged && currentHealth <= maxHealth * 0.25f)
        {
            EnterRage();
        }

        // En fase 2 ya no se inmuta con cada golpe: no se le puede encadenar sin respuesta
        if (!isStunned && !isPhase2 && !isBusy && !isCharging)
        {
            nextActionTime = Mathf.Max(nextActionTime, Time.time + 0.5f);
            anim.SetTrigger(TriggerHitHash);
        }
    }

    // Vuelve al color de la fase cuando acaba el destello de daño.
    private void ActualizarColor()
    {
        if (spriteRenderer != null && Time.time >= flashUntil && !isBusy)
        {
            spriteRenderer.color = isStunned ? new Color(0.75f, 0.75f, 1f) : BaseColor;
        }
    }

    // Pasa la vida a la barra. BarraVida trabaja con enteros, así que redondeamos hacia arriba
    // para que no se vea vacía mientras al jefe le quede algo de vida.
    private void ActualizarBarraVida()
    {
        if (barraVida != null)
        {
            barraVida.Actualizar(Mathf.CeilToInt(currentHealth), Mathf.CeilToInt(maxHealth));
        }
    }

    // Termina el combate y limpia las acciones que sigan activas.
    private void Die()
    {
        isDead = true;
        isBusy = false;
        isCharging = false;
        StopAllCoroutines();
        stunRoutine = null;
        gasRoutine = null;

        anim.speed = 1f;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
        }

        if (barraVida != null)
        {
            barraVida.Ocultar();
        }
        anim.SetTrigger(DieHash);
        rb.linearVelocity = Vector2.zero;

        Sonido.Play("Nivel3Audio/boss_muerte", 1f, 0f);
        Vector3 centro = bossCollider != null ? bossCollider.bounds.center : transform.position;
        Particulas.Estallido(centro, new Color(0.5f, 1f, 0.3f, 0.9f), 40, 9f, 0.35f, 1.4f, 0.6f);
        Particulas.Estallido(centro, new Color(1f, 0.9f, 0.5f), 25, 12f, 0.15f, 0.8f, 1f);
        CamaraTemblor.Temblar(0.4f, 1.5f);

        if (bossCollider != null)
        {
            bossCollider.enabled = false;
        }

        isStunned = false;
        anim.SetBool(IsStunnedHash, false);

        if (toxicGasZone != null)
        {
            toxicGasZone.SetActive(false);
        }

        // Limpia los ataques que quedaran en pantalla
        foreach (NubeToxica n in FindObjectsByType<NubeToxica>()) Destroy(n.gameObject);
        foreach (OndaChoque o in FindObjectsByType<OndaChoque>()) Destroy(o.gameObject);
        foreach (ProyectilJefe p in FindObjectsByType<ProyectilJefe>()) Destroy(p.gameObject);
    }

    // Detiene las rutinas y oculta el gas cuando se desactiva el componente.
    private void OnDisable()
    {
        if (stunRoutine != null)
        {
            StopCoroutine(stunRoutine);
            stunRoutine = null;
        }

        isStunned = false;
        isBusy = false;
        invulnerable = false;
        if (isCharging)
        {
            isCharging = false;
            StopMovement();
        }
        if (anim != null)
        {
            anim.SetBool(IsStunnedHash, false);
        }

        if (gasRoutine != null)
        {
            StopCoroutine(gasRoutine);
            gasRoutine = null;
        }

        if (toxicGasZone != null)
        {
            toxicGasZone.SetActive(false);
        }
    }

    // Dibuja en el editor los alcances de los ataques.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, meleeRange);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, gasAttackRange);
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(new Vector3(minX, transform.position.y, 0f), new Vector3(maxX, transform.position.y, 0f));
    }
}
