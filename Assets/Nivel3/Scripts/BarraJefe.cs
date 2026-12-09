using UnityEngine;
using UnityEngine.UI;

// Barra de vida grande del jefe, abajo en el centro de la pantalla (estilo de los menús del juego).
// La crea SalaJefe al despertar al jefe. El trozo de vida perdida se queda blanco un momento
// y luego baja, para que se note cuánto daño has hecho. En la fase 2 la barra se pone naranja
// y en la furia roja.
public class BarraJefe : MonoBehaviour
{
    private BossComportamiento jefe;
    private RectTransform relleno;
    private RectTransform rastro;
    private Image imagenRelleno;
    private CanvasGroup grupo;
    private float mostrado = 1f;    // lo que marca el rastro blanco (0..1)
    private float esperaRastro;
    private float anterior = 1f;
    private const float Ancho = 900f;

    public static BarraJefe Crear(BossComportamiento jefe, string nombre)
    {
        GameObject canvasGo = new GameObject("BarraJefe");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        BarraJefe b = canvasGo.AddComponent<BarraJefe>();
        b.jefe = jefe;
        b.grupo = canvasGo.AddComponent<CanvasGroup>();
        b.grupo.alpha = 0f;
        b.grupo.blocksRaycasts = false;

        // Marco
        GameObject marco = new GameObject("Marco", typeof(RectTransform), typeof(Image));
        marco.transform.SetParent(canvasGo.transform, false);
        RectTransform mrt = (RectTransform)marco.transform;
        mrt.anchorMin = mrt.anchorMax = mrt.pivot = new Vector2(0.5f, 0f);
        mrt.anchoredPosition = new Vector2(0f, 70f);
        mrt.sizeDelta = new Vector2(Ancho + 16f, 44f);
        Image imgMarco = marco.GetComponent<Image>();
        Ponerbarra(imgMarco, new Color(0.35f, 0.3f, 0.25f, 1f));

        b.rastro = Barra(marco.transform, "Rastro", new Color(1f, 0.95f, 0.85f, 1f));
        b.relleno = Barra(marco.transform, "Relleno", EstiloUI.Dorado);
        b.imagenRelleno = b.relleno.GetComponent<Image>();

        Text t = EstiloUI.Texto(marco.transform, "Nombre", nombre, 34, EstiloUI.Dorado);
        RectTransform trt = (RectTransform)t.transform;
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, 26f);
        return b;
    }

    private static RectTransform Barra(Transform padre, string nombre, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(8f, 0f);
        rt.sizeDelta = new Vector2(Ancho, 28f);
        Image img = go.GetComponent<Image>();
        Ponerbarra(img, color);
        return rt;
    }

    private static void Ponerbarra(Image img, Color color)
    {
        if (EstiloUI.SpriteBarra != null)
        {
            img.sprite = EstiloUI.SpriteBarra;
            img.type = Image.Type.Sliced;
        }
        img.color = color;
    }

    private void Update()
    {
        if (jefe == null)
        {
            Destroy(gameObject);
            return;
        }

        float vida = jefe.VidaMaxima > 0f ? Mathf.Clamp01(jefe.VidaActual / jefe.VidaMaxima) : 0f;

        // Aparece y, al morir el jefe, se desvanece
        float objetivoAlfa = jefe.IsDead ? 0f : 1f;
        grupo.alpha = Mathf.MoveTowards(grupo.alpha, objetivoAlfa, Time.unscaledDeltaTime * (jefe.IsDead ? 0.8f : 2f));

        if (vida < anterior)
        {
            esperaRastro = 0.5f; // el trozo blanco espera medio segundo antes de bajar
        }
        anterior = vida;
        esperaRastro -= Time.deltaTime;
        if (esperaRastro <= 0f)
        {
            mostrado = Mathf.MoveTowards(mostrado, vida, Time.deltaTime * 0.6f);
        }
        mostrado = Mathf.Max(mostrado, vida);

        relleno.sizeDelta = new Vector2(Ancho * vida, relleno.sizeDelta.y);
        rastro.sizeDelta = new Vector2(Ancho * mostrado, rastro.sizeDelta.y);
        relleno.gameObject.SetActive(vida > 0.001f);
        rastro.gameObject.SetActive(mostrado > 0.001f);

        Color color = jefe.EnFuria ? new Color(0.9f, 0.15f, 0.1f) : jefe.EnFase2 ? new Color(1f, 0.5f, 0.1f) : EstiloUI.Dorado;
        // En la furia la barra late
        if (jefe.EnFuria)
        {
            color = Color.Lerp(color, new Color(1f, 0.5f, 0.4f), 0.5f + 0.5f * Mathf.Sin(Time.time * 10f));
        }
        imagenRelleno.color = color;
    }
}
