using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Reconstruye el nivel 1: pinta los tiles, pone bordes neón, pinchos, monedas,
/// checkpoints, la meta y el HUD. Menú: NeoFrenesi > Reconstruir nivel 1.
/// </summary>
public static class LevelBuilder
{
    private const int SectionWidth = 20;
    private const int Rows = 12;
    private const string ArtFolder = "Assets/LevelArt";
    private const string RutaNivel = "Assets/Scenes/Level 1.unity";

    private const string FillTilePath =
        "Assets/Sprites_Cyber/craftpix-net-111332-free-factory-pixel-art-32x32-tileset-for-cyberpunk/1 Tiles/IndustrialTile_26_0.asset";
    private const string TopTilePath =
        "Assets/Sprites_Cyber/craftpix-net-111332-free-factory-pixel-art-32x32-tileset-for-cyberpunk/1 Tiles/IndustrialTile_25_0.asset";
    private const string CoinPrefabPath = "Assets/Prefabs/NeoCoin.prefab";
    private const string SpikeSpritePath = "Assets/Trampa_Pincho1.png";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
    private const string ButtonSpritePath = "Assets/MenuArt/btn_neon.png";

    private static readonly Color Verde = new Color(0.30f, 1f, 0.72f);
    private static readonly Color Cian = new Color(0.36f, 0.88f, 1f);
    private static readonly Color Magenta = new Color(1f, 0.24f, 0.85f);

    // Cada sección mide 20 de ancho y 12 de alto. Fila 0 = arriba (y=11), fila 11 = suelo (y=0).
    // '#' bloque   '^' pincho   'o' moneda   'C' checkpoint   'G' meta   'P' inicio
    // Cada sección mide 20 de ancho y 12 de alto. Fila 0 = arriba (y=11), fila 11 = suelo (y=0).
    // '#' bloque   '^' pincho   'o' moneda   'C' checkpoint   'G' meta   'P' inicio
    // Diseño: piso liso para aprender, huecos de 3-4, escaleras de a 1 bloque,
    // pinchos siempre con piso debajo y monedas a no más de 3 bloques de una superficie.
    // Cada sección mide 20 de ancho y 12 de alto. Fila 0 = arriba (y=11), fila 11 = suelo (y=0).
    // '#' bloque   '^' pincho   'o' moneda   'C' checkpoint   'G' meta   'P' inicio
    // Diseño medido contra la física: salto de ~3,8 de alto, huecos de hasta 4,
    // escalones de a 1 y monedas siempre a 3 bloques o menos de una superficie.
    private static readonly string[][] Sections =
    {
        new[]
        {
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "         ooo        ",
            "    oo              ",
            " P                  ",
            "####################",
        },
        new[]
        {
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "     ooo            ",
            "   oo               ",
            "                    ",
            "####   #############",
        },
        new[]
        {
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "            ooo     ",
            "          ######### ",
            "        ###         ",
            "      ###           ",
            " C  ###             ",
            "####################",
        },
        new[]
        {
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "        oooo        ",
            "        #####       ",
            "   oo          oo   ",
            "   ^^          ^^   ",
            "#########    #######",
        },
        new[]
        {
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "     oo           oo",
            "                    ",
            "                    ",
            "####    ####    ####",
        },
        new[]
        {
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "            oooo    ",
            "            ####    ",
            "      oooo          ",
            "     ^^^^           ",
            "####################",
        },
        new[]
        {
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                ooo ",
            "                ####",
            "             ###    ",
            "          ###       ",
            "       ###          ",
            " C  ###             ",
            "####################",
        },
        new[]
        {
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "                    ",
            "####                ",
            "    ###             ",
            "       ###          ",
            "          ###       ",
            "             ooo  G ",
            "####################",
        },
    };

    /// El builder trabaja sobre la escena abierta. Si no es la del nivel, la abre
    /// (preguntando antes si hay cambios sin guardar), así el menú funciona
    /// desde cualquier escena y no explota buscando objetos que no existen.
    private static bool AsegurarEscenaDelNivel()
    {
        Scene activa = SceneManager.GetActiveScene();
        if (activa.path == RutaNivel) return true;

        if (activa.isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return false;

        EditorSceneManager.OpenScene(RutaNivel, OpenSceneMode.Single);
        Debug.Log("LevelBuilder: abrí " + RutaNivel + " para reconstruir el nivel.");
        return true;
    }

    [MenuItem("NeoFrenesi/Reconstruir nivel 1")]
    public static void Build()
    {
        if (!AsegurarEscenaDelNivel()) return;
        ConstruirDesde(Sections, "Level 2");
    }

    /// Construye el nivel sobre la ESCENA ABIERTA usando el mapa que se le pase.
    /// Lo usa también Level2Builder para armar el nivel 2 con el mismo código.
    public static void ConstruirDesde(string[][] secciones, string escenaSiguiente)
    {
        EnsureLevelArt();

        Sprite neonLine = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/neon_line.png");
        Sprite glowDown = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/glow_down.png");
        Sprite fogSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/fog.png");
        Sprite vignette = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/vignette.png");
        Sprite spikeSprite = LoadSprite(SpikeSpritePath);
        GameObject coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CoinPrefabPath);
        Sprite buttonFrame = AssetDatabase.LoadAssetAtPath<Sprite>(ButtonSpritePath);
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        TileBase fillTile = AssetDatabase.LoadAssetAtPath<TileBase>(FillTilePath);
        TileBase topTile = AssetDatabase.LoadAssetAtPath<TileBase>(TopTilePath);

        if (neonLine == null || spikeSprite == null || coinPrefab == null || font == null ||
            fillTile == null || topTile == null)
        {
            Debug.LogError("LevelBuilder: faltan assets para armar el nivel.");
            return;
        }

        char[,] map = ParseMap(secciones);
        if (map == null) return;
        int width = map.GetLength(0);

        GameObject previous = GameObject.Find("NivelGenerado");
        if (previous != null) Object.DestroyImmediate(previous);

        GameObject root = new GameObject("NivelGenerado");

        // ------------------------------------------------ tiles y bordes neón
        Tilemap[] tilemaps = Object.FindObjectsByType<Tilemap>();
        foreach (Tilemap map2 in tilemaps) map2.ClearAllTiles();

        AjustarEscalaYColliders();

        GameObject factory = GameObject.Find("Factory");
        if (factory == null || !factory.TryGetComponent(out Tilemap tilemap))
        {
            Debug.LogError("LevelBuilder: la escena abierta no tiene el tilemap 'Factory'. Abrí " + RutaNivel);
            return;
        }
        TilemapRenderer renderer = tilemap.GetComponent<TilemapRenderer>();
        if (renderer != null) renderer.sortingOrder = 0;
        // El tile art del pack es muy oscuro: se sube el brillo del tilemap
        tilemap.color = new Color(3.0f, 3.0f, 3.4f, 1f);

        int topCount = 0;

        for (int c = 0; c < width; c++)
        {
            for (int r = 0; r < Rows; r++)
            {
                if (map[c, r] != '#') continue;

                int y = Rows - 1 - r;
                bool isTop = r == 0 || map[c, r - 1] != '#';
                tilemap.SetTile(new Vector3Int(c, y, 0), isTop ? topTile : fillTile);
                if (isTop) topCount++;
            }

            // Relleno bajo el suelo para que el nivel tenga cuerpo visual
            if (map[c, Rows - 1] == '#')
            {
                tilemap.SetTile(new Vector3Int(c, -1, 0), fillTile);
                tilemap.SetTile(new Vector3Int(c, -2, 0), fillTile);
            }

            // Plataformas flotantes de 2 de espesor (antes eran de 1 y parecían de papel)
            for (int r = 0; r < Rows - 1; r++)
            {
                if (map[c, r] != '#' || map[c, r + 1] == '#') continue;
                int yPlataforma = Rows - 1 - r;
                tilemap.SetTile(new Vector3Int(c, yPlataforma - 1, 0), fillTile);
            }
        }

        // Bordes neón sobre cada superficie continua
        for (int r = 0; r < Rows; r++)
        {
            int c = 0;
            while (c < width)
            {
                if (map[c, r] != '#' || (r > 0 && map[c, r - 1] == '#'))
                {
                    c++;
                    continue;
                }

                int start = c;
                while (c < width && map[c, r] == '#' && (r == 0 || map[c, r - 1] != '#')) c++;
                int length = c - start;
                int y = Rows - 1 - r;

                GameObject edge = NewSprite("BordeNeon", root.transform, neonLine, Color.white,
                    new Vector3(start + length * 0.5f, y + 0.99f, 0f), 5);   // justo en la superficie: si no, el personaje parece flotar
                edge.transform.localScale = new Vector3(length, 0.28f, 1f);
                SpriteRenderer sr = edge.GetComponent<SpriteRenderer>();
                sr.color = y == 0 ? Verde : Cian;

                // Resplandor que ilumina el cuerpo de la plataforma (el tile art es muy oscuro)
                if (glowDown != null)
                {
                    Color color = y == 0 ? Verde : Cian;
                    GameObject glow = NewSprite("Brillo", root.transform, glowDown,
                        new Color(color.r, color.g, color.b, 0.20f),
                        new Vector3(start + length * 0.5f, y + 1f - 0.5f, 0f), 1);
                    glow.transform.localScale = new Vector3(length, 1f, 1f);
                }
            }
        }

        // Bordes verticales: marcan las paredes donde se puede hacer salto de pared
        for (int c = 0; c < width; c++)
        {
            for (int lado = -1; lado <= 1; lado += 2)
            {
                int r = 0;
                while (r < Rows)
                {
                    if (!EsParedExpuesta(map, width, c, r, lado))
                    {
                        r++;
                        continue;
                    }

                    int inicio = r;
                    while (r < Rows && EsParedExpuesta(map, width, c, r, lado)) r++;
                    int largo = r - inicio;
                    if (largo < 2) continue;

                    float centroY = Rows - inicio - largo * 0.5f;
                    float x = c + (lado < 0 ? 0f : 1f);

                    GameObject pared = NewSprite("BordePared", root.transform, neonLine,
                        new Color(Cian.r, Cian.g, Cian.b, 0.55f), new Vector3(x, centroY, 0f), 4);
                    pared.transform.localScale = new Vector3(0.28f, largo, 1f);
                }
            }
        }

        // ------------------------------------------------ objetos del nivel
        GameObject player = GameObject.Find("Player");
        int coinCount = 0;
        int spikeCount = 0;

        for (int c = 0; c < width; c++)
        {
            for (int r = 0; r < Rows; r++)
            {
                char cell = map[c, r];
                if (cell == '#' || cell == ' ') continue;

                int y = Rows - 1 - r;
                Vector3 center = new Vector3(c + 0.5f, y + 0.5f, 0f);

                switch (cell)
                {
                    case 'P':
                        if (player != null)
                        {
                            player.transform.position = new Vector3(c + 0.5f, y + 0.9f, 0f);
                            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                            if (rb != null) rb.linearVelocity = Vector2.zero;
                        }
                        break;

                    case 'o':
                        if (coinPrefab != null)
                        {
                            GameObject coin = (GameObject)PrefabUtility.InstantiatePrefab(coinPrefab, root.transform);
                            coin.transform.position = center;
                            coin.transform.localScale = Vector3.one * 0.12f;
                            coinCount++;
                        }
                        break;

                    case '^':
                        CrearPincho(root.transform, spikeSprite, new Vector3(c + 0.5f, y + 0.5f, 0f));
                        spikeCount++;
                        break;

                    case 'C':
                        CrearCheckpoint(root.transform, new Vector3(c + 0.5f, y, 0f), neonLine);
                        break;

                    case 'G':
                        CrearMeta(root.transform, new Vector3(c + 0.5f, y, 0f), neonLine, escenaSiguiente);
                        break;
                }
            }
        }

        // ------------------------------------------------ ambiente
        ReconstruirColliders();
        AjustarCamara(fogSprite, vignette);
        OscurecerFondo(width);
        AjustarZonaMuerte(width);
        AjustarJugador();
        CrearHUD(font, buttonFrame, escenaSiguiente);
        CrearAudio();
        CrearDecorado(map, width);

        // Apagar los objetos viejos del nivel original
        foreach (string nombre in new[] { "Trampa_Pincho", "Trampa_Pincho (2)", "NeoCoin", "NeoCoin (1)" })
        {
            GameObject viejo = GameObject.Find(nombre);
            if (viejo != null) viejo.SetActive(false);
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log($"Nivel reconstruido: {width} celdas de ancho, {topCount} tiles de superficie, " +
                  $"{coinCount} monedas, {spikeCount} pinchos.");
    }

    // --------------------------------------------------------------- mapa

    /// Verdadero si la celda es sólida y tiene aire del lado indicado.
    private static bool EsParedExpuesta(char[,] map, int width, int c, int r, int lado)
    {
        if (map[c, r] != '#') return false;

        int vecino = c + lado;
        if (vecino < 0 || vecino >= width) return true;
        return map[vecino, r] != '#';
    }

    private static char[,] ParseMap(string[][] secciones)
    {
        int width = secciones.Length * SectionWidth;
        var map = new char[width, Rows];

        for (int s = 0; s < secciones.Length; s++)
        {
            string[] section = secciones[s];
            if (section.Length != Rows)
            {
                Debug.LogError($"LevelBuilder: la sección {s + 1} tiene {section.Length} filas y deberían ser {Rows}.");
                return null;
            }

            for (int r = 0; r < Rows; r++)
            {
                string line = section[r];
                if (line.Length > SectionWidth)
                {
                    Debug.LogError($"LevelBuilder: la fila {r + 1} de la sección {s + 1} es más larga que {SectionWidth}.");
                    return null;
                }

                for (int c = 0; c < SectionWidth; c++)
                {
                    char cell = c < line.Length ? line[c] : ' ';
                    map[s * SectionWidth + c, r] = cell;
                }
            }
        }

        return map;
    }

    // ------------------------------------------------------------ objetos

    private static void CrearPincho(Transform parent, Sprite sprite, Vector3 position)
    {
        var go = new GameObject("Pincho");
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.tag = "Hazard";

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 2;
        sr.color = new Color(1f, 0.38f, 0.45f, 1f);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(0.7f, 0.55f);
        box.offset = new Vector2(0f, -0.15f);
    }

    private static void CrearCheckpoint(Transform parent, Vector3 basePosition, Sprite neonLine)
    {
        var go = new GameObject("Checkpoint");
        go.transform.SetParent(parent, false);
        go.transform.position = basePosition;

        GameObject haz = NewSprite("Haz", go.transform, neonLine, Cian,
            new Vector3(0f, 1.1f, 0f), 3);
        haz.transform.localScale = new Vector3(0.14f, 2.2f, 1f);

        GameObject nucleo = NewSprite("Nucleo", go.transform, neonLine, Cian,
            new Vector3(0f, 2.3f, 0f), 4);
        nucleo.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
        nucleo.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(1.1f, 2.6f);
        box.offset = new Vector2(0f, 1.3f);

        Checkpoint checkpoint = go.AddComponent<Checkpoint>();
        checkpoint.haz = haz.GetComponent<SpriteRenderer>();
        checkpoint.nucleo = nucleo.GetComponent<SpriteRenderer>();
    }

    private static void CrearMeta(Transform parent, Vector3 basePosition, Sprite neonLine,
        string escenaSiguiente)
    {
        var go = new GameObject("Meta");
        go.transform.SetParent(parent, false);
        go.transform.position = basePosition;

        // Marco del portal
        GameObject marcoIzq = NewSprite("MarcoIzq", go.transform, neonLine, Magenta, new Vector3(-1.2f, 1.6f, 0f), 3);
        marcoIzq.transform.localScale = new Vector3(0.16f, 3.2f, 1f);
        GameObject marcoDer = NewSprite("MarcoDer", go.transform, neonLine, Magenta, new Vector3(1.2f, 1.6f, 0f), 3);
        marcoDer.transform.localScale = new Vector3(0.16f, 3.2f, 1f);
        GameObject marcoSup = NewSprite("MarcoSup", go.transform, neonLine, Magenta, new Vector3(0f, 3.2f, 0f), 3);
        marcoSup.transform.localScale = new Vector3(2.55f, 0.16f, 1f);

        // Interior brillante
        GameObject interior = NewSprite("Interior", go.transform, neonLine, new Color(0.5f, 0.9f, 1f, 0.35f),
            new Vector3(0f, 1.6f, 0f), 2);
        interior.transform.localScale = new Vector3(2.3f, 3.1f, 1f);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(2.2f, 3f);
        box.offset = new Vector2(0f, 1.5f);

        LevelGoal meta = go.AddComponent<LevelGoal>();
        meta.escenaMenu = "MainMenu";
        meta.escenaSiguiente = escenaSiguiente;
    }

    private static GameObject NewSprite(string name, Transform parent, Sprite sprite, Color color,
        Vector3 localPosition, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return go;
    }

    // ------------------------------------------------------------- ambiente

    private static void AjustarCamara(Sprite fog, Sprite vignette)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        cam.backgroundColor = new Color(0.03f, 0.02f, 0.08f, 1f);
        cam.orthographicSize = 4.2f;

        // Encuadre un poco más pegado al jugador
        if (cam.TryGetComponent(out CameraTracker tracker))
        {
            var so = new SerializedObject(tracker);
            SerializedProperty offset = so.FindProperty("offset");
            if (offset != null) offset.vector3Value = new Vector3(0f, 1.2f, -10f);
            SerializedProperty avanzada = so.FindProperty("camaraAvanzada");
            if (avanzada != null) avanzada.boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        Transform existing = cam.transform.Find("AmbienteNivel");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        var ambiente = new GameObject("AmbienteNivel");
        ambiente.transform.SetParent(cam.transform, false);
        ambiente.transform.localPosition = new Vector3(0f, 0f, 10f);

        if (fog != null)
        {
            GameObject fogGO = NewSprite("Fog", ambiente.transform, fog, new Color(1f, 1f, 1f, 0.9f),
                new Vector3(0f, 0f, 0f), -5);
            fogGO.transform.localScale = new Vector3(80f, 3f, 1f);
        }

        if (vignette != null)
        {
            GameObject vigGO = NewSprite("Vignette", ambiente.transform, vignette, new Color(1f, 1f, 1f, 1f),
                new Vector3(0f, 0f, 0.1f), -4);
            vigGO.transform.localScale = new Vector3(2.6f, 1.5f, 1f);
        }
    }

    /// Arma el fondo del nivel: una sola imagen, la misma del menú principal
    /// (composición completa de estrellas + ciudad + agua), repetida a lo ancho
    /// y espejada para que la unión no tenga costura.
    /// Al ser una sola capa no hay saltos de color ni de escala entre capas,
    /// que era lo que se veía raro con el set anterior.
    private static void OscurecerFondo(int anchoNivel)
    {
        GameObject parallax = GameObject.Find("Parallax");
        if (parallax == null)
        {
            Debug.LogWarning("LevelBuilder: no encontré el objeto Parallax en la escena abierta.");
            return;
        }

        for (int i = parallax.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(parallax.transform.GetChild(i).gameObject);

        parallax.transform.position = Vector3.zero;

        foreach (CapaFondo capa in CapasFondo)
            CrearCapaParallax(parallax.transform, capa, capa.archivo, anchoNivel);

        // "Fondo" es un objeto viejo sin sprite: no aporta nada y ensucia la escena
        GameObject fondo = GameObject.Find("Fondo");
        if (fondo != null) fondo.SetActive(false);
    }

    /// Una capa del fondo.
    private struct CapaFondo
    {
        public string nombre;
        public string archivo;
        public float altoMundo;   // alto de cada copia, en unidades de mundo
        public float yInferior;
        public int orden;
        public float factor;
        public Color tinte;
    }

    private const string FondoMenu =
        "Assets/Sprites_Cyber/background_city_skyline/Background_City_Skyline/Exemples/" +
        "Background_City_Skyline_(Visualisation03).png";

    // Una sola imagen, la misma del menú: es una composición completa
    // (estrellas + ciudad + agua), así que no hay costuras entre capas.
    // Se repite a lo ancho del nivel, espejada, y casi no se mueve.
    private static readonly CapaFondo[] CapasFondo =
    {
        new CapaFondo
        {
            nombre = "Cielo",
            archivo = FondoMenu,
            altoMundo = 20f,
            yInferior = -4f,
            orden = -60,
            factor = 0.96f,
            tinte = new Color(0.92f, 0.92f, 1f, 1f)
        },
    };

    /// Repite la capa a lo ancho del nivel alternando copias espejadas
    /// (el espejo hace que la unión no tenga costura).
    private static void CrearCapaParallax(Transform padre, CapaFondo capa, string ruta, int anchoNivel)
    {
        Sprite sprite = LoadSprite(ruta);
        if (sprite == null)
        {
            Debug.LogWarning("LevelBuilder: falta el fondo " + ruta);
            return;
        }

        // La escala sale del alto deseado: así la imagen siempre cubre la cámara
        float escala = capa.altoMundo / Mathf.Max(0.01f, sprite.bounds.size.y);
        float anchoCopia = sprite.bounds.size.x * escala;
        float altoCopia = sprite.bounds.size.y * escala;
        int copias = Mathf.CeilToInt((anchoNivel + 70f) / Mathf.Max(1f, anchoCopia)) + 1;

        var contenedor = new GameObject("Capa_" + capa.nombre);
        contenedor.transform.SetParent(padre, false);

        // Se apoya por el borde inferior, así todas las capas comparten piso
        contenedor.transform.localPosition = new Vector3(-30f, capa.yInferior + altoCopia * 0.5f, 0f);

        for (int i = 0; i < copias; i++)
        {
            var copia = new GameObject(capa.nombre + "_" + i);
            copia.transform.SetParent(contenedor.transform, false);
            copia.transform.localPosition = new Vector3(anchoCopia * 0.5f + i * anchoCopia, 0f, 0f);
            copia.transform.localScale = new Vector3(i % 2 == 0 ? escala : -escala, escala, 1f);

            var sr = copia.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = capa.tinte;
            sr.sortingOrder = capa.orden;
        }

        ParallaxDrift drift = contenedor.AddComponent<ParallaxDrift>();
        drift.cameraTransform = Camera.main != null ? Camera.main.transform : null;
        drift.factor = capa.factor;
    }

    /// Rehace SOLO el fondo de la escena abierta (no toca tiles, monedas ni el jugador).
    [MenuItem("NeoFrenesi/Rehacer fondo del nivel 1")]
    public static void RehacerFondo()
    {
        if (!AsegurarEscenaDelNivel()) return;

        int ancho = Sections.Length * SectionWidth;
        OscurecerFondo(ancho);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        Debug.Log("LevelBuilder: fondo rehecho para un nivel de " + ancho + " celdas de ancho.");
    }

    /// Los tilemaps venían escalados a 0.5 (un tile = medio mundo), por eso los
    /// colliders no coincidían con los objetos. Se normaliza a 1 celda = 1 unidad.
    private static void AjustarEscalaYColliders()
    {
        GameObject grid = GameObject.Find("Grid");
        if (grid != null) grid.transform.localScale = Vector3.one;

        foreach (string nombre in new[] { "Factory", "Industry" })
        {
            GameObject go = GameObject.Find(nombre);
            if (go == null) continue;

            go.transform.localScale = Vector3.one;

            // El CompositeCollider estaba vacío y sin usar: se deja solo el del tilemap
            if (go.TryGetComponent(out CompositeCollider2D composite))
                Object.DestroyImmediate(composite);
            if (go.TryGetComponent(out Rigidbody2D rb))
                Object.DestroyImmediate(rb);
            if (!go.TryGetComponent(out TilemapCollider2D _))
                go.AddComponent<TilemapCollider2D>();
        }
    }

    /// El TilemapCollider2D no recalcula sus formas cuando se pintan tiles por
    /// código: se recrea para que la colisión coincida con el dibujo.
    private static void ReconstruirColliders()
    {
        foreach (string nombre in new[] { "Factory", "Industry" })
        {
            GameObject go = GameObject.Find(nombre);
            if (go == null) continue;

            TilemapCollider2D viejo = go.GetComponent<TilemapCollider2D>();
            if (viejo != null) Object.DestroyImmediate(viejo);

            go.AddComponent<TilemapCollider2D>();
        }

        Physics2D.SyncTransforms();
    }

    private static void AjustarZonaMuerte(int width)
    {
        GameObject deathZone = GameObject.Find("DeathZone");
        if (deathZone == null) return;

        deathZone.transform.position = new Vector3(width * 0.5f, -6f, 0f);
        if (deathZone.TryGetComponent(out BoxCollider2D box))
            box.size = new Vector2(width + 40f, 2f);
    }

    private static void AjustarJugador()
    {
        GameObject player = GameObject.Find("Player");
        if (player == null) return;

        // La capa Ground es la misma que la de los tiles: el chequeo de suelo
        // detectaba al propio jugador y permitía saltar en el aire.
        player.layer = 0;

        // El jugador por delante de props, monedas y bordes neón
        if (player.TryGetComponent(out SpriteRenderer playerSprite))
            playerSprite.sortingOrder = 10;

        if (player.TryGetComponent(out PlayerController controller))
        {
            var so = new SerializedObject(controller);
            so.FindProperty("walkSpeed").floatValue = 6.5f;
            so.FindProperty("sprintSpeed").floatValue = 11f;
            so.FindProperty("jumpForce").floatValue = 15f;
            so.FindProperty("checkRadius").floatValue = 0.18f;
            so.FindProperty("feelAvanzado").boolValue = true;
            so.FindProperty("knockbackForce").vector2Value = new Vector2(4f, 5f);
            so.FindProperty("knockbackDuration").floatValue = 0.15f;
            so.FindProperty("invulnerabilidad").floatValue = 0.7f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // El GroundCheck estaba dentro del cuerpo: al dejar de detectarse a sí mismo
        // el jugador nunca tocaba el suelo (no saltaba ni animaba). Se baja al borde
        // inferior de la cápsula.
        Transform groundCheck = player.transform.Find("GroundCheck");
        if (groundCheck != null)
            groundCheck.localPosition = new Vector3(0f, -0.46f, 0f);
    }

    // ------------------------------------------------------------------ HUD

    private static void CrearHUD(TMP_FontAsset font, Sprite buttonFrame, string escenaSiguiente)
    {
        GameObject canvasGO = GameObject.Find("Canvas");
        if (canvasGO == null) return;

        Transform viejo = canvasGO.transform.Find("Monedas");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
        Transform viejoPanel = canvasGO.transform.Find("PanelFinal");
        if (viejoPanel != null) Object.DestroyImmediate(viejoPanel.gameObject);

        // Contador de monedas arriba a la derecha
        RectTransform contador = NewUIRect("Monedas", canvasGO.transform);
        contador.anchorMin = contador.anchorMax = new Vector2(1f, 1f);
        contador.pivot = new Vector2(1f, 1f);
        contador.anchoredPosition = new Vector2(-40f, -32f);
        contador.sizeDelta = new Vector2(240f, 56f);

        // Ícono de NeoCoin a la derecha del número
        Sprite coinSprite = LoadSprite("Assets/NeoCoin.png");
        if (coinSprite != null)
        {
            RectTransform icono = NewUIRect("Icono", contador);
            icono.anchorMin = icono.anchorMax = new Vector2(1f, 0.5f);
            icono.pivot = new Vector2(1f, 0.5f);
            icono.anchoredPosition = new Vector2(-4f, 0f);
            icono.sizeDelta = new Vector2(52f, 52f);
            Image iconoImagen = icono.gameObject.AddComponent<Image>();
            iconoImagen.sprite = coinSprite;
            iconoImagen.preserveAspect = true;
            iconoImagen.raycastTarget = false;
        }

        RectTransform textoRect = NewUIRect("Texto", contador);
        textoRect.anchorMin = Vector2.zero;
        textoRect.anchorMax = Vector2.one;
        textoRect.offsetMin = Vector2.zero;
        textoRect.offsetMax = new Vector2(-62f, 0f);

        TextMeshProUGUI texto = textoRect.gameObject.AddComponent<TextMeshProUGUI>();
        texto.font = font;
        texto.text = "0";
        texto.fontSize = 42f;
        texto.fontStyle = FontStyles.Bold;
        texto.color = Verde;
        texto.alignment = TextAlignmentOptions.Right;
        texto.raycastTarget = false;

        CoinHUD hud = contador.gameObject.AddComponent<CoinHUD>();
        hud.texto = texto;
        hud.prefijo = "";

        // Vida como máscaras (estilo Hollow Knight) en vez de texto
        Sprite vidaSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/vida.png");
        if (vidaSprite != null)
        {
            RectTransform vida = NewUIRect("Vida", canvasGO.transform);
            vida.anchorMin = vida.anchorMax = new Vector2(0f, 1f);
            vida.pivot = new Vector2(0f, 1f);
            vida.anchoredPosition = new Vector2(40f, -32f);
            vida.sizeDelta = new Vector2(240f, 56f);

            var mascaras = new Image[3];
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

            VidaUI vidaUI = BuscarEnEscena<VidaUI>();
            if (vidaUI != null)
            {
                vidaUI.mascaras = mascaras;
                vidaUI.colorLlena = Verde;
                vidaUI.colorVacia = new Color(1f, 1f, 1f, 0.12f);

                var soVida = new SerializedObject(vidaUI);
                SerializedProperty propTexto = soVida.FindProperty("textoVida");
                if (propTexto != null) propTexto.objectReferenceValue = null;
                soVida.ApplyModifiedPropertiesWithoutUndo();
            }

            Transform textoViejo = canvasGO.transform.Find("TextoVida");
            if (textoViejo != null) textoViejo.gameObject.SetActive(false);
        }

        // Panel de nivel completado
        RectTransform panel = NewUIRect("PanelFinal", canvasGO.transform);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;

        Image fondo = panel.gameObject.AddComponent<Image>();
        fondo.color = new Color(0.02f, 0.01f, 0.05f, 0.78f);
        fondo.raycastTarget = false;

        CanvasGroup grupoPanel = panel.gameObject.AddComponent<CanvasGroup>();
        grupoPanel.alpha = 0f;
        grupoPanel.blocksRaycasts = false;

        RectTransform tarjeta = NewUIRect("Tarjeta", panel);
        tarjeta.anchorMin = tarjeta.anchorMax = new Vector2(0.5f, 0.5f);
        tarjeta.sizeDelta = new Vector2(900f, 400f);

        Image marco = tarjeta.gameObject.AddComponent<Image>();
        if (buttonFrame != null)
        {
            marco.sprite = buttonFrame;
            marco.type = Image.Type.Sliced;
        }
        marco.color = new Color(0.05f, 0.35f, 0.28f, 1f);

        RectTransform tituloRect = NewUIRect("Titulo", tarjeta);
        tituloRect.anchorMin = tituloRect.anchorMax = new Vector2(0.5f, 0.5f);
        tituloRect.anchoredPosition = new Vector2(0f, 60f);
        tituloRect.sizeDelta = new Vector2(820f, 110f);
        TextMeshProUGUI titulo = tituloRect.gameObject.AddComponent<TextMeshProUGUI>();
        titulo.font = font;
        titulo.text = "¡NIVEL COMPLETADO!";
        titulo.fontSize = 62f;
        titulo.fontStyle = FontStyles.Bold;
        titulo.color = Verde;
        titulo.alignment = TextAlignmentOptions.Center;

        RectTransform detalleRect = NewUIRect("Detalle", tarjeta);
        detalleRect.anchorMin = detalleRect.anchorMax = new Vector2(0.5f, 0.5f);
        detalleRect.anchoredPosition = new Vector2(0f, -40f);
        detalleRect.sizeDelta = new Vector2(820f, 60f);
        TextMeshProUGUI detalle = detalleRect.gameObject.AddComponent<TextMeshProUGUI>();
        detalle.font = font;
        detalle.text = "NeoCreds: 0";
        detalle.fontSize = 40f;
        detalle.color = new Color(0.85f, 0.97f, 1f);
        detalle.alignment = TextAlignmentOptions.Center;

        RectTransform pistaRect = NewUIRect("Pista", tarjeta);
        pistaRect.anchorMin = pistaRect.anchorMax = new Vector2(0.5f, 0.5f);
        pistaRect.anchoredPosition = new Vector2(0f, -125f);
        pistaRect.sizeDelta = new Vector2(820f, 50f);
        TextMeshProUGUI pista = pistaRect.gameObject.AddComponent<TextMeshProUGUI>();
        pista.font = font;
        pista.text = escenaSiguiente == "boss"
            ? "Entrando a la pelea del jefe..."
            : "Entrando al Nivel 2...";
        pista.fontSize = 26f;
        pista.color = new Color(1f, 1f, 1f, 0.5f);
        pista.alignment = TextAlignmentOptions.Center;

        LevelGoal meta = null;
        foreach (LevelGoal candidato in Resources.FindObjectsOfTypeAll<LevelGoal>())
        {
            if (candidato == null || !candidato.gameObject.scene.IsValid()) continue;
            meta = candidato;
            break;
        }

        if (meta != null)
        {
            meta.panel = grupoPanel;
            meta.titulo = titulo;
            meta.detalle = detalle;
            // La escena siguiente ya la define CrearMeta con el mapa actual
        }
    }

    /// Crea el objeto de audio del nivel con los sonidos del pack ya asignados.
    private static void CrearAudio()
    {
        GameObject viejo = GameObject.Find("Audio");
        if (viejo != null) Object.DestroyImmediate(viejo);

        var go = new GameObject("Audio");
        var audio = go.AddComponent<AudioManager>();

        audio.salto = Clip("Assets/Audio/Retro/jump.wav");
        audio.aterrizaje = Clip("Assets/Audio/Materials/metal_blunt_tap.wav");
        audio.dano = Clip("Assets/Audio/Retro/hurt.wav");
        audio.muerte = Clip("Assets/Audio/Retro/lose.wav");
        audio.moneda = Clip("Assets/Audio/Retro/coin.wav");
        audio.checkpoint = Clip("Assets/Audio/UI/sci_fi_confirm.wav");
        audio.meta = Clip("Assets/Audio/Musical Effects/8_bit_level_complete.wav");
        audio.planeo = Clip("Assets/Audio/Other/whoosh_1.wav");
        audio.deslizamiento = Clip("Assets/Resources/Sonidos/Deslizamiento.wav");
        audio.ambiente = Clip("Assets/Audio/Environment/ambient_wind.wav");
        audio.pasos = new[]
        {
            Clip("Assets/Audio/Footsteps/digital_footstep_concrete_1.wav"),
            Clip("Assets/Audio/Footsteps/digital_footstep_concrete_2.wav"),
            Clip("Assets/Audio/Footsteps/digital_footstep_concrete_3.wav"),
            Clip("Assets/Audio/Footsteps/digital_footstep_concrete_4.wav"),
        };
    }

    private static AudioClip Clip(string path)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) Debug.LogWarning("LevelBuilder: falta el audio " + path);
        return clip;
    }

    /// Props en el suelo y pantallas de neón en el fondo: rompen la uniformidad
    /// del pasillo sin afectar la jugabilidad.
    private static void CrearDecorado(char[,] map, int width)
    {
        const string props = "Assets/Sprites_Cyber/craftpix-net-314143-free-industrial-zone-tileset-pixel-art/3 Objects/";
        const string pantallas = "Assets/Sprites_Cyber/craftpix-net-314143-free-industrial-zone-tileset-pixel-art/4 Animated objects/";

        string[] nombres =
        {
            "Barrel1", "Barrel2", "Box1", "Box3", "Fence1", "Locker1",
            "Fire-extinguisher1", "Bucket", "Bench", "Box5", "Barrel3", "Mop",
        };

        var random = new System.Random(4821);

        // Props apoyados en el suelo
        int c = 4;
        while (c < width - 4)
        {
            c += random.Next(7, 14);
            if (c >= width - 4) break;

            bool sueloFirme = map[c, Rows - 1] == '#';
            bool libre = map[c, Rows - 2] != '^' && map[c, Rows - 2] != 'C';
            if (!sueloFirme || !libre) continue;

            Sprite sprite = LoadSprite(props + nombres[random.Next(nombres.Length)] + ".png");
            if (sprite == null) continue;

            float alto = Mathf.Lerp(0.8f, 1.5f, (float)random.NextDouble());
            float escala = alto / Mathf.Max(0.01f, sprite.bounds.size.y);

            var go = new GameObject("Decorado");
            go.transform.SetParent(null, false);
            go.transform.position = new Vector3(c + 0.5f, 1f + alto * 0.5f, 0f);
            go.transform.localScale = Vector3.one * escala;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 2;
            sr.color = new Color(0.85f, 0.85f, 0.95f, 1f);
            go.transform.SetParent(GameObject.Find("NivelGenerado").transform, true);
        }

        // Pantallas de neón colgadas en el fondo
        int p = 14;
        while (p < width - 6)
        {
            p += random.Next(22, 34);
            if (p >= width - 6) break;

            Sprite sprite = LoadSprite(pantallas + (random.Next(2) == 0 ? "Screen1.png" : "Screen2.png"));
            if (sprite == null) continue;

            float alto = Mathf.Lerp(2.2f, 3.4f, (float)random.NextDouble());
            float escala = alto / Mathf.Max(0.01f, sprite.bounds.size.y);

            var go = new GameObject("Pantalla");
            go.transform.SetParent(GameObject.Find("NivelGenerado").transform, false);
            go.transform.position = new Vector3(p + 0.5f, Mathf.Lerp(5f, 8.5f, (float)random.NextDouble()), 0f);
            go.transform.localScale = Vector3.one * escala;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = -1;
            sr.color = new Color(0.55f, 0.5f, 0.75f, 0.8f);
        }

        CrearAmbiente();
    }

    /// Conecta el ambiente animado (polvo, parpadeo de pantallas, pulso del neón).
    private static void CrearAmbiente()
    {
        GameObject raiz = GameObject.Find("NivelGenerado");
        if (raiz == null) return;

        var ambiente = raiz.GetComponent<NivelAmbiente>();
        if (ambiente == null) ambiente = raiz.AddComponent<NivelAmbiente>();

        ambiente.polvo = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MenuArt/dot.png");

        var pantallas = new List<SpriteRenderer>();
        var bordes = new List<SpriteRenderer>();

        foreach (SpriteRenderer sr in raiz.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.gameObject.name.StartsWith("Pantalla")) pantallas.Add(sr);
            else if (sr.gameObject.name.StartsWith("Borde")) bordes.Add(sr);
        }

        ambiente.pantallas = pantallas.ToArray();
        ambiente.bordes = bordes.ToArray();
    }

    private static RectTransform NewUIRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // ----------------------------------------------------------------- arte

    private static void EnsureLevelArt()
    {
        EnsureFolder(ArtFolder);
        WritePng(ArtFolder + "/neon_line.png", MakeNeonLine(), FilterMode.Bilinear);
        WritePng(ArtFolder + "/glow_down.png", MakeGlowDown(), FilterMode.Bilinear);
        WritePng(ArtFolder + "/vida.png", MakeVidaIcon(), FilterMode.Bilinear);
        WritePng(ArtFolder + "/fog.png", MakeFog(), FilterMode.Bilinear);
        WritePng(ArtFolder + "/vignette.png", MakeVignette(), FilterMode.Bilinear);
        AssetDatabase.SaveAssets();
    }

    private static Texture2D MakeNeonLine()
    {
        const int size = 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            float v = Mathf.Abs((y + 0.5f) / size - 0.5f) * 2f;   // 0 centro, 1 borde
            float alpha = Mathf.Pow(1f - Mathf.Clamp01(v), 2.4f);
            var color = new Color(1f, 1f, 1f, alpha);
            for (int x = 0; x < size; x++) pixels[y * size + x] = color;
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    /// Degradado vertical: opaco arriba, transparente abajo. Sirve para que el
    /// neón "ilumine" el cuerpo de la plataforma.
    private static Texture2D MakeGlowDown()
    {
        const int size = 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            float t = (y + 0.5f) / size;                 // 1 arriba, 0 abajo
            float alpha = Mathf.Pow(t, 1.8f);
            var color = new Color(1f, 1f, 1f, alpha);
            for (int x = 0; x < size; x++) pixels[y * size + x] = color;
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    /// Ícono de vida: rombo con borde (se tiñe desde el código).
    private static Texture2D MakeVidaIcon()
    {
        const int size = 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs((x + 0.5f) / size * 2f - 1f);
                float py = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                float d = px + py;                      // distancia tipo rombo
                Color color;
                if (d > 0.92f) color = new Color(1f, 1f, 1f, 0f);
                else if (d > 0.62f) color = new Color(1f, 1f, 1f, 1f);      // borde
                else color = new Color(1f, 1f, 1f, 0.55f);                  // relleno
                pixels[y * size + x] = color;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    private static Texture2D MakeFog()
    {
        const int width = 8;
        const int height = 128;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        var pixels = new Color32[width * height];
        Color frio = new Color(0.05f, 0.08f, 0.18f);

        for (int y = 0; y < height; y++)
        {
            float t = y / (float)(height - 1);
            float alpha = Mathf.Lerp(0.45f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.85f)));
            var color = new Color(frio.r, frio.g, frio.b, alpha);
            for (int x = 0; x < width; x++) pixels[y * width + x] = color;
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    private static Texture2D MakeVignette()
    {
        const int size = 256;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.41421f;
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - 0.45f) / 0.55f)) * 0.45f;
                pixels[y * size + x] = new Color(0.01f, 0f, 0.03f, alpha);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    private static void WritePng(string assetPath, Texture2D texture, FilterMode filter)
    {
        string absolute = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
        Directory.CreateDirectory(Path.GetDirectoryName(absolute));
        File.WriteAllBytes(absolute, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        if (AssetImporter.GetAtPath(assetPath) is not TextureImporter importer) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 32f;
        importer.filterMode = filter;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    private static Sprite LoadSprite(string path)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            if (asset is Sprite sprite) return sprite;
        return null;
    }

    private static T BuscarEnEscena<T>() where T : Component
    {
        foreach (T candidato in Resources.FindObjectsOfTypeAll<T>())
        {
            if (candidato == null) continue;
            GameObject go = candidato.gameObject;
            if (!go.scene.IsValid() || !go.scene.isLoaded) continue;
            return candidato;
        }

        return null;
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
        string name = Path.GetFileName(folder);
        if (!string.IsNullOrEmpty(parent)) AssetDatabase.CreateFolder(parent, name);
    }

    [MenuItem("NeoFrenesi/Vista previa del nivel")]
    public static void Preview()
    {
        LevelPreview.Render(new Vector3(14f, 3f, 0f), 4.2f, "nivel_1.png");
        LevelPreview.Render(new Vector3(70f, 4.5f, 0f), 4.2f, "nivel_2.png");
        LevelPreview.Render(new Vector3(90f, 6f, 0f), 4.2f, "nivel_3.png");
        LevelPreview.Render(new Vector3(110f, 3f, 0f), 4.2f, "nivel_4.png");
        LevelPreview.Render(new Vector3(130f, 3f, 0f), 4.2f, "nivel_5.png");
    }
}
// Herramienta de edición del nivel 1.
