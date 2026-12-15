using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Arma la pelea del jefe: jugador cenital, HUD con vida y reloj, panel de fin
/// y conexión con el BossController. Menú: NeoFrenesi > Reconstruir escena del jefe.
/// </summary>
public static class BossBuilder
{
    private const string RutaAnimator = "Assets/Animation/Player/PlayerAnimator.controller";
    private const string CarpetaArte = "Assets/LevelArt";
    private const string SpritePersonaje =
        "Assets/Sprites_Cyber/warped_city_files/warped city files/SPRITES/player/idle/idle-1.png";

    private static readonly Color Verde = new Color(0.30f, 1f, 0.72f);
    private static readonly Color Magenta = new Color(1f, 0.24f, 0.85f);

    [MenuItem("NeoFrenesi/Reconstruir escena del jefe")]
    public static void Build()
    {
        Scene escena = SceneManager.GetActiveScene();
        if (escena.name != "boss")
        {
            Debug.LogError("BossBuilder: abrí la escena boss.unity antes de reconstruirla.");
            return;
        }

        foreach (string nombre in new[] { "Jugador", "CanvasJefe", "Arena", "Audio" })
        {
            GameObject viejo = GameObject.Find(nombre);
            if (viejo != null) Object.DestroyImmediate(viejo);
        }

        // ---------------------------------------------------------- jugador
        GameObject jugador = CrearJugador();

        // ----------------------------------------------------------- cámara
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.backgroundColor = new Color(0.05f, 0.03f, 0.12f, 1f);
            cam.orthographicSize = 6.5f;

            var tracker = cam.GetComponent<CameraTracker>();
            if (tracker == null) tracker = cam.gameObject.AddComponent<CameraTracker>();

            var so = new SerializedObject(tracker);
            so.FindProperty("target").objectReferenceValue = jugador.transform;
            so.FindProperty("offset").vector3Value = new Vector3(0f, 3.5f, -10f);
            so.FindProperty("smoothTime").floatValue = 0.18f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // El jefe estaba en y=11 y el jugador abajo: no entraban juntos en cámara
        BossController jefeEscena = Object.FindAnyObjectByType<BossController>();
        if (jefeEscena != null)
        {
            jefeEscena.transform.position = new Vector3(7f, 5f, 0f);
            // Estaba escalado x15 (74 unidades) y a escala 1 medía medio metro:
            // con 8 queda un jefe de ~2,6 x 4 unidades.
            jefeEscena.transform.localScale = Vector3.one * 8f;

            // El sprite del jefe quedaba tapado por los tiles (mismo orden de dibujo)
            var srJefe = jefeEscena.GetComponent<SpriteRenderer>();
            if (srJefe != null)
            {
                srJefe.sortingLayerName = "Default";
                srJefe.sortingOrder = 10;
            }
        }

        // El piso decorativo va detrás de todo y más oscuro, para que resalte lo que importa
        GameObject suelo = GameObject.Find("Tilemap_suelo");
        if (suelo != null)
        {
            if (suelo.TryGetComponent(out TilemapRenderer renderSuelo)) renderSuelo.sortingOrder = -10;
            if (suelo.TryGetComponent(out UnityEngine.Tilemaps.Tilemap mapSuelo))
                mapSuelo.color = new Color(0.45f, 0.45f, 0.62f, 1f);
        }

        // -------------------------------------------------------------- HUD
        CanvasGroup panelFin;
        TextMeshProUGUI tituloFin, detalleFin, textoTiempo;
        Image[] mascaras;
        CrearHUD(out panelFin, out tituloFin, out detalleFin, out textoTiempo, out mascaras);

        // ------------------------------------------------------------ arena
        var arenaGO = new GameObject("Arena");
        var arena = arenaGO.AddComponent<BossArena>();
        arena.duracion = 45f;
        arena.mascaras = mascaras;
        arena.textoTiempo = textoTiempo;
        arena.panelFin = panelFin;
        arena.tituloFin = tituloFin;
        arena.detalleFin = detalleFin;
        arena.escenaMenu = "MainMenu";
        arena.escenaReintentar = "boss";

        var tp = jugador.GetComponent<TopDownPlayer>();
        tp.arena = arena;
        tp.sprite = jugador.GetComponentInChildren<SpriteRenderer>();
        tp.anim = jugador.GetComponent<Animator>();

        // ------------------------------------------- conectar al jefe
        BossController jefe = Object.FindAnyObjectByType<BossController>();
        if (jefe != null)
        {
            jefe.jugador = jugador.transform;
            Debug.Log("BossBuilder: jefe conectado al jugador.");
        }
        else
        {
            Debug.LogWarning("BossBuilder: no encontré el BossController en la escena.");
        }

        CrearAudio();

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("BossBuilder: escena del jefe reconstruida.");
    }

    // -------------------------------------------------------------- jugador

    private static GameObject CrearJugador()
    {
        var go = new GameObject("Jugador");
        go.tag = "Player";
        go.transform.position = new Vector3(7f, -3f, 0f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.32f;

        Animator animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController =
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(RutaAnimator);

        var visual = new GameObject("Visual");
        visual.transform.SetParent(go.transform, false);
        // En cenital la cámara está más lejos: el personaje se agranda para que se lea
        visual.transform.localScale = Vector3.one * 1.9f;
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite(SpritePersonaje);
        sr.sortingOrder = 10;

        var tp = go.AddComponent<TopDownPlayer>();
        tp.sprite = sr;
        tp.anim = animator;
        tp.velocidad = 7f;
        tp.vidaMaxima = 3;

        return go;
    }

    // ------------------------------------------------------------------ HUD

    private static void CrearHUD(out CanvasGroup panelFin, out TextMeshProUGUI tituloFin,
        out TextMeshProUGUI detalleFin, out TextMeshProUGUI textoTiempo, out Image[] mascaras)
    {
        var canvasGO = new GameObject("CanvasJefe", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Sprite vidaSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CarpetaArte + "/vida.png");
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        // Máscaras de vida (arriba a la izquierda)
        RectTransform vida = NewUIRect("Vida", canvasGO.transform);
        vida.anchorMin = vida.anchorMax = new Vector2(0f, 1f);
        vida.pivot = new Vector2(0f, 1f);
        vida.anchoredPosition = new Vector2(40f, -32f);
        vida.sizeDelta = new Vector2(240f, 56f);

        mascaras = new Image[3];
        for (int i = 0; i < mascaras.Length; i++)
        {
            RectTransform icono = NewUIRect("Mascara" + i, vida);
            icono.anchorMin = icono.anchorMax = new Vector2(0f, 0.5f);
            icono.pivot = new Vector2(0f, 0.5f);
            icono.anchoredPosition = new Vector2(i * 60f, 0f);
            icono.sizeDelta = new Vector2(48f, 48f);

            Image imagen = icono.gameObject.AddComponent<Image>();
            imagen.sprite = vidaSprite;
            imagen.color = Verde;
            imagen.raycastTarget = false;
            mascaras[i] = imagen;
        }

        // Reloj (arriba al centro)
        RectTransform tiempo = NewUIRect("Tiempo", canvasGO.transform);
        tiempo.anchorMin = tiempo.anchorMax = new Vector2(0.5f, 1f);
        tiempo.pivot = new Vector2(0.5f, 1f);
        tiempo.anchoredPosition = new Vector2(0f, -30f);
        tiempo.sizeDelta = new Vector2(300f, 70f);
        textoTiempo = tiempo.gameObject.AddComponent<TextMeshProUGUI>();
        textoTiempo.font = font;
        textoTiempo.text = "45s";
        textoTiempo.fontSize = 54f;
        textoTiempo.fontStyle = FontStyles.Bold;
        textoTiempo.color = Magenta;
        textoTiempo.alignment = TextAlignmentOptions.Center;
        textoTiempo.raycastTarget = false;

        // Panel final
        RectTransform panel = NewUIRect("PanelFin", canvasGO.transform);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;

        Image fondo = panel.gameObject.AddComponent<Image>();
        fondo.color = new Color(0.02f, 0.01f, 0.05f, 0.8f);
        fondo.raycastTarget = false;

        panelFin = panel.gameObject.AddComponent<CanvasGroup>();
        panelFin.alpha = 0f;

        RectTransform tarjeta = NewUIRect("Tarjeta", panel);
        tarjeta.anchorMin = tarjeta.anchorMax = new Vector2(0.5f, 0.5f);
        tarjeta.sizeDelta = new Vector2(900f, 360f);
        Image marco = tarjeta.gameObject.AddComponent<Image>();
        Sprite botonSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MenuArt/btn_neon.png");
        if (botonSprite != null)
        {
            marco.sprite = botonSprite;
            marco.type = Image.Type.Sliced;
        }
        marco.color = new Color(0.05f, 0.35f, 0.28f, 1f);

        RectTransform tituloRect = NewUIRect("Titulo", tarjeta);
        tituloRect.anchorMin = tituloRect.anchorMax = new Vector2(0.5f, 0.5f);
        tituloRect.anchoredPosition = new Vector2(0f, 60f);
        tituloRect.sizeDelta = new Vector2(820f, 110f);
        tituloFin = tituloRect.gameObject.AddComponent<TextMeshProUGUI>();
        tituloFin.font = font;
        tituloFin.text = "¡JEFE DERROTADO!";
        tituloFin.fontSize = 58f;
        tituloFin.fontStyle = FontStyles.Bold;
        tituloFin.color = Verde;
        tituloFin.alignment = TextAlignmentOptions.Center;

        RectTransform detalleRect = NewUIRect("Detalle", tarjeta);
        detalleRect.anchorMin = detalleRect.anchorMax = new Vector2(0.5f, 0.5f);
        detalleRect.anchoredPosition = new Vector2(0f, -50f);
        detalleRect.sizeDelta = new Vector2(820f, 60f);
        detalleFin = detalleRect.gameObject.AddComponent<TextMeshProUGUI>();
        detalleFin.font = font;
        detalleFin.text = "";
        detalleFin.fontSize = 34f;
        detalleFin.color = new Color(0.85f, 0.97f, 1f);
        detalleFin.alignment = TextAlignmentOptions.Center;
    }

    private static RectTransform NewUIRect(string nombre, Transform padre)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return (RectTransform)go.transform;
    }

    // ---------------------------------------------------------------- audio

    private static void CrearAudio()
    {
        var go = new GameObject("Audio");
        var audio = go.AddComponent<AudioManager>();
        audio.dano = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Retro/hurt.wav");
        audio.muerte = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Retro/lose.wav");
        audio.meta = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Musical Effects/8_bit_level_complete.wav");
        audio.ambiente = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Environment/ambient_wind.wav");
        audio.volumenAmbiente = 0.2f;
    }

    private static Sprite LoadSprite(string ruta)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ruta))
            if (asset is Sprite sprite) return sprite;
        return null;
    }
}
