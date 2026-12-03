// Hasta la Última Trucha – Hace que el juego corra fluido en el navegador:
// junta piezas para dibujarlas de una sola vez y no dibuja lo pequeño que está lejos.
using System.Collections.Generic;
using UnityEngine;

public static class Fusion
{
    static Material pintura;
    static readonly Dictionary<(Mesh, Color), Mesh> tenidas = new Dictionary<(Mesh, Color), Mesh>();

    /// Material que lee el color de los vértices (null si el navegador no lo soporta).
    public static Material Pintura
    {
        get
        {
            if (pintura != null) return pintura;
            Shader s = Resources.Load<Shader>("ColorVertice");
            if (s != null && s.isSupported) pintura = new Material(s) { name = "ColorVertice" };
            return pintura;
        }
    }

    /// La misma malla, con el color guardado en sus vértices.
    public static Mesh Tenida(Mesh m, Color c)
    {
        var clave = (m, c);
        if (tenidas.TryGetValue(clave, out Mesh t) && t != null) return t;
        t = Object.Instantiate(m);
        var col = new Color[m.vertexCount];
        Color lineal = c.linear;
        for (int i = 0; i < col.Length; i++) col[i] = lineal;
        t.colors = col; t.uv = null; t.tangents = null;
        tenidas[clave] = t;
        return t;
    }

    /// Une las piezas de un animal. 'moviles' son las partes que se mueven solas (cuello, patas, alas).
    public static void Animal(Transform raiz, params Transform[] moviles)
    {
        if (raiz == null || Pintura == null) return;
        var grupos = new Dictionary<Transform, List<CombineInstance>>();
        var usadas = new List<GameObject>();
        bool sombra = false;
        foreach (MeshFilter f in raiz.GetComponentsInChildren<MeshFilter>(true))
        {
            MeshRenderer r = f.GetComponent<MeshRenderer>();
            if (r == null || !r.enabled || f.sharedMesh == null || !f.sharedMesh.isReadable) continue;
            Material m = r.sharedMaterial;
            if (m == null || !m.HasProperty("_BaseColor") || m.IsKeywordEnabled("_EMISSION")) continue;
            Transform dueno = raiz;
            for (Transform t = f.transform; t != null && t != raiz; t = t.parent)
                if (System.Array.IndexOf(moviles, t) >= 0) { dueno = t; break; }
            if (!grupos.TryGetValue(dueno, out List<CombineInstance> lista)) grupos[dueno] = lista = new List<CombineInstance>();
            lista.Add(new CombineInstance { mesh = Tenida(f.sharedMesh, m.GetColor("_BaseColor")), transform = dueno.worldToLocalMatrix * f.transform.localToWorldMatrix });
            sombra |= r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off;
            r.enabled = false;
        }
        foreach (var g in grupos) Objeto(g.Key.name + "_Unido", g.Value, g.Key, sombra);
    }

    public static GameObject Objeto(string nombre, List<CombineInstance> piezas, Transform padre, bool sombra)
    {
        Mesh m = new Mesh { name = nombre, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        m.CombineMeshes(piezas.ToArray(), true, true);
        GameObject o = new GameObject(nombre);
        o.transform.SetParent(padre, false);
        o.AddComponent<MeshFilter>().sharedMesh = m;
        MeshRenderer r = o.AddComponent<MeshRenderer>();
        r.sharedMaterial = Pintura;
        r.shadowCastingMode = sombra ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        return o;
    }

    // ---------- lo pequeño y lejano no se dibuja ----------
    const int Cerca = 20, Medio = 21, Lejos = 22;
    static readonly string[] SiempreVisible = { "Marcador", "Ficha", "Faro", "Flecha", "Cono", "Icono", "Meta", "Portal", "Banderin", "Agua", "Rio", "Huella", "Ocin", "Luz", "Distancia" };

    /// Menos de 1 = dibuja menos lejos (lo usa CalidadAutomatica).
    public static float Alcance = 1f;

    public static void PonerDistancias()
    {
        Camera c = Camera.main;
        if (c == null) return;
        float[] d = new float[32];
        d[Cerca] = 42f * Alcance; d[Medio] = 85f * Alcance; d[Lejos] = 150f * Alcance;
        c.layerCullDistances = d;
        c.layerCullSpherical = true;
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r.gameObject.layer != 0 || r is ParticleSystemRenderer || r is LineRenderer) continue;
            if (r.GetComponentInParent<JugadorValeria>(true) != null || r.GetComponentInParent<DronChalwa>(true) != null) continue;
            bool ver = false;
            for (Transform t = r.transform; t != null && !ver; t = t.parent)
                foreach (string s in SiempreVisible) if (t.name.StartsWith(s)) { ver = true; break; }
            if (ver) continue;
            float tam = r.bounds.size.magnitude;
            if (tam < 1.3f) r.gameObject.layer = Cerca;
            else if (tam < 3.2f) r.gameObject.layer = Medio;
            else if (tam < 9f) r.gameObject.layer = Lejos;
        }
    }
}
