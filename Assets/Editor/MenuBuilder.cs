using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Genera el arte del menú (marco de botón, degradado, punto) y reconstruye
/// la jerarquía del Canvas de MainMenu con los botones ya conectados.
/// Menú: NeoFrenesi > Reconstruir menú principal
/// </summary>
public static class MenuBuilder
{
    private const string ArtFolder = "Assets/MenuArt";
    private const string SkyPath =
        "Assets/Sprites_Cyber/background_city_skyline/Background_City_Skyline/Exemples/Background_City_Skyline_(Visualisation03).png";
    private const string CoinPath = "Assets/NeoCoin.png";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    public static readonly Color Accent = new Color(0.31f, 1f, 0.72f);
    public static readonly Color AccentAlt = new Color(1f, 0.24f, 0.85f);
    public static readonly Color TextMain = new Color(0.90f, 0.99f, 1f);
    public static readonly Color TextSoft = new Color(0.62f, 0.86f, 0.88f);

    [MenuItem("NeoFrenesi/Reconstruir menú principal")]
    public static void Build()
    {
        EnsureArtAssets();

        Sprite sky = LoadSprite(SkyPath);
        Sprite coin = LoadSprite(CoinPath);
        Sprite button = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/btn_neon.png");
        Sprite gradient = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/grad_bottom.png");
        Sprite dot = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/dot.png");
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        Material glow = EnsureGlowMaterial(font);

        if (sky == null || coin == null || button == null || gradient == null || dot == null || font == null)
        {
            Debug.LogError("MenuBuilder: faltan assets para armar el menú.");
            return;
        }

        GameObject canvasGO = GameObject.Find("Canvas");
        if (canvasGO == null)
        {
            Debug.LogError("MenuBuilder: no encontré el Canvas en la escena abierta.");
            return;
        }

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        if (scaler != null) scaler.matchWidthOrHeight = 0.5f;

        Transform previous = canvasGO.transform.Find("MenuRoot");
        if (previous != null) Object.DestroyImmediate(previous.gameObject);

        RectTransform root = NewRect("MenuRoot", canvasGO.transform);
        Stretch(root);
        CanvasGroup rootGroup = root.gameObject.AddComponent<CanvasGroup>();

        // ---------- Fondo ----------
        RectTransform background = NewRect("Background", root);
        Stretch(background);
        Image bgImage = background.gameObject.AddComponent<Image>();
        bgImage.sprite = sky;
        bgImage.color = Color.white;
        bgImage.raycastTarget = false;
        AspectRatioFitter fitter = background.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = sky.rect.width / sky.rect.height;

        RectTransform tint = NewRect("Tint", root);
        Stretch(tint);
        Image tintImage = tint.gameObject.AddComponent<Image>();
        tintImage.color = new Color(0.03f, 0.01f, 0.07f, 0.42f);
        tintImage.raycastTarget = false;

        RectTransform vignette = NewRect("Vignette", root);
        Stretch(vignette);
        Image vignetteImage = vignette.gameObject.AddComponent<Image>();
        vignetteImage.sprite = gradient;
        vignetteImage.color = Color.white;
        vignetteImage.raycastTarget = false;

        RectTransform dust = NewRect("Dust", root);
        Stretch(dust);

        // ---------- Título ----------
        RectTransform titleBlock = NewRect("TitleBlock", root);
        SetRect(titleBlock, new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1500f, 470f));

        RectTransform coinRect = NewRect("Coin", titleBlock);
        SetRect(coinRect, new Vector2(0.5f, 0.5f), new Vector2(0f, 165f), new Vector2(150f, 150f));
        Image coinImage = coinRect.gameObject.AddComponent<Image>();
        coinImage.sprite = coin;
        coinImage.preserveAspect = true;
        coinImage.raycastTarget = false;

        TextMeshProUGUI title = NewText("Title", titleBlock, "NEOFRENESI", font, 130f, TextMain,
            new Vector2(0f, -10f), new Vector2(1500f, 190f));
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 14f;
        if (glow != null) title.fontSharedMaterial = glow;

        RectTransform divider = NewRect("Divider", titleBlock);
        SetRect(divider, new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(520f, 3f));
        Image dividerImage = divider.gameObject.AddComponent<Image>();
        dividerImage.sprite = dot;
        dividerImage.color = new Color(Accent.r, Accent.g, Accent.b, 0.95f);
        dividerImage.raycastTarget = false;

        foreach (float side in new[] { -1f, 1f })
        {
            RectTransform diamond = NewRect("DividerEnd", titleBlock);
            SetRect(diamond, new Vector2(0.5f, 0.5f), new Vector2(280f * side, -120f), new Vector2(11f, 11f));
            diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image diamondImage = diamond.gameObject.AddComponent<Image>();
            diamondImage.sprite = dot;
            diamondImage.color = side < 0 ? Accent : AccentAlt;
            diamondImage.raycastTarget = false;
        }

        TextMeshProUGUI subtitle = NewText("Subtitle", titleBlock, "CORRE · ESQUIVA · SOBREVIVE", font, 26f,
            new Color(TextSoft.r, TextSoft.g, TextSoft.b, 0.9f), new Vector2(0f, -158f), new Vector2(1500f, 44f));
        subtitle.characterSpacing = 20f;

        // ---------- Botones ----------
        RectTransform buttons = NewRect("Buttons", root);
        SetRect(buttons, new Vector2(0.5f, 0.5f), new Vector2(0f, -185f), new Vector2(700f, 320f));

        Button playButton = CreateButton("Btn_Play", buttons, "JUGAR", new Vector2(0f, 56f), true,
            Accent, button, dot, font, glow);
        Button quitButton = CreateButton("Btn_Quit", buttons, "SALIR", new Vector2(0f, -84f), false,
            AccentAlt, button, dot, font, glow);

        // ---------- Pie ----------
        TextMeshProUGUI footer = NewText("Footer", root, "v0.1 — NEOFRENESI", font, 20f,
            new Color(1f, 1f, 1f, 0.35f), Vector2.zero, new Vector2(700f, 30f));
        footer.alignment = TextAlignmentOptions.BottomLeft;
        RectTransform footerRect = footer.rectTransform;
        footerRect.anchorMin = footerRect.anchorMax = Vector2.zero;
        footerRect.pivot = Vector2.zero;
        footerRect.anchoredPosition = new Vector2(52f, 38f);
        footerRect.sizeDelta = new Vector2(700f, 30f);

        // ---------- Fundido ----------
        RectTransform fade = NewRect("FadeOverlay", root);
        Stretch(fade);
        Image fadeImage = fade.gameObject.AddComponent<Image>();
        fadeImage.color = new Color(0f, 0f, 0f, 0f);
        fadeImage.raycastTarget = false;
        CanvasGroup fadeGroup = fade.gameObject.AddComponent<CanvasGroup>();
        fadeGroup.alpha = 0f;
        fadeGroup.blocksRaycasts = false;

        // ---------- Conexiones ----------
        MainMenu menu = FindInScene<MainMenu>();
        if (menu != null)
        {
            UnityEventTools.AddPersistentListener(playButton.onClick, menu.PlayGame);
            UnityEventTools.AddPersistentListener(quitButton.onClick, menu.QuitGame);
        }
        else
        {
            Debug.LogWarning("MenuBuilder: no encontré el componente MainMenu para conectar los botones.");
        }

        SerializedObject menuSO = menu != null ? new SerializedObject(menu) : null;
        if (menuSO != null)
        {
            SerializedProperty prop = menuSO.FindProperty("fadeOverlay");
            if (prop != null) prop.objectReferenceValue = fadeGroup;
            menuSO.ApplyModifiedPropertiesWithoutUndo();
        }

        EventSystem eventSystem = FindInScene<EventSystem>();
        if (eventSystem != null) eventSystem.firstSelectedGameObject = playButton.gameObject;

        // ---------- Ambiente ----------
        MenuAmbience ambience = root.gameObject.AddComponent<MenuAmbience>();
        ambience.rootGroup = rootGroup;
        ambience.staggerGroups = new[]
        {
            playButton.GetComponent<CanvasGroup>(),
            quitButton.GetComponent<CanvasGroup>(),
        };
        ambience.background = background;
        ambience.coin = coinRect;
        ambience.title = title;
        ambience.titleGlow = new Color(0.25f, 1f, 0.72f, 0.55f);
        ambience.dustRoot = dust;
        ambience.dustSprite = dot;

        CrearAudio();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("MenuBuilder: menú reconstruido.");
    }

    /// Audio del menú: hover, click y ambiente suave de ciudad.
    private static void CrearAudio()
    {
        GameObject viejo = GameObject.Find("Audio");
        if (viejo != null) Object.DestroyImmediate(viejo);

        var go = new GameObject("Audio");
        var audio = go.AddComponent<AudioManager>();
        audio.uiHover = Clip("Assets/Audio/UI/sci_fi_hover.wav");
        audio.uiClick = Clip("Assets/Audio/UI/sci_fi_select.wav");
        audio.ambiente = Clip("Assets/Audio/Environment/ambient_wind.wav");
        audio.volumenAmbiente = 0.22f;
    }

    private static AudioClip Clip(string path)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) Debug.LogWarning("MenuBuilder: falta el audio " + path);
        return clip;
    }

    // ---------------------------------------------------------------- botones

    private static Button CreateButton(string name, Transform parent, string text, Vector2 position,
        bool primary, Color accent, Sprite frameSprite, Sprite dotSprite, TMP_FontAsset font, Material glow)
    {
        RectTransform rect = NewRect(name, parent);
        SetRect(rect, new Vector2(0.5f, 0.5f), position, new Vector2(470f, 94f));

        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = frameSprite;
        image.type = Image.Type.Sliced;
        image.color = primary ? accent : new Color(accent.r, accent.g, accent.b, 1f);

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;

        CanvasGroup group = rect.gameObject.AddComponent<CanvasGroup>();

        TextMeshProUGUI label = NewText("Label", rect, text, font, 38f,
            primary ? TextMain : new Color(0.95f, 0.85f, 0.95f),
            Vector2.zero, Vector2.zero);
        Stretch(label.rectTransform);
        label.fontStyle = FontStyles.Bold;
        label.characterSpacing = 10f;

        RectTransform line = NewRect("Underline", rect);
        SetRect(line, new Vector2(0.5f, 0f), new Vector2(0f, 11f), new Vector2(0f, 3f));
        Image lineImage = line.gameObject.AddComponent<Image>();
        lineImage.sprite = dotSprite;
        lineImage.color = accent;
        lineImage.raycastTarget = false;

        MenuButtonFX fx = rect.gameObject.AddComponent<MenuButtonFX>();
        fx.frame = image;
        fx.label = label;
        fx.underline = lineImage;
        fx.accent = accent;
        fx.labelIdle = primary ? TextMain : new Color(0.92f, 0.80f, 0.92f);
        fx.labelHover = Color.white;
        fx.SetPrimary(primary);

        return button;
    }

    // ------------------------------------------------------------------- arte

    private static void EnsureArtAssets()
    {
        EnsureFolder(ArtFolder);
        WritePng(ArtFolder + "/dot.png", MakeDot(), Vector4.zero, FilterMode.Point);
        WritePng(ArtFolder + "/btn_neon.png", MakeButtonFrame(),
            new Vector4(30f, 30f, 30f, 30f), FilterMode.Bilinear);
        WritePng(ArtFolder + "/grad_bottom.png", MakeBottomGradient(), Vector4.zero, FilterMode.Bilinear);
        AssetDatabase.SaveAssets();
    }

    private static Texture2D MakeDot()
    {
        var texture = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        var pixels = new Color32[64];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    /// Marco blanco con relleno oscuro y esquinas cortadas (9-slice, borde 30px).
    private static Texture2D MakeButtonFrame()
    {
        const int size = 128;
        const int chamfer = 9;
        const int border = 2;

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];

        bool Inside(int x, int y)
        {
            if (x < 0 || y < 0 || x >= size || y >= size) return false;
            if (x + y < chamfer) return false;
            if ((size - 1 - x) + y < chamfer) return false;
            if (x + (size - 1 - y) < chamfer) return false;
            if ((size - 1 - x) + (size - 1 - y) < chamfer) return false;
            return true;
        }

        Color32 fill = new Color32(12, 14, 24, 246);
        Color32 edge = new Color32(255, 255, 255, 255);
        Color32 clear = new Color32(0, 0, 0, 0);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Color32 color = clear;
                if (Inside(x, y))
                {
                    bool isEdge = false;
                    for (int dy = -border + 1; dy < border && !isEdge; dy++)
                        for (int dx = -border + 1; dx < border && !isEdge; dx++)
                            if (!Inside(x + dx, y + dy)) isEdge = true;

                    color = isEdge ? edge : fill;
                }

                pixels[y * size + x] = color;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    /// Degradado negro abajo (legibilidad de botones) y un poco arriba (título).
    private static Texture2D MakeBottomGradient()
    {
        const int width = 8;
        const int height = 256;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        var pixels = new Color32[width * height];

        Color dark = new Color(0.02f, 0.005f, 0.045f);

        for (int y = 0; y < height; y++)
        {
            float t = y / (float)(height - 1);           // 0 = abajo, 1 = arriba
            float bottom = Mathf.Lerp(0.88f, 0f, Mathf.Clamp01(t / 0.62f));
            float top = Mathf.Lerp(0f, 0.55f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.80f) / 0.20f)));
            float alpha = Mathf.Clamp01(Mathf.Max(bottom, top));
            var color = new Color(dark.r, dark.g, dark.b, alpha);

            for (int x = 0; x < width; x++) pixels[y * width + x] = color;
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    private static void WritePng(string assetPath, Texture2D texture, Vector4 border, FilterMode filter)
    {
        string absolute = AbsolutePath(assetPath);
        Directory.CreateDirectory(Path.GetDirectoryName(absolute));
        File.WriteAllBytes(absolute, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spriteBorder = border;
        importer.spritePixelsPerUnit = 100f;
        importer.filterMode = filter;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    private static Material EnsureGlowMaterial(TMP_FontAsset font)
    {
        if (font == null) return null;

        string path = ArtFolder + "/TitleGlow.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(font.material) { name = "TitleGlow" };
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.CopyPropertiesFromMaterial(font.material);
        }

        material.EnableKeyword("UNDERLAY_ON");
        material.DisableKeyword("UNDERLAY_INNER");
        material.SetColor("_UnderlayColor", new Color(0.25f, 1f, 0.72f, 0.55f));
        material.SetFloat("_UnderlayOffsetX", 0f);
        material.SetFloat("_UnderlayOffsetY", 0f);
        material.SetFloat("_UnderlayDilate", 0.15f);
        material.SetFloat("_UnderlaySoftness", 0.6f);
        EditorUtility.SetDirty(material);
        return material;
    }

    // --------------------------------------------------------------- helpers

    private static T FindInScene<T>() where T : Component
    {
        foreach (T candidate in Resources.FindObjectsOfTypeAll<T>())
        {
            if (candidate == null) continue;
            GameObject go = candidate.gameObject;
            if (!go.scene.IsValid() || !go.scene.isLoaded) continue;
            if (go.hideFlags != HideFlags.None) continue;
            return candidate;
        }

        return null;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static TextMeshProUGUI NewText(string name, Transform parent, string text, TMP_FontAsset font,
        float size, Color color, Vector2 position, Vector2 rectSize)
    {
        RectTransform rect = NewRect(name, parent);
        SetRect(rect, new Vector2(0.5f, 0.5f), position, rectSize);

        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    private static Sprite LoadSprite(string path)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            if (asset is Sprite sprite) return sprite;
        return null;
    }

    private static string AbsolutePath(string assetPath)
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
        string name = Path.GetFileName(folder);
        if (!string.IsNullOrEmpty(parent)) AssetDatabase.CreateFolder(parent, name);
    }

    // ------------------------------------------------------------- vista previa

    [MenuItem("NeoFrenesi/Vista previa del menú")]
    public static void PreviewMenu()
    {
        GameObject canvasGO = GameObject.Find("Canvas");
        if (canvasGO == null) return;

        Canvas canvas = canvasGO.GetComponent<Canvas>();
        var camGO = new GameObject("MenuPreviewCam") { hideFlags = HideFlags.HideAndDontSave };
        Camera cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.orthographic = true;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 500f;
        camGO.transform.position = new Vector3(20000f, 20000f, -10f);

        var renderTexture = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = renderTexture;

        RenderMode previousMode = canvas.renderMode;
        Camera previousCamera = canvas.worldCamera;
        float previousPlane = canvas.planeDistance;

        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 10f;
        Canvas.ForceUpdateCanvases();
        cam.Render();

        RenderTexture previousActive = RenderTexture.active;
        RenderTexture.active = renderTexture;
        var texture = new Texture2D(renderTexture.width, renderTexture.height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0f, 0f, renderTexture.width, renderTexture.height), 0, 0);
        texture.Apply();
        RenderTexture.active = previousActive;

        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));
        Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, "menu_preview.png");
        File.WriteAllBytes(file, texture.EncodeToPNG());

        canvas.renderMode = previousMode;
        canvas.worldCamera = previousCamera;
        canvas.planeDistance = previousPlane;

        Object.DestroyImmediate(texture);
        cam.targetTexture = null;
        Object.DestroyImmediate(camGO);
        renderTexture.Release();
        Object.DestroyImmediate(renderTexture);

        Debug.Log("Vista previa guardada en: " + file);
    }
}
