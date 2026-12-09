using System.Collections;
using UnityEngine;

// Sala del jefe (nivel 3). Va en el objeto TriggerPuerta: cuando el jugador entra,
// baja la puerta para encerrarlo y despierta al jefe. No hay punto de control:
// si el jugador muere, la partida vuelve a empezar desde el nivel 1 (lo hace GameManager).
// También lleva la música del nivel, el filtro de humo escondido y, al ganar,
// la pantalla final con el tiempo y la vuelta al menú.
// (Antes se llamaba GameManager; ahora el GameManager es el común de Comun/Scripts.)
[RequireComponent(typeof(BoxCollider2D))]
public class SalaJefe : MonoBehaviour
{
    // Referencias y ajustes para abrir la puerta y activar al jefe.
    [SerializeField] private Transform doorTilemap;
    [SerializeField] private GridLayout grid;
    [SerializeField] private BossComportamiento boss;
    [SerializeField, Min(1)] private int blocksToMove = 6;
    // Segundos que tarda la puerta en bajar (0 = de golpe)
    [SerializeField, Min(0f)] private float duracionPuerta = 0.35f;
    // Dónde está escondido el filtro de humo (el foso escalonado de abajo a la izquierda)
    [SerializeField] private bool ponerFiltroHumo = true;
    [SerializeField] private Vector2 posicionFiltroHumo = new Vector2(12f, -12.4f);

    [Header("Trampas del bosque")]
    // Respiraderos de gas (posición del suelo donde salen)
    [SerializeField] private Vector2[] respiraderosGas = { new Vector2(9.5f, -2f), new Vector2(35.8f, -9f) };
    [SerializeField, Min(0f)] private float danoRespiradero = 10f;

    [Header("Presentación del jefe")]
    [SerializeField] private string nombreJefe = "EL GUARDIÁN PODRIDO";
    [SerializeField] private string subtituloJefe = "Señor del bosque envenenado";

    // La presentación solo se ve la primera vez (en los siguientes intentos se salta)
    private static bool presentacionVista;

    private GameObject finJuegoCanvas;

    private bool finJuegoMostrado;

    // Para que la puerta solo se mueva una vez
    private bool doorHasMoved;
    private Rigidbody2D bossRigidbody;

    // Comprueba las referencias y deja al jefe inactivo hasta abrir la puerta.
    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;

        if (doorTilemap == null || grid == null || boss == null)
        {
            Debug.LogError("GameManager necesita referencias al Tilemap Puerta, al Grid y al jefe.", this);
            enabled = false;
            return;
        }

        bossRigidbody = boss.GetComponent<Rigidbody2D>();
        bossRigidbody.simulated = false;
        boss.enabled = false;

        finJuegoCanvas = GameObject.FindGameObjectWithTag("FinJuego");

        if (finJuegoCanvas == null)
        {
            Debug.LogWarning("No se encontró ningún objeto con el tag FinJuego; al ganar solo se volverá al menú.", this);
        }
        else
        {
            finJuegoCanvas.SetActive(false);
        }
    }

    // Música tranquila mientras se explora el bosque. El nivel siempre empieza de cero:
    // hay que volver a encontrar el filtro de humo.
    private void Start()
    {
        MusicaNivel3.Crear().TocarBosque();
        ObjetoNivel3.OlvidarFiltro();

        BosqueNivel3.Crear(respiraderosGas, danoRespiradero, boss.GetComponent<SpriteRenderer>());

        if (ponerFiltroHumo)
        {
            ObjetoNivel3.CrearFiltro(posicionFiltroHumo, boss.GetComponent<SpriteRenderer>());
        }
    }

    // Al entrar el jugador, mueve el Tilemap y activa al jefe una sola vez.
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (doorHasMoved || !other.CompareTag("Player"))
        {
            return;
        }

        doorHasMoved = true;

        // Calcula cuánto mide en el mundo bajar 'blocksToMove' casillas y mueve la puerta
        Vector3 startCell = grid.CellToWorld(Vector3Int.zero);
        Vector3 destinationCell = grid.CellToWorld(Vector3Int.down * blocksToMove);
        StartCoroutine(BajarPuerta(destinationCell - startCell));

        Sonido.Play("Nivel3Audio/boss_golpe", 0.9f, 0f, 0.7f);
        CamaraTemblor.Temblar(0.25f, 0.5f);
        if (MusicaNivel3.Instancia != null)
        {
            MusicaNivel3.Instancia.TocarJefe();
        }

        if (presentacionVista)
        {
            DespertarJefe();
        }
        else
        {
            presentacionVista = true;
            StartCoroutine(Presentacion(other.gameObject));
        }
    }

    // Activa las físicas y el comportamiento del jefe
    private void DespertarJefe()
    {
        bossRigidbody.simulated = true;
        boss.enabled = true;
        // Barra de vida grande abajo en la pantalla
        BarraJefe.Crear(boss, nombreJefe);
        Sonido.Play("Nivel3Audio/boss_rugido", 0.8f, 0f);
        CamaraTemblor.Temblar(0.3f, 0.9f);
    }

    // Pequeña cinemática: el jugador se queda quieto, la cámara va hasta el jefe, sale su nombre, ruge y vuelve
    private IEnumerator Presentacion(GameObject jugador)
    {
        PlayerMov mov = jugador.GetComponent<PlayerMov>();
        Rigidbody2D rbJugador = jugador.GetComponent<Rigidbody2D>();
        Animator animJugador = jugador.GetComponent<Animator>();
        if (mov != null)
        {
            mov.enabled = false;
        }
        if (rbJugador != null)
        {
            rbJugador.linearVelocity = new Vector2(0f, rbJugador.linearVelocity.y);
        }
        if (animJugador != null)
        {
            animJugador.SetBool("IsMoving", false);
        }

        Camera cam = Camera.main;
        Transform camT = cam != null ? cam.transform : null;
        Vector3 localInicial = camT != null ? camT.localPosition : Vector3.zero;
        Vector3 desplazamiento = Vector3.zero;
        if (camT != null)
        {
            float objetivoX = boss.transform.position.x - 2.5f;
            desplazamiento = new Vector3(objetivoX - camT.position.x, boss.transform.position.y + 1.5f - camT.position.y, 0f);
        }

        yield return new WaitForSeconds(0.4f);
        yield return MoverCamara(camT, localInicial, Vector3.zero, desplazamiento, 1f);

        GameManager.Mensaje("<size=72>" + nombreJefe + "</size>\n<size=34>" + subtituloJefe + "</size>", 2.2f);
        Sonido.Play("Nivel3Audio/boss_rugido", 1f, 0f, 0.9f);
        CamaraTemblor.Temblar(0.35f, 1.2f);
        Vector3 centro = boss.GetComponent<Collider2D>().bounds.center;
        Particulas.Estallido(centro, new Color(0.5f, 1f, 0.3f, 0.7f), 25, 7f, 0.35f, 1.2f, -0.2f);
        yield return new WaitForSeconds(1.8f);

        yield return MoverCamara(camT, localInicial, desplazamiento, Vector3.zero, 0.6f);
        if (camT != null)
        {
            camT.localPosition = localInicial;
        }

        if (mov != null)
        {
            mov.enabled = true;
        }
        DespertarJefe();
    }

    private static IEnumerator MoverCamara(Transform camT, Vector3 localInicial, Vector3 desde, Vector3 hasta, float segundos)
    {
        if (camT == null)
        {
            yield break;
        }
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / segundos);
            Vector3 mundo = Vector3.Lerp(desde, hasta, k);
            camT.localPosition = localInicial + (camT.parent != null ? camT.parent.InverseTransformVector(mundo) : mundo);
            yield return null;
        }
    }

    // La puerta baja deprisa en vez de teletransportarse
    private IEnumerator BajarPuerta(Vector3 desplazamiento)
    {
        Vector3 inicio = doorTilemap.position;
        Vector3 fin = inicio + desplazamiento;
        for (float t = 0f; t < duracionPuerta; t += Time.deltaTime)
        {
            float k = t / duracionPuerta;
            doorTilemap.position = Vector3.Lerp(inicio, fin, k * k);
            yield return null;
        }
        doorTilemap.position = fin;
    }

    private void Update()
    {
        if (!finJuegoMostrado && boss != null && boss.IsDead)
        {
            MostrarFinJuego();
        }
    }

    private void MostrarFinJuego()
    {
        finJuegoMostrado = true;
        if (MusicaNivel3.Instancia != null)
        {
            MusicaNivel3.Instancia.Victoria();
        }
        // Estadísticas de la partida (y récord si se empezó desde "Jugar")
        bool completa = GameManager.PartidaDesdeElPrincipio;
        bool record = GameManager.TerminarPartida();
        string texto = "Tiempo:  " + GameManager.FormatoTiempo(GameManager.TiempoPartida)
            + "\nEnemigos derrotados:  " + GameManager.EnemigosPartida
            + "\nIntentos fallidos:  " + GameManager.Muertes
            + "\nDificultad:  " + GameManager.NombreDificultad(GameManager.Dificultad);
        if (record)
        {
            texto += "\n<color=#FFD54A>¡NUEVO RÉCORD!</color>";
        }
        else if (completa)
        {
            texto += "\nRécord:  " + GameManager.FormatoTiempo(GameManager.Record(GameManager.Dificultad));
        }
        StartCoroutine(TerminarJuego(texto));
    }

    // Deja ver la muerte del jefe y el cartel "JEFE DERROTADO"; luego el jugador recicla su botella
    // en un contenedor amarillo (FinalReciclaje) y sale la pantalla final con las estadísticas.
    private IEnumerator TerminarJuego(string estadisticas)
    {
        yield return new WaitForSeconds(1.5f);
        if (finJuegoCanvas != null)
        {
            finJuegoCanvas.SetActive(true);
            yield return new WaitForSeconds(2f);
            finJuegoCanvas.SetActive(false);
        }

        GameObject jugador = GameObject.FindGameObjectWithTag("Player");
        bool terminado = false;
        if (jugador != null)
        {
            FinalReciclaje.Empezar(jugador, boss.transform.position, () => terminado = true);
            while (!terminado)
            {
                yield return null;
            }
        }

        // Partida terminada: se empieza de cero la próxima vez
        PlayerMov.danoExtra = 0f;
        GameManager.PantallaFinal("¡HAS SALVADO EL BOSQUE!", estadisticas);
    }
}
