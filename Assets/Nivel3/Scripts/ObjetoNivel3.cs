using UnityEngine;

// Objetos que se pueden coger en el nivel 3 (creados por código, sin prefab):
//  - Corazón: lo suelta el jefe al entrar en la fase 2 y a veces al quedarse aturdido. Cura.
//  - Filtro de humo: está escondido en el foso de abajo a la izquierda. Con él, el gas del jefe no hace daño.
public class ObjetoNivel3 : MonoBehaviour
{
    public enum Tipo { Corazon, FiltroHumo }

    // true cuando el jugador lleva el filtro (se pierde cada vez que empieza el nivel)
    public static bool TieneFiltroHumo { get; private set; }

    private Tipo tipo;
    private float cura;
    private float sueloY;
    private float velocidadY;
    private float vida = -1f;
    private float tiempo;
    private Vector3 basePos;
    private bool enSuelo;
    private Collider2D colliderJugador;
    private Botellous.PlayerDamageReceiver jugador;
    private SpriteRenderer sr;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        TieneFiltroHumo = false;
    }

    // Al empezar el nivel se pierde el filtro
    public static void OlvidarFiltro()
    {
        TieneFiltroHumo = false;
    }

    public static ObjetoNivel3 CrearCorazon(Vector3 posicion, float sueloY, float cura, SpriteRenderer referencia)
    {
        ObjetoNivel3 o = Crear(Tipo.Corazon, posicion, new Color(1f, 0.2f, 0.3f), referencia);
        o.cura = cura;
        o.sueloY = sueloY + 0.4f;
        o.velocidadY = 6f; // da un saltito al aparecer
        o.vida = 12f;
        return o;
    }

    public static ObjetoNivel3 CrearFiltro(Vector3 posicion, SpriteRenderer referencia)
    {
        ObjetoNivel3 o = Crear(Tipo.FiltroHumo, posicion, new Color(0.3f, 0.95f, 1f), referencia);
        o.enSuelo = true;
        o.basePos = posicion;
        return o;
    }

    // Máscara de gas de 16 x 16 píxeles dibujada a partir de un mapa de letras
    private static Sprite mascara;
    private static Sprite MascaraDeGas()
    {
        if (mascara != null)
        {
            return mascara;
        }
        string[] mapa =
        {
            "................",
            "....########....",
            "...#aaaaaaaa#...",
            "..#aaaaaaaaaa#..",
            "..#a###aa###a#..",
            "..#a#gg##gg#a#..",
            "..#a#gh##gh#a#..",
            "..#a###aa###a#..",
            "..#aaaa##aaaa#..",
            "...#aa####aa#...",
            "....##ffff##....",
            "....#fhfhff#....",
            "....#ffffff#....",
            "....#fhfhff#....",
            ".....######.....",
            "................",
        };
        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int fila = 0; fila < 16; fila++)
        {
            for (int x = 0; x < 16; x++)
            {
                Color c;
                switch (mapa[fila][x])
                {
                    case '#': c = new Color(0.08f, 0.1f, 0.08f); break;
                    case 'a': c = new Color(0.42f, 0.48f, 0.42f); break;
                    case 'g': c = new Color(0.35f, 0.9f, 1f); break;
                    case 'h': c = new Color(0.85f, 1f, 1f); break;
                    case 'f': c = new Color(0.22f, 0.28f, 0.22f); break;
                    default: c = new Color(0f, 0f, 0f, 0f); break;
                }
                tex.SetPixel(x, 15 - fila, c); // la fila 0 del mapa es la de arriba
            }
        }
        tex.Apply();
        mascara = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        return mascara;
    }

    private static ObjetoNivel3 Crear(Tipo tipo, Vector3 posicion, Color color, SpriteRenderer referencia)
    {
        SpriteRenderer sr = EfectosJefe.CrearCirculo(tipo.ToString(), posicion, Vector2.one * 0.7f, Color.white, referencia);
        // Sprites pixel art: el corazón es el mismo que el del nivel 1; el filtro es una máscara de gas
        Sprite dibujo = tipo == Tipo.Corazon ? Resources.Load<Sprite>("Nivel3Sprites/corazon") : MascaraDeGas();
        if (dibujo != null)
        {
            sr.sprite = dibujo;
        }
        else
        {
            sr.color = color;
        }
        // Halo brillante alrededor
        SpriteRenderer halo = EfectosJefe.CrearCirculo("Halo", posicion, Vector2.one, new Color(color.r, color.g, color.b, 0.3f), referencia);
        halo.transform.SetParent(sr.transform, false);
        halo.transform.localPosition = Vector3.zero;
        halo.transform.localScale = Vector3.one * 2.2f;
        halo.sortingOrder = sr.sortingOrder - 1;

        ObjetoNivel3 o = sr.gameObject.AddComponent<ObjetoNivel3>();
        o.tipo = tipo;
        o.sr = sr;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            o.jugador = p.GetComponent<Botellous.PlayerDamageReceiver>();
            o.colliderJugador = p.GetComponent<Collider2D>();
        }
        return o;
    }

    private void Update()
    {
        tiempo += Time.deltaTime;

        // El corazón cae hasta el suelo; luego los dos flotan arriba y abajo
        if (!enSuelo)
        {
            velocidadY += Physics2D.gravity.y * Time.deltaTime;
            Vector3 p = transform.position + Vector3.up * velocidadY * Time.deltaTime;
            if (velocidadY < 0f && p.y <= sueloY)
            {
                p.y = sueloY;
                enSuelo = true;
                basePos = p;
            }
            transform.position = p;
        }
        else
        {
            transform.position = basePos + Vector3.up * Mathf.Sin(tiempo * 3f) * 0.15f;
        }
        float latido = 1f + 0.12f * Mathf.Sin(tiempo * (tipo == Tipo.Corazon ? 9f : 4f));
        transform.localScale = Vector3.one * 0.55f * latido;

        // Desaparece si no se coge a tiempo (parpadea al final)
        if (vida > 0f)
        {
            vida -= Time.deltaTime;
            sr.enabled = vida > 2.5f || Mathf.Repeat(vida * 8f, 1f) < 0.6f;
            if (vida <= 0f)
            {
                Destroy(gameObject);
                return;
            }
        }

        if (EfectosJefe.JugadorEnCirculo(colliderJugador, transform.position, 0.5f))
        {
            Recoger();
        }
    }

    private void Recoger()
    {
        Sonido.Play("Sonidos/recoger", 0.8f, 0f);
        if (tipo == Tipo.Corazon)
        {
            jugador.Heal(cura);
            GameManager.Mensaje("+" + Mathf.RoundToInt(cura) + " de vida", 1.2f);
            DamagePopup.Show(transform.position + Vector3.up * 0.5f, cura, new Color(0.4f, 1f, 0.4f));
        }
        else
        {
            TieneFiltroHumo = true;
            GameManager.Indicador("FILTRO DE HUMO");
            GameManager.Mensaje("¡FILTRO DE HUMO!\n<size=30>El gas del jefe ya no te hace daño</size>", 3.5f);
        }
        Destroy(gameObject);
    }
}
