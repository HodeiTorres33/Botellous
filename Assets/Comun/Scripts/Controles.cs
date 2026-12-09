using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// Acciones que el jugador puede hacer (se pueden cambiar de tecla en Opciones > Controles)
public enum Accion { Izquierda, Derecha, Saltar, Atacar, Interactuar, Pausa }

// Lectura de controles común a todo el juego: teclado (con teclas cambiables), ratón, mando y móvil.
//  - Teclado: las teclas se guardan con PlayerPrefs ("Tecla_Saltar", ...). Por defecto A, D, W, J, E y Esc.
//  - Ratón: el clic izquierdo siempre ataca.
//  - Mando: stick izquierdo o cruceta para andar, A (abajo) saltar, X (izquierda) atacar,
//    Y (arriba) interactuar y Start pausa.
//  - Móvil: los botones de ControlesMovil "pulsan" A, D, W, Esc y el clic, así que en el móvil
//    también se aceptan siempre las teclas por defecto aunque se hayan cambiado.
public static class Controles
{
    private static readonly Key[] PorDefecto = { Key.A, Key.D, Key.W, Key.J, Key.E, Key.Escape };
    private static readonly Key[] teclas = new Key[PorDefecto.Length];
    private static bool cargadas;

    public static Key Tecla(Accion a)
    {
        Cargar();
        return teclas[(int)a];
    }

    public static void CambiarTecla(Accion a, Key tecla)
    {
        Cargar();
        // Si otra acción ya usaba esa tecla, se intercambian para que no haya dos acciones con la misma
        for (int i = 0; i < teclas.Length; i++)
        {
            if (teclas[i] == tecla && i != (int)a)
            {
                teclas[i] = teclas[(int)a];
                PlayerPrefs.SetString("Tecla_" + (Accion)i, teclas[i].ToString());
            }
        }
        teclas[(int)a] = tecla;
        PlayerPrefs.SetString("Tecla_" + a, tecla.ToString());
        PlayerPrefs.Save();
    }

    public static void Restablecer()
    {
        for (int i = 0; i < PorDefecto.Length; i++)
        {
            teclas[i] = PorDefecto[i];
            PlayerPrefs.DeleteKey("Tecla_" + (Accion)i);
        }
        PlayerPrefs.Save();
        cargadas = true;
    }

    // Nombre bonito de la tecla para enseñarlo en el menú
    public static string NombreTecla(Accion a)
    {
        Key k = Tecla(a);
        switch (k)
        {
            case Key.Space: return "Espacio";
            case Key.Escape: return "Esc";
            case Key.LeftArrow: return "←";
            case Key.RightArrow: return "→";
            case Key.UpArrow: return "↑";
            case Key.DownArrow: return "↓";
            case Key.Enter: return "Intro";
            case Key.LeftShift: return "Mayús";
            case Key.RightShift: return "Mayús dcha.";
            case Key.LeftCtrl: return "Ctrl";
            case Key.Tab: return "Tab";
            default:
                string s = k.ToString();
                return s.StartsWith("Digit") ? s.Substring(5) : s.ToUpper();
        }
    }

    public static string NombreAccion(Accion a)
    {
        switch (a)
        {
            case Accion.Izquierda: return "Izquierda";
            case Accion.Derecha: return "Derecha";
            case Accion.Saltar: return "Saltar";
            case Accion.Atacar: return "Atacar";
            case Accion.Interactuar: return "Interactuar";
            default: return "Pausa";
        }
    }

    // ------------------------------------------------------------------ Lectura

    // -1 izquierda, +1 derecha, 0 quieto
    public static float Horizontal()
    {
        float x = 0f;
        if (Mantenida(Accion.Izquierda)) x -= 1f;
        if (Mantenida(Accion.Derecha)) x += 1f;
        Gamepad g = Gamepad.current;
        if (g != null)
        {
            float stick = g.leftStick.x.ReadValue() + g.dpad.x.ReadValue();
            if (Mathf.Abs(stick) > 0.4f) x = Mathf.Sign(stick);
        }
        return Mathf.Clamp(x, -1f, 1f);
    }

    public static bool Pulsada(Accion a)
    {
        if (TeclaPulsada(a)) return true;
        Gamepad g = Gamepad.current;
        if (g != null)
        {
            ButtonControl b = BotonMando(g, a);
            if (b != null && b.wasPressedThisFrame) return true;
        }
        return a == Accion.Atacar && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    }

    public static bool Soltada(Accion a)
    {
        if (TeclaSoltada(a)) return true;
        Gamepad g = Gamepad.current;
        if (g != null)
        {
            ButtonControl b = BotonMando(g, a);
            if (b != null && b.wasReleasedThisFrame) return true;
        }
        return false;
    }

    public static bool Mantenida(Accion a)
    {
        if (TeclaMantenida(a)) return true;
        Gamepad g = Gamepad.current;
        if (g != null)
        {
            ButtonControl b = BotonMando(g, a);
            if (b != null && b.isPressed) return true;
        }
        return a == Accion.Atacar && Mouse.current != null && Mouse.current.leftButton.isPressed;
    }

    // ------------------------------------------------------------------ Detalles

    // Botón del mando para cada acción (andar va con el stick, así que no tiene botón)
    private static ButtonControl BotonMando(Gamepad g, Accion a)
    {
        switch (a)
        {
            case Accion.Saltar: return g.buttonSouth;
            case Accion.Atacar: return g.buttonWest;
            case Accion.Interactuar: return g.buttonNorth;
            case Accion.Pausa: return g.startButton;
            default: return null;
        }
    }

    // En el móvil también vale la tecla por defecto (la que "pulsan" los botones táctiles)
    private static bool UsarPorDefecto(Accion a)
    {
        return Application.isMobilePlatform && PorDefecto[(int)a] != Tecla(a);
    }

    private static bool TeclaPulsada(Accion a)
    {
        Keyboard k = Keyboard.current;
        if (k == null) return false;
        return k[Tecla(a)].wasPressedThisFrame || (UsarPorDefecto(a) && k[PorDefecto[(int)a]].wasPressedThisFrame);
    }

    private static bool TeclaSoltada(Accion a)
    {
        Keyboard k = Keyboard.current;
        if (k == null) return false;
        return k[Tecla(a)].wasReleasedThisFrame || (UsarPorDefecto(a) && k[PorDefecto[(int)a]].wasReleasedThisFrame);
    }

    private static bool TeclaMantenida(Accion a)
    {
        Keyboard k = Keyboard.current;
        if (k == null) return false;
        return k[Tecla(a)].isPressed || (UsarPorDefecto(a) && k[PorDefecto[(int)a]].isPressed);
    }

    private static void Cargar()
    {
        if (cargadas) return;
        cargadas = true;
        for (int i = 0; i < PorDefecto.Length; i++)
        {
            teclas[i] = PorDefecto[i];
            string guardada = PlayerPrefs.GetString("Tecla_" + (Accion)i, "");
            if (System.Enum.TryParse(guardada, out Key k) && k != Key.None)
            {
                teclas[i] = k;
            }
        }
    }
}
