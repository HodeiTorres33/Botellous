using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramientas del nivel 3 (menú Botellous > Nivel 3). Se pueden volver a ejecutar sin problema.
public static class ConfigurarJefeNivel3
{
    const string ControllerPath = "Assets/Nivel3/Jefe/Boss_idle_0.controller";
    const string ThrowClipPath = "Assets/Nivel3/Jefe/Boss_throw.anim";
    const string EscenaNivel3 = "Assets/Escenas/Nivel3.unity";
    const string Setas = "Assets/Nivel3/AssetsExternos/karsiori/TileMap/Decorations/";

    // ------------------------------------------------------------------ Animación de lanzar

    // Añade al Animator del jefe el estado "Boss_throw" (la animación de lanzar que ya existía)
    // con su parámetro Trigger_Throw. Si ya está, no hace nada.
    [MenuItem("Botellous/Nivel 3/Configurar animación de lanzar del jefe")]
    public static void Configurar()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ThrowClipPath);
        if (controller == null || clip == null)
        {
            Debug.LogError("[Nivel3] No se encontró el Animator o la animación de lanzar del jefe.");
            return;
        }

        if (!controller.parameters.Any(p => p.name == "Trigger_Throw"))
        {
            controller.AddParameter("Trigger_Throw", AnimatorControllerParameterType.Trigger);
        }

        var sm = controller.layers[0].stateMachine;
        var throwState = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "Boss_throw");
        var idle = sm.defaultState;

        if (throwState == null)
        {
            throwState = sm.AddState("Boss_throw", new Vector3(500f, 300f, 0f));
            throwState.motion = clip;

            var entrar = idle.AddTransition(throwState);
            entrar.hasExitTime = false;
            entrar.duration = 0f;
            entrar.AddCondition(AnimatorConditionMode.If, 0f, "Trigger_Throw");

            var salir = throwState.AddTransition(idle);
            salir.hasExitTime = true;
            salir.exitTime = 0.95f;
            salir.duration = 0f;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[Nivel3] Estado Boss_throw añadido al Animator del jefe.");
        }
    }

    // ------------------------------------------------------------------ Setas del bosque

    struct Seta
    {
        public EnemigoBosque.Tipo tipo;
        public Vector2 pies;
        public float rango;
        public Seta(EnemigoBosque.Tipo t, float x, float y, float r = 0f) { tipo = t; pies = new Vector2(x, y); rango = r; }
    }

    // Dónde va cada seta (x, altura del suelo). Para moverlas, cambiad estos números
    // o moved los objetos en la escena (el menú vuelve a crearlas desde cero).
    static readonly Seta[] Posiciones =
    {
        new Seta(EnemigoBosque.Tipo.Saltarina, 16f, -2f, 3.5f),
        new Seta(EnemigoBosque.Tipo.Venenosa, 21f, -9f),
        new Seta(EnemigoBosque.Tipo.Saltarina, 28f, -9f, 3f),
        new Seta(EnemigoBosque.Tipo.Escupidora, 32.5f, -9f),
        new Seta(EnemigoBosque.Tipo.Venenosa, 15f, -13f),
    };

    [MenuItem("Botellous/Nivel 3/Colocar setas del bosque")]
    public static void ColocarSetas()
    {
        var escena = EditorSceneManager.OpenScene(EscenaNivel3, OpenSceneMode.Single);

        // Borra las anteriores para no duplicarlas
        GameObject viejo = GameObject.Find("SetasBosque");
        if (viejo != null)
        {
            Object.DestroyImmediate(viejo);
        }

        GameObject jugador = GameObject.FindGameObjectWithTag("Player");
        SpriteRenderer srJugador = jugador != null ? jugador.GetComponent<SpriteRenderer>() : null;
        GameObject raiz = new GameObject("SetasBosque");

        int n = 1;
        foreach (Seta s in Posiciones)
        {
            string archivo = s.tipo == EnemigoBosque.Tipo.Saltarina ? "MUSHROOM 2-1.png"
                           : s.tipo == EnemigoBosque.Tipo.Escupidora ? "MUSHROOM 1-1.png" : "MUSHROOM 1-2.png";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Setas + archivo);
            if (sprite == null)
            {
                Debug.LogError("[Nivel3] No se encontró el sprite " + archivo);
                continue;
            }

            GameObject go = new GameObject("Seta" + s.tipo + "_" + n++);
            go.transform.SetParent(raiz.transform, false);
            go.transform.position = s.pies;
            float escala = s.tipo == EnemigoBosque.Tipo.Saltarina ? 4f : s.tipo == EnemigoBosque.Tipo.Escupidora ? 2.6f : 2.3f;
            go.transform.localScale = Vector3.one * escala;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (s.tipo == EnemigoBosque.Tipo.Venenosa)
            {
                sr.color = new Color(0.8f, 0.5f, 1f);
            }
            if (srJugador != null)
            {
                sr.sortingLayerID = srJugador.sortingLayerID;
                sr.sortingOrder = srJugador.sortingOrder - 1;
            }
            go.AddComponent<BoxCollider2D>().isTrigger = true;

            EnemigoBosque e = go.AddComponent<EnemigoBosque>();
            e.tipo = s.tipo;
            switch (s.tipo)
            {
                case EnemigoBosque.Tipo.Saltarina:
                    e.vida = 40f; e.dano = 10f; e.distanciaVer = 7f; e.rangoMovimiento = s.rango;
                    break;
                case EnemigoBosque.Tipo.Escupidora:
                    e.vida = 60f; e.dano = 10f; e.distanciaVer = 8f;
                    break;
                case EnemigoBosque.Tipo.Venenosa:
                    e.vida = 20f; e.dano = 12f; e.probabilidadCorazon = 0f;
                    break;
            }
        }

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Nivel3] Setas colocadas: " + (n - 1));
    }

    // ------------------------------------------------------------------ Build

    [MenuItem("Botellous/Compilar para Windows")]
    public static void CompilarWindows()
    {
        string carpeta = Path.GetFullPath(Path.Combine(Application.dataPath, "../build/Windows"));
        Directory.CreateDirectory(carpeta);
        var escenas = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var informe = BuildPipeline.BuildPlayer(escenas, Path.Combine(carpeta, "Botellous.exe"),
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("[Build] Windows: " + informe.summary.result + " -> " + carpeta);
    }

    // APK de prueba (firmada con la clave de depuración, para instalar a mano en un móvil)
    [MenuItem("Botellous/Compilar para Android (APK)")]
    public static void CompilarAndroid()
    {
        string carpeta = Path.GetFullPath(Path.Combine(Application.dataPath, "../build/Android"));
        Directory.CreateDirectory(carpeta);
        EditorUserBuildSettings.buildAppBundle = false;
        var escenas = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var informe = BuildPipeline.BuildPlayer(escenas, Path.Combine(carpeta, "Botellous.apk"),
            BuildTarget.Android, BuildOptions.None);
        Debug.Log("[Build] Android: " + informe.summary.result + " -> " + carpeta);
    }

    // Línea de comandos: APK de Android y después Windows (así el proyecto se queda en Windows)
    public static void CompilarAndroidYWindows()
    {
        CompilarAndroid();
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
        CompilarWindows();
    }

    // Para la línea de comandos: todo lo anterior seguido
    public static void PrepararYCompilar()
    {
        Configurar();
        ColocarSetas();
        CompilarWindows();
    }
}
