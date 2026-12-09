using UnityEngine;

// Onda de choque que avanza por el suelo tras el golpe del jefe (fase 2). Hay que saltarla.
public class OndaChoque : MonoBehaviour
{
    private float direccion;
    private float velocidad;
    private float dano;
    private float minX;
    private float maxX;
    private bool yaGolpeo;
    private Botellous.PlayerDamageReceiver jugador;
    private Collider2D colliderJugador;
    private SpriteRenderer sr;
    private float tiempo;

    public static void Crear(Vector2 pie, float direccion, float velocidad, float dano, float minX, float maxX,
                             Botellous.PlayerDamageReceiver jugador, SpriteRenderer referencia)
    {
        SpriteRenderer sr = EfectosJefe.CrearCirculo("OndaChoque", pie + Vector2.up * 0.35f, new Vector2(0.9f, 0.9f),
            new Color(1f, 0.55f, 0.15f, 0.9f), referencia);
        OndaChoque o = sr.gameObject.AddComponent<OndaChoque>();
        o.sr = sr;
        o.direccion = Mathf.Sign(direccion);
        o.velocidad = velocidad;
        o.dano = dano;
        o.minX = minX;
        o.maxX = maxX;
        o.jugador = jugador;
        o.colliderJugador = jugador != null ? jugador.GetComponent<Collider2D>() : null;
    }

    private void Update()
    {
        tiempo += Time.deltaTime;
        transform.position += Vector3.right * direccion * velocidad * Time.deltaTime;
        // Palpita para que se vea "viva"
        float s = 0.9f + 0.15f * Mathf.Sin(tiempo * 30f);
        transform.localScale = new Vector3(0.9f * s, 0.9f * (1f + 0.2f * Mathf.Sin(tiempo * 22f)), 1f);

        if (!yaGolpeo && EfectosJefe.JugadorEnRect(colliderJugador, transform.position, new Vector2(0.7f, 0.8f)))
        {
            yaGolpeo = true;
            jugador.TakeDamage(dano);
            CamaraTemblor.Temblar(0.15f, 0.2f);
        }

        // Se apaga al llegar al borde de la sala
        float x = transform.position.x;
        if (x < minX - 6f || x > maxX + 6f)
        {
            sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, sr.color.a - Time.deltaTime * 4f);
            if (sr.color.a <= 0f)
            {
                Destroy(gameObject);
            }
        }
        if (tiempo > 4f)
        {
            Destroy(gameObject);
        }
    }
}
