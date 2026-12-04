using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Genera el ejecutable de Windows (x86_64) en Builds/Windows/UMBRAL.exe.
/// Desde el editor: menú UMBRAL > Construir build de Windows.
/// Desde la consola:
///   Unity.exe -batchmode -quit -projectPath . -executeMethod ConstruirBuild.Windows -logFile Builds/build.log
/// </summary>
public static class ConstruirBuild
{
    public const string Ruta = "Builds/Windows/UMBRAL.exe";
    const string EscenaPrincipal = "Assets/Scenes/SampleScene.unity";

    [MenuItem("UMBRAL/Construir build de Windows")]
    public static void Windows()
    {
        // SampleScene siempre va primero (índice 0): es la que se carga al abrir el juego
        var escenas = EditorBuildSettings.scenes
            .Where(s => s.enabled && s.path != EscenaPrincipal)
            .Select(s => s.path)
            .Prepend(EscenaPrincipal)
            .ToArray();

        Directory.CreateDirectory(Path.GetDirectoryName(Ruta));

        var opciones = new BuildPlayerOptions
        {
            scenes = escenas,
            locationPathName = Ruta,
            target = BuildTarget.StandaloneWindows64,   // Windows x86_64
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None,
        };

        BuildSummary resumen = BuildPipeline.BuildPlayer(opciones).summary;
        if (resumen.result == BuildResult.Succeeded)
        {
            Debug.Log($"Build lista: {Ruta} ({resumen.totalSize / (1024f * 1024f):0.0} MB, {resumen.totalTime.TotalSeconds:0} s)");
        }
        else
        {
            Debug.LogError($"La build falló: {resumen.result} ({resumen.totalErrors} errores). Revisa la consola.");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
