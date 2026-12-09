using UnityEngine;
using UnityEngine.UI;

// Animación de la pantalla "HAS MUERTO": la botella protagonista, triste, llorando.
// Es pixel art hecho a partir de mapas de letras (dos fotogramas para que las lágrimas bajen)
// y además le caen gotas. Vive en la interfaz del GameManager y se ve a la vez que el título.
public class BotellaLlorando : MonoBehaviour
{
    // 14 x 25 píxeles. Fotograma A: lágrimas junto a los ojos
    private static readonly string[] FotogramaA =
    {
        ".....####.....",
        "....#cccc#....",
        "....#cccc#....",
        ".....####.....",
        ".....#bb#.....",
        "....#bbbb#....",
        "...#bbbbbb#...",
        "..#bbbbbbbb#..",
        "..#bhbbbbbb#..",
        "..#bhbbbbbb#..",
        "..#bbebbebb#..",
        "..#bebbbbeb#..",
        "..#bbkbbkbb#..",
        "..#bbtbbtbb#..",
        "..#bhbbbbbb#..",
        "..#bhbbbbbb#..",
        "..#bbbkkbbb#..",
        "..#bbkbbkbb#..",
        "..#wwwwwwww#..",
        "..#wwwwwwww#..",
        "..#bhbbbbbb#..",
        "..#bhbbbbbb#..",
        "..#bbbbbbbb#..",
        "..#bbbbbbbb#..",
        "...########...",
    };

    // Fotograma B: las lágrimas han bajado por las mejillas
    private static readonly string[] FotogramaB =
    {
        ".....####.....",
        "....#cccc#....",
        "....#cccc#....",
        ".....####.....",
        ".....#bb#.....",
        "....#bbbb#....",
        "...#bbbbbb#...",
        "..#bbbbbbbb#..",
        "..#bhbbbbbb#..",
        "..#bhbbbbbb#..",
        "..#bbebbebb#..",
        "..#bebbbbeb#..",
        "..#bbkbbkbb#..",
        "..#bhbbbbbb#..",
        "..#bhtbbtbb#..",
        "..#bbtbbtbb#..",
        "..#bbbkkbbb#..",
        "..#bbkbbkbb#..",
        "..#wwwwwwww#..",
        "..#wwwwwwww#..",
        "..#bhbbbbbb#..",
        "..#bhbbbbbb#..",
        "..#bbbbbbbb#..",
        "..#bbbbbbbb#..",
        "...########...",
    };

    private const float Pixel = 9f; // cada píxel del dibujo mide 9 x 9 en la interfaz
    private static readonly Color ColorLagrima = new Color(0.7f, 0.9f, 1f, 1f);

    private Image imagen;
    private Sprite spriteA, spriteB;
    private Text referenciaAlfa; // el título "HAS MUERTO": la botella aparece y se va con él
    private readonly Image[] gotas = new Image[8];
    private readonly Vector2[] velocidades = new Vector2[8];
    private float siguienteGota;
    private int lado;

    public static BotellaLlorando Crear(Transform canvas, Text titulo)
    {
        GameObject go = new GameObject("BotellaLlorando", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(canvas, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 270f);
        rt.sizeDelta = new Vector2(14f * Pixel, 25f * Pixel);

        BotellaLlorando b = go.AddComponent<BotellaLlorando>();
        b.imagen = go.GetComponent<Image>();
        b.imagen.raycastTarget = false;
        b.spriteA = CrearSprite(FotogramaA);
        b.spriteB = CrearSprite(FotogramaB);
        b.imagen.sprite = b.spriteA;
        b.referenciaAlfa = titulo;

        for (int i = 0; i < b.gotas.Length; i++)
        {
            GameObject g = new GameObject("Gota", typeof(RectTransform), typeof(Image));
            g.transform.SetParent(go.transform, false);
            ((RectTransform)g.transform).sizeDelta = new Vector2(Pixel, Pixel * 1.5f);
            b.gotas[i] = g.GetComponent<Image>();
            b.gotas[i].raycastTarget = false;
            b.gotas[i].enabled = false;
        }
        go.SetActive(false);
        return b;
    }

    public void Mostrar()
    {
        foreach (Image g in gotas)
        {
            g.enabled = false;
        }
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
    }

    public void Ocultar()
    {
        gameObject.SetActive(false);
    }

    private void Update()
    {
        float t = Time.unscaledTime;
        float alfa = referenciaAlfa != null ? referenciaAlfa.color.a : 1f;

        // Llora: cambia de fotograma, se balancea y "solloza" (se encoge un poco a golpes)
        imagen.sprite = Mathf.Repeat(t * 3f, 1f) < 0.5f ? spriteA : spriteB;
        imagen.color = new Color(1f, 1f, 1f, alfa);
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.2f) * 5f);
        float sollozo = Mathf.Abs(Mathf.Sin(t * 7f)) * 0.04f;
        transform.localScale = new Vector3(1f + sollozo, 1f - sollozo, 1f);

        // Gotas que saltan de los ojos y caen
        float dt = Time.unscaledDeltaTime;
        if (t >= siguienteGota)
        {
            siguienteGota = t + 0.18f;
            lado = lado == 0 ? 1 : -lado; // una gota de cada ojo
            foreach (Image g in gotas)
            {
                if (g.enabled)
                {
                    continue;
                }
                g.enabled = true;
                RectTransform r = (RectTransform)g.transform;
                // Los ojos están en las columnas 5 y 8 del dibujo, a media altura
                r.anchoredPosition = new Vector2(lado * 1.5f * Pixel, -0.5f * Pixel);
                velocidades[System.Array.IndexOf(gotas, g)] = new Vector2(lado * Random.Range(60f, 140f), Random.Range(40f, 120f));
                break;
            }
        }
        for (int i = 0; i < gotas.Length; i++)
        {
            if (!gotas[i].enabled)
            {
                continue;
            }
            RectTransform r = (RectTransform)gotas[i].transform;
            velocidades[i] += Vector2.down * 900f * dt;
            r.anchoredPosition += velocidades[i] * dt;
            gotas[i].color = new Color(ColorLagrima.r, ColorLagrima.g, ColorLagrima.b, alfa);
            if (r.anchoredPosition.y < -260f)
            {
                gotas[i].enabled = false;
            }
        }
    }

    private static Sprite CrearSprite(string[] mapa)
    {
        int alto = mapa.Length;
        int ancho = mapa[0].Length;
        Texture2D tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int fila = 0; fila < alto; fila++)
        {
            for (int x = 0; x < ancho; x++)
            {
                Color c;
                switch (mapa[fila][x])
                {
                    case '#': c = new Color(0.1f, 0.2f, 0.35f); break;
                    case 'c': c = new Color(0.9f, 0.95f, 1f); break;
                    case 'b': c = new Color(0.35f, 0.65f, 1f); break;
                    case 'h': c = new Color(0.8f, 0.95f, 1f); break;
                    case 'e': c = new Color(0.1f, 0.15f, 0.3f); break;
                    case 'k': c = new Color(0.1f, 0.15f, 0.3f); break;
                    case 't': c = new Color(0.75f, 0.95f, 1f); break;
                    case 'w': c = new Color(1f, 1f, 1f); break;
                    default: c = new Color(0f, 0f, 0f, 0f); break;
                }
                tex.SetPixel(x, alto - 1 - fila, c);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, ancho, alto), new Vector2(0.5f, 0.5f), 100f);
    }
}
