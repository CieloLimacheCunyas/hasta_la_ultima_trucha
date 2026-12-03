// Hasta la Última Trucha – Pariahuanca: iglesia, pileta, mercado, plaza empedrada y banderines,
// y casas de adobe blanco con techo de teja. Las casas conservan sus paredes, interiores y pistas.
// Se arma al dar Play, antes de los niveles, para que las misiones busquen lugares libres.
using System.Collections.Generic;
using UnityEngine;

public static class PuebloNuevo
{
    const float PlazaX = 95.5f, PlazaZ = 66f, PlazaRadio = 14.5f;

    static Transform raiz;
    static Material molde, modelo;
    static bool listo;

    /// ¿Está dentro de la plaza empedrada? (ahí no crece pasto)
    public static bool EnPlaza(float x, float z, float margen = 0f)
    {
        if (!listo) return false;
        float dx = x - PlazaX, dz = z - PlazaZ;
        return dx * dx + dz * dz < (PlazaRadio + margen) * (PlazaRadio + margen);
    }

    static float Suelo(float x, float z)
    {
        Terrain t = Terrain.activeTerrain;
        return t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y;
    }

    static Material Color_(Color c, float liso = 0.08f)
    {
        Material m = new Material(molde);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
        if (m.HasProperty("_BaseMap")) { m.SetTextureScale("_BaseMap", Vector2.one); m.SetTextureOffset("_BaseMap", Vector2.zero); }
        if (m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
        m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", liso);
        return m;
    }

    public static void Construir(Transform zonas)
    {
        listo = false;
        if (Terrain.activeTerrain == null) return;
        var casas = new List<Transform>();
        foreach (Transform t in zonas.GetComponentsInChildren<Transform>(true))
            if ((t.name.StartsWith("Casa_") || t.name == "Radio_Pariahuanca" || t.name == "Local_Comunal") && t.Find("Pared_Fondo") != null) casas.Add(t);
        if (casas.Count == 0) return;
        molde = casas[0].Find("Pared_Fondo").GetComponent<Renderer>().sharedMaterial;
        modelo = Color_(Color.white);
        Texture2D tex = Resources.Load<Texture2D>("Modelos/Pueblo/pueblo_color");
        if (tex == null) return;
        modelo.SetTexture("_BaseMap", tex);
        modelo.SetTextureScale("_BaseMap", Vector2.one);
        modelo.SetTextureOffset("_BaseMap", Vector2.zero);

        raiz = new GameObject("Pueblo_Nuevo").transform;
        Vector3 centro = new Vector3(PlazaX, Suelo(PlazaX, PlazaZ), PlazaZ);
        for (int i = 0; i < casas.Count; i++) Fachada(casas[i], i);
        Vector3 iglesia = LugarIglesia(centro);
        Iglesia(iglesia, centro);
        Pileta(new Vector3(95f, 0f, 77.5f));
        Puesto(new Vector3(87.6f, 0f, 69f), centro);
        Puesto(new Vector3(84.5f, 0f, 60.5f), centro);
        Puesto(new Vector3(104.8f, 0f, 72.2f), centro);
        Camioneta(zonas);
        Plaza();
        Banderines(casas);
        ZonasNuevas.Mina(zonas, raiz);
        Physics.SyncTransforms();
        listo = true;
    }

    static GameObject Modelo(string nombre, Vector3 pos, Quaternion rot)
    {
        GameObject pref = Resources.Load<GameObject>("Modelos/Pueblo/" + nombre);
        if (pref == null) return null;
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(raiz, false);
        g.transform.SetPositionAndRotation(pos, rot);
        GameObject m = Object.Instantiate(pref, g.transform, false);
        foreach (Renderer r in m.GetComponentsInChildren<Renderer>()) r.sharedMaterial = modelo;
        return g;
    }

    static void Choque(GameObject g, Vector3 centro, Vector3 tam)
    {
        BoxCollider b = g.AddComponent<BoxCollider>();
        b.center = centro; b.size = tam;
    }

    static Quaternion Hacia(Vector3 desde, Vector3 a)
    {
        Vector3 d = a - desde; d.y = 0f;
        return Quaternion.LookRotation(d);
    }

    static GameObject Caja(string nombre, Transform padre, Vector3 local, Vector3 escala, Material m, Mesh cubo)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(padre, false);
        g.transform.localPosition = local; g.transform.localScale = escala;
        g.AddComponent<MeshFilter>().sharedMesh = cubo;
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    // ---------- casas ----------
    static Material cal, madera, celeste;
    static readonly Color[] Zocalos =
    {
        new Color(0.12f, 0.31f, 0.47f), new Color(0.72f, 0.36f, 0.2f), new Color(0.82f, 0.6f, 0.24f), new Color(0.36f, 0.5f, 0.23f),
    };

    static void Fachada(Transform casa, int n)
    {
        if (cal == null)
        {
            cal = Color_(new Color(0.93f, 0.88f, 0.78f)); madera = Color_(new Color(0.42f, 0.28f, 0.17f)); celeste = Color_(new Color(0.4f, 0.66f, 0.76f));
        }
        Transform fondo = casa.Find("Pared_Fondo"), izq = casa.Find("Pared_Izq");
        if (izq == null) return;
        float w = fondo.localScale.x, h = fondo.localScale.y, d = izq.localScale.z;
        Mesh cubo = fondo.GetComponent<MeshFilter>().sharedMesh;
        Material zocalo = Color_(Zocalos[n % Zocalos.Length]);

        var paredes = new List<Transform>();
        foreach (Transform t in casa)
        {
            Renderer r = t.GetComponent<Renderer>();
            if (r == null) continue;
            if (t.name.StartsWith("Pared_")) { r.sharedMaterial = cal; paredes.Add(t); }
            else if (t.name == "Dintel" || t.name.StartsWith("Timpano")) r.sharedMaterial = cal;
            else if (t.name.StartsWith("Techo_")) r.sharedMaterial = madera;   // queda como cielo raso
        }
        foreach (Transform p in paredes)
            Caja("Zocalo", casa, new Vector3(p.localPosition.x, 0.4f, p.localPosition.z),
                 new Vector3(p.localScale.x + 0.06f, 0.8f, p.localScale.z + 0.06f), zocalo, cubo);

        float alza = Mathf.Max(1f, d / 7f);
        // techo de teja y los triángulos de los costados
        GameObject techo = Modelo("techo_teja", casa.TransformPoint(new Vector3(0f, h, 0f)), casa.rotation * Quaternion.Euler(0f, 90f, 0f));
        // la cumbrera va a lo ancho de la casa, con un poco de alero
        if (techo != null) techo.transform.localScale = new Vector3((d + 1.2f) / 9f, alza, (w + 1f) / 7.9f);
        Mesh m = new Mesh { name = "Hastial" };
        float x = w / 2f + 0.1f, z = d / 2f + 0.1f;
        m.vertices = new[] { new Vector3(x, 0, -z), new Vector3(x, 0, z), new Vector3(x, 2.15f * alza, 0), new Vector3(-x, 0, -z), new Vector3(-x, 0, z), new Vector3(-x, 2.15f * alza, 0) };
        m.triangles = new[] { 0, 2, 1, 3, 4, 5 };
        m.RecalculateNormals(); m.RecalculateBounds();
        Caja("Hastial", casa, new Vector3(0f, h, 0f), Vector3.one, cal, m);

        // marco de la puerta y ventanas con balcón
        float f = d / 2f;
        Caja("Marco", casa, new Vector3(-0.97f, 1.3f, f), new Vector3(0.16f, 2.6f, 0.42f), celeste, cubo);
        Caja("Marco", casa, new Vector3(0.97f, 1.3f, f), new Vector3(0.16f, 2.6f, 0.42f), celeste, cubo);
        Caja("Marco", casa, new Vector3(0f, 2.66f, f), new Vector3(2.1f, 0.16f, 0.42f), celeste, cubo);
        foreach (float lado in new[] { -1f, 1f })
        {
            GameObject v = Modelo("puerta_ventana", Vector3.zero, casa.rotation);
            if (v == null) break;
            Renderer ventana = null;
            foreach (Renderer r in v.GetComponentsInChildren<Renderer>())
                if (r.name.Contains("Ventana")) ventana = r; else r.gameObject.SetActive(false);
            if (ventana == null) { Object.Destroy(v); break; }
            Vector3 lugar = casa.TransformPoint(new Vector3(lado * (0.9f + w / 2f) * 0.5f, 1.85f, f + 0.36f));
            Vector3 c = ventana.transform.TransformPoint(ventana.GetComponent<MeshFilter>().sharedMesh.bounds.center);
            v.transform.position += lugar - c;
        }
    }

    // ---------- edificios y objetos ----------
    /// El sitio más plano alrededor de la plaza donde la iglesia entra sin chocar con nada.
    static Vector3 LugarIglesia(Vector3 centro)
    {
        Vector3 mejor = centro + new Vector3(0f, 0f, 30f); float nota = 999f;
        for (float r = 21f; r <= 46f; r += 1f)
            for (float a = 0f; a < 360f; a += 4f)
            {
                Vector3 p = centro + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                Quaternion rot = Hacia(p, centro);
                float alto = -999f, bajo = 999f;
                for (int x = -1; x <= 1; x++)
                    for (int z = -1; z <= 1; z++)
                    {
                        Vector3 q = p + rot * new Vector3(x * 4.6f, 0f, z * 7f);
                        float y = Suelo(q.x, q.z); alto = Mathf.Max(alto, y); bajo = Mathf.Min(bajo, y);
                    }
                float n = (alto - bajo) * 4f + (r - 21f) * 0.12f + Mathf.Abs(alto - centro.y);
                if (n >= nota) continue;
                bool libre = true;
                foreach (Collider c in Physics.OverlapBox(new Vector3(p.x, alto + 3.2f, p.z), new Vector3(5.4f, 2.6f, 7.8f), rot, ~0, QueryTriggerInteraction.Ignore))
                    if (!(c is TerrainCollider) && !c.CompareTag("Player") && c.GetComponentInParent<Caminante>() == null && !c.name.StartsWith("Tronco")) { libre = false; break; }
                if (!libre) continue;
                nota = n; mejor = p;
            }
        Debug.Log("Iglesia en " + mejor + " nota " + nota);
        return mejor;
    }

    static void Iglesia(Vector3 p, Vector3 centro)
    {
        Quaternion rot = Hacia(p, centro);
        float alto = -999f, bajo = 999f;
        foreach (float x in new[] { -4.6f, 0f, 4.6f })
            foreach (float z in new[] { -7f, 0f, 7f })
            {
                Vector3 q = p + rot * new Vector3(x, 0f, z);
                float y = Suelo(q.x, q.z); alto = Mathf.Max(alto, y); bajo = Mathf.Min(bajo, y);
            }
        // los árboles que estaban en ese lugar se quitan
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name.StartsWith("Arbol"))
            {
                Vector3 l = Quaternion.Inverse(rot) * (t.position - p);
                if (Mathf.Abs(l.x) < 7f && Mathf.Abs(l.z) < 10f) t.gameObject.SetActive(false);
            }
        p.y = alto + 0.05f;
        GameObject g = Modelo("iglesia", p, rot);
        if (g == null) return;
        Choque(g, new Vector3(0f, 3f, 0f), new Vector3(9.2f, 6f, 14.1f));
        // base de piedra: tapa el hueco si el terreno está inclinado
        Mesh cubo = molde != null ? CuboDe() : null;
        Material piedra = Color_(new Color(0.95f, 0.92f, 0.86f));
        piedra.SetTexture("_BaseMap", Empedrado()); piedra.SetTextureScale("_BaseMap", new Vector2(4f, 1.2f));
        if (cubo != null) Caja("Base", g.transform, new Vector3(0f, -(alto - bajo) / 2f - 0.2f, 0f), new Vector3(10f, alto - bajo + 0.5f, 14.9f), piedra, cubo);
    }

    static Mesh cuboGuardado;
    static Mesh CuboDe()
    {
        if (cuboGuardado == null)
        {
            GameObject t = GameObject.Find("Pared_Fondo");
            if (t != null) cuboGuardado = t.GetComponent<MeshFilter>().sharedMesh;
        }
        return cuboGuardado;
    }

    static void Pileta(Vector3 p)
    {
        p.y = Suelo(p.x, p.z);
        GameObject g = Modelo("pileta", p, Quaternion.identity);
        if (g == null) return;
        Choque(g, new Vector3(0f, 0.6f, 0f), new Vector3(3.2f, 1.2f, 3.2f));
        // agua de manantial: limpia desde el principio
        const int n = 20;
        var v = new Vector3[n + 1]; var tri = new int[n * 3];
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n;
            v[i + 1] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.5f;
            tri[i * 3] = 0; tri[i * 3 + 1] = (i + 1) % n + 1; tri[i * 3 + 2] = i + 1;
        }
        Mesh m = new Mesh { name = "Agua_Pileta", vertices = v, triangles = tri };
        m.RecalculateNormals(); m.RecalculateBounds();
        Caja("Agua_Pileta", g.transform, new Vector3(0f, 0.5f, 0f), Vector3.one, Color_(new Color(0.25f, 0.72f, 0.69f, 0.8f), 0.9f), m);
    }

    static void Puesto(Vector3 p, Vector3 centro)
    {
        p.y = Suelo(p.x, p.z);
        GameObject g = Modelo("puesto_mercado", p, Hacia(p, centro));
        if (g != null) Choque(g, new Vector3(0f, 0.6f, 0f), new Vector3(2.8f, 1.2f, 1.5f));
    }

    static void Camioneta(Transform zonas)
    {
        Transform vieja = null;
        foreach (Transform t in zonas.GetComponentsInChildren<Transform>(true)) if (t.name == "Camioneta_OEFA") { vieja = t; break; }
        if (vieja == null) return;
        Transform caja = vieja.Find("Carroceria");
        Vector3 p = caja != null ? caja.position : new Vector3(104f, 0f, 58f);
        p.y = Suelo(p.x, p.z);
        if (Modelo("camioneta_oefa", p, caja != null ? caja.rotation : Quaternion.Euler(0f, 20f, 0f)) == null) return;
        foreach (Renderer r in vieja.GetComponentsInChildren<Renderer>()) r.enabled = false;   // los choques se quedan
    }

    // ---------- plaza ----------
    static void Plaza()
    {
        const int anillos = 14, n = 56;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int a = 0; a <= anillos; a++)
            for (int i = 0; i < n; i++)
            {
                float ang = i * Mathf.PI * 2f / n, r = PlazaRadio * a / anillos;
                if (a == anillos) r += Mathf.Sin(ang * 7f) * 0.25f + Mathf.Sin(ang * 13f) * 0.2f;
                float x = PlazaX + Mathf.Cos(ang) * r, z = PlazaZ + Mathf.Sin(ang) * r;
                v.Add(new Vector3(x, Suelo(x, z) + 0.04f, z)); uv.Add(new Vector2(x, z) / 4f);
                if (a == anillos) continue;
                int p = a * n + i, q = a * n + (i + 1) % n;
                tri.Add(p); tri.Add(q); tri.Add(p + n);
                tri.Add(q); tri.Add(q + n); tri.Add(p + n);
            }
        Mesh m = new Mesh { name = "Plaza" };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        Material mat = Color_(Color.white, 0.15f);
        mat.SetTexture("_BaseMap", Empedrado());
        mat.SetTextureScale("_BaseMap", Vector2.one);
        Caja("Plaza_Empedrada", raiz, Vector3.zero, Vector3.one, mat, m);
    }

    /// Piedras redondeadas que se repiten sin costuras.
    static Texture2D Empedrado()
    {
        const int tam = 256, lado = 9;
        var az = new System.Random(5);
        var p = new Vector2[lado * lado]; var tono = new float[lado * lado];
        for (int i = 0; i < p.Length; i++)
        {
            p[i] = new Vector2((i % lado + 0.2f + 0.6f * (float)az.NextDouble()) / lado, (i / lado + 0.2f + 0.6f * (float)az.NextDouble()) / lado);
            tono[i] = 0.8f + 0.25f * (float)az.NextDouble();
        }
        Texture2D t = new Texture2D(tam, tam, TextureFormat.RGBA32, true);
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                float a = 9f, b = 9f; int cual = 0;
                for (int i = 0; i < p.Length; i++)
                {
                    float dx = Mathf.Abs((float)x / tam - p[i].x), dy = Mathf.Abs((float)y / tam - p[i].y);
                    dx = Mathf.Min(dx, 1f - dx); dy = Mathf.Min(dy, 1f - dy);
                    float d = Mathf.Sqrt(dx * dx + dy * dy) * lado;
                    if (d < a) { b = a; a = d; cual = i; } else if (d < b) b = d;
                }
                Color c = Color.Lerp(new Color(0.4f, 0.35f, 0.26f), new Color(0.66f, 0.62f, 0.54f) * tono[cual], Mathf.SmoothStep(0f, 1f, (b - a) * 5f));
                c.a = 1f; t.SetPixel(x, y, c);
            }
        t.Apply(); t.anisoLevel = 4;
        return t;
    }

    // ---------- banderines de fiesta entre las casas ----------
    static void Banderines(List<Transform> casas)
    {
        var techos = new List<Vector3>();
        foreach (Transform c in casas) if (c.name != "Local_Comunal") techos.Add(c.TransformPoint(new Vector3(0f, 5.2f, 3.4f)));
        Color[] colores = { new Color(0.85f, 0.2f, 0.22f), new Color(0.96f, 0.74f, 0.2f), new Color(0.2f, 0.6f, 0.62f), new Color(0.95f, 0.93f, 0.86f), new Color(0.6f, 0.25f, 0.55f) };
        var v = new List<Vector3>(); var tri = new List<int>[colores.Length];
        for (int i = 0; i < tri.Length; i++) tri[i] = new List<int>();
        for (int k = 0; k < techos.Count; k += 2)
        {
            Vector3 a = techos[k], b = techos[(k + 3) % techos.Count];
            Vector3 dir = (b - a).normalized;
            int n = Mathf.FloorToInt(Vector3.Distance(a, b) / 0.6f);
            for (int i = 1; i < n; i++)
            {
                float t = (float)i / n;
                Vector3 p = Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0.9f;
                int j = v.Count;
                v.Add(p - dir * 0.15f); v.Add(p + dir * 0.15f); v.Add(p + Vector3.down * 0.34f);
                List<int> q = tri[i % colores.Length];
                q.Add(j); q.Add(j + 1); q.Add(j + 2); q.Add(j); q.Add(j + 2); q.Add(j + 1);
            }
        }
        Mesh m = new Mesh { name = "Banderines", subMeshCount = colores.Length };
        m.SetVertices(v);
        for (int i = 0; i < tri.Length; i++) m.SetTriangles(tri[i], i);
        var normales = new Vector3[v.Count];
        for (int i = 0; i < normales.Length; i++) normales[i] = Vector3.up;   // parejos de los dos lados
        m.normals = normales; m.RecalculateBounds();
        GameObject g = Caja("Banderines", raiz, Vector3.zero, Vector3.one, null, m);
        var mats = new Material[colores.Length];
        for (int i = 0; i < mats.Length; i++) mats[i] = Color_(colores[i]);
        g.GetComponent<MeshRenderer>().sharedMaterials = mats;
        g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
