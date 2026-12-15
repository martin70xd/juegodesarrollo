using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Crea (o reconstruye) el Nivel 2: el que enseña salto en la pared y
/// deslizamiento. Toma la escena del Nivel 1 como base (jugador, cámara, HUD,
/// tilemaps) y la vuelve a pintar con el mapa de acá abajo.
///
/// Menú: NeoFrenesi > Crear o reconstruir nivel 2
/// Deja el nivel registrado en Build Settings entre el Nivel 1 y el jefe, y la
/// meta del Nivel 2 lleva al jefe.
/// </summary>
public static class Level2Builder
{
    private const string RutaNivel1 = "Assets/Scenes/Level 1.unity";
    private const string RutaNivel2 = "Assets/Scenes/Level 2.unity";
    private const string RutaJefe = "Assets/Scenes/boss.unity";

    // '#' bloque   '^' pincho   'o' moneda   'C' checkpoint   'G' meta   'P' inicio
    // Las columnas con dos paredes enfrentadas (separadas por 3) son las
    // chimeneas para el salto en pared; las monedas de arriba son la recompensa.
    private static readonly string[][] Mapa =
    {
        // 1) Piso liso para deslizarse y juntar monedas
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
            "                    ",
            "      oo     oo     ",
            " P                  ",
            "####################",
        },
        // 2) Chimenea: dos paredes enfrentadas con monedas arriba
        new[]
        {
            "                    ",
            "                    ",
            "                    ",
            "     #   #          ",
            "     #   # oooo     ",
            "     #   #######    ",
            "     #   #          ",
            "     #   #          ",
            "     #   #          ",
            "                    ",
            "                    ",
            "####################",
        },
        // 3) Túnel bajo: hay que deslizarse con C para pasar y juntar las monedas.
        //    El techo va en la fila y=3 porque el builder rellena un tile debajo
        //    de cada plataforma: así el hueco libre queda de 1 bloque justo.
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
            "     ##########     ",
            "                    ",
            "   oooooooooooo     ",
            "####################",
        },
        // 4) Segunda chimenea y la meta
        new[]
        {
            "                    ",
            "                    ",
            "                    ",
            "     #   #          ",
            "     #   # oooo     ",
            "     #   #######    ",
            "     #   #          ",
            "     #   #          ",
            "     #   #          ",
            "                    ",
            "            ooo   G ",
            "####################",
        },
    };

    [MenuItem("NeoFrenesi/Crear o reconstruir nivel 2")]
    public static void Crear()
    {
        if (!File.Exists(RutaNivel1))
        {
            Debug.LogError("Level2Builder: no existe " + RutaNivel1);
            return;
        }

        // 1) La primera vez se copia la escena del Nivel 1: así el Nivel 2 ya
        //    trae jugador, cámara, canvas, tilemaps y sistema de audio.
        if (!File.Exists(RutaNivel2))
        {
            if (!AssetDatabase.CopyAsset(RutaNivel1, RutaNivel2))
            {
                Debug.LogError("Level2Builder: no pude copiar la escena del Nivel 1.");
                return;
            }

            AssetDatabase.Refresh();
            Debug.Log("Level2Builder: escena del Nivel 2 creada a partir del Nivel 1.");
        }

        // 2) Abrir el Nivel 2 y construirlo con el mapa de arriba
        Scene activa = SceneManager.GetActiveScene();
        if (activa.isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene escena = EditorSceneManager.OpenScene(RutaNivel2, OpenSceneMode.Single);
        LevelBuilder.ConstruirDesde(Mapa, "boss");

        // 3) Registrarlo en Build Settings entre el Nivel 1 y el jefe
        RegistrarEnBuildSettings();

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);

        Debug.Log("Level2Builder: Nivel 2 listo — " + (Mapa.Length * 20) +
                  " celdas de ancho, meta hacia '" + Path.GetFileNameWithoutExtension(RutaJefe) + "'.");
    }

    private static void RegistrarEnBuildSettings()
    {
        var lista = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        lista.RemoveAll(e => e.path == RutaNivel2);

        // Limpieza: la escena vieja del nivel no se entrega
        lista.RemoveAll(e => e.path.Contains("(viejo)"));

        var nueva = new EditorBuildSettingsScene(RutaNivel2, true);
        int posicionJefe = lista.FindIndex(e => e.path == RutaJefe);

        if (posicionJefe >= 0) lista.Insert(posicionJefe, nueva);
        else lista.Add(nueva);

        EditorBuildSettings.scenes = lista.ToArray();
    }
}
