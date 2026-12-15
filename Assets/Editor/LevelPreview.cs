using System.IO;
using UnityEngine;

/// <summary>
/// Renderiza una porción del nivel a PNG para revisar el diseño sin entrar en Play.
/// </summary>
public static class LevelPreview
{
    public static void Render(Vector3 center, float orthographicSize, string fileName,
        int width = 1920, int height = 1080)
    {
        // Usa la cámara real del juego para que la vista incluya niebla y viñeta
        Camera cam = Camera.main;
        GameObject camGO = null;
        Vector3 previousPosition = Vector3.zero;
        float previousSize = 0f;

        if (cam != null)
        {
            previousPosition = cam.transform.position;
            previousSize = cam.orthographicSize;
            cam.transform.position = new Vector3(center.x, center.y, previousPosition.z);
            cam.orthographicSize = orthographicSize;
        }
        else
        {
            camGO = new GameObject("LevelPreviewCam") { hideFlags = HideFlags.HideAndDontSave };
            cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthographicSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = -100f;
            cam.farClipPlane = 100f;
            cam.transform.position = new Vector3(center.x, center.y, -50f);
        }

        var renderTexture = new RenderTexture(width, height, 24);
        cam.targetTexture = renderTexture;
        cam.Render();

        RenderTexture previousActive = RenderTexture.active;
        RenderTexture.active = renderTexture;
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
        texture.Apply();
        RenderTexture.active = previousActive;

        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));
        Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, fileName);
        File.WriteAllBytes(file, texture.EncodeToPNG());

        cam.targetTexture = null;
        Object.DestroyImmediate(texture);
        if (camGO != null)
        {
            Object.DestroyImmediate(camGO);
        }
        else
        {
            cam.transform.position = previousPosition;
            cam.orthographicSize = previousSize;
        }
        renderTexture.Release();
        Object.DestroyImmediate(renderTexture);

        Debug.Log("Vista previa del nivel: " + file);
    }
}
