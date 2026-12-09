using System.Collections;
using UnityEngine;

// Escena final del juego (al derrotar al jefe del nivel 3):
// cae un contenedor amarillo de reciclaje, el jugador lanza su botella dentro
// y, después de "¡RECICLADO!", sale la pantalla final con las estadísticas.
// Los dibujos (contenedor y botella) son pixel art hechos a partir de mapas de letras.
public class FinalReciclaje : MonoBehaviour
{
    // Contenedor amarillo de 20 x 24 píxeles (la fila de arriba del mapa es la de arriba del dibujo)
    private static readonly string[] MapaContenedor =
    {
        "........####........",
        "........#..#........",
        ".##################.",
        ".#LLLLLLLLLLLLLLLL#.",
        ".##################.",
        "..#YYYYYYYYYYYYYY#..",
        "..#YyYYYYYYYYYYyY#..",
        "..#YyYYYYwwYYYYyY#..",
        "..#YyYYYwYYwYYYyY#..",
        "..#YyYYwYYYYwYYyY#..",
        "..#YyYwwwwwwwwYyY#..",
        "..#YyYYYYYYYYYYyY#..",
        "..#YyYYYYYYYYYYyY#..",
        "..#YyYYYYYYYYYYyY#..",
        "..#YyYYYYYYYYYYyY#..",
        "..#YyYYYYYYYYYYyY#..",
        "..#YyYYYYYYYYYYyY#..",
        "..#YyYYYYYYYYYYyY#..",
        "..#YyYYYYYYYYYYyY#..",
        "..#YYYYYYYYYYYYYY#..",
        "..#YYYYYYYYYYYYYY#..",
        "..################..",
        "...##..........##...",
        "...##..........##...",
    };

    // Botella de agua azul de 6 x 14 píxeles (como la que lleva el jugador en la mochila)
    private static readonly string[] MapaBotella =
    {
        "..##..",
        ".#cc#.",
        "..##..",
        ".#bb#.",
        "#bbbb#",
        "#bhbb#",
        "#bhbb#",
        "#bbbb#",
        "#wwww#",
        "#wwww#",
        "#bbbb#",
        "#bhbb#",
        "#bbbb#",
        ".####.",
    };

    private const float AltoContenedor = 1.6f; // en unidades del mundo

    public static void Empezar(GameObject jugador, Vector3 posicionJefe, System.Action alTerminar)
    {
        FinalReciclaje f = new GameObject("FinalReciclaje").AddComponent<FinalReciclaje>();
        f.StartCoroutine(f.Escena(jugador, posicionJefe, alTerminar));
    }

    private IEnumerator Escena(GameObject jugador, Vector3 posicionJefe, System.Action alTerminar)
    {
        // El jugador se queda quieto mirando hacia donde estaba el jefe
        PlayerMov mov = jugador.GetComponent<PlayerMov>();
        Rigidbody2D rb = jugador.GetComponent<Rigidbody2D>();
        Animator anim = jugador.GetComponent<Animator>();
        SpriteRenderer srJugador = jugador.GetComponent<SpriteRenderer>();
        Collider2D colJugador = jugador.GetComponent<Collider2D>();
        if (mov != null) mov.enabled = false;
        if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        if (anim != null) anim.SetBool("IsMoving", false);

        Vector3 pj = colJugador != null ? colJugador.bounds.center : jugador.transform.position;
        float pies = colJugador != null ? colJugador.bounds.min.y : jugador.transform.position.y;
        float lado = Mathf.Sign(posicionJefe.x - pj.x);
        if (lado == 0f) lado = 1f;
        if (srJugador != null) srJugador.flipX = lado < 0f;

        // El contenedor va entre el jugador y donde estaba el jefe, a una distancia cómoda para lanzar
        float distancia = Mathf.Clamp(Mathf.Abs(posicionJefe.x - pj.x), 3f, 5.5f);
        float x = pj.x + lado * distancia;
        float suelo = BuscarSuelo(x, pj.y + 3f, pies, jugador);

        // Cae el contenedor
        SpriteRenderer contenedor = CrearDibujo("ContenedorAmarillo", MapaContenedor, 24f / AltoContenedor,
            new Vector2(0.5f, 0f), srJugador, 1);
        Transform tc = contenedor.transform;
        float alturaInicial = suelo + 7f;
        tc.position = new Vector3(x, alturaInicial, 0f);
        float vy = 0f;
        while (tc.position.y > suelo)
        {
            vy -= 30f * Time.deltaTime;
            tc.position += Vector3.up * vy * Time.deltaTime;
            yield return null;
        }
        tc.position = new Vector3(x, suelo, 0f);
        Particulas.Polvo(tc.position, 10);
        CamaraTemblor.Temblar(0.2f, 0.25f);
        Sonido.Play("Sonidos/golpe_acierto", 0.9f, 0f, 0.6f);
        yield return Aplastar(tc, 0.25f);

        GameManager.Mensaje("¡Al contenedor amarillo!", 1.6f);
        yield return new WaitForSeconds(0.9f);

        // El jugador lanza la botella en parábola
        if (anim != null) anim.SetTrigger("Attack");
        yield return new WaitForSeconds(0.15f);
        SpriteRenderer botella = CrearDibujo("Botella", MapaBotella, 24f, new Vector2(0.5f, 0.5f), srJugador, 3);
        Vector3 desde = pj + Vector3.up * 0.3f;
        Vector3 hasta = new Vector3(x, suelo + AltoContenedor + 0.25f, 0f);
        Sonido.Play("Sonidos/botella_vuelo", 0.7f, 0f);
        const float vuelo = 0.9f;
        float alturaArco = 2.5f + Mathf.Max(0f, hasta.y - desde.y);
        for (float t = 0f; t < vuelo; t += Time.deltaTime)
        {
            float k = t / vuelo;
            Vector3 p = Vector3.Lerp(desde, hasta, k) + Vector3.up * (4f * alturaArco * k * (1f - k));
            botella.transform.position = p;
            botella.transform.rotation = Quaternion.Euler(0f, 0f, -lado * 540f * k);
            yield return null;
        }

        // Entra por la boca del contenedor (se dibuja por detrás) y desaparece
        botella.sortingOrder = contenedor.sortingOrder - 1;
        botella.transform.rotation = Quaternion.identity;
        for (float t = 0f; t < 0.15f; t += Time.deltaTime)
        {
            botella.transform.position = hasta + Vector3.down * (t / 0.15f) * 0.8f;
            yield return null;
        }
        Destroy(botella.gameObject);

        Sonido.Play("Sonidos/botella_contenedor", 1f, 0f);
        CamaraTemblor.Temblar(0.15f, 0.2f);
        Vector3 boca = new Vector3(x, suelo + AltoContenedor, 0f);
        Particulas.Estallido(boca, new Color(1f, 0.85f, 0.2f, 1f), 18, 6f, 0.12f, 0.8f, 1.2f);
        Particulas.Estallido(boca, new Color(0.5f, 1f, 0.4f, 1f), 12, 4f, 0.1f, 1f, 0.6f);
        yield return Aplastar(tc, 0.3f);

        Sonido.Play("Sonidos/fanfarria", 0.8f, 0f);
        GameManager.Mensaje("<size=90>¡RECICLADO!</size>", 2.2f);
        // Destellos que suben del contenedor mientras sale el texto
        for (int i = 0; i < 6; i++)
        {
            Particulas.Estallido(boca + Vector3.right * Random.Range(-0.5f, 0.5f), new Color(1f, 0.95f, 0.6f, 1f), 5, 2.5f, 0.1f, 0.9f, -0.4f);
            yield return new WaitForSeconds(0.3f);
        }
        yield return new WaitForSeconds(0.6f);

        alTerminar?.Invoke();
    }

    // El contenedor se aplasta un poco y vuelve a su forma (efecto "blandito" de dibujos animados)
    private static IEnumerator Aplastar(Transform t, float duracion)
    {
        for (float k = 0f; k < duracion; k += Time.deltaTime)
        {
            float a = Mathf.Sin(k / duracion * Mathf.PI) * 0.18f;
            t.localScale = new Vector3(1f + a, 1f - a, 1f);
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    // Altura del suelo en 'x' (lo primero sólido que hay debajo que no sea el jugador)
    private static float BuscarSuelo(float x, float desdeY, float porDefecto, GameObject jugador)
    {
        foreach (RaycastHit2D h in Physics2D.RaycastAll(new Vector2(x, desdeY), Vector2.down, 12f))
        {
            if (!h.collider.isTrigger && !h.collider.transform.IsChildOf(jugador.transform)
                && h.collider.GetComponentInParent<BossComportamiento>() == null)
            {
                return h.point.y;
            }
        }
        return porDefecto;
    }

    private static SpriteRenderer CrearDibujo(string nombre, string[] mapa, float pixelesPorUnidad, Vector2 pivote,
        SpriteRenderer referencia, int ordenExtra)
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
                tex.SetPixel(x, alto - 1 - fila, ColorDe(mapa[fila][x]));
            }
        }
        tex.Apply();

        GameObject go = new GameObject(nombre);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, ancho, alto), pivote, pixelesPorUnidad);
        if (referencia != null)
        {
            sr.sortingLayerID = referencia.sortingLayerID;
            sr.sortingOrder = referencia.sortingOrder + ordenExtra;
        }
        return sr;
    }

    private static Color ColorDe(char c)
    {
        switch (c)
        {
            case '#': return new Color(0.15f, 0.1f, 0.02f);
            case 'L': return new Color(0.85f, 0.62f, 0.05f);
            case 'Y': return new Color(1f, 0.82f, 0.1f);
            case 'y': return new Color(0.85f, 0.65f, 0.05f);
            case 'w': return new Color(1f, 1f, 0.9f);
            case 'c': return new Color(0.9f, 0.95f, 1f);
            case 'b': return new Color(0.35f, 0.65f, 1f);
            case 'h': return new Color(0.8f, 0.95f, 1f);
            default: return new Color(0f, 0f, 0f, 0f);
        }
    }
}
