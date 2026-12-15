using UnityEngine;

/// <summary>
/// Teclas configurables del juego. Los scripts del jugador leen de acá en vez
/// de pedirle las teclas al Input Manager, así el menú de Opciones puede
/// cambiarlas y la elección queda guardada en PlayerPrefs entre partidas.
/// </summary>
public static class KeyBinds
{
    public enum Accion
    {
        Izquierda,
        Derecha,
        Arriba,
        Abajo,
        Saltar,
        Correr,
        Deslizarse,
        Pausa
    }

    public static readonly Accion[] Acciones =
    {
        Accion.Izquierda, Accion.Derecha, Accion.Arriba, Accion.Abajo,
        Accion.Saltar, Accion.Correr, Accion.Deslizarse, Accion.Pausa
    };

    // Valores de fábrica (coinciden con los controles que ya usaba el juego).
    private static readonly KeyCode[] porDefecto =
    {
        KeyCode.A, KeyCode.D, KeyCode.W, KeyCode.S,
        KeyCode.Space, KeyCode.LeftShift, KeyCode.C, KeyCode.Escape
    };

    private static readonly KeyCode[] valores = new KeyCode[Acciones.Length];
    private static bool cargado;

    /// Avisa cuando cambia alguna tecla (lo usa la UI de Opciones para refrescar).
    public static event System.Action Cambio;

    // ------------------------------------------------------------- persistencia

    public static void AsegurarCarga()
    {
        if (!cargado) Cargar();
    }

    public static void Cargar()
    {
        cargado = true;

        for (int i = 0; i < Acciones.Length; i++)
        {
            valores[i] = (KeyCode)PlayerPrefs.GetInt(Clave(Acciones[i]), (int)porDefecto[i]);
        }
    }

    public static KeyCode Obtener(Accion accion)
    {
        AsegurarCarga();
        return valores[Indice(accion)];
    }

    public static void Asignar(Accion accion, KeyCode tecla)
    {
        AsegurarCarga();

        valores[Indice(accion)] = tecla;
        PlayerPrefs.SetInt(Clave(accion), (int)tecla);
        PlayerPrefs.Save();

        Cambio?.Invoke();
    }

    public static void Restablecer()
    {
        for (int i = 0; i < Acciones.Length; i++)
        {
            valores[i] = porDefecto[i];
            PlayerPrefs.DeleteKey(Clave(Acciones[i]));
        }

        PlayerPrefs.Save();
        cargado = true;
        Cambio?.Invoke();
    }

    private static string Clave(Accion accion) => "Tecla." + accion;

    private static int Indice(Accion accion)
    {
        for (int i = 0; i < Acciones.Length; i++)
            if (Acciones[i] == accion) return i;

        return 0;
    }

    // ----------------------------------------------------------------- lecturas

    public static float Horizontal()
    {
        float valor = 0f;

        if (Input.GetKey(Obtener(Accion.Izquierda))) valor -= 1f;
        if (Input.GetKey(Obtener(Accion.Derecha))) valor += 1f;

        return valor;
    }

    public static float Vertical()
    {
        float valor = 0f;

        if (Input.GetKey(Obtener(Accion.Abajo))) valor -= 1f;
        if (Input.GetKey(Obtener(Accion.Arriba))) valor += 1f;

        return valor;
    }

    public static bool SaltarPulsado => Input.GetKeyDown(Obtener(Accion.Saltar));
    public static bool SaltarMantenido => Input.GetKey(Obtener(Accion.Saltar));
    public static bool Corriendo => Input.GetKey(Obtener(Accion.Correr));
    public static bool DeslizarsePulsado => Input.GetKeyDown(Obtener(Accion.Deslizarse));
    public static bool PausaPulsada => Input.GetKeyDown(Obtener(Accion.Pausa));

    // ------------------------------------------------------------------- textos

    /// Nombre corto y legible para mostrar en el menú de Opciones.
    public static string Nombre(KeyCode tecla)
    {
        switch (tecla)
        {
            case KeyCode.Space: return "ESPACIO";
            case KeyCode.Escape: return "ESC";
            case KeyCode.LeftShift: return "SHIFT IZQ";
            case KeyCode.RightShift: return "SHIFT DER";
            case KeyCode.LeftControl: return "CTRL IZQ";
            case KeyCode.RightControl: return "CTRL DER";
            case KeyCode.LeftAlt: return "ALT IZQ";
            case KeyCode.RightAlt: return "ALT DER";
            case KeyCode.Return: return "ENTER";
            case KeyCode.Backspace: return "BORRAR";
            case KeyCode.Tab: return "TAB";
            case KeyCode.UpArrow: return "FLECHA ARRIBA";
            case KeyCode.DownArrow: return "FLECHA ABAJO";
            case KeyCode.LeftArrow: return "FLECHA IZQ";
            case KeyCode.RightArrow: return "FLECHA DER";
            case KeyCode.Comma: return "COMA";
            case KeyCode.Period: return "PUNTO";
            case KeyCode.Minus: return "GUION";
            case KeyCode.None: return "—";
            default: return tecla.ToString().ToUpperInvariant();
        }
    }

    public static string Nombre(Accion accion) => Nombre(Obtener(accion));

    public static string Etiqueta(Accion accion)
    {
        switch (accion)
        {
            case Accion.Izquierda: return "Izquierda";
            case Accion.Derecha: return "Derecha";
            case Accion.Arriba: return "Arriba";
            case Accion.Abajo: return "Abajo";
            case Accion.Saltar: return "Saltar";
            case Accion.Correr: return "Correr";
            case Accion.Deslizarse: return "Deslizarse";
            case Accion.Pausa: return "Pausa";
            default: return accion.ToString();
        }
    }

    /// Teclas que se pueden asignar desde el menú (las comunes, sin teclas de sistema).
    public static readonly KeyCode[] Asignables = ConstruirAsignables();

    private static KeyCode[] ConstruirAsignables()
    {
        var lista = new System.Collections.Generic.List<KeyCode>();

        for (int i = (int)KeyCode.A; i <= (int)KeyCode.Z; i++) lista.Add((KeyCode)i);
        for (int i = (int)KeyCode.Alpha0; i <= (int)KeyCode.Alpha9; i++) lista.Add((KeyCode)i);

        lista.AddRange(new[]
        {
            KeyCode.Space, KeyCode.LeftShift, KeyCode.RightShift,
            KeyCode.LeftControl, KeyCode.RightControl, KeyCode.LeftAlt, KeyCode.RightAlt,
            KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow,
            KeyCode.Return, KeyCode.Tab, KeyCode.Backspace, KeyCode.Backslash,
            KeyCode.Comma, KeyCode.Period, KeyCode.Minus, KeyCode.Equals,
            KeyCode.Semicolon, KeyCode.Quote, KeyCode.Slash, KeyCode.LeftBracket, KeyCode.RightBracket,
            KeyCode.Keypad0, KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad4,
            KeyCode.Keypad5, KeyCode.Keypad6, KeyCode.Keypad7, KeyCode.Keypad8, KeyCode.Keypad9,
            KeyCode.Insert, KeyCode.Delete, KeyCode.Home, KeyCode.End,
            KeyCode.PageUp, KeyCode.PageDown, KeyCode.Escape
        });

        return lista.ToArray();
    }
}
