using UnityEngine;

// Nube de gas que deja el jefe: se queda un rato y quita vida poco a poco a quien esté dentro.
public class NubeToxica : MonoBehaviour
{
    private float radio;
    private float duracion;
    private float danoPorTick;
    private float intervalo;
    private float tiempo;
    private float siguienteTick;
    private Botellous.PlayerDamageReceiver jugador;
    private Collider2D colliderJugador;
    private SpriteRenderer[] bolas;
    private Vector3[] offsets;

    public static void Crear(Vector2 centro, float radio, float duracion, float danoPorTick, float intervalo,
                             Botellous.PlayerDamageReceiver jugador, SpriteRenderer referencia)
    {
        GameObject go = new GameObject("NubeToxica");
        go.transform.position = centro;
        NubeToxica n = go.AddComponent<NubeToxica>();
        n.radio = radio;
        n.duracion = duracion;
        n.danoPorTick = danoPorTick;
        n.intervalo = intervalo;
        n.jugador = jugador;
        n.colliderJugador = jugador != null ? jugador.GetComponent<Collider2D>() : null;
        n.siguienteTick = 0.3f;

        // Varias bolas de humo verde que se mueven un poco
        n.bolas = new SpriteRenderer[7];
        n.offsets = new Vector3[n.bolas.Length];
        for (int i = 0; i < n.bolas.Length; i++)
        {
            n.offsets[i] = new Vector3(Random.Range(-radio * 0.7f, radio * 0.7f), Random.Range(-radio * 0.3f, radio * 0.4f), 0f);
            n.bolas[i] = EfectosJefe.CrearCirculo("Humo", centro + (Vector2)n.offsets[i],
                Vector2.one * Random.Range(radio * 0.9f, radio * 1.4f), new Color(0.45f, 0.9f, 0.25f, 0f), referencia);
            n.bolas[i].transform.SetParent(go.transform, true);
        }
    }

    private void Update()
    {
        tiempo += Time.deltaTime;

        // Aparece rápido, se mantiene y se desvanece al final
        float alfa = Mathf.Min(tiempo / 0.3f, 1f) * Mathf.Clamp01((duracion - tiempo) / 0.8f) * 0.45f;
        for (int i = 0; i < bolas.Length; i++)
        {
            Color c = bolas[i].color;
            c.a = alfa;
            bolas[i].color = c;
            bolas[i].transform.position = transform.position + offsets[i]
                + new Vector3(Mathf.Sin(tiempo * 1.3f + i) * 0.3f, Mathf.Sin(tiempo * 0.9f + i * 2f) * 0.2f, 0f);
        }

        if (tiempo >= siguienteTick && tiempo < duracion - 0.5f)
        {
            siguienteTick = tiempo + intervalo;
            if (EfectosJefe.JugadorEnCirculo(colliderJugador, transform.position, radio))
            {
                jugador.TakeDamage(danoPorTick);
            }
        }

        if (tiempo >= duracion)
        {
            Destroy(gameObject);
        }
    }
}
