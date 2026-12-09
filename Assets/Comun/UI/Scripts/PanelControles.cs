using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Panel "CONTROLES" del menú principal (se crea por código con el estilo del menú).
// Al pulsar el botón de una acción, la siguiente tecla que se pulse pasa a ser la de esa acción.
// Esc cancela (salvo si se está cambiando la tecla de Pausa).
public class PanelControles : MonoBehaviour
{
    private readonly Text[] textosTecla = new Text[6];
    private int esperando = -1;

    public static PanelControles Crear(Transform canvas)
    {
        // Fondo oscuro que tapa todo y bloquea los clics a lo de detrás
        GameObject fondo = new GameObject("PanelControles", typeof(RectTransform), typeof(Image));
        fondo.transform.SetParent(canvas, false);
        RectTransform frt = (RectTransform)fondo.transform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = frt.offsetMax = Vector2.zero;
        fondo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

        PanelControles p = fondo.AddComponent<PanelControles>();
        RectTransform panel = EstiloUI.Panel(fondo.transform, "Marco", new Vector2(900f, 840f));

        Text titulo = EstiloUI.Texto(panel, "Titulo", "CONTROLES", 72, EstiloUI.Dorado);
        ((RectTransform)titulo.transform).anchoredPosition = new Vector2(0f, 340f);

        for (int i = 0; i < 6; i++)
        {
            int indice = i;
            float y = 225f - i * 80f;
            Text nombre = EstiloUI.Texto(panel, "Accion" + i, Controles.NombreAccion((Accion)i), 40, Color.white);
            RectTransform nrt = (RectTransform)nombre.transform;
            nrt.sizeDelta = new Vector2(360f, 64f);
            nrt.anchoredPosition = new Vector2(-180f, y);
            nombre.alignment = TextAnchor.MiddleLeft;

            Button b = EstiloUI.Boton(panel, "Tecla" + i, "", new Vector2(300f, 64f), 36, () => p.EsperarTecla(indice));
            ((RectTransform)b.transform).anchoredPosition = new Vector2(190f, y);
            p.textosTecla[i] = b.GetComponentInChildren<Text>();
        }

        Text mando = EstiloUI.Texto(panel, "Mando",
            "Mando: stick o cruceta para andar · A saltar · X atacar · Y interactuar · Start pausa\nEl clic izquierdo del ratón también ataca",
            24, EstiloUI.DoradoClaro);
        ((RectTransform)mando.transform).anchoredPosition = new Vector2(0f, -255f);

        Button restablecer = EstiloUI.Boton(panel, "Restablecer", "Restablecer", new Vector2(320f, 72f), 40, p.Restablecer);
        ((RectTransform)restablecer.transform).anchoredPosition = new Vector2(-190f, -345f);
        Button volver = EstiloUI.Boton(panel, "Volver", "Volver", new Vector2(320f, 72f), 40, p.Cerrar);
        ((RectTransform)volver.transform).anchoredPosition = new Vector2(190f, -345f);

        p.Actualizar();
        return p;
    }

    public void Abrir()
    {
        esperando = -1;
        Actualizar();
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
    }

    public void Cerrar()
    {
        esperando = -1;
        Sonido.Play("Sonidos/recoger", 0.3f, 0f, 0.8f);
        gameObject.SetActive(false);
    }

    private void EsperarTecla(int indice)
    {
        esperando = indice;
        // Sin botón seleccionado, para que Intro o Espacio no vuelvan a "pulsar" el botón
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
        Sonido.Play("Sonidos/recoger", 0.3f, 0f, 1.2f);
        Actualizar();
    }

    private void Restablecer()
    {
        Controles.Restablecer();
        esperando = -1;
        Sonido.Play("Sonidos/recoger", 0.4f, 0f);
        Actualizar();
    }

    private void Update()
    {
        if (esperando < 0 || Keyboard.current == null)
        {
            return;
        }
        foreach (var tecla in Keyboard.current.allKeys)
        {
            if (!tecla.wasPressedThisFrame)
            {
                continue;
            }
            if (tecla.keyCode == Key.Escape && (Accion)esperando != Accion.Pausa)
            {
                esperando = -1; // cancelar
            }
            else
            {
                Controles.CambiarTecla((Accion)esperando, tecla.keyCode);
                Sonido.Play("Sonidos/recoger", 0.5f, 0f);
                esperando = -1;
            }
            Actualizar();
            return;
        }
    }

    private void Actualizar()
    {
        for (int i = 0; i < textosTecla.Length; i++)
        {
            textosTecla[i].text = i == esperando ? "Pulsa una tecla..." : Controles.NombreTecla((Accion)i);
            textosTecla[i].color = i == esperando ? Color.white : EstiloUI.Dorado;
        }
    }
}
