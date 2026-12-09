using System.Collections;
using UnityEngine;

// Tutorial corto al empezar el nivel 1: enseña los controles (con las teclas que haya elegido
// el jugador en Opciones > Controles) y pasa al siguiente consejo en cuanto el jugador lo hace.
// Solo sale la primera vez de cada partida nueva (no cada vez que se muere y se vuelve al nivel 1).
public class Tutorial : MonoBehaviour
{
    private static bool visto;

    // Lo llama GameManager.NuevaPartida (al darle a "Jugar")
    public static void Reiniciar()
    {
        visto = false;
    }

    // Lo llama GameManager al cargar el nivel 1
    public static void EmpezarSiHaceFalta()
    {
        if (visto)
        {
            return;
        }
        visto = true;
        new GameObject("Tutorial").AddComponent<Tutorial>();
    }

    private IEnumerator Start()
    {
        // Espera a que se quite el título del nivel
        yield return new WaitForSeconds(2.2f);

        bool movil = Application.isMobilePlatform;
        string andar = movil ? "Usa la cruceta para andar"
            : "Anda con " + Controles.NombreTecla(Accion.Izquierda) + " y " + Controles.NombreTecla(Accion.Derecha);
        string saltar = movil ? "Pulsa arriba en la cruceta para saltar"
            : "Salta con " + Controles.NombreTecla(Accion.Saltar) + " (mantén para saltar más alto)";
        string atacar = movil ? "Pulsa el botón de atacar"
            : "Ataca con " + Controles.NombreTecla(Accion.Atacar) + " o con el clic izquierdo";
        string coger = movil ? "Mantén el botón de la mano para coger objetos y abrir puertas"
            : "Mantén " + Controles.NombreTecla(Accion.Interactuar) + " para coger objetos y abrir puertas";

        yield return Consejo(andar, () => Mathf.Abs(Controles.Horizontal()) > 0.1f);
        yield return Consejo(saltar, () => Controles.Pulsada(Accion.Saltar));
        yield return Consejo(atacar, () => Controles.Pulsada(Accion.Atacar));
        yield return Consejo(coger, null);
        GameManager.Mensaje("<size=32>Si mueres, vuelves a empezar desde el nivel 1. ¡Suerte!</size>", 3.5f);
        Destroy(gameObject, 4f);
    }

    // Enseña el consejo hasta que el jugador hace la acción (o un rato si no hay acción que esperar)
    private IEnumerator Consejo(string texto, System.Func<bool> hecho)
    {
        float hasta = Time.time + (hecho == null ? 4f : 12f);
        float minimo = Time.time + 1.2f;
        bool cumplido = false;
        while (Time.time < hasta)
        {
            // Se vuelve a poner cada poco para que no se desvanezca mientras espera
            GameManager.Mensaje("<size=34>" + texto + "</size>", 0.6f);
            if (hecho != null && hecho())
            {
                cumplido = true;
            }
            if (cumplido && Time.time >= minimo)
            {
                break;
            }
            yield return null;
        }
        GameManager.Mensaje("<size=34>" + texto + "</size>", 0.3f);
        yield return new WaitForSeconds(0.8f);
    }
}
