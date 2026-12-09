using UnityEngine;

// Ambiente y trampas del bosque del nivel 3 (lo crea SalaJefe al empezar el nivel):
//  - hojas que caen alrededor de la cámara,
//  - respiraderos de gas en el suelo que hay que saltar en el momento justo.
public class BosqueNivel3 : MonoBehaviour
{
    private static readonly Color[] ColoresHoja =
    {
        new Color(0.85f, 0.55f, 0.15f, 0.9f),
        new Color(0.75f, 0.35f, 0.1f, 0.9f),
        new Color(0.45f, 0.65f, 0.2f, 0.9f),
        new Color(0.95f, 0.75f, 0.25f, 0.9f),
    };

    private float siguienteHoja;

    public static void Crear(Vector2[] respiraderos, float danoRespiradero, SpriteRenderer referencia)
    {
        GameObject go = new GameObject("BosqueNivel3");
        go.AddComponent<BosqueNivel3>();
        for (int i = 0; i < respiraderos.Length; i++)
        {
            // Cada uno con un ritmo distinto para que no salgan todos a la vez
            RespiraderoGas.Crear(respiraderos[i], 3.4f + i * 0.4f, i * 1.3f, danoRespiradero, referencia);
        }
    }

    private void Update()
    {
        Camera cam = Camera.main;
        if (cam == null || Time.time < siguienteHoja)
        {
            return;
        }
        siguienteHoja = Time.time + Random.Range(0.25f, 0.6f);

        // Nace por encima de la parte visible y cae balanceándose
        float alto = cam.orthographicSize;
        float ancho = alto * cam.aspect;
        Vector3 c = cam.transform.position;
        Vector3 pos = new Vector3(c.x + Random.Range(-ancho, ancho * 1.2f), c.y + alto + 0.5f, 0f);
        Vector2 vel = new Vector2(Random.Range(-1.2f, -0.3f), Random.Range(-1.2f, -0.7f));
        Color color = ColoresHoja[Random.Range(0, ColoresHoja.Length)];
        Particulas.Crear(pos, vel, color, Random.Range(0.18f, 0.28f), 9f, 0f, 8).Escala(new Vector2(1.6f, 0.7f));
    }
}
