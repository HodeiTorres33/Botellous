using UnityEngine;

// Hace temblar la cámara principal (golpes fuertes, explosiones, rugidos...).
// Uso: CamaraTemblor.Temblar(0.25f, 0.3f);  (fuerza, segundos)
// Se añade sola a la cámara la primera vez que se usa. Funciona aunque la cámara sea hija del jugador,
// porque mueve su posición local y luego la devuelve a su sitio.
public class CamaraTemblor : MonoBehaviour
{
    private float fuerza;
    private float tiempoRestante;
    private float duracionTotal;
    private Vector3 desplazamientoAplicado;

    public static void Temblar(float fuerza, float duracion)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            return;
        }

        CamaraTemblor temblor = cam.GetComponent<CamaraTemblor>();
        if (temblor == null)
        {
            temblor = cam.gameObject.AddComponent<CamaraTemblor>();
        }

        // Si ya está temblando, se queda con el temblor más fuerte
        if (fuerza >= temblor.fuerza * (temblor.tiempoRestante / Mathf.Max(0.01f, temblor.duracionTotal)))
        {
            temblor.fuerza = fuerza;
            temblor.tiempoRestante = duracion;
            temblor.duracionTotal = duracion;
        }
    }

    private void LateUpdate()
    {
        // Quita el desplazamiento del fotograma anterior
        transform.localPosition -= desplazamientoAplicado;
        desplazamientoAplicado = Vector3.zero;

        if (tiempoRestante <= 0f || Time.timeScale == 0f)
        {
            return;
        }

        tiempoRestante -= Time.deltaTime;
        float f = fuerza * Mathf.Clamp01(tiempoRestante / duracionTotal);
        Vector2 r = Random.insideUnitCircle * f;
        // La escala del padre puede no ser 1, así que pasamos el desplazamiento a espacio local
        Vector3 mundo = new Vector3(r.x, r.y, 0f);
        desplazamientoAplicado = transform.parent != null ? transform.parent.InverseTransformVector(mundo) : mundo;
        transform.localPosition += desplazamientoAplicado;
    }

    private void OnDisable()
    {
        transform.localPosition -= desplazamientoAplicado;
        desplazamientoAplicado = Vector3.zero;
    }
}
