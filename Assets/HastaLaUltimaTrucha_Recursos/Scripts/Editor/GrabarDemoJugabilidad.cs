// Hasta la Última Trucha – Menú para grabar la demo de jugabilidad (solo en el Editor).
// Pone la vista Game en 1920x1080, deja la señal para DemoJugabilidad y entra a Play.
// También arranca solo si aparece el archivo Capturas_Demo/INICIAR_DEMO.txt.
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class GrabarDemoJugabilidad
{
    static double siguiente;

    static GrabarDemoJugabilidad()
    {
        EditorApplication.update += Vigilar;
    }

    static void Vigilar()
    {
        if (EditorApplication.timeSinceStartup < siguiente || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        siguiente = EditorApplication.timeSinceStartup + 1.0;
        string pedido = Path.Combine(DemoJugabilidad.Carpeta, "INICIAR_DEMO.txt");
        if (!File.Exists(pedido)) return;
        string niveles = File.ReadAllText(pedido).Trim();
        try { File.Delete(pedido); } catch { }
        Empezar(string.IsNullOrEmpty(niveles) ? "1,2,3,4,6,8,10,14,20" : niveles);
    }

    [MenuItem("Hasta la Última Trucha/Grabar demo de jugabilidad")]
    static void Grabar() => Empezar("1,2,3,4,6,8,10,14,20");

    [MenuItem("Hasta la Última Trucha/Grabar prueba corta (nivel 1)")]
    static void Prueba() => Empezar("1");

    static void Empezar(string niveles)
    {
        if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        Directory.CreateDirectory(DemoJugabilidad.Carpeta);
        File.WriteAllText(DemoJugabilidad.Bandera, "niveles=" + niveles + "\ncalidad=88\n");
        PonerResolucion(1920, 1080);
        Debug.Log("[DemoJugabilidad] Grabando niveles " + niveles + ". Los cuadros quedan en " + DemoJugabilidad.Carpeta);
        EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
    }

    /// La vista Game a una resolución fija (si no existe, la crea).
    static void PonerResolucion(int w, int h)
    {
        try
        {
            Assembly asm = typeof(Editor).Assembly;
            Type tSizes = asm.GetType("UnityEditor.GameViewSizes");
            Type tSingle = typeof(ScriptableSingleton<>).MakeGenericType(tSizes);
            object inst = tSingle.GetProperty("instance").GetValue(null);
            object grupoTipo = tSizes.GetProperty("currentGroupType").GetValue(inst);
            object grupo = tSizes.GetMethod("GetGroup").Invoke(inst, new[] { grupoTipo });
            Type tGrupo = grupo.GetType();
            int total = (int)tGrupo.GetMethod("GetTotalCount").Invoke(grupo, null);
            int idx = -1;
            for (int i = 0; i < total; i++)
            {
                object s = tGrupo.GetMethod("GetGameViewSize").Invoke(grupo, new object[] { i });
                Type ts = s.GetType();
                int sw = (int)ts.GetProperty("width").GetValue(s);
                int sh = (int)ts.GetProperty("height").GetValue(s);
                string tipo = ts.GetProperty("sizeType").GetValue(s).ToString();
                if (sw == w && sh == h && tipo == "FixedResolution") { idx = i; break; }
            }
            if (idx < 0)
            {
                Type tSize = asm.GetType("UnityEditor.GameViewSize");
                Type tTipo = asm.GetType("UnityEditor.GameViewSizeType");
                ConstructorInfo ctor = tSize.GetConstructor(new[] { tTipo, typeof(int), typeof(int), typeof(string) });
                object nuevo = ctor.Invoke(new object[] { Enum.Parse(tTipo, "FixedResolution"), w, h, "Demo " + w + "x" + h });
                tGrupo.GetMethod("AddCustomSize").Invoke(grupo, new[] { nuevo });
                idx = total;
            }
            Type tGV = asm.GetType("UnityEditor.GameView");
            EditorWindow gv = EditorWindow.GetWindow(tGV);
            BindingFlags bf = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo prop = tGV.GetProperty("selectedSizeIndex", bf);
            if (prop != null && prop.CanWrite) prop.SetValue(gv, idx);
            else
            {
                MethodInfo m = tGV.GetMethod("SizeSelectionCallback", bf);
                if (m != null) m.Invoke(gv, new object[] { idx, null });
            }
            Debug.Log("[DemoJugabilidad] Vista Game en " + w + "x" + h + " (opción " + idx + ").");
        }
        catch (Exception e)
        {
            Debug.LogWarning("[DemoJugabilidad] No pude poner la vista Game en " + w + "x" + h + ": " + e.Message);
        }
    }
}
