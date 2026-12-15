using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Sonidos del juego. Un solo lugar donde se asignan los clips y todos los
/// scripts piden "soná el salto" sin saber nada de AudioSources.
/// Si no hay AudioManager en la escena, las llamadas no hacen nada.
/// Los volúmenes salen de GameSettings (los maneja el menú de Opciones).
/// </summary>
public class AudioManager : MonoBehaviour
{
    [Header("Jugador")]
    public AudioClip salto;
    public AudioClip saltoPared;
    public AudioClip aterrizaje;
    public AudioClip aterrizajeDuro;
    public AudioClip planeo;
    [Tooltip("Frisa del deslizamiento. Si se deja vacío se usa Resources/Sonidos/Deslizamiento")]
    public AudioClip deslizamiento;
    public AudioClip dano;
    public AudioClip danoExtra;
    public AudioClip muerte;
    public AudioClip[] pasos;

    [Header("Mundo")]
    public AudioClip moneda;
    public AudioClip checkpoint;
    public AudioClip meta;

    [Header("Jefe")]
    public AudioClip disparo;
    public AudioClip disparoFuerte;
    public AudioClip cortina;
    public AudioClip impactoBala;
    public AudioClip jefeGolpe;
    public AudioClip jefeDerrota;

    [Header("UI")]
    public AudioClip uiHover;
    public AudioClip uiClick;

    [Header("Ambiente")]
    public AudioClip ambiente;

    [Header("Música de fondo")]
    [Tooltip("Si se deja vacío, se carga sola desde Resources/Music según la escena")]
    public AudioClip musica;
    [Range(0f, 1f)] public float volumenMusica = 0.5f;

    [Header("Mezcla")]
    [Range(0f, 1f)] public float volumenGeneral = 0.85f;
    [Range(0f, 1f)] public float volumenAmbiente = 0.3f;
    [Range(0f, 0.3f)] public float variacionPitch = 0.06f;

    public static AudioManager Instancia { get; private set; }

    private AudioSource[] pool;
    private int siguiente;
    private AudioSource ambienteSource;
    private static AudioClip cacheDeslizamiento;
    private static bool buscadoDeslizamiento;
    private AudioSource musicaSource;
    private float proximoPaso;

    private void Awake()
    {
        Instancia = this;

        GameSettings.AsegurarCarga();

        pool = new AudioSource[8];
        for (int i = 0; i < pool.Length; i++)
        {
            pool[i] = gameObject.AddComponent<AudioSource>();
            pool[i].playOnAwake = false;
            pool[i].spatialBlend = 0f;
        }

        ambienteSource = gameObject.AddComponent<AudioSource>();
        ambienteSource.playOnAwake = false;
        ambienteSource.loop = true;
        ambienteSource.spatialBlend = 0f;

        musicaSource = gameObject.AddComponent<AudioSource>();
        musicaSource.playOnAwake = false;
        musicaSource.loop = true;
        musicaSource.spatialBlend = 0f;

        if (ambiente != null)
        {
            ambienteSource.clip = ambiente;
            ambienteSource.Play();
        }

        AplicarVolumenes();
        GameSettings.Cambio += AplicarVolumenes;

        ReproducirMusica();
    }

    private void OnDestroy()
    {
        GameSettings.Cambio -= AplicarVolumenes;
        if (Instancia == this) Instancia = null;
    }

    // ---------------------------------------------------------------- volúmenes

    /// Toma los volúmenes guardados y los aplica a todo lo que suena.
    public void AplicarVolumenes()
    {
        volumenGeneral = GameSettings.VolumenSonido;

        if (ambienteSource != null)
            ambienteSource.volume = Mathf.Clamp01(volumenAmbiente * volumenGeneral);

        if (musicaSource != null)
            musicaSource.volume = Mathf.Clamp01(volumenMusica * GameSettings.VolumenMusica);
    }

    // ------------------------------------------------------------------- música

    /// Arranca (o cambia) la música de fondo de la escena actual.
    public void ReproducirMusica()
    {
        AudioClip clip = musica != null ? musica : MusicaDeEscena();
        if (clip == null || musicaSource == null) return;

        if (musicaSource.clip == clip && musicaSource.isPlaying) return;

        musicaSource.clip = clip;
        musicaSource.loop = true;
        musicaSource.volume = Mathf.Clamp01(volumenMusica * GameSettings.VolumenMusica);
        musicaSource.Play();
    }

    public void PararMusica()
    {
        if (musicaSource != null) musicaSource.Stop();
    }

    /// Música de la escena según su nombre (archivos en Resources/Music).
    private static AudioClip MusicaDeEscena()
    {
        string escena = SceneManager.GetActiveScene().name;
        string nombre = escena == "MainMenu" ? "Menu" : escena == "boss" ? "Jefe" : "Nivel";

        return Resources.Load<AudioClip>("Music/" + nombre);
    }

    // ------------------------------------------------------------- genérico

    public void Sonar(AudioClip clip, float volumen = 1f, float pitch = 1f)
    {
        if (clip == null || pool == null) return;

        AudioSource source = pool[siguiente];
        siguiente = (siguiente + 1) % pool.Length;

        source.Stop();
        source.clip = clip;
        source.pitch = pitch;
        source.volume = Mathf.Clamp01(volumen * volumenGeneral);
        source.Play();
    }

    /// Igual que Sonar pero con una variación leve de tono para que no suene repetido.
    public void SonarVariado(AudioClip clip, float volumen = 1f)
    {
        float pitch = 1f + Random.Range(-variacionPitch, variacionPitch);
        Sonar(clip, volumen, pitch);
    }

    // --------------------------------------------------------------- atajos

    public void SonarSalto() => SonarVariado(salto, 0.7f);
    public void SonarSaltoPared() => SonarVariado(saltoPared != null ? saltoPared : salto, 0.65f);
    public void SonarPlaneo() => Sonar(planeo, 0.3f);

    public void SonarAterrizaje(bool duro = false)
    {
        if (duro && aterrizajeDuro != null) SonarVariado(aterrizajeDuro, 0.85f);
        else SonarVariado(aterrizaje, 0.5f);
    }

    public void SonarDano()
    {
        // Dos capas: el golpe seco + el quejido, suena mucho más contundente
        SonarVariado(dano, 0.85f);
        if (danoExtra != null) SonarVariado(danoExtra, 0.55f);
    }

    public void SonarMuerte() => Sonar(muerte, 0.9f);

    /// Frisa del deslizamiento: usa el clip del Inspector o el de Resources.
    public void SonarDeslizamiento()
    {
        AudioClip clip = deslizamiento;

        if (clip == null)
        {
            if (!buscadoDeslizamiento)
            {
                buscadoDeslizamiento = true;
                cacheDeslizamiento = Resources.Load<AudioClip>("Sonidos/Deslizamiento");
            }

            clip = cacheDeslizamiento;
        }

        if (clip == null) clip = aterrizaje != null ? aterrizaje : aterrizajeDuro;

        SonarVariado(clip, 0.45f);
    }
    public void SonarMoneda() => SonarVariado(moneda, 0.7f);
    public void SonarCheckpoint() => Sonar(checkpoint, 0.8f);
    public void SonarMeta() => Sonar(meta, 0.9f);
    public void SonarHover() => SonarVariado(uiHover, 0.35f);
    public void SonarClick() => Sonar(uiClick, 0.8f);

    // ---------------------------------------------------------------- jefe

    public void SonarDisparo() => SonarVariado(disparo, 0.4f);
    public void SonarDisparoFuerte() => SonarVariado(disparoFuerte != null ? disparoFuerte : disparo, 0.55f);
    public void SonarCortina() => Sonar(cortina, 0.55f);
    public void SonarImpactoBala() => SonarVariado(impactoBala, 0.22f);
    public void SonarJefeGolpe() => SonarVariado(jefeGolpe, 0.7f);
    public void SonarJefeDerrota() => Sonar(jefeDerrota, 0.9f);

    /// Pasos: se llaman mientras corre y el propio manager limita la cadencia.
    public void SonarPaso(float velocidad)
    {
        if (pasos == null || pasos.Length == 0) return;
        if (Time.time < proximoPaso) return;

        proximoPaso = Time.time + Mathf.Lerp(0.36f, 0.18f, Mathf.Clamp01(velocidad / 10f));
        Sonar(pasos[Random.Range(0, pasos.Length)], 0.35f, 1f + Random.Range(-0.08f, 0.08f));
    }
}
