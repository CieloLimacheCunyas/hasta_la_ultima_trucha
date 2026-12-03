// Hasta la Última Trucha – Campamento minero y orillas del río con sus nuevos modelos:
// toldos, torre, excavadora, reflectores, puente colgante, totora, rocas y letreros.
using System.Collections.Generic;
using UnityEngine;

public static class ZonasNuevas
{
    static readonly Dictionary<string, Material> pinturas = new Dictionary<string, Material>();

    static Material Pintura(string carpeta)
    {
        if (pinturas.TryGetValue(carpeta, out Material m) && m != null) return m;
        m = new Material(MundoVivo.I.Mat(Color.white, 0.12f));
        m.SetTexture("_BaseMap", Resources.Load<Texture2D>("Modelos/" + carpeta + "/" + carpeta.ToLower() + "_color"));
        m.SetColor("_BaseColor", Color.white);
        pinturas[carpeta] = m;
        return m;
    }

    static float Suelo(float x, float z)
    {
        Terrain t = Terrain.activeTerrain;
        return t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y;
    }

    static GameObject Objeto(string carpeta, string nombre, Vector3 pos, float giro, Transform padre, float escala = 1f)
    {
        GameObject pref = Resources.Load<GameObject>("Modelos/" + carpeta + "/" + nombre);
        if (pref == null) return null;
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(padre, false);
        g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, giro, 0f));
        g.transform.localScale = Vector3.one * escala;
        foreach (Renderer r in Object.Instantiate(pref, g.transform, false).GetComponentsInChildren<Renderer>()) r.sharedMaterial = Pintura(carpeta);
        return g;
    }

    static void Choque(GameObject g, Vector3 centro, Vector3 tam)
    {
        if (g == null) return;
        BoxCollider b = g.AddComponent<BoxCollider>();
        b.center = centro; b.size = tam;
    }

    // ---------- campamento minero ----------
    public static void Mina(Transform zonas, Transform raiz)
    {
        if (MundoVivo.I == null || Resources.Load<GameObject>("Modelos/Mina/carpa") == null) return;
        foreach (Transform t in zonas.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("Carpa_") && t.Find("Lona") != null)
            {
                Transform lona = t.Find("Lona");
                foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) r.enabled = false;
                foreach (Collider c in t.GetComponentsInChildren<Collider>()) c.enabled = false;   // el toldo es abierto: se puede pasar por debajo
                Vector3 p = new Vector3(lona.position.x, Suelo(lona.position.x, lona.position.z), lona.position.z);
                float giro = lona.eulerAngles.y + 180f;
                Objeto("Mina", "carpa", p, giro, raiz, 1.15f);
                // bidones debajo del toldo: sirven para esconderse agachada
                Quaternion q = Quaternion.Euler(0f, giro, 0f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 b = p + q * new Vector3(-1.6f + i * 0.75f, 0f, -0.6f + (i % 2) * 0.35f);
                    Choque(Objeto("Mina", "bidon", b, i * 70f, raiz, 1.15f), new Vector3(0f, 0.46f, 0f), new Vector3(0.6f, 0.92f, 0.6f));
                }
            }
            else if (t.name == "Bidon_Cianuro" || t.name == "Generador")
            {
                MeshRenderer r = t.GetComponent<MeshRenderer>();
                if (r == null || !r.enabled) continue;
                r.enabled = false;
                Vector3 p = new Vector3(t.position.x, r.bounds.min.y, t.position.z);
                if (t.name == "Generador") Objeto("Mina", "generador", p, t.eulerAngles.y, raiz, 1.15f);
                else Objeto("Mina", "bidon", p, t.position.x * 40f, raiz, 1.3f);
            }
        }
        Choque(Objeto("Mina", "torre_vigia", P(274f, 283f), 200f, raiz), new Vector3(0f, 1.6f, 0f), new Vector3(2.4f, 3.2f, 2.4f));
        Choque(Objeto("Mina", "excavadora", P(322f, 285f), 235f, raiz, 1.2f), new Vector3(0f, 1f, 0f), new Vector3(2.1f, 2f, 3.4f));
        Choque(Objeto("Mina", "letrero_mina", P(270f, 261f), 224f, raiz, 1.4f), new Vector3(0f, 0.8f, 0f), new Vector3(1.2f, 1.6f, 0.2f));
        foreach (Vector3 p in new[] { P(289f, 281f), P(303f, 282f) })
        {
            GameObject g = Objeto("Mina", "reflector", p, 180f, raiz);
            if (g == null) continue;
            Choque(g, new Vector3(0f, 2f, 0f), new Vector3(0.5f, 4f, 0.5f));
            Light l = new GameObject("Luz").AddComponent<Light>();
            l.transform.SetParent(g.transform, false);
            l.transform.localPosition = new Vector3(0f, 3.7f, 0.8f);
            l.type = LightType.Point; l.range = 15f; l.intensity = 6f; l.color = new Color(1f, 0.86f, 0.6f); l.shadows = LightShadows.None;
        }
    }

    static Vector3 P(float x, float z) => new Vector3(x, Suelo(x, z), z);

    // ---------- río ----------
    static float CentroRio(float z) => (0.5f + 0.13f * Mathf.Sin(z / 400f * Mathf.PI * 2.2f + 0.3f)) * 400f;

    /// Dónde termina el agua hacia un lado del río (la orilla).
    static float Orilla(MundoVivo m, float z, float lado)
    {
        float x = CentroRio(z);
        for (float d = 0f; d < 26f; d += 0.5f) if (!m.HayAgua(x + d * lado, z)) return x + d * lado;
        return x + 12f * lado;
    }

    public static void Rio(MundoVivo m)
    {
        if (Resources.Load<GameObject>("Modelos/Rio/totora") == null) return;
        Transform raiz = new GameObject("Rio_Adornos").transform;
        raiz.SetParent(m.transform, false);
        var az = new System.Random(77);
        float R(float a, float b) => a + (float)az.NextDouble() * (b - a);

        // totora y rocas en las dos orillas, juntas por zonas para que se dibujen rápido
        var totora = new List<CombineInstance>(); var rocas = new List<CombineInstance>();
        for (float z = 24f; z < 380f; z += 2.4f)
            foreach (float lado in new[] { -1f, 1f })
            {
                if (Mathf.Abs(z - 232f) < 3.5f) continue;   // ahí va el puente
                if (R(0f, 1f) < 0.55f)
                {
                    int n = az.Next(1, 4);
                    for (int i = 0; i < n; i++) Sumar(totora, "totora", m, Orilla(m, z, lado) - lado * R(0.2f, 2.2f), z + R(-1f, 1f), R(0f, 360f), R(0.7f, 1.15f));
                }
                if (R(0f, 1f) < 0.3f) Sumar(rocas, "roca_" + "abc"[az.Next(0, 3)], m, Orilla(m, z, lado) + lado * R(-1.5f, 1.2f), z, R(0f, 360f), R(0.6f, 1.7f));
            }
        Juntar("Totora", totora, 30, raiz); Juntar("Rocas_Rio", rocas, 30, raiz);

        Objeto("Rio", "letrero_agua", P(Orilla(m, 176f, -1f) - 2.5f, 176f), 250f, raiz, 1.3f);
        Objeto("Rio", "letrero_agua", P(Orilla(m, 212f, -1f) - 2.5f, 212f), 230f, raiz, 1.3f);
        Objeto("Rio", "bote", P(Orilla(m, 150f, -1f) - 1.8f, 150f), 25f, raiz, 1.2f);
        Puente(m, 232f, raiz);
    }

    static void Sumar(List<CombineInstance> lista, string nombre, MundoVivo m, float x, float z, float giro, float escala)
    {
        GameObject pref = Resources.Load<GameObject>("Modelos/Rio/" + nombre);
        if (pref == null) return;
        Matrix4x4 sitio = Matrix4x4.TRS(new Vector3(x, Suelo(x, z) - 0.08f, z), Quaternion.Euler(0f, giro, 0f), Vector3.one * escala);
        foreach (MeshFilter f in pref.GetComponentsInChildren<MeshFilter>())
            if (f.sharedMesh.isReadable) lista.Add(new CombineInstance { mesh = f.sharedMesh, transform = sitio * f.transform.localToWorldMatrix });
    }

    /// Cambia los árboles por alisos y eucaliptos, agrupados por zona para que se dibujen rápido.
    /// Los troncos conservan su choque. Devuelve false si faltan los modelos.
    public static bool Arboles(Transform raiz)
    {
        if (Resources.Load<GameObject>("Modelos/Rio/aliso") == null) return false;
        const float Zona = 65f;
        var az = new System.Random(19);
        float R(float a, float b) => a + (float)az.NextDouble() * (b - a);
        Color[] tonos = { Color.white, new Color(0.84f, 0.95f, 0.8f), new Color(1f, 0.96f, 0.72f) };
        var grupos = new Dictionary<string, List<CombineInstance>>();
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (!t.name.StartsWith("Arbol") || t.Find("Tronco") == null) continue;
            foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = false;
            string clave = Mathf.FloorToInt(t.position.x / Zona) + "_" + Mathf.FloorToInt(t.position.z / Zona) + "_" + az.Next(0, tonos.Length);
            if (!grupos.TryGetValue(clave, out List<CombineInstance> lista)) grupos[clave] = lista = new List<CombineInstance>();
            GameObject pref = Resources.Load<GameObject>("Modelos/Rio/" + (R(0f, 1f) < 0.3f ? "eucalipto" : "aliso"));
            Matrix4x4 sitio = Matrix4x4.TRS(new Vector3(t.position.x, Suelo(t.position.x, t.position.z) - 0.15f, t.position.z), Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(1f, R(0.9f, 1.15f), 1f) * R(0.9f, 1.4f));
            foreach (MeshFilter f in pref.GetComponentsInChildren<MeshFilter>())
                if (f.sharedMesh.isReadable) lista.Add(new CombineInstance { mesh = f.sharedMesh, transform = sitio * f.transform.localToWorldMatrix });
        }
        foreach (var g in grupos)
        {
            int antes = raiz.childCount;
            Juntar("Bosque", g.Value, 400, raiz);
            Color c = tonos[int.Parse(g.Key.Substring(g.Key.LastIndexOf('_') + 1))];
            if (!pinturas.TryGetValue("Bosque" + c, out Material m) || m == null) { m = new Material(Pintura("Rio")); m.SetColor("_BaseColor", c); pinturas["Bosque" + c] = m; }
            for (int i = antes; i < raiz.childCount; i++) raiz.GetChild(i).GetComponent<MeshRenderer>().sharedMaterial = m;
        }
        return true;
    }

    static void Juntar(string nombre, List<CombineInstance> lista, int porZona, Transform raiz)
    {
        for (int i = 0; i < lista.Count; i += porZona)
        {
            Mesh malla = new Mesh { name = nombre, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            malla.CombineMeshes(lista.GetRange(i, Mathf.Min(porZona, lista.Count - i)).ToArray(), true, true);
            GameObject g = new GameObject(nombre);
            g.transform.SetParent(raiz, false);
            g.AddComponent<MeshFilter>().sharedMesh = malla;
            g.AddComponent<MeshRenderer>().sharedMaterial = Pintura("Rio");
        }
    }

    /// Puente colgante de orilla a orilla: se puede cruzar sin tocar el agua.
    static void Puente(MundoVivo m, float z, Transform raiz)
    {
        float x0 = Orilla(m, z, -1f) - 1.5f, x1 = Orilla(m, z, 1f) + 1.5f;
        // se apoya donde la orilla ya es firme
        for (int i = 0; i < 12 && Suelo(x0 - 0.5f, z) > Suelo(x0, z) + 0.08f; i++) x0 -= 0.5f;
        for (int i = 0; i < 12 && Suelo(x1 + 0.5f, z) > Suelo(x1, z) + 0.08f; i++) x1 += 0.5f;
        Vector3 a = P(x0, z), b = P(x1, z);
        Vector3 dir = (b - a).normalized;
        float largo = Vector3.Distance(a, b);
        int tramos = Mathf.Max(1, Mathf.RoundToInt(largo / 14f));
        float paso = largo / tramos;
        for (int i = 0; i < tramos; i++)
        {
            GameObject g = Objeto("Rio", "puente_colgante", a + dir * paso * (i + 0.5f), 0f, raiz);
            if (g == null) return;
            g.transform.localScale = new Vector3(paso / 13.9f, 1f, 1.3f);
            g.transform.rotation = Quaternion.FromToRotation(Vector3.right, dir);

            // a qué altura están los tablones dentro del modelo (los extremos son lo más alto)
            float tabla = 0f;
            foreach (MeshFilter mf in g.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh.isReadable) continue;
                MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                Physics.SyncTransforms();
                for (float k = -0.46f; k <= 0.46f; k += 0.02f)
                {
                    Vector3 q = g.transform.TransformPoint(new Vector3(k * 13.9f, 3f, 0f));
                    if (mc.Raycast(new Ray(q, -g.transform.up), out RaycastHit h, 6f)) tabla = Mathf.Max(tabla, g.transform.InverseTransformPoint(h.point).y);
                }
                Object.DestroyImmediate(mc);
            }
            g.transform.position += Vector3.up * (0.05f - tabla);
            // piso firme y barandas: no se puede caer entre los tablones
            Choque(g, new Vector3(0f, tabla - 0.2f, 0f), new Vector3(14.2f, 0.2f, 1.6f));
            Choque(g, new Vector3(0f, tabla + 0.5f, 0.8f), new Vector3(13.9f, 1.2f, 0.1f));
            Choque(g, new Vector3(0f, tabla + 0.5f, -0.8f), new Vector3(13.9f, 1.2f, 0.1f));
        }
        Physics.SyncTransforms();
        Debug.Log("Puente de " + a + " a " + b);
    }
}
