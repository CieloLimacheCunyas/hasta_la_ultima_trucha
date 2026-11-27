// Hasta la Última Trucha – Letras nítidas en la ventana Game.
// En pantallas con escala de Windows mayor a 100 %, Unity muestra el juego a 1.3x
// ("Low Resolution Aspect Ratios") y todo se ve borroso. Este script lo apaga solo
// cada vez que abres el proyecto y cada vez que das Play.
// También está en el menú: Hasta la Última Trucha > Letras nítidas.
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class LetrasNitidas
{
    static LetrasNitidas()
    {
        EditorApplication.delayCall += AplicarSinAviso;
        EditorApplication.playModeStateChanged += cambio =>
        {
            if (cambio == PlayModeStateChange.EnteredPlayMode) EditorApplication.delayCall += AplicarSinAviso;
        };
    }

    static void AplicarSinAviso() { Aplicar(); }

    [MenuItem("Hasta la Última Trucha/Letras nítidas", false, 20)]
    static void DesdeMenu()
    {
        if (Aplicar()) Debug.Log("Letras nítidas: listo (escala 1x).");
        else Debug.LogWarning("No se pudo cambiar solo. Hazlo a mano: Game > Free Aspect > desmarca \"Low Resolution Aspect Ratios\" y pon Scale en 1x.");
    }

    static bool Aplicar()
    {
        try
        {
            Type tipo = Type.GetType("UnityEditor.GameView,UnityEditor");
            if (tipo == null) return false;
            const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            bool algo = false;
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(tipo))
            {
                PropertyInfo baja = tipo.GetProperty("lowResolutionForAspectRatios", F);
                if (baja != null && baja.CanWrite && (bool)baja.GetValue(o)) { baja.SetValue(o, false); algo = true; }
                MethodInfo zoom = tipo.GetMethod("SnapZoom", F, null, new[] { typeof(float) }, null);
                if (zoom != null) { zoom.Invoke(o, new object[] { 1f }); algo = true; }
                ((EditorWindow)o).Repaint();
            }
            return algo;
        }
        catch (Exception)
        {
            return false;   // si Unity cambió algo por dentro, no rompe nada
        }
    }
}
