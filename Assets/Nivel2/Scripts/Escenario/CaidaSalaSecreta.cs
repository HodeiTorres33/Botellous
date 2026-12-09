using UnityEngine;

// Trigger dentro de los pozos que bajan a las salas secretas.
// Si el jugador cae por el pozo, pierde la mitad de la vida.
// Si pasa por aquí subiendo en el ascensor, no le pasa nada.
public class CaidaSalaSecreta : MonoBehaviour
{
    // Parte de la vida máxima que se pierde al caer (0.5 = la mitad).
    // Antes se calculaba con una vida de 6 puntos, pero la barra tiene 5 y se quitaba el 60 %.
    [Range(0f, 1f)] public float parteDeLaVida = 0.5f;

    // Al caer por el pozo el jugador pierde la mitad de la vida (si sube en el ascensor, no)
    void OnTriggerEnter2D(Collider2D otro)
    {
        if (!otro.CompareTag("Player"))
        {
            return;
        }

        // Si entra por debajo del centro del trigger es que viene subiendo (en el ascensor)
        if (otro.transform.position.y < transform.position.y)
        {
            return;
        }

        Botellous.PlayerDamageReceiver vida = otro.GetComponentInParent<Botellous.PlayerDamageReceiver>();
        if (vida != null)
        {
            vida.TakeDamage(vida.MaxHealth * parteDeLaVida);
        }
    }
}
