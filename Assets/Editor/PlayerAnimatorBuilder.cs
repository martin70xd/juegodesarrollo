using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Arma los AnimationClip del personaje del pack (warped city) y un Animator
/// con los estados: Idle, Walk, Run, Jump, Climb (pared) y Fall.
/// Menú: NeoFrenesi > Reconstruir animaciones del jugador
/// </summary>
public static class PlayerAnimatorBuilder
{
    private const string Base =
        "Assets/Sprites_Cyber/warped_city_files/warped city files/SPRITES/player/";
    private const string Carpeta = "Assets/Animation/Player";
    private const string ControladorPath = Carpeta + "/PlayerAnimator.controller";

    [MenuItem("NeoFrenesi/Reconstruir animaciones del jugador")]
    public static void Build()
    {
        EnsureFolder("Assets/Animation");
        EnsureFolder(Carpeta);

        AnimationClip idle = CrearClip("Idle", Base + "idle/", "idle-", 4, 8f, true);
        AnimationClip walk = CrearClip("Walk", Base + "walk/", "walk-", 16, 16f, true);
        AnimationClip run = CrearClip("Run", Base + "run/", "run-", 8, 18f, true);
        AnimationClip climb = CrearClip("Climb", Base + "climb/", "climb-", 6, 12f, true);

        // Los clips de salto del pack son volteretas completas (frames cabeza abajo):
        // se usan solo poses sueltas, que se leen mucho mejor en un plataformas.
        AnimationClip jump = CrearPose("Jump", Base + "jump/", "jump-1.png");
        AnimationClip fall = CrearPose("Fall", Base + "jump/", "jump-4.png");
        AnimationClip crouch = CrearPose("Crouch", Base + "crouch/", "crouch.png");
        AnimationClip hurt = CrearPose("Hurt", Base + "hurt/", "hurt.png", 0.3f);

        if (idle == null || walk == null || run == null || jump == null || climb == null || fall == null ||
            crouch == null || hurt == null)
        {
            Debug.LogError("PlayerAnimatorBuilder: faltan frames del personaje.");
            return;
        }

        AssetDatabase.DeleteAsset(ControladorPath);
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControladorPath);

        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("IsWallSliding", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Falling", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState sIdle = NuevoEstado(sm, "Idle", idle, new Vector3(300, 60, 0));
        AnimatorState sWalk = NuevoEstado(sm, "Walk", walk, new Vector3(300, 140, 0));
        AnimatorState sRun = NuevoEstado(sm, "Run", run, new Vector3(300, 220, 0));
        AnimatorState sJump = NuevoEstado(sm, "Jump", jump, new Vector3(560, 300, 0));
        AnimatorState sClimb = NuevoEstado(sm, "Climb", climb, new Vector3(560, 140, 0));
        AnimatorState sFall = NuevoEstado(sm, "Fall", fall, new Vector3(560, 60, 0));
        AnimatorState sCrouch = NuevoEstado(sm, "Crouch", crouch, new Vector3(300, 300, 0));
        AnimatorState sHurt = NuevoEstado(sm, "Hurt", hurt, new Vector3(60, 300, 0));

        sm.defaultState = sIdle;

        // Daño: máxima prioridad, vuelve sola al estado de suelo
        AnimatorStateTransition aHurt = sm.AddAnyStateTransition(sHurt);
        aHurt.hasExitTime = false;
        aHurt.duration = 0.04f;
        aHurt.AddCondition(AnimatorConditionMode.If, 1f, "Hurt");

        AnimatorStateTransition salirHurt = sHurt.AddTransition(sIdle);
        salirHurt.hasExitTime = true;
        salirHurt.exitTime = 1f;
        salirHurt.duration = 0.1f;

        // Suelo: idle / walk / run según velocidad
        Transicion(sIdle, sWalk, 0.08f, AnimatorConditionMode.Greater, 0.1f, "Speed");
        Transicion(sWalk, sIdle, 0.08f, AnimatorConditionMode.Less, 0.1f, "Speed");
        Transicion(sWalk, sRun, 0.08f, AnimatorConditionMode.Greater, 8.5f, "Speed");
        Transicion(sRun, sWalk, 0.08f, AnimatorConditionMode.Less, 8.5f, "Speed");
        Transicion(sRun, sIdle, 0.08f, AnimatorConditionMode.Less, 0.1f, "Speed");

        // Aire: pared primero, si no salto/caída
        AnimatorStateTransition aClimb = sm.AddAnyStateTransition(sClimb);
        aClimb.hasExitTime = false;
        aClimb.duration = 0.08f;
        aClimb.AddCondition(AnimatorConditionMode.If, 1f, "IsWallSliding");

        AnimatorStateTransition aJump = sm.AddAnyStateTransition(sJump);
        aJump.hasExitTime = false;
        aJump.duration = 0.06f;
        aJump.AddCondition(AnimatorConditionMode.IfNot, 1f, "IsGrounded");
        aJump.AddCondition(AnimatorConditionMode.IfNot, 1f, "IsWallSliding");
        aJump.AddCondition(AnimatorConditionMode.IfNot, 1f, "Falling");

        AnimatorStateTransition aFall = sm.AddAnyStateTransition(sFall);
        aFall.hasExitTime = false;
        aFall.duration = 0.1f;
        aFall.AddCondition(AnimatorConditionMode.IfNot, 1f, "IsGrounded");
        aFall.AddCondition(AnimatorConditionMode.IfNot, 1f, "IsWallSliding");
        aFall.AddCondition(AnimatorConditionMode.If, 1f, "Falling");

        // Vuelta al suelo
        Transicion(sJump, sIdle, 0.1f, AnimatorConditionMode.If, 1f, "IsGrounded");
        Transicion(sFall, sIdle, 0.1f, AnimatorConditionMode.If, 1f, "IsGrounded");
        Transicion(sClimb, sIdle, 0.1f, AnimatorConditionMode.If, 1f, "IsGrounded");

        // Agacharse (solo en el suelo)
        AnimatorStateTransition aCrouch = sm.AddAnyStateTransition(sCrouch);
        aCrouch.hasExitTime = false;
        aCrouch.duration = 0.08f;
        aCrouch.AddCondition(AnimatorConditionMode.If, 1f, "Crouch");
        aCrouch.AddCondition(AnimatorConditionMode.If, 1f, "IsGrounded");

        Transicion(sCrouch, sIdle, 0.1f, AnimatorConditionMode.IfNot, 1f, "Crouch");

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();

        AplicarAlJugador(ctrl);
        Debug.Log("PlayerAnimatorBuilder: animaciones del jugador reconstruidas.");
    }

    // --------------------------------------------------------------- clips

    private static AnimationClip CrearClip(string nombre, string carpeta, string prefijo, int frames,
        float fps, bool loop)
    {
        var sprites = new List<Sprite>();
        for (int i = 1; i <= frames; i++)
        {
            string ruta = carpeta + prefijo + i + ".png";
            Sprite sprite = LoadSprite(ruta);
            if (sprite == null)
            {
                Debug.LogWarning("PlayerAnimatorBuilder: falta " + ruta);
                continue;
            }
            sprites.Add(sprite);
        }

        if (sprites.Count == 0) return null;

        string rutaClip = Carpeta + "/" + nombre + ".anim";
        AssetDatabase.DeleteAsset(rutaClip);
        var clip = new AnimationClip { name = nombre, frameRate = fps };

        var claves = new List<ObjectReferenceKeyframe>();
        for (int i = 0; i < sprites.Count; i++)
            claves.Add(new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] });

        var binding = new EditorCurveBinding
        {
            path = "Visual",
            type = typeof(SpriteRenderer),
            propertyName = "m_Sprite",
        };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, claves.ToArray());

        var ajustes = AnimationUtility.GetAnimationClipSettings(clip);
        ajustes.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, ajustes);

        AssetDatabase.CreateAsset(clip, rutaClip);
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(rutaClip);
    }

    /// Clip de una sola pose (se queda fija en el aire).
    private static AnimationClip CrearPose(string nombre, string carpeta, string archivo, float duracion = 0f)
    {
        Sprite sprite = LoadSprite(carpeta + archivo);
        if (sprite == null)
        {
            Debug.LogWarning("PlayerAnimatorBuilder: falta " + carpeta + archivo);
            return null;
        }

        string rutaClip = Carpeta + "/" + nombre + ".anim";
        AssetDatabase.DeleteAsset(rutaClip);
        var clip = new AnimationClip { name = nombre, frameRate = 12f };

        var claves = new List<ObjectReferenceKeyframe>
        {
            new ObjectReferenceKeyframe { time = 0f, value = sprite },
        };
        if (duracion > 0f)
            claves.Add(new ObjectReferenceKeyframe { time = duracion, value = sprite });

        var binding = new EditorCurveBinding
        {
            path = "Visual",
            type = typeof(SpriteRenderer),
            propertyName = "m_Sprite",
        };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, claves.ToArray());

        var ajustes = AnimationUtility.GetAnimationClipSettings(clip);
        ajustes.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, ajustes);

        AssetDatabase.CreateAsset(clip, rutaClip);
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(rutaClip);
    }

    // ---------------------------------------------------------- controlador

    private static AnimatorState NuevoEstado(AnimatorStateMachine sm, string nombre, Motion motion, Vector3 pos)
    {
        AnimatorState estado = sm.AddState(nombre, pos);
        estado.motion = motion;
        return estado;
    }

    private static void Transicion(AnimatorState origen, AnimatorState destino, float duracion,
        AnimatorConditionMode modo, float umbral, string parametro)
    {
        AnimatorStateTransition t = origen.AddTransition(destino);
        t.hasExitTime = false;
        t.duration = duracion;
        t.AddCondition(modo, umbral, parametro);
    }

    // ------------------------------------------------------------- jugador

    private static void AplicarAlJugador(AnimatorController ctrl)
    {
        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogError("PlayerAnimatorBuilder: no encontré el Player en la escena.");
            return;
        }

        var srViejo = player.GetComponent<SpriteRenderer>();
        if (srViejo != null) Object.DestroyImmediate(srViejo);

        Transform visual = player.transform.Find("Visual");
        if (visual == null)
        {
            var go = new GameObject("Visual");
            go.transform.SetParent(player.transform, false);
            visual = go.transform;
        }

        var sr = visual.GetComponent<SpriteRenderer>();
        if (sr == null) sr = visual.gameObject.AddComponent<SpriteRenderer>();

        Sprite idle1 = LoadSprite(Base + "idle/idle-1.png");
        sr.sprite = idle1;
        sr.sortingOrder = 10;

        if (idle1 != null)
        {
            // Pies justo en el borde del collider + un pelo arriba para que las botas
            // no queden metidas dentro del brillo neón del suelo.
            float pies = idle1.bounds.center.y - idle1.bounds.size.y * 0.5f;
            visual.localPosition = new Vector3(0f, -0.5f - pies + 0.095f, 0f);
            Debug.Log($"PlayerAnimatorBuilder: visual en y={visual.localPosition.y:F2}");
        }

        Animator animator = player.GetComponent<Animator>();
        if (animator != null) animator.runtimeAnimatorController = ctrl;
    }

    // ------------------------------------------------------------- helpers

    private static Sprite LoadSprite(string ruta)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ruta))
            if (asset is Sprite sprite) return sprite;
        return null;
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
        string name = Path.GetFileName(folder);
        if (!string.IsNullOrEmpty(parent)) AssetDatabase.CreateFolder(parent, name);
    }
}
