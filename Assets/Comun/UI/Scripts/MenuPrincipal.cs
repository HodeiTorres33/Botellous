using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menú principal (portada del juego). Los botones Jugar, Opciones, Créditos y Salir
// están dibujados en la imagen de fondo; encima hay botones transparentes que llaman a estas funciones.
public class MenuPrincipal : MonoBehaviour
{
    // Nombre exacto de la escena con la que empieza el juego (sin el .unity)
    public string escenaJuego = "Level1Joel";
    public GameObject panelOpciones;
    public GameObject panelCreditos;
    // Botón "Reanudar partida" del panel de opciones
    public Button botonReanudar;

    // Prepara el menú: tiempo normal, paneles cerrados y botón de reanudar
    void Start()
    {
        // Por si venimos del menú de pausa con el juego congelado
        Time.timeScale = 1f;
        CerrarPaneles();

        // Si nunca se ha jugado no hay nada que reanudar, así que el botón sale desactivado
        botonReanudar.interactable = PlayerPrefs.HasKey("UltimoNivel");

        // El slider de volumen de opciones empieza en el volumen guardado
        Slider sliderVolumen = panelOpciones.GetComponentInChildren<Slider>(true);
        if (sliderVolumen != null)
        {
            sliderVolumen.SetValueWithoutNotify(GameManager.Volumen);
        }

        CrearSelectorDificultad();
        TocarMusica();
    }

    // Música del menú en bucle, entrando poco a poco
    private void TocarMusica()
    {
        AudioClip clip = Sonido.Cargar("Sonidos/musica_menu");
        if (clip == null)
        {
            return;
        }
        AudioSource musica = gameObject.AddComponent<AudioSource>();
        musica.clip = clip;
        musica.loop = true;
        musica.volume = 0f;
        musica.Play();
        StartCoroutine(SubirVolumen(musica, 0.45f, 2f));
    }

    private IEnumerator SubirVolumen(AudioSource fuente, float objetivo, float segundos)
    {
        for (float t = 0f; t < segundos; t += Time.unscaledDeltaTime)
        {
            fuente.volume = objetivo * t / segundos;
            yield return null;
        }
        fuente.volume = objetivo;
    }

    // Los paneles aparecen con una pequeña animación (crecen y se hacen visibles)
    private IEnumerator Aparecer(GameObject panel)
    {
        CanvasGroup grupo = panel.GetComponent<CanvasGroup>();
        if (grupo == null)
        {
            grupo = panel.AddComponent<CanvasGroup>();
        }
        Transform t = panel.transform;
        Vector3 escala = Vector3.one;
        for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / 0.25f)
        {
            float e = 1f - (1f - k) * (1f - k);
            grupo.alpha = e;
            t.localScale = escala * Mathf.Lerp(0.85f, 1f, e);
            yield return null;
        }
        grupo.alpha = 1f;
        t.localScale = escala;
    }

    // Botones de controles y dificultad, y el récord, abajo a la izquierda de la portada
    // (creados por código con los mismos sprites y letra que los botones del menú)
    private Text textoDificultad;
    private Text textoRecord;
    private PanelControles panelControles;

    private void CrearSelectorDificultad()
    {
        Canvas canvas = panelOpciones.GetComponentInParent<Canvas>(true);
        if (canvas == null)
        {
            return;
        }

        Transform raiz = canvas.rootCanvas.transform;
        Button dificultad = EstiloUI.Boton(raiz, "BotonDificultad", "", new Vector2(400f, 72f), 34, CambiarDificultad);
        RectTransform rt = (RectTransform)dificultad.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(30f, 80f);
        textoDificultad = dificultad.GetComponentInChildren<Text>();

        textoRecord = EstiloUI.Texto(dificultad.transform, "Record", "", 26, EstiloUI.DoradoClaro);
        RectTransform rrt = (RectTransform)textoRecord.transform;
        rrt.anchorMin = rrt.anchorMax = rrt.pivot = new Vector2(0f, 0.5f);
        rrt.anchoredPosition = new Vector2(6f, -58f);
        rrt.sizeDelta = new Vector2(600f, 36f);
        textoRecord.alignment = TextAnchor.MiddleLeft;

        Button controles = EstiloUI.Boton(raiz, "BotonControles", "Controles", new Vector2(400f, 72f), 34, AbrirControles);
        RectTransform crt = (RectTransform)controles.transform;
        crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0f, 0f);
        crt.anchoredPosition = new Vector2(30f, 165f);

        // Justo encima del fondo, para que los paneles de opciones y créditos se dibujen por encima
        dificultad.transform.SetSiblingIndex(1);
        controles.transform.SetSiblingIndex(1);
        ActualizarTextosDificultad();

        panelControles = PanelControles.Crear(raiz);
        panelControles.gameObject.SetActive(false);
    }

    // Abre el panel para cambiar las teclas
    public void AbrirControles()
    {
        Sonido.Play("Sonidos/recoger", 0.3f, 0f, 0.8f);
        panelControles.Abrir();
        StartCoroutine(Aparecer(panelControles.gameObject));
    }

    // Fácil -> Normal -> Difícil -> Fácil...
    public void CambiarDificultad()
    {
        GameManager.Dificultad = (Dificultad)(((int)GameManager.Dificultad + 1) % 3);
        Sonido.Play("Sonidos/recoger", 0.5f, 0f);
        ActualizarTextosDificultad();
    }

    private void ActualizarTextosDificultad()
    {
        Dificultad d = GameManager.Dificultad;
        textoDificultad.text = "Dificultad: " + GameManager.NombreDificultad(d);
        float record = GameManager.Record(d);
        textoRecord.text = record > 0f ? "Récord (" + GameManager.NombreDificultad(d) + "): " + GameManager.FormatoTiempo(record) : "Sin récord todavía";
    }

    // Carga el último nivel en el que estuvo el jugador (lo guarda MenuPausa al empezar cada nivel)
    public void Reanudar()
    {
        GameManager.ContinuarPartida();
        GameManager.CargarEscena(PlayerPrefs.GetString("UltimoNivel"));
    }

    // Empieza una partida nueva desde el nivel 1
    public void Jugar()
    {
        // Partida nueva: el jugador empieza sin dagas
        // Partida nueva: tiempo, muertes y dagas a cero
        GameManager.NuevaPartida();
        GameManager.CargarEscena(escenaJuego);
    }

    // Enseña el panel de opciones (volumen, pantalla completa, reanudar)
    public void AbrirOpciones()
    {
        panelOpciones.SetActive(true);
        Sonido.Play("Sonidos/recoger", 0.3f, 0f, 0.8f);
        StartCoroutine(Aparecer(panelOpciones));
    }

    // Enseña el panel de créditos
    public void AbrirCreditos()
    {
        panelCreditos.SetActive(true);
        Sonido.Play("Sonidos/recoger", 0.3f, 0f, 0.8f);
        StartCoroutine(Aparecer(panelCreditos));
    }

    // Botón "Volver" de los dos paneles
    public void CerrarPaneles()
    {
        panelOpciones.SetActive(false);
        panelCreditos.SetActive(false);
    }

    // Slider de volumen (de 0 a 1): cambia el volumen de todo el juego
    public void CambiarVolumen(float volumen)
    {
        // Se guarda para la próxima vez que se abra el juego
        GameManager.Volumen = volumen;
    }

    // Casilla de pantalla completa
    public void CambiarPantallaCompleta(bool activada)
    {
        Screen.fullScreen = activada;
    }

    // Cierra el juego
    public void Salir()
    {
        Debug.Log("Salir del juego");
        Application.Quit(); // en el editor no hace nada, solo funciona en el juego ya compilado
    }
}
