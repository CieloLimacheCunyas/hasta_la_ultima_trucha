// Hasta la Última Trucha – arma la demo jugable para navegador (WebGL).
// Menú: Hasta la Última Trucha > Construir demo WebGL
// Deja la demo en la carpeta "Builds/WebGL" (al lado de Assets).
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ConstruirDemoWebGL
{
    [InitializeOnLoadMethod]
    static void Continuar()
    {
        if (!SessionState.GetBool("construirWeb", false) || EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL) return;
        SessionState.EraseBool("construirWeb");
        EditorApplication.delayCall += Construir;
    }

    [MenuItem("Hasta la Última Trucha/Construir demo WebGL")]
    public static void Construir()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            EditorUtility.DisplayDialog("Falta el módulo WebGL",
                "Unity no tiene instalado «WebGL Build Support».\n\nAbre Unity Hub > Instalaciones > ⚙ de Unity 6 > Agregar módulos > marca «WebGL Build Support» > Instalar. Luego vuelve a usar este menú.",
                "Entendido");
            File.WriteAllText(Path.Combine(Application.dataPath, "..", "Builds_estado.txt"), "SIN_MODULO_WEBGL");
            return;
        }

        // Unity debe estar en la plataforma Web ANTES de construir: si no, mezcla los ajustes de PC
        // con los de la web, descarta los shaders y el suelo sale de color magenta.
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
        {
            SessionState.SetBool("construirWeb", true);      // sigue solo cuando Unity termine de cambiar
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            return;
        }

        // Sin compresión: funciona en cualquier página (itch.io, GitHub Pages, etc.)
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.productName = "Hasta la Última Trucha";
        PlayerSettings.companyName = "Cielo y Eliana";
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        PlayerSettings.runInBackground = true;

        string salida = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "WebGL"));
        Directory.CreateDirectory(salida);

        var opciones = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Valle_Yuracyacu.unity" },
            locationPathName = salida,
            target = BuildTarget.WebGL,
            targetGroup = BuildTargetGroup.WebGL,
            options = BuildOptions.None
        };
        BuildReport r = BuildPipeline.BuildPlayer(opciones);
        string estado = r.summary.result == BuildResult.Succeeded
            ? "OK " + (r.summary.totalSize / (1024 * 1024)) + " MB en " + r.summary.totalTime
            : "ERROR " + r.summary.result + " (" + r.summary.totalErrors + " errores)";
        File.WriteAllText(Path.Combine(Application.dataPath, "..", "Builds_estado.txt"), estado);
        Debug.Log("[Demo WebGL] " + estado);
    }
}
