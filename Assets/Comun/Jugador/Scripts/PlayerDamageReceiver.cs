using UnityEngine;
using UnityEngine.SceneManagement;

namespace Botellous
{
    // Vida del jugador. La usan los 3 niveles, aunque cada uno hace daño de una forma:
    //  - Nivel 1 y nivel 3: los enemigos y el jefe llaman a TakeDamage (con decimales).
    //  - Nivel 2: los esqueletos, balas y trampas mandan "RecibirDano" con SendMessage (puntos enteros).
    // Implementa IDamageable para que los enemigos del nivel 1 lo puedan encontrar.
    public class PlayerDamageReceiver : MonoBehaviour, IDamageable
    {
        // Vida del jugador; los valores se pueden ajustar desde el Inspector.
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField] private float currentHealth;
        // La barra de vida tiene 5 segmentos: 1 punto del nivel 2 = 1 segmento = maxHealth / 5
        [SerializeField] private int puntosNivel2 = 5;
        [SerializeField] private BarraVida barraVida;
        // Segundos que tarda en reiniciarse el nivel al morir
        [SerializeField] private float segundosReinicio = 2f;
        // Tras un golpe, el jugador es invulnerable un momento (parpadea) para que dos golpes
        // seguidos en el mismo instante no le quiten media vida de golpe.
        [SerializeField, Min(0f)] private float invulnerableTrasGolpe = 0.4f;
        // Sonido al recibir daño (si se deja vacío se usa Resources/Sonidos/jugador_herido)
        [SerializeField] private AudioClip sonidoHerido;

        private bool isDead;

        // Vida máxima actual (la usa la caída a la sala secreta del nivel 2 para quitar la mitad)
        public float MaxHealth => maxHealth;
        private SpriteRenderer spriteRenderer;
        // Tiempo que le queda al jugador para seguir en rojo tras un golpe
        private float tiempoRojo = 0f;
        private float invulnerableHasta = 0f;

        // Restaura la vida al comenzar la partida.
        private void Awake()
        {
            currentHealth = maxHealth;
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (sonidoHerido == null)
            {
                sonidoHerido = Resources.Load<AudioClip>("Sonidos/jugador_herido");
            }
        }

        // Pone la barra llena al empezar el nivel
        private void Start()
        {
            ActualizarBarra();
        }

        // Vuelve a su color normal cuando se acaba el tiempo en rojo
        private void Update()
        {
            tiempoRojo = tiempoRojo - Time.deltaTime;
            if (tiempoRojo <= 0 && spriteRenderer != null)
            {
                // Parpadea mientras es invulnerable
                bool parpadeo = !isDead && Time.time < invulnerableHasta && Mathf.Repeat(Time.time * 16f, 1f) < 0.5f;
                spriteRenderer.color = parpadeo ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
            }
        }

        // Resta vida y reinicia el nivel cuando llega a cero.
        public void TakeDamage(float amount)
        {
            // Si ya está muerto o el daño no es válido no hacemos nada
            // (Un golpe que quita toda la vida de una vez, como caer al vacío, mata aunque sea invulnerable;
            // si no, el jugador seguiría cayendo para siempre.)
            bool golpeLetal = amount >= maxHealth;
            if (isDead || amount <= 0f || (Time.time < invulnerableHasta && !golpeLetal))
            {
                return;
            }

            // La dificultad elegida en el menú cambia el daño recibido
            amount *= GameManager.MultDanoRecibido;
            invulnerableHasta = Time.time + invulnerableTrasGolpe;
            Sonido.Play(sonidoHerido, 0.8f, 0.08f);
            CamaraTemblor.Temblar(0.12f, 0.15f);

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            ActualizarBarra();

            // Se pone rojo un momento para que se note el golpe
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.red;
                tiempoRojo = 0.15f;
            }

            if (currentHealth <= 0f)
            {
                isDead = true;
                // Sonido de derrota: el mismo, más grave
                Sonido.Play(sonidoHerido, 1f, 0f, 0.6f);
                Debug.Log("El jugador ha sido derrotado.", this);
                // Quita las dagas cogidas en este intento para que no se dupliquen al reiniciar
                GetComponent<PlayerMov>().QuitarMejorasDelNivel();
                // Lo dejamos quieto pero activo, porque la cámara es hija del jugador
                // (si lo desactivamos, la pantalla se queda en negro)
                GetComponent<PlayerMov>().enabled = false;
                GetComponent<Rigidbody2D>().simulated = false;
                // Pantalla de "HAS MUERTO" y vuelta al nivel 1 con fundido
                GameManager.RegistrarMuerte();
                GameManager.MostrarGameOver(segundosReinicio);
            }
        }

        // Cura sin pasar de la vida máxima (corazón del nivel 1 y al matar enemigos).
        public void Heal(float amount)
        {
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            ActualizarBarra();
        }

        // Sube la vida máxima; si alsoHeal es true también cura esa cantidad (corazón del nivel 1).
        public void AddMaxHealth(float amount, bool alsoHeal)
        {
            maxHealth = maxHealth + amount;
            if (alsoHeal)
            {
                currentHealth = currentHealth + amount;
            }
            ActualizarBarra();
        }

        // Nivel 2: los esqueletos, las balas y las trampas quitan puntos de vida.
        // Pasamos los puntos a vida (con 100 de vida y 5 puntos, 1 punto = 20).
        public void RecibirDano(int puntos)
        {
            TakeDamage(puntos * maxHealth / puntosNivel2);
        }

        // Nivel 2: al matar un esqueleto se recuperan puntos de vida.
        public void RecuperarVida(int puntos)
        {
            Heal(puntos * maxHealth / puntosNivel2);
        }

        // La barra va por segmentos, así que pasamos la vida a segmentos (redondeando hacia arriba)
        private void ActualizarBarra()
        {
            if (barraVida != null)
            {
                int puntos = Mathf.CeilToInt(currentHealth / maxHealth * puntosNivel2);
                barraVida.Actualizar(puntos, puntosNivel2);
            }
        }

        // Vuelve a empezar la partida desde el nivel 1 (por si algún script lo llama con Invoke)
        private void ReiniciarNivel()
        {
            GameManager.ReiniciarPartida();
        }
    }
}
