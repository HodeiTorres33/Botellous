using UnityEngine;

// Trampa del bosque: un agujero en el suelo que cada pocos segundos echa un chorro de gas venenoso.
// Antes de salir, burbujea para avisar. Lo crea BosqueNivel3 por código.
public class RespiraderoGas : MonoBehaviour
{
    private float periodo;
    private float desfase;
    private float dano;
    private Botellous.PlayerDamageReceiver jugador;
    private Collider2D colliderJugador;
    private SpriteRenderer base_;
    private bool golpeoEsteCiclo;
    private float siguienteBurbuja;

    private const float Aviso = 0.9f;
    private const float Chorro = 1.1f;
    private const float Alto = 2.6f;
    private const float Ancho = 1.1f;

    public static void Crear(Vector2 suelo, float periodo, float desfase, float dano, SpriteRenderer referencia)
    {
        // Mancha oscura en el suelo para que se vea dónde está la trampa
        SpriteRenderer b = EfectosJefe.CrearCirculo("RespiraderoGas", suelo, new Vector2(1.2f, 0.35f), new Color(0.15f, 0.35f, 0.1f, 0.9f), referencia);
        RespiraderoGas r = b.gameObject.AddComponent<RespiraderoGas>();
        r.base_ = b;
        r.periodo = periodo;
        r.desfase = desfase;
        r.dano = dano;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            r.jugador = p.GetComponent<Botellous.PlayerDamageReceiver>();
            r.colliderJugador = p.GetComponent<Collider2D>();
        }
    }

    private void Update()
    {
        float t = Mathf.Repeat(Time.time + desfase, periodo);
        float inicioChorro = periodo - Chorro;
        float inicioAviso = inicioChorro - Aviso;
        Vector3 pos = transform.position;

        if (t < inicioAviso)
        {
            golpeoEsteCiclo = false;
            base_.color = new Color(0.15f, 0.35f, 0.1f, 0.9f);
            return;
        }

        if (t < inicioChorro)
        {
            // Aviso: la mancha se ilumina y salen burbujas
            float k = (t - inicioAviso) / Aviso;
            base_.color = Color.Lerp(new Color(0.15f, 0.35f, 0.1f, 0.9f), new Color(0.5f, 1f, 0.3f, 1f), Mathf.PingPong(k * 6f, 1f));
            if (Time.time >= siguienteBurbuja)
            {
                siguienteBurbuja = Time.time + 0.08f;
                Particulas.Crear(pos + Vector3.right * Random.Range(-0.4f, 0.4f), new Vector2(0f, Random.Range(0.8f, 1.6f)),
                    new Color(0.55f, 1f, 0.35f, 0.8f), Random.Range(0.1f, 0.18f), 0.5f, -0.3f, 6);
            }
            return;
        }

        // Chorro de gas
        if (Time.time >= siguienteBurbuja)
        {
            siguienteBurbuja = Time.time + 0.03f;
            Particulas.Crear(pos + Vector3.right * Random.Range(-0.3f, 0.3f), new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(5f, 7f)),
                new Color(0.45f, 0.95f, 0.25f, 0.55f), Random.Range(0.4f, 0.7f), 0.55f, 0.6f, 6);
        }
        if (!golpeoEsteCiclo && jugador != null
            && EfectosJefe.JugadorEnRect(colliderJugador, pos + Vector3.up * Alto * 0.5f, new Vector2(Ancho, Alto)))
        {
            golpeoEsteCiclo = true;
            jugador.TakeDamage(dano);
        }
    }
}
