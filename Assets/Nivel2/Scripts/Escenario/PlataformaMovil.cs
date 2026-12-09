using UnityEngine;

// Plataforma que va y viene entre su posición inicial y otro punto.
public class PlataformaMovil : MonoBehaviour
{
    // Distancia desde la posición inicial hasta el otro extremo del recorrido
    public Vector3 desplazamiento = new Vector3(6f, 0f, 0f);
    public float velocidad = 2f;

    private Vector3 puntoA;
    private Vector3 puntoB;
    // true = va hacia el punto B, false = vuelve al punto A
    private bool yendoAB = true;
    // Jugador que va encima (lo movemos con la plataforma en vez de hacerlo hijo:
    // hacer hijo a un cuerpo con físicas no lo arrastra bien y la cámara, que es hija del jugador, temblaba)
    private Rigidbody2D jugadorEncima;

    // Guarda los dos extremos del recorrido
    void Start()
    {
        puntoA = transform.position;
        puntoB = transform.position + desplazamiento;
    }

    // Mueve la plataforma hacia el extremo al que va, a velocidad constante
    void FixedUpdate()
    {
        Vector3 destino = puntoA;
        if (yendoAB)
        {
            destino = puntoB;
        }

        Vector3 antes = transform.position;
        transform.position = Vector3.MoveTowards(transform.position, destino, velocidad * Time.fixedDeltaTime);

        // El jugador se mueve lo mismo que la plataforma
        if (jugadorEncima != null)
        {
            jugadorEncima.position += (Vector2)(transform.position - antes);
        }

        // Al llegar a un extremo, cambia de sentido
        if (transform.position == destino)
        {
            yendoAB = !yendoAB;
        }
    }

    // Si el jugador está de pie encima (le toca por arriba), se mueve con ella
    void OnCollisionStay2D(Collision2D otro)
    {
        if (!otro.gameObject.CompareTag("Player"))
        {
            return;
        }
        // Está encima si sus pies están a la altura de la parte de arriba de la plataforma
        Collider2D mio = otro.otherCollider;
        bool encima = otro.collider.bounds.min.y >= mio.bounds.max.y - 0.15f;
        jugadorEncima = encima ? otro.rigidbody : null;
    }

    // Al bajarse deja de moverse con ella
    void OnCollisionExit2D(Collision2D otro)
    {
        if (otro.gameObject.CompareTag("Player"))
        {
            jugadorEncima = null;
        }
    }
}
