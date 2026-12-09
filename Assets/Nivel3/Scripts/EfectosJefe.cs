using UnityEngine;

// Utilidades compartidas por los ataques del jefe del nivel 3:
// crea sprites sencillos por código (círculo difuminado) y comprueba si el jugador está dentro de una zona.
public static class EfectosJefe
{
    private static Sprite circulo;

    // Círculo blanco en pixel art (16 x 16, sin suavizar, como el resto del juego); se tiñe con SpriteRenderer.color.
    // El borde es un poco más transparente para que se note el contorno.
    public static Sprite Circulo()
    {
        if (circulo != null)
        {
            return circulo;
        }

        const int tam = 16;
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float dx = (x + 0.5f) / tam * 2f - 1f;
                float dy = (y + 0.5f) / tam * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = d > 1f ? 0f : d > 0.8f ? 0.65f : 1f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        // 16 píxeles por unidad: el sprite mide 1 x 1 unidades
        circulo = Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), tam);
        return circulo;
    }

    // Crea un objeto con un círculo de color, dibujado por delante del escenario.
    public static SpriteRenderer CrearCirculo(string nombre, Vector3 posicion, Vector2 tamano, Color color, SpriteRenderer referencia)
    {
        GameObject go = new GameObject(nombre);
        go.transform.position = posicion;
        go.transform.localScale = new Vector3(tamano.x, tamano.y, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Circulo();
        sr.color = color;
        if (referencia != null)
        {
            sr.sortingLayerID = referencia.sortingLayerID;
            sr.sortingOrder = referencia.sortingOrder + 1;
        }
        return sr;
    }

    // true si el collider del jugador toca el rectángulo indicado.
    public static bool JugadorEnRect(Collider2D jugador, Vector2 centro, Vector2 tamano)
    {
        if (jugador == null || !jugador.enabled)
        {
            return false;
        }
        Bounds zona = new Bounds(centro, new Vector3(tamano.x, tamano.y, 1000f));
        Bounds b = jugador.bounds;
        b.center = new Vector3(b.center.x, b.center.y, 0f);
        zona.center = new Vector3(zona.center.x, zona.center.y, 0f);
        return zona.Intersects(b);
    }

    // true si el collider del jugador está dentro del círculo indicado.
    public static bool JugadorEnCirculo(Collider2D jugador, Vector2 centro, float radio)
    {
        if (jugador == null || !jugador.enabled)
        {
            return false;
        }
        Vector2 masCercano = jugador.bounds.ClosestPoint(new Vector3(centro.x, centro.y, jugador.bounds.center.z));
        return (masCercano - centro).sqrMagnitude <= radio * radio;
    }
}
