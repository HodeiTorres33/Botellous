using System.Collections;
using UnityEngine;

// Música del nivel 3: bosque tranquilo al explorar, música del jefe al cerrarse la puerta,
// más rápida en la segunda fase y fanfarria de victoria al ganar.
// La crea el GameManager por código; los clips están en Nivel3/Resources/Nivel3Audio.
public class MusicaNivel3 : MonoBehaviour
{
    public static MusicaNivel3 Instancia { get; private set; }

    [SerializeField, Range(0f, 1f)] private float volumen = 0.45f;

    private AudioSource a;
    private AudioSource b;
    private Coroutine fundido;

    public static MusicaNivel3 Crear()
    {
        if (Instancia != null)
        {
            return Instancia;
        }
        return new GameObject("MusicaNivel3").AddComponent<MusicaNivel3>();
    }

    private void Awake()
    {
        Instancia = this;
        a = NuevaFuente();
        b = NuevaFuente();
    }

    private void OnDestroy()
    {
        if (Instancia == this)
        {
            Instancia = null;
        }
    }

    private AudioSource NuevaFuente()
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.volume = 0f;
        return s;
    }

    public void TocarBosque()
    {
        CambiarA(Sonido.Cargar("Nivel3Audio/musica_bosque"), 2f);
    }

    public void TocarJefe()
    {
        CambiarA(Sonido.Cargar("Nivel3Audio/musica_jefe"), 0.6f);
    }

    // Segunda fase: la misma música pero algo más rápida y aguda (más tensión)
    public void Fase2()
    {
        StartCoroutine(SubirTono(a.isPlaying && a.volume > b.volume ? a : b, 1.1f, 1.5f));
    }

    public void Victoria()
    {
        if (fundido != null)
        {
            StopCoroutine(fundido);
        }
        fundido = StartCoroutine(Fundir(null, 0.5f));
        Sonido.Play("Nivel3Audio/victoria", 0.9f, 0f);
    }

    private void CambiarA(AudioClip clip, float segundos)
    {
        if (clip == null)
        {
            return;
        }
        if (fundido != null)
        {
            StopCoroutine(fundido);
        }
        fundido = StartCoroutine(Fundir(clip, segundos));
    }

    // Fundido cruzado: la fuente que sonaba baja y la otra sube con el clip nuevo
    private IEnumerator Fundir(AudioClip clip, float segundos)
    {
        AudioSource sale = a.volume >= b.volume ? a : b;
        AudioSource entra = sale == a ? b : a;
        float volSale = sale.volume;

        if (clip != null)
        {
            entra.clip = clip;
            entra.pitch = 1f;
            entra.volume = 0f;
            entra.Play();
        }

        for (float t = 0f; t < segundos; t += Time.unscaledDeltaTime)
        {
            float k = t / segundos;
            sale.volume = Mathf.Lerp(volSale, 0f, k);
            if (clip != null)
            {
                entra.volume = Mathf.Lerp(0f, volumen, k);
            }
            yield return null;
        }

        sale.volume = 0f;
        sale.Stop();
        if (clip != null)
        {
            entra.volume = volumen;
        }
        fundido = null;
    }

    private IEnumerator SubirTono(AudioSource s, float objetivo, float segundos)
    {
        float inicio = s.pitch;
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            s.pitch = Mathf.Lerp(inicio, objetivo, t / segundos);
            yield return null;
        }
        s.pitch = objetivo;
    }
}
