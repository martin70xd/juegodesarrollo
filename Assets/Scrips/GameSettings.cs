using UnityEngine;

/// <summary>
/// Volúmenes del juego, guardados en PlayerPrefs para que se mantengan entre
/// partidas y entre escenas (cada escena tiene su propio AudioManager).
/// El menú de Opciones escribe acá y el AudioManager se entera por el evento.
/// </summary>
public static class GameSettings
{
    public const string ClaveSonido = "Volumen.Sonido";
    public const string ClaveMusica = "Volumen.Musica";

    public const float SonidoPorDefecto = 0.85f;
    public const float MusicaPorDefecto = 0.55f;

    private static bool cargado;
    private static float sonido = SonidoPorDefecto;
    private static float musica = MusicaPorDefecto;

    /// Avisa cuando cambia un volumen (lo escucha el AudioManager).
    public static event System.Action Cambio;

    public static float VolumenSonido
    {
        get { AsegurarCarga(); return sonido; }
        set
        {
            AsegurarCarga();
            sonido = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(ClaveSonido, sonido); // en memoria: se escribe al cerrar
            Cambio?.Invoke();
        }
    }

    public static float VolumenMusica
    {
        get { AsegurarCarga(); return musica; }
        set
        {
            AsegurarCarga();
            musica = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(ClaveMusica, musica);
            Cambio?.Invoke();
        }
    }

    public static void AsegurarCarga()
    {
        if (!cargado) Cargar();
    }

    public static void Cargar()
    {
        cargado = true;
        sonido = PlayerPrefs.GetFloat(ClaveSonido, SonidoPorDefecto);
        musica = PlayerPrefs.GetFloat(ClaveMusica, MusicaPorDefecto);
    }

    /// Vuelca a disco lo que ya está en memoria (se llama al cerrar Opciones).
    public static void Guardar()
    {
        PlayerPrefs.SetFloat(ClaveSonido, sonido);
        PlayerPrefs.SetFloat(ClaveMusica, musica);
        PlayerPrefs.Save();
    }

    public static void Restablecer()
    {
        sonido = SonidoPorDefecto;
        musica = MusicaPorDefecto;

        PlayerPrefs.DeleteKey(ClaveSonido);
        PlayerPrefs.DeleteKey(ClaveMusica);
        PlayerPrefs.Save();
        cargado = true;

        Cambio?.Invoke();
    }
}
