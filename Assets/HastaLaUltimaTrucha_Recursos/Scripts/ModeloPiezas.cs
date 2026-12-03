// Hasta la Última Trucha – Nuevos cuerpos para Kamil, Chalwa y las truchas.
// Son modelos por piezas (patas, hélices, cola) que mueve AnimacionSimple.
using System.Collections.Generic;
using UnityEngine;

public static class ModeloPiezas
{
    static readonly Dictionary<Color, Material> materiales = new Dictionary<Color, Material>();

    static Material Pintura(Color c)
    {
        if (materiales.TryGetValue(c, out Material m) && m != null) return m;
        m = new Material(MundoVivo.I.Mat(Color.white, 0.2f));
        m.SetTexture("_BaseMap", Resources.Load<Texture2D>("Modelos/Animales/animales_color"));
        m.SetColor("_BaseColor", c);
        materiales[c] = m;
        return m;
    }

    public static void PonerTodos()
    {
        foreach (SeguirJugador k in Object.FindObjectsByType<SeguirJugador>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Poner(k.gameObject, "kamil", Color.white);
        foreach (DronChalwa d in Object.FindObjectsByType<DronChalwa>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Poner(d.gameObject, "chalwa", Color.white);
        foreach (NadarTrucha t in Object.FindObjectsByType<NadarTrucha>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Poner(t.gameObject, "trucha", Color.white);
        // las truchas muertas se ven pálidas
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t != null && t.name == "Trucha_Muerta") Poner(t.gameObject, "trucha", new Color(0.72f, 0.76f, 0.68f), false);
    }

    public static bool Poner(GameObject ser, string modelo, Color color, bool seMueve = true)
    {
        GameObject pref = Resources.Load<GameObject>("Modelos/Animales/" + modelo);
        if (pref == null || MundoVivo.I == null || ser.transform.Find("Modelo_" + modelo) != null) return false;
        foreach (AnimacionSimple a in ser.GetComponentsInChildren<AnimacionSimple>(true)) a.enabled = false;
        foreach (MeshRenderer r in ser.GetComponentsInChildren<MeshRenderer>(true)) if (r.GetComponent<TextMesh>() == null) r.enabled = false;

        // las piezas viejas cambian de nombre para que nadie las confunda con las nuevas
        foreach (Transform t in ser.GetComponentsInChildren<Transform>(true))
            if (t != ser.transform && (t.name == "Cuerpo" || t.name == "Cola" || t.name.StartsWith("Pata_") || t.name.StartsWith("Helice_"))) t.name = "Viejo_" + t.name;

        GameObject raiz = new GameObject("Modelo_" + modelo);
        raiz.transform.SetParent(ser.transform, false);
        GameObject g = Object.Instantiate(pref, raiz.transform, false);
        foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
        {
            r.sharedMaterial = Pintura(color);
            // un eje derecho para cada pieza: así las patas y las hélices giran hacia donde deben
            GameObject eje = new GameObject(r.name);
            eje.transform.SetParent(raiz.transform, false);
            eje.transform.position = r.transform.position;
            r.transform.SetParent(eje.transform, true);
            r.name += "_malla";
        }
        if (seMueve) raiz.AddComponent<AnimacionSimple>();
        return true;
    }
}
