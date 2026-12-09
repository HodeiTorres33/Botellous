using UnityEngine;

// Frasco venenoso que lanza el jefe: vuela en parábola y se rompe al tocar al jugador o el suelo.
// Lo crea BossComportamiento por código; no hace falta prefab.
public class ProyectilJefe : MonoBehaviour
{
    private float dano;
    private Botellous.PlayerDamageReceiver jugador;
    private Collider2D colliderJugador;
    private Transform jefe;
    private Rigidbody2D rb;
    private bool roto;
    private float sueloY;
    private float vidaRestante = 5f;

    public static void Lanzar(Vector2 origen, Vector2 destino, float tiempoVuelo, float dano,
                              Botellous.PlayerDamageReceiver jugador, Transform jefe, SpriteRenderer referencia, float sueloY)
    {
        SpriteRenderer sr = EfectosJefe.CrearCirculo("ProyectilJefe", origen, new Vector2(0.45f, 0.45f),
            new Color(0.55f, 1f, 0.35f), referencia);
        // Brillo exterior para que se vea bien sobre el fondo
        SpriteRenderer brillo = EfectosJefe.CrearCirculo("Brillo", origen, Vector2.one, new Color(0.4f, 1f, 0.2f, 0.35f), referencia);
        brillo.transform.SetParent(sr.transform, false);
        brillo.transform.localPosition = Vector3.zero;
        brillo.transform.localScale = Vector3.one * 2.2f;
        brillo.sortingOrder = sr.sortingOrder - 1;

        ProyectilJefe p = sr.gameObject.AddComponent<ProyectilJefe>();
        p.dano = dano;
        p.jugador = jugador;
        p.colliderJugador = jugador != null ? jugador.GetComponent<Collider2D>() : null;
        p.jefe = jefe;
        p.sueloY = sueloY;

        p.rb = sr.gameObject.AddComponent<Rigidbody2D>();
        p.rb.gravityScale = 1f;
        p.rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        CircleCollider2D col = sr.gameObject.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.5f;

        // Velocidad para llegar al destino justo en 'tiempoVuelo' segundos
        float g = Mathf.Abs(Physics2D.gravity.y) * p.rb.gravityScale;
        Vector2 d = destino - origen;
        p.rb.linearVelocity = new Vector2(d.x / tiempoVuelo, d.y / tiempoVuelo + 0.5f * g * tiempoVuelo);
        p.rb.angularVelocity = Random.Range(-720f, 720f);
    }

    private void Update()
    {
        if (roto)
        {
            return;
        }

        // Golpe al jugador (comprobado a mano para no depender de capas ni de triggers)
        if (EfectosJefe.JugadorEnCirculo(colliderJugador, transform.position, 0.3f))
        {
            jugador.TakeDamage(dano);
            Romper();
            return;
        }

        vidaRestante -= Time.deltaTime;
        if (vidaRestante <= 0f || (rb.linearVelocity.y < 0f && transform.position.y <= sueloY))
        {
            Romper();
        }
    }

    // Choca con el escenario
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (roto || other.isTrigger || (jefe != null && other.transform.IsChildOf(jefe)))
        {
            return;
        }
        if (other.GetComponentInParent<Botellous.PlayerDamageReceiver>() != null)
        {
            return; // del jugador ya se encarga Update
        }
        if (rb.linearVelocity.y < 0f)
        {
            Romper();
        }
    }

    private void Romper()
    {
        roto = true;
        Sonido.Play("Nivel3Audio/proyectil_impacto", 0.6f, 0.15f);

        // Pequeña salpicadura que se desvanece
        for (int i = 0; i < 6; i++)
        {
            SpriteRenderer gota = EfectosJefe.CrearCirculo("Gota", transform.position, Vector2.one * Random.Range(0.12f, 0.25f),
                new Color(0.5f, 1f, 0.3f, 0.9f), GetComponent<SpriteRenderer>());
            Rigidbody2D grb = gota.gameObject.AddComponent<Rigidbody2D>();
            grb.linearVelocity = new Vector2(Random.Range(-3f, 3f), Random.Range(2f, 5f));
            Destroy(gota.gameObject, 0.6f);
        }
        Destroy(gameObject);
    }
}
