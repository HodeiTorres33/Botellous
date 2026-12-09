using UnityEngine;

// Partículas sencillas hechas con sprites (sin materiales ni ParticleSystem, así funcionan seguro con el
// render 2D del proyecto). Uso: Particulas.Estallido(posicion, color, cantidad, velocidad, tamaño, vida).
public class Particulas : MonoBehaviour
{
    private static Sprite circulo;
    // Capa de dibujo del jugador: las partículas se dibujan en la misma capa, por delante
    private static int capa;
    private static int ordenBase;

    public static void UsarCapaDe(SpriteRenderer referencia)
    {
        if (referencia != null)
        {
            capa = referencia.sortingLayerID;
            ordenBase = referencia.sortingOrder;
        }
    }

    private Vector2 velocidad;
    private float gravedad;
    private float vida;
    private float vidaTotal;
    private float tamano;
    private SpriteRenderer sr;
    private Color color;
    private float giro;

    // Estallido en todas direcciones (chispas al golpear, polvo al aterrizar...)
    public static void Estallido(Vector3 posicion, Color color, int cantidad, float velocidad, float tamano, float vida,
                                 float gravedad = 1f, float anguloMin = 0f, float anguloMax = 360f, int ordenDibujo = 5)
    {
        for (int i = 0; i < cantidad; i++)
        {
            float ang = Random.Range(anguloMin, anguloMax) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            Crear(posicion, dir * velocidad * Random.Range(0.4f, 1f), color, tamano * Random.Range(0.6f, 1.2f),
                  vida * Random.Range(0.6f, 1f), gravedad, ordenDibujo);
        }
    }

    // Polvo a los pies (al saltar y al aterrizar)
    public static void Polvo(Vector3 pies, int cantidad = 6)
    {
        Estallido(pies, new Color(0.85f, 0.8f, 0.7f, 0.7f), cantidad, 2.2f, 0.22f, 0.4f, -0.2f, 10f, 170f);
    }

    public static Particulas Crear(Vector3 posicion, Vector2 velocidad, Color color, float tamano, float vida,
                                   float gravedad, int ordenDibujo)
    {
        GameObject go = new GameObject("Particula");
        go.transform.position = new Vector3(posicion.x, posicion.y, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Circulo();
        sr.color = color;
        sr.sortingLayerID = capa;
        sr.sortingOrder = ordenBase + ordenDibujo;
        Particulas p = go.AddComponent<Particulas>();
        p.sr = sr;
        p.color = color;
        p.velocidad = velocidad;
        p.gravedad = gravedad;
        p.vida = p.vidaTotal = vida;
        p.tamano = tamano;
        p.giro = Random.Range(-360f, 360f);
        go.transform.localScale = Vector3.one * tamano;
        return p;
    }

    // Permite cambiar la forma (por ejemplo, hojas alargadas)
    public Particulas Escala(Vector2 forma)
    {
        transform.localScale = new Vector3(tamano * forma.x, tamano * forma.y, 1f);
        tamano = 0f; // el tamaño ya no se reduce con el tiempo
        return this;
    }

    private void Update()
    {
        vida -= Time.deltaTime;
        if (vida <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        velocidad += Physics2D.gravity * gravedad * 0.3f * Time.deltaTime;
        transform.position += (Vector3)(velocidad * Time.deltaTime);
        transform.Rotate(0f, 0f, giro * Time.deltaTime);

        float k = vida / vidaTotal;
        if (tamano > 0f)
        {
            transform.localScale = Vector3.one * tamano * (0.4f + 0.6f * k);
        }
        Color c = color;
        c.a = color.a * Mathf.Clamp01(k * 2f);
        sr.color = c;
    }

    private static Sprite Circulo()
    {
        if (circulo != null)
        {
            return circulo;
        }
        // Partícula pixel art: un cuadradito de 4 x 4 píxeles con las esquinas recortadas, sin suavizar
        const int tam = 4;
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                bool esquina = (x == 0 || x == tam - 1) && (y == 0 || y == tam - 1);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, esquina ? 0f : 1f));
            }
        }
        tex.Apply();
        circulo = Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), tam);
        return circulo;
    }
}
