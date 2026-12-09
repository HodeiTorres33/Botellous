using System.Collections.Generic;
using UnityEngine;

// Ayudante para reproducir efectos de sonido desde cualquier script sin tener que
// poner un AudioSource a mano en cada objeto.
// Los clips se cargan de una carpeta "Resources" (por ejemplo Resources/Sonidos/salto.wav
// se carga con Sonido.Cargar("Sonidos/salto")).
public static class Sonido
{
    private static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    private static AudioSource[] altavoces;
    private static int siguiente;

    // Carga un clip de Resources una sola vez (devuelve null si no existe).
    public static AudioClip Cargar(string ruta)
    {
        if (!cache.TryGetValue(ruta, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>(ruta);
            cache[ruta] = clip;
        }
        return clip;
    }

    // Reproduce un clip en 2D. variacionTono cambia un poco el tono para que no suene repetitivo.
    public static void Play(AudioClip clip, float volumen = 1f, float variacionTono = 0.05f, float tono = 1f)
    {
        if (clip == null)
        {
            return;
        }

        AudioSource fuente = SiguienteAltavoz();
        fuente.pitch = tono * (1f + Random.Range(-variacionTono, variacionTono));
        fuente.PlayOneShot(clip, volumen);
    }

    public static void Play(string ruta, float volumen = 1f, float variacionTono = 0.05f, float tono = 1f)
    {
        Play(Cargar(ruta), volumen, variacionTono, tono);
    }

    // Varios altavoces para que los sonidos con distinto tono no se pisen entre sí.
    private static AudioSource SiguienteAltavoz()
    {
        if (altavoces == null || altavoces[0] == null)
        {
            GameObject go = new GameObject("Sonido (efectos)");
            Object.DontDestroyOnLoad(go);
            altavoces = new AudioSource[8];
            for (int i = 0; i < altavoces.Length; i++)
            {
                altavoces[i] = go.AddComponent<AudioSource>();
                altavoces[i].playOnAwake = false;
                altavoces[i].spatialBlend = 0f;
            }
        }

        siguiente = (siguiente + 1) % altavoces.Length;
        return altavoces[siguiente];
    }
}
