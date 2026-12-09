using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Estilo de la interfaz creada por código, para que se vea igual que los menús del juego:
// los mismos sprites pixel art del menú (Resources/UI, copiados de Comun/UI/Sprites/Menu),
// la misma letra y el mismo dorado de los títulos y botones.
public static class EstiloUI
{
    // Colores de los textos del menú principal
    public static readonly Color Dorado = new Color(1f, 0.85f, 0.2f, 1f);
    public static readonly Color DoradoClaro = new Color(1f, 0.92f, 0.6f, 1f);
    public static readonly Color Contorno = new Color(0.12f, 0.07f, 0.02f, 1f);

    private static Sprite boton, panel, barra, tirador;

    public static Sprite SpriteBoton => boton != null ? boton : (boton = Resources.Load<Sprite>("UI/menu_boton"));
    public static Sprite SpritePanel => panel != null ? panel : (panel = Resources.Load<Sprite>("UI/menu_panel"));
    public static Sprite SpriteBarra => barra != null ? barra : (barra = Resources.Load<Sprite>("UI/menu_barra"));
    public static Sprite SpriteTirador => tirador != null ? tirador : (tirador = Resources.Load<Sprite>("UI/menu_tirador"));

    // Texto con la letra del juego, en negrita y con contorno oscuro
    public static Text Texto(Transform padre, string nombre, string contenido, int tamano, Color color)
    {
        Text t = GameManager.CrearTexto(padre, nombre, tamano, new Vector2(0.5f, 0.5f), Vector2.zero);
        t.text = contenido;
        t.color = color;
        t.GetComponent<Outline>().effectColor = Contorno;
        return t;
    }

    // Panel con el marco del menú
    public static RectTransform Panel(Transform padre, string nombre, Vector2 tamano)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.sizeDelta = tamano;
        Image img = go.GetComponent<Image>();
        PonerSprite(img, SpritePanel, new Color(0.08f, 0.07f, 0.06f, 0.95f));
        return rt;
    }

    // Botón con el mismo marco y texto dorado que los del menú principal
    public static Button Boton(Transform padre, string nombre, string texto, Vector2 tamano, int tamanoLetra, UnityAction alPulsar)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(padre, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.sizeDelta = tamano;
        Image img = go.GetComponent<Image>();
        PonerSprite(img, SpriteBoton, new Color(0.22f, 0.2f, 0.18f, 0.95f));

        Button b = go.GetComponent<Button>();
        b.targetGraphic = img;
        ColorBlock c = b.colors;
        c.normalColor = Color.white;
        c.highlightedColor = new Color(1f, 0.93f, 0.75f);
        c.pressedColor = new Color(0.75f, 0.65f, 0.5f);
        c.selectedColor = Color.white;
        b.colors = c;
        if (alPulsar != null)
        {
            b.onClick.AddListener(alPulsar);
        }

        Text t = Texto(go.transform, "Texto", texto, tamanoLetra, Dorado);
        ((RectTransform)t.transform).sizeDelta = tamano;
        return b;
    }

    // Pinta un slider (creado con DefaultControls) con la barra y el tirador del menú
    public static void EstilizarSlider(Slider s)
    {
        foreach (Image img in s.GetComponentsInChildren<Image>(true))
        {
            if (img.name == "Background")
            {
                PonerSprite(img, SpriteBarra, new Color(0.15f, 0.13f, 0.1f, 1f));
                img.color = new Color(0.45f, 0.4f, 0.35f, 1f);
            }
            else if (img.name == "Fill")
            {
                PonerSprite(img, SpriteBarra, Dorado);
                img.color = Dorado;
            }
            else if (img.name == "Handle" && SpriteTirador != null)
            {
                img.sprite = SpriteTirador;
                img.type = Image.Type.Simple;
                img.color = Color.white;
                img.preserveAspect = true;
            }
        }
    }

    private static void PonerSprite(Image img, Sprite sprite, Color siNoHay)
    {
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f; // igual que en el menú
            img.color = Color.white;
        }
        else
        {
            img.color = siNoHay;
        }
    }
}
