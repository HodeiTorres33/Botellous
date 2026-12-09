using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menú de pausa (GDD 7.1): congela el juego con Time.timeScale = 0.
// Se abre y se cierra con Esc (o la tecla elegida en Opciones > Controles, o Start en el mando). En el móvil, el botón de pausa de ControlesMovil también "pulsa" Esc.
public class MenuPausa : MonoBehaviour
{
    // Panel oscuro con los botones (empieza desactivado)
    public GameObject panelPausa;
    // Nombre exacto de la escena del menú principal (sin el .unity)
    public string escenaMenuPrincipal = "MenuPrincipal";

    private bool pausado = false;

    // Empieza sin pausa y guarda en qué nivel estamos
    void Start()
    {
        panelPausa.SetActive(false);
        CrearSliderVolumen();

        // Guardamos en qué nivel está el jugador para poder reanudar desde el menú principal.
        // PlayerPrefs guarda datos pequeños que se mantienen aunque se cierre el juego.
        PlayerPrefs.SetString("UltimoNivel", SceneManager.GetActiveScene().name);
        PlayerPrefs.Save();
    }

    // Esc abre o cierra la pausa (el botón de pausa del móvil también pulsa Esc)
    void Update()
    {
        if (Controles.Pulsada(Accion.Pausa))
        {
            if (pausado)
            {
                Reanudar();
            }
            else
            {
                Pausar();
            }
        }
    }

    // Si el juego deja de estar delante (cambias de ventana, te llaman al móvil...) se pausa solo
    void OnApplicationFocus(bool tieneFoco)
    {
        if (!tieneFoco)
        {
            PausarSiSeEstaJugando();
        }
    }

    void OnApplicationPause(bool enPausa)
    {
        if (enPausa)
        {
            PausarSiSeEstaJugando();
        }
    }

    // Solo si se está jugando de verdad (no en un fundido ni en la pantalla de nivel superado)
    private void PausarSiSeEstaJugando()
    {
        if (!pausado && Time.timeScale > 0.5f)
        {
            Pausar();
        }
    }

    // Abre el panel de pausa y congela el juego
    public void Pausar()
    {
        pausado = true;
        panelPausa.SetActive(true);
        // Con la escala de tiempo a 0 se para todo lo que usa Time.deltaTime, las físicas y las animaciones
        Time.timeScale = 0f;
        // El sonido no depende del tiempo del juego, así que lo pausamos aparte
        AudioListener.pause = true;
    }

    // Cierra el panel y el juego sigue
    public void Reanudar()
    {
        pausado = false;
        panelPausa.SetActive(false);
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    // Vuelve a empezar la partida desde el nivel 1 (igual que al morir)
    public void ReiniciarNivel()
    {
        // Quitamos las dagas cogidas en este intento para que no se dupliquen al reiniciar
        PlayerMov jugador = FindAnyObjectByType<PlayerMov>();
        if (jugador != null)
        {
            jugador.QuitarMejorasDelNivel();
        }

        // GameManager devuelve el tiempo y el sonido antes de cambiar de escena
        GameManager.ReiniciarPartida();
    }

    // Vuelve al menú principal
    public void IrAlMenuPrincipal()
    {
        GameManager.CargarEscena(escenaMenuPrincipal);
    }

    // Añade al panel de pausa un control de volumen (se guarda para las siguientes partidas)
    private void CrearSliderVolumen()
    {
        GameObject slider = DefaultControls.CreateSlider(new DefaultControls.Resources());
        slider.name = "SliderVolumen";
        slider.transform.SetParent(panelPausa.transform, false);
        RectTransform rt = (RectTransform)slider.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(60f, 40f);
        rt.sizeDelta = new Vector2(360f, 30f);

        Slider s = slider.GetComponent<Slider>();
        s.minValue = 0f;
        s.maxValue = 1f;
        s.SetValueWithoutNotify(GameManager.Volumen);
        s.onValueChanged.AddListener(v => GameManager.Volumen = v);
        // Con la barra y el tirador pixel art del menú principal
        EstiloUI.EstilizarSlider(s);

        Text etiqueta = EstiloUI.Texto(slider.transform, "Etiqueta", "Volumen", 30, Color.white);
        RectTransform ert = (RectTransform)etiqueta.transform;
        ert.anchorMin = ert.anchorMax = new Vector2(0f, 0.5f);
        ert.anchoredPosition = new Vector2(-20f, 0f);
        ert.pivot = new Vector2(1f, 0.5f);
        ert.sizeDelta = new Vector2(200f, 40f);
        etiqueta.alignment = TextAnchor.MiddleRight;
    }
}
