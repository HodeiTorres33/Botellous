using UnityEngine;

// Enemigos del bosque del nivel 3 (setas). Usan los sprites de seta del tileset del bosque
// y se animan por código (botan, se estiran, tiemblan...), así que no necesitan Animator.
//  - Saltarina: persigue al jugador a saltos y hace daño al tocarle.
//  - Escupidora: parece una decoración hasta que te acercas; luego te lanza esporas en parábola.
//  - Venenosa: si te acercas tiembla y revienta en una nube tóxica (si la matas antes, la nube es más pequeña).
// Se colocan en la escena con el menú Botellous > Nivel 3 > Colocar setas del bosque.
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class EnemigoBosque : MonoBehaviour
{
    public enum Tipo { Saltarina, Escupidora, Venenosa }

    public Tipo tipo = Tipo.Saltarina;
    [Min(1f)] public float vida = 40f;
    [Min(0f)] public float dano = 10f;
    // Distancia a la que se fija en el jugador
    [Min(0.5f)] public float distanciaVer = 7f;
    // Saltarina: cuánto se puede alejar de su sitio (a cada lado)
    [Min(0f)] public float rangoMovimiento = 4f;
    [Range(0f, 1f)] public float probabilidadCorazon = 0.3f;

    private SpriteRenderer sr;
    private Collider2D col;
    private Botellous.PlayerDamageReceiver jugador;
    private Collider2D colliderJugador;
    private Vector3 escalaBase;
    private Color colorBase;
    private float sueloY;
    private float origenX;
    private float vidaMax;
    private bool muerta;
    private bool despierta;
    private float flashHasta;
    private float siguienteAccion;
    private float siguienteContacto;
    private float tiempo;

    // Salto (saltarina)
    private bool saltando;
    private float saltoInicio;
    private float saltoDesdeX;
    private float saltoHastaX;
    private const float DuracionSalto = 0.5f;
    private const float AlturaSalto = 1.3f;

    // Carga antes de atacar (escupidora y venenosa)
    private float cargandoHasta = -1f;

    private void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        col.isTrigger = true; // el jugador no choca con ellas, solo recibe daño
        escalaBase = transform.localScale;
        colorBase = sr.color;
        sueloY = transform.position.y;
        origenX = transform.position.x;
        if (GameManager.Dificultad == Dificultad.Facil)
        {
            vida *= 0.75f;
        }
        vidaMax = vida;
        siguienteAccion = Time.time + Random.Range(0.3f, 1f);
        tiempo = Random.Range(0f, 10f);

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            jugador = p.GetComponent<Botellous.PlayerDamageReceiver>();
            colliderJugador = p.GetComponent<Collider2D>();
        }
    }

    private void Update()
    {
        if (muerta || jugador == null)
        {
            return;
        }
        tiempo += Time.deltaTime;

        Vector2 aJugador = colliderJugador.bounds.center - transform.position;
        bool loVe = Mathf.Abs(aJugador.x) <= distanciaVer && Mathf.Abs(aJugador.y) <= 3.5f;

        switch (tipo)
        {
            case Tipo.Saltarina: ActualizarSaltarina(aJugador, loVe); break;
            case Tipo.Escupidora: ActualizarEscupidora(aJugador, loVe); break;
            case Tipo.Venenosa: ActualizarVenenosa(aJugador); break;
        }

        // Destello rojo al recibir un golpe
        sr.color = Time.time < flashHasta ? new Color(1f, 0.4f, 0.4f) : colorBase;
    }

    // ------------------------------------------------------------------ Saltarina

    private void ActualizarSaltarina(Vector2 aJugador, bool loVe)
    {
        if (saltando)
        {
            float k = (Time.time - saltoInicio) / DuracionSalto;
            if (k >= 1f)
            {
                saltando = false;
                transform.position = new Vector3(saltoHastaX, sueloY, 0f);
                transform.localScale = new Vector3(escalaBase.x * 1.3f, escalaBase.y * 0.7f, 1f); // aplastada al caer
                Particulas.Polvo(transform.position, 4);
                siguienteAccion = Time.time + (loVe ? 0.45f : 1.4f);
            }
            else
            {
                float x = Mathf.Lerp(saltoDesdeX, saltoHastaX, k);
                float y = sueloY + 4f * AlturaSalto * k * (1f - k);
                transform.position = new Vector3(x, y, 0f);
                transform.localScale = new Vector3(escalaBase.x * 0.85f, escalaBase.y * 1.2f, 1f);
            }
            ComprobarContacto();
            return;
        }

        // Vuelve poco a poco a su forma y respira
        float respira = 1f + 0.06f * Mathf.Sin(tiempo * 5f);
        transform.localScale = Vector3.Lerp(transform.localScale,
            new Vector3(escalaBase.x / respira, escalaBase.y * respira, 1f), Time.deltaTime * 10f);
        ComprobarContacto();

        if (Time.time < siguienteAccion)
        {
            return;
        }

        // Salta hacia el jugador si lo ve; si no, da saltitos por su zona
        float objetivo = loVe ? transform.position.x + Mathf.Sign(aJugador.x) * 2.2f
                              : origenX + Random.Range(-rangoMovimiento, rangoMovimiento) * 0.5f;
        saltoDesdeX = transform.position.x;
        saltoHastaX = Mathf.Clamp(objetivo, origenX - rangoMovimiento, origenX + rangoMovimiento);
        sr.flipX = saltoHastaX < saltoDesdeX;
        saltoInicio = Time.time;
        saltando = true;
        if (loVe)
        {
            Sonido.Play("Sonidos/salto", 0.35f, 0.1f, 0.7f);
        }
    }

    // ------------------------------------------------------------------ Escupidora

    private void ActualizarEscupidora(Vector2 aJugador, bool loVe)
    {
        // Dormida parece una seta más del decorado
        if (!despierta)
        {
            if (loVe)
            {
                despierta = true;
                siguienteAccion = Time.time + 0.8f;
                Sonido.Play("Nivel3Audio/boss_herido", 0.5f, 0.05f, 1.8f);
                Particulas.Estallido(transform.position + Vector3.up * 0.4f, new Color(0.6f, 1f, 0.4f, 0.8f), 8, 3f, 0.2f, 0.6f, 0.5f);
            }
            return;
        }

        sr.flipX = aJugador.x < 0f;

        if (cargandoHasta > 0f)
        {
            // Se hincha antes de escupir
            float k = 1f - (cargandoHasta - Time.time) / 0.55f;
            transform.localScale = escalaBase * (1f + 0.3f * Mathf.Clamp01(k)) + new Vector3(Mathf.Sin(tiempo * 40f) * 0.05f, 0f, 0f);
            if (Time.time >= cargandoHasta)
            {
                cargandoHasta = -1f;
                Escupir();
                transform.localScale = new Vector3(escalaBase.x * 1.15f, escalaBase.y * 0.8f, 1f);
                siguienteAccion = Time.time + Random.Range(1.8f, 2.6f);
            }
            return;
        }

        transform.localScale = Vector3.Lerp(transform.localScale, escalaBase, Time.deltaTime * 8f);
        if (loVe && Time.time >= siguienteAccion)
        {
            cargandoHasta = Time.time + 0.55f;
        }
    }

    private void Escupir()
    {
        Sonido.Play("Nivel3Audio/boss_lanzar", 0.5f, 0.1f, 1.5f);
        Vector2 origen = transform.position + Vector3.up * (col.bounds.size.y * 0.8f);
        Vector2 destino = colliderJugador.bounds.center;
        float t = Mathf.Clamp(Mathf.Abs(destino.x - origen.x) / 7f, 0.6f, 1.3f);
        ProyectilJefe.Lanzar(origen, destino, t, dano, jugador, transform, sr, sueloY);
    }

    // ------------------------------------------------------------------ Venenosa

    private void ActualizarVenenosa(Vector2 aJugador)
    {
        if (cargandoHasta > 0f)
        {
            // Tiembla, se hincha y parpadea: ¡aléjate!
            float k = 1f - (cargandoHasta - Time.time) / 0.9f;
            transform.localScale = escalaBase * (1f + 0.45f * k);
            transform.position = new Vector3(origenX + Random.Range(-0.06f, 0.06f), sueloY, 0f);
            colorBase = Mathf.Repeat(Time.time * 10f, 1f) < 0.5f ? new Color(1f, 0.5f, 1f) : new Color(0.75f, 0.45f, 1f);
            if (Time.time >= cargandoHasta)
            {
                Reventar(2.4f, 4f, true);
            }
            return;
        }

        float respira = 1f + 0.08f * Mathf.Sin(tiempo * 3f);
        transform.localScale = new Vector3(escalaBase.x * respira, escalaBase.y / respira, 1f);
        if (Mathf.Abs(aJugador.x) <= 2.3f && Mathf.Abs(aJugador.y) <= 2f)
        {
            cargandoHasta = Time.time + 0.9f;
            Sonido.Play("Nivel3Audio/boss_carga", 0.5f, 0f, 1.6f);
        }
    }

    // Suelta una nube de gas y desaparece
    private void Reventar(float radio, float duracion, bool golpeDirecto)
    {
        muerta = true;
        Sonido.Play("Nivel3Audio/boss_gas", 0.7f, 0.1f, 1.3f);
        Particulas.Estallido(transform.position + Vector3.up * 0.4f, new Color(0.7f, 0.4f, 1f, 0.9f), 18, 6f, 0.25f, 0.7f, 0.5f);
        bool protegido = ObjetoNivel3.TieneFiltroHumo;
        if (golpeDirecto && !protegido && EfectosJefe.JugadorEnCirculo(colliderJugador, transform.position, radio * 0.7f))
        {
            jugador.TakeDamage(dano);
        }
        NubeToxica.Crear(transform.position + Vector3.up * radio * 0.4f, radio, duracion,
            protegido ? 0f : dano * 0.5f, 0.6f, jugador, sr);
        Destroy(gameObject);
    }

    // ------------------------------------------------------------------ Daño

    private void ComprobarContacto()
    {
        if (Time.time >= siguienteContacto && EfectosJefe.JugadorEnRect(colliderJugador, col.bounds.center, col.bounds.size * 0.8f))
        {
            jugador.TakeDamage(dano);
            siguienteContacto = Time.time + 1.3f;

            // Tras morder, la saltarina rebota hacia atrás para no quedarse pegada al jugador
            if (tipo == Tipo.Saltarina && !saltando)
            {
                float lado = Mathf.Sign(transform.position.x - colliderJugador.bounds.center.x);
                if (lado == 0f) lado = 1f;
                saltoDesdeX = transform.position.x;
                saltoHastaX = Mathf.Clamp(saltoDesdeX + lado * 2f, origenX - rangoMovimiento, origenX + rangoMovimiento);
                sr.flipX = saltoHastaX < saltoDesdeX;
                saltoInicio = Time.time;
                saltando = true;
                siguienteAccion = Time.time + 1f;
            }
        }
    }

    // Lo llama el ataque del jugador (PlayerMov)
    public void TakeDamage(float cantidad)
    {
        if (muerta || cantidad <= 0f)
        {
            return;
        }

        vida -= cantidad;
        flashHasta = Time.time + 0.12f;
        despierta = true;
        DamagePopup.Show(new Vector3(transform.position.x, col.bounds.max.y + 0.2f, 0f), Mathf.Round(cantidad), Color.white);
        Particulas.Estallido(col.bounds.center, new Color(0.9f, 0.85f, 0.7f), 6, 4f, 0.15f, 0.35f, 1f);
        Sonido.Play("Nivel3Audio/boss_herido", 0.45f, 0.1f, 1.7f);
        GameManager.Paron(0.03f);

        // Pequeño retroceso (la saltarina sale despedida hacia atrás)
        if (tipo == Tipo.Saltarina && !saltando)
        {
            float lado = Mathf.Sign(transform.position.x - colliderJugador.bounds.center.x);
            saltoDesdeX = transform.position.x;
            saltoHastaX = Mathf.Clamp(saltoDesdeX + lado * 1.2f, origenX - rangoMovimiento, origenX + rangoMovimiento);
            saltoInicio = Time.time;
            saltando = true;
        }

        if (vida <= 0f)
        {
            Morir();
        }
    }

    private void Morir()
    {
        GameManager.RegistrarEnemigo();
        if (tipo == Tipo.Venenosa)
        {
            // Aunque la mates, suelta una nube pequeña: golpea y apártate
            Reventar(1.5f, 2.5f, false);
            return;
        }

        muerta = true;
        Sonido.Play("Nivel3Audio/proyectil_impacto", 0.6f, 0.1f, 0.8f);
        Particulas.Estallido(col.bounds.center, new Color(0.95f, 0.6f, 0.3f, 0.9f), 16, 6f, 0.22f, 0.7f, 1f);
        Particulas.Estallido(col.bounds.center, new Color(0.6f, 1f, 0.4f, 0.7f), 10, 2.5f, 0.35f, 1f, -0.2f);
        if (Random.value < probabilidadCorazon)
        {
            ObjetoNivel3.CrearCorazon(col.bounds.center, sueloY, 15f, sr);
        }
        Destroy(gameObject);
    }
}
