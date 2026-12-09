using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Dificultad elegida en el menú principal. Cambia el daño que recibe el jugador y la vida del jefe.
public enum Dificultad { Facil = 0, Normal = 1, Dificil = 2 }

// Gestor común de toda la partida (sirve para los 3 niveles).
// Se crea solo al arrancar el juego y no se destruye al cambiar de escena, así que NO hay que ponerlo en ninguna escena.
// Se encarga de:
//  - la dificultad y el volumen (se guardan con PlayerPrefs),
//  - el tiempo de partida, las muertes y los récords,
//  - la regla de la partida: si mueres, vuelves a empezar desde el nivel 1,
//  - cambiar de escena con fundido a negro y el nombre del nivel,
//  - la pantalla de "HAS MUERTO" y la de "NIVEL SUPERADO" con las estadísticas,
//  - mensajes en pantalla y el pequeño parón al golpear (hit-stop).
// Uso desde otros scripts: GameManager.CargarEscena("Nivel3"), GameManager.Mensaje("Hola", 2f), etc.
public class GameManager : MonoBehaviour
{
    public static GameManager Instancia { get; private set; }

    // Nombre de la escena del menú (no cuenta tiempo de partida y no enseña título)
    public const string EscenaMenu = "MenuPrincipal";

    // ------------------------------------------------------------------ Estado de la partida
    public static float TiempoPartida { get; private set; }
    public static int Muertes { get; private set; }
    // Solo hay récord si la partida se empezó desde "Jugar" (no desde "Reanudar")
    public static bool PartidaDesdeElPrincipio { get; private set; }
    // Enemigos derrotados en esta partida y en el nivel actual
    public static int EnemigosPartida { get; private set; }
    public static int EnemigosNivel { get; private set; }
    // Tiempo de partida que llevaba al empezar el nivel actual
    private static float inicioNivel;

    // Primer nivel: al morir en cualquier nivel se vuelve aquí y la partida empieza de cero
    public const string EscenaPrimerNivel = "Level1Joel";

    // ------------------------------------------------------------------ Interfaz (se crea por código)
    private Image fundido;
    private Text titulo;
    private Text subtitulo;
    private Text mensaje;
    private Text reloj;
    private Text indicador;
    private BotellaLlorando botellaLlorando;
    private float mensajeHasta;
    private bool cambiandoEscena;
    private Coroutine paron;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Crear()
    {
        // Valores de partida limpios cada vez que arranca el juego (también al dar a Play en el editor)
        TiempoPartida = 0f;
        Muertes = 0;
        PartidaDesdeElPrincipio = false;
        EnemigosPartida = 0;

        GameObject go = new GameObject("GameManager");
        DontDestroyOnLoad(go);
        go.AddComponent<GameManager>();
    }

    private void Awake()
    {
        Instancia = this;
        AudioListener.volume = Volumen;
        CrearInterfaz();
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
    }

    private void Update()
    {
        // El reloj solo corre jugando (con la pausa Time.deltaTime vale 0)
        if (!EnMenu && !cambiandoEscena)
        {
            TiempoPartida += Time.deltaTime;
        }

        // HUD: tiempo de partida (solo en los niveles)
        reloj.text = EnMenu ? "" : "TIEMPO " + FormatoTiempo(TiempoPartida);

        if (mensaje.text.Length > 0 && Time.unscaledTime > mensajeHasta)
        {
            Color c = mensaje.color;
            c.a -= Time.unscaledDeltaTime * 2f;
            mensaje.color = c;
            if (c.a <= 0f)
            {
                mensaje.text = "";
            }
        }
    }

    private static bool EnMenu => SceneManager.GetActiveScene().name == EscenaMenu;

    // ------------------------------------------------------------------ Dificultad

    public static Dificultad Dificultad
    {
        get { return (Dificultad)Mathf.Clamp(PlayerPrefs.GetInt("Dificultad", 1), 0, 2); }
        set { PlayerPrefs.SetInt("Dificultad", (int)value); PlayerPrefs.Save(); }
    }

    public static string NombreDificultad(Dificultad d)
    {
        return d == Dificultad.Facil ? "Fácil" : d == Dificultad.Dificil ? "Difícil" : "Normal";
    }

    // Multiplicador del daño que recibe el jugador
    public static float MultDanoRecibido
    {
        get { return Dificultad == Dificultad.Facil ? 0.6f : Dificultad == Dificultad.Dificil ? 1.3f : 1f; }
    }

    // Multiplicador de la vida del jefe del nivel 3
    public static float MultVidaJefe
    {
        get { return Dificultad == Dificultad.Facil ? 0.75f : Dificultad == Dificultad.Dificil ? 1.15f : 1f; }
    }

    // ------------------------------------------------------------------ Volumen

    public static float Volumen
    {
        get { return PlayerPrefs.GetFloat("Volumen", 1f); }
        set
        {
            float v = Mathf.Clamp01(value);
            AudioListener.volume = v;
            PlayerPrefs.SetFloat("Volumen", v);
            PlayerPrefs.Save();
        }
    }

    // ------------------------------------------------------------------ Partida y récords

    // "Jugar" en el menú principal
    public static void NuevaPartida()
    {
        TiempoPartida = 0f;
        Muertes = 0;
        PartidaDesdeElPrincipio = true;
        EnemigosPartida = 0;
        PlayerMov.danoExtra = 0f;
        Tutorial.Reiniciar();
    }

    // "Reanudar" en el menú principal: se juega, pero esa partida no cuenta para el récord
    public static void ContinuarPartida()
    {
        PartidaDesdeElPrincipio = false;
    }

    public static void RegistrarMuerte()
    {
        Muertes++;
    }

    // Lo llaman los enemigos de los 3 niveles al morir
    public static void RegistrarEnemigo()
    {
        EnemigosPartida++;
        EnemigosNivel++;
    }

    // Mejor tiempo guardado para una dificultad (0 = no hay récord)
    public static float Record(Dificultad d)
    {
        return PlayerPrefs.GetFloat("Record_" + (int)d, 0f);
    }

    // Se llama al derrotar al jefe. Devuelve true si es un récord nuevo.
    public static bool TerminarPartida()
    {
        PlayerPrefs.DeleteKey("UltimoNivel"); // ya no hay nada que reanudar
        bool nuevo = false;
        if (PartidaDesdeElPrincipio)
        {
            float anterior = Record(Dificultad);
            if (anterior <= 0f || TiempoPartida < anterior)
            {
                PlayerPrefs.SetFloat("Record_" + (int)Dificultad, TiempoPartida);
                nuevo = true;
            }
        }
        PlayerPrefs.Save();
        PartidaDesdeElPrincipio = false;
        return nuevo;
    }

    public static string FormatoTiempo(float segundos)
    {
        int s = Mathf.FloorToInt(segundos);
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }

    // ------------------------------------------------------------------ Reiniciar la partida

    // Vuelve a empezar desde el nivel 1: tiempo a cero, sin daga y sin nada que reanudar.
    // (Las muertes se siguen contando: son los intentos de esta sesión.)
    private static void EmpezarDeCero()
    {
        TiempoPartida = 0f;
        PartidaDesdeElPrincipio = true;
        EnemigosPartida = 0;
        PlayerMov.danoExtra = 0f;
        PlayerPrefs.DeleteKey("UltimoNivel");
        PlayerPrefs.Save();
    }

    // "Reiniciar" del menú de pausa: también manda al nivel 1
    public static void ReiniciarPartida()
    {
        EmpezarDeCero();
        CargarEscena(EscenaPrimerNivel);
    }

    // ------------------------------------------------------------------ Cambio de escena

    // Carga una escena con fundido a negro. Usar siempre esto en vez de SceneManager.LoadScene.
    public static void CargarEscena(string nombre)
    {
        if (Instancia == null)
        {
            SceneManager.LoadScene(nombre);
            return;
        }
        if (Instancia.cambiandoEscena)
        {
            return;
        }
        Instancia.StartCoroutine(Instancia.RutinaCargar(nombre, 0.45f, null, null));
    }

    // Fin de un nivel (puerta del nivel 1, salida del nivel 2): congela el juego, enseña
    // "¡NIVEL X SUPERADO!" con el tiempo y los enemigos, y al pulsar cualquier tecla pasa al siguiente.
    public static void CompletarNivel(string siguiente)
    {
        if (Instancia == null)
        {
            SceneManager.LoadScene(siguiente);
            return;
        }
        if (Instancia.cambiandoEscena)
        {
            return;
        }
        Instancia.StartCoroutine(Instancia.RutinaCompletar(siguiente));
    }

    private IEnumerator RutinaCompletar(string siguiente)
    {
        cambiandoEscena = true; // el reloj se para
        int numero = SceneManager.GetActiveScene().buildIndex; // el menú es la 0, el nivel 1 es la 1...
        float tiempoNivel = TiempoPartida - inicioNivel;

        PlayerMov jugador = FindAnyObjectByType<PlayerMov>();
        if (jugador != null)
        {
            jugador.enabled = false;
        }
        Time.timeScale = 0f;
        Sonido.Play("Sonidos/fanfarria", 0.8f, 0f);

        string cuerpo = "Tiempo del nivel:  " + FormatoTiempo(tiempoNivel)
            + "\nEnemigos derrotados:  " + EnemigosNivel
            + "\nTiempo total:  " + FormatoTiempo(TiempoPartida);
        yield return RutinaPantalla("¡NIVEL " + numero + " SUPERADO!", cuerpo, "continuar", siguiente, 8f);
    }

    // Pantalla final al vencer al jefe: título, estadísticas y vuelta al menú al pulsar una tecla
    public static void PantallaFinal(string textoTitulo, string cuerpo)
    {
        if (Instancia == null)
        {
            SceneManager.LoadScene(EscenaMenu);
            return;
        }
        Instancia.cambiandoEscena = true;
        Instancia.StartCoroutine(Instancia.RutinaPantalla(textoTitulo, cuerpo, "volver al menú", EscenaMenu, 25f));
    }

    // Oscurece la pantalla, enseña el título dorado y el texto, espera a que se pulse algo y carga 'siguiente'
    private IEnumerator RutinaPantalla(string textoTitulo, string cuerpo, string paraQue, string siguiente, float esperaMaxima)
    {
        Time.timeScale = 0f;
        mensaje.text = "";
        mensajeHasta = 0f;
        fundido.raycastTarget = true;
        titulo.text = textoTitulo;
        titulo.color = new Color(1f, 0.85f, 0.2f, 0f);
        subtitulo.text = "\n" + cuerpo + "\n\n<size=26>Pulsa cualquier tecla para " + paraQue + "</size>";

        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
        {
            SetAlfa(t / 0.5f * 0.8f, t / 0.5f);
            yield return null;
        }
        SetAlfa(0.8f, 1f);

        // Espera a que pulse algo (o un rato), pero no antes de 1 segundo para que dé tiempo a leerlo
        float hasta = Time.unscaledTime + esperaMaxima;
        yield return new WaitForSecondsRealtime(1f);
        while (Time.unscaledTime < hasta && !AlgunaTeclaPulsada())
        {
            yield return null;
        }

        for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.4f;
            SetAlfa(0.8f + 0.2f * k, 1f - k);
            yield return null;
        }
        SetAlfa(1f, 0f);
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(siguiente);
    }

    // Teclado, ratón, mando o pantalla táctil
    public static bool AlgunaTeclaPulsada()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) return true;
        Gamepad g = Gamepad.current;
        return g != null && (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame);
    }

    // Pantalla de derrota: oscurece, enseña "HAS MUERTO" y vuelve a empezar la partida desde el nivel 1.
    public static void MostrarGameOver(float segundos)
    {
        EmpezarDeCero();
        if (Instancia == null)
        {
            SceneManager.LoadScene(EscenaPrimerNivel);
            return;
        }
        if (Instancia.cambiandoEscena)
        {
            return;
        }
        Sonido.Play("Sonidos/game_over", 0.8f, 0f);
        // Quita cualquier mensaje (por ejemplo un consejo del tutorial) para que no tape la pantalla
        Instancia.mensaje.text = "";
        Instancia.mensajeHasta = 0f;
        // La botella, triste, llora mientras sale "HAS MUERTO"
        Instancia.botellaLlorando.Mostrar();
        string sub = "Vuelves al nivel 1...";
        Instancia.StartCoroutine(Instancia.RutinaCargar(EscenaPrimerNivel,
            Mathf.Max(0.5f, segundos), "HAS MUERTO", sub));
    }

    private IEnumerator RutinaCargar(string escena, float duracionFundido, string textoTitulo, string textoSub)
    {
        cambiandoEscena = true;
        fundido.raycastTarget = true;
        titulo.color = new Color(0.85f, 0.1f, 0.1f, 0f);
        titulo.text = textoTitulo ?? "";
        subtitulo.text = textoSub ?? "";

        for (float t = 0f; t < duracionFundido; t += Time.unscaledDeltaTime)
        {
            float k = t / duracionFundido;
            SetAlfa(k * (textoTitulo != null ? 0.85f : 1f), k);
            yield return null;
        }
        SetAlfa(textoTitulo != null ? 0.85f : 1f, 1f);
        if (textoTitulo != null)
        {
            // Un poco más de tiempo para ver a la botella llorando
            yield return new WaitForSecondsRealtime(1.8f);
        }

        // Si veníamos de la pausa el juego estaría congelado
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(escena);
    }

    // Al cargar cualquier escena: fundido desde negro y nombre del nivel
    private void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        StopAllCoroutines();
        paron = null;
        botellaLlorando.Ocultar();
        // Empieza a contar el tiempo y los enemigos de este nivel
        inicioNivel = TiempoPartida;
        EnemigosNivel = 0;
        indicador.text = "";
        Time.timeScale = 1f;
        StartCoroutine(RutinaEntrar(TituloDe(escena.name)));

        // Consejos de controles al empezar el nivel 1 (solo la primera vez de cada partida)
        if (escena.name == EscenaPrimerNivel)
        {
            Tutorial.EmpezarSiHaceFalta();
        }
    }

    private IEnumerator RutinaEntrar(string nombreNivel)
    {
        cambiandoEscena = false;
        titulo.text = nombreNivel ?? "";
        titulo.color = new Color(1f, 0.85f, 0.2f, 0f);
        subtitulo.text = nombreNivel != null ? "Dificultad: " + NombreDificultad(Dificultad) : "";
        SetAlfa(1f, nombreNivel != null ? 1f : 0f);
        fundido.raycastTarget = false;

        yield return new WaitForSecondsRealtime(nombreNivel != null ? 0.9f : 0.05f);
        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
        {
            float k = 1f - t / 0.6f;
            SetAlfa(k, nombreNivel != null ? 1f : k);
            yield return null;
        }
        SetAlfa(0f, nombreNivel != null ? 1f : 0f);

        if (nombreNivel != null)
        {
            yield return new WaitForSecondsRealtime(1.2f);
            for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                SetAlfa(0f, 1f - t / 0.8f);
                yield return null;
            }
        }
        SetAlfa(0f, 0f);
    }

    // Nombre que se enseña al entrar en cada nivel
    private static string TituloDe(string escena)
    {
        switch (escena)
        {
            case "Level1Joel": return "NIVEL 1";
            case "Nivel2_Catacumbas": return "NIVEL 2 · LAS CATACUMBAS";
            case "Nivel3": return "NIVEL 3 · EL BOSQUE";
            default: return null;
        }
    }

    private void SetAlfa(float negro, float textos)
    {
        fundido.color = new Color(0f, 0f, 0f, negro);
        Color c = titulo.color; c.a = textos; titulo.color = c;
        subtitulo.color = new Color(1f, 1f, 1f, textos * 0.8f);
    }

    // ------------------------------------------------------------------ Mensajes y hit-stop

    // Texto pequeño debajo del reloj (por ejemplo "FILTRO DE HUMO"). Vacío para quitarlo.
    public static void Indicador(string texto)
    {
        if (Instancia != null)
        {
            Instancia.indicador.text = texto;
        }
    }

    // Texto corto en la parte de arriba de la pantalla (por ejemplo al coger un objeto)
    public static void Mensaje(string texto, float segundos)
    {
        // Mientras sale "HAS MUERTO" o la pantalla de fin de nivel no se ponen mensajes encima
        if (Instancia == null || Instancia.cambiandoEscena)
        {
            return;
        }
        Instancia.mensaje.text = texto;
        Instancia.mensaje.color = new Color(1f, 0.95f, 0.6f, 1f);
        Instancia.mensajeHasta = Time.unscaledTime + segundos;
    }

    // Congela el juego un instante para que los golpes se sientan más fuertes
    public static void Paron(float segundos)
    {
        if (Instancia == null || Time.timeScale != 1f || Instancia.cambiandoEscena)
        {
            return;
        }
        Instancia.paron = Instancia.StartCoroutine(Instancia.RutinaParon(segundos));
    }

    private IEnumerator RutinaParon(float segundos)
    {
        const float lento = 0.05f;
        Time.timeScale = lento;
        yield return new WaitForSecondsRealtime(segundos);
        // Si mientras tanto se abrió la pausa (timeScale = 0) no la quitamos
        if (Time.timeScale == lento)
        {
            Time.timeScale = 1f;
        }
        paron = null;
    }

    // ------------------------------------------------------------------ Interfaz

    private void CrearInterfaz()
    {
        GameObject canvasGo = new GameObject("InterfazGameManager");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // por encima de todo
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        GameObject f = new GameObject("Fundido", typeof(RectTransform), typeof(Image));
        f.transform.SetParent(canvasGo.transform, false);
        RectTransform rt = (RectTransform)f.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        fundido = f.GetComponent<Image>();
        fundido.color = new Color(0f, 0f, 0f, 0f);
        fundido.raycastTarget = false;

        titulo = CrearTexto(canvasGo.transform, "Titulo", 96, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f));
        subtitulo = CrearTexto(canvasGo.transform, "Subtitulo", 40, new Vector2(0.5f, 0.5f), new Vector2(0f, -50f));
        mensaje = CrearTexto(canvasGo.transform, "Mensaje", 44, new Vector2(0.5f, 1f), new Vector2(0f, -170f));
        botellaLlorando = BotellaLlorando.Crear(canvasGo.transform, titulo);

        reloj = CrearTexto(canvasGo.transform, "Reloj", 30, new Vector2(1f, 1f), new Vector2(-30f, -24f));
        ((RectTransform)reloj.transform).sizeDelta = new Vector2(400f, 44f);
        reloj.alignment = TextAnchor.UpperRight;
        reloj.color = new Color(1f, 0.92f, 0.6f, 0.95f); // dorado claro, como el menú
        indicador = CrearTexto(canvasGo.transform, "Indicador", 26, new Vector2(1f, 1f), new Vector2(-30f, -64f));
        ((RectTransform)indicador.transform).sizeDelta = new Vector2(400f, 40f);
        indicador.alignment = TextAnchor.UpperRight;
        indicador.color = new Color(1f, 0.85f, 0.2f, 1f);
    }

    public static Font Fuente()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return font != null ? font : Font.CreateDynamicFontFromOSFont("Arial", 32);
    }

    public static Text CrearTexto(Transform padre, string nombre, int tamano, Vector2 ancla, Vector2 posicion)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = ancla;
        rt.anchoredPosition = posicion;
        rt.sizeDelta = new Vector2(1600f, tamano * 1.6f);
        Text t = go.AddComponent<Text>();
        t.font = Fuente();
        t.fontSize = tamano;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.text = "";
        t.color = new Color(1f, 1f, 1f, 0f);
        // Contorno marrón oscuro, como los textos dorados del menú
        Outline contorno = go.AddComponent<Outline>();
        contorno.effectDistance = new Vector2(2f, -2f);
        contorno.effectColor = new Color(0.12f, 0.07f, 0.02f, 1f);
        return t;
    }
}
