// Hasta la Última Trucha – El valle cobra vida.
// Se arma solo al dar Play (no hay que poner nada en la escena):
//   • Árboles más bonitos (copas con forma de nube, eucaliptos, se mecen con el viento).
//   • Plantas, ichu, flores y piedras repartidas por el valle (cerca de casas, estanques y caminos).
//   • Agua que se mueve (ondas que corren por el río y giran en los estanques).
//   • Truchas nadando en las piscigranjas.
//   • Animales: alpacas, bandadas de pájaros, un cóndor, mariposas y luciérnagas.
//   • Misterio: cuervos que rondan, burbujas tóxicas en el río y luces extrañas en los cerros de noche.
//   • Se ve más 3D: brillo en las luces (bloom), colores de cine, viñeta, sombras suaves,
//     bordes suavizados y desenfoque de fondo en el menú.
//   • Lluvia con relámpagos (nivel 14) y truchitas que se sueltan en el río (nivel 17).
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class MundoVivo : MonoBehaviour
{
    public static MundoVivo I;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar()
    {
        if (I != null) return;
        if (Terrain.activeTerrain == null || GameObject.Find("Zonas_del_Valle") == null) return;
        new GameObject("Mundo_Vivo").AddComponent<MundoVivo>();
    }

    // ------------------------------------------------------------------
    Terrain terreno;
    Vector3 tPos, tTam;
    Material plantilla;
    readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();
    readonly List<Vector3> anclas = new List<Vector3>();
    readonly List<Bounds> zonasAgua = new List<Bounds>();
    bool[,] celdasAgua;
    const float Celda = 2f;
    int capaCamino = -1;

    // seres vivos (los mueve este mismo script: más rápido que cientos de scripts sueltos)
    readonly List<Pez> peces = new List<Pez>();
    readonly List<Bandada> bandadas = new List<Bandada>();
    readonly List<Alpaca> alpacas = new List<Alpaca>();
    readonly List<Bicho> mariposas = new List<Bicho>();
    readonly List<Bicho> luciernagas = new List<Bicho>();
    readonly List<Bicho> burbujas = new List<Bicho>();
    readonly List<Bicho> lucesRaras = new List<Bicho>();
    readonly List<Transform> arboles = new List<Transform>();
    readonly List<float> fasesArbol = new List<float>();
    readonly List<Quaternion> rotArbol = new List<Quaternion>();
    readonly List<AguaViva> aguas = new List<AguaViva>();
    Light farolMenu;
    bool listo;

    void Awake() { I = this; }

    IEnumerator Start()
    {
        terreno = Terrain.activeTerrain;
        tPos = terreno.transform.position;
        tTam = terreno.terrainData.size;
        terreno.heightmapPixelError = 2f;   // las rocas y árboles lejanos no flotan
        plantilla = BuscarPlantilla();
        Random.State antes = Random.state;
        Random.InitState(1234);            // el valle se ve igual cada vez que juegas

        // en los estanques 1, 2 y 3 el cianuro mató a las truchas;
        // el 4 se llena con agua de manantial: ahí no hay truchas muertas
        Bounds cuarto = new Bounds(Vector3.zero, Vector3.zero); bool hayCuarto = false;
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.gameObject.name == "Agua_Estanque" && r.transform.parent != null && r.transform.parent.name == "Estanque_4")
            { cuarto = r.bounds; cuarto.Expand(new Vector3(2f, 6f, 2f)); hayCuarto = true; }
        if (hayCuarto)
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t != null && t.name == "Trucha_Muerta" && cuarto.Contains(t.position)) t.gameObject.SetActive(false);
        try { ModeloPiezas.PonerTodos(); } catch (System.Exception e) { Debug.LogWarning("Animales: " + e.Message); }
        BuscarAnclas();
        MarcarAgua();
        BuscarCapaCamino();
        SuavizarNiebla();
        try { ZonasNuevas.Rio(this); } catch (System.Exception e) { Debug.LogWarning("Río: " + e.Message); }
        yield return null;
        try { MejorarArboles(); } catch (System.Exception e) { Debug.LogWarning("Árboles: " + e.Message); }
        yield return null;
        try { AguaQueSeMueve(); } catch (System.Exception e) { Debug.LogWarning("Agua: " + e.Message); }
        yield return null;
        try { Esparcir(); } catch (System.Exception e) { Debug.LogWarning("Plantas: " + e.Message); }
        yield return null;
        try { CrearPeces(); } catch (System.Exception e) { Debug.LogWarning("Peces: " + e.Message); }
        try { CrearAves(); } catch (System.Exception e) { Debug.LogWarning("Aves: " + e.Message); }
        try { CrearAlpacas(); } catch (System.Exception e) { Debug.LogWarning("Alpacas: " + e.Message); }
        try { CrearOvejas(); } catch (System.Exception e) { Debug.LogWarning("Ovejas: " + e.Message); }
        try { CrearGallinas(); } catch (System.Exception e) { Debug.LogWarning("Gallinas: " + e.Message); }
        try { CrearPerros(); } catch (System.Exception e) { Debug.LogWarning("Perros: " + e.Message); }
        try { CrearPatos(); } catch (System.Exception e) { Debug.LogWarning("Patos: " + e.Message); }
        try { CrearBichos(); } catch (System.Exception e) { Debug.LogWarning("Bichos: " + e.Message); }
        try { CrearMisterio(); } catch (System.Exception e) { Debug.LogWarning("Misterio: " + e.Message); }

        try { gameObject.AddComponent<PastoVivo>().Iniciar(this, terreno); } catch (System.Exception e) { Debug.LogWarning("Pasto: " + e.Message); }
        if (JugadorValeria.Instancia != null) ModeloAnimado.Poner(JugadorValeria.Instancia.gameObject, "valeria");
        foreach (GuardiaVigia g in FindObjectsByType<GuardiaVigia>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!g.name.Contains("Tuerto")) ModeloAnimado.Poner(g.gameObject, "encapuchado");
        foreach (HuirDelJugador h in FindObjectsByType<HuirDelJugador>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            ModeloAnimado.Poner(h.gameObject, "encapuchado");
        ModeloAnimado.PonerVecinos();
        try { PostProceso(); } catch (System.Exception e) { Debug.LogWarning("Post-proceso: " + e.Message); }
        GameObject f = new GameObject("Farol_Menu");
        farolMenu = f.AddComponent<Light>();
        farolMenu.type = LightType.Point; farolMenu.range = 9f; farolMenu.intensity = 0f;
        farolMenu.color = new Color(1f, 0.72f, 0.4f); farolMenu.shadows = LightShadows.None;

        // rendimiento: cada animal se dibuja en pocas piezas y lo pequeño que está lejos no se dibuja
        foreach (Alpaca a in alpacas) Fusion.Animal(a.t, a.cuello, a.patas0, a.patas1, a.patas2, a.patas3);
        foreach (Bandada b in bandadas) foreach (Ave a in b.aves) Fusion.Animal(a.t, a.alaI, a.alaD);
        Fusion.Alcance = 1f;
        Fusion.PonerDistancias();
        if (!Application.isEditor) gameObject.AddComponent<CalidadAutomatica>();

        Random.state = antes;
        listo = true;
    }

    /// La niebla de cianuro: verde y translúcida, sin verse fosforescente.
    static void SuavizarNiebla()
    {
        GameObject n = GameObject.Find("Niebla_Cianuro");
        if (n == null) return;
        foreach (ParticleSystem p in n.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule m = p.main;
            m.startColor = new Color(0.5f, 0.82f, 0.34f, 0.2f);
            ParticleSystem.ColorOverLifetimeModule c = p.colorOverLifetime;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            c.enabled = true; c.color = g;
            p.Clear(); p.Play();
        }
    }

    // =====================================================================
    // AYUDANTES
    // =====================================================================
    float Altura(float x, float z) => terreno.SampleHeight(new Vector3(x, 0f, z)) + tPos.y;
    float Pendiente(float x, float z) => terreno.terrainData.GetSteepness((x - tPos.x) / tTam.x, (z - tPos.z) / tTam.z);
    bool DentroTerreno(float x, float z, float margen) =>
        x > tPos.x + margen && x < tPos.x + tTam.x - margen && z > tPos.z + margen && z < tPos.z + tTam.z - margen;

    /// 0 = día, 1 = atardecer, 2 = noche (lo decide la luz que puso el Juego).
    public static int Momento()
    {
        float a = RenderSettings.ambientIntensity;
        return a < 0.6f ? 2 : a < 0.95f ? 1 : 0;
    }

    Material BuscarPlantilla()
    {
        foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            Material m = r.sharedMaterial;
            if (m != null && m.shader != null && m.shader.name.Contains("Universal Render Pipeline/Lit")) return m;
        }
        return null;
    }

    public Material Mat(Color c, float liso = 0.15f, bool brilla = false)
    {
        string k = c.r.ToString("0.00") + c.g.ToString("0.00") + c.b.ToString("0.00") + liso.ToString("0.0") + brilla;
        if (materiales.TryGetValue(k, out Material m)) return m;
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        m = plantilla != null ? new Material(plantilla) : new Material(s);
        if (s != null && plantilla == null) m.shader = s;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
        // la plantilla puede traer la textura repetida o con relieve: se empieza de cero
        if (m.HasProperty("_BaseMap")) { m.SetTextureScale("_BaseMap", Vector2.one); m.SetTextureOffset("_BaseMap", Vector2.zero); }
        if (m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
        m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", liso);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (brilla)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor", c * 2.2f);
        }
        materiales[k] = m;
        return m;
    }

    /// Material semitransparente (conos de visión de los vigías).
    public Material MatTransparente(Color c)
    {
        Material m = new Material(Mat(new Color(c.r, c.g, c.b), 0f, true));
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHATEST_ON");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetColor("_BaseColor", c);
        m.SetColor("_EmissionColor", new Color(c.r, c.g, c.b) * 0.5f);
        return m;
    }

    // =====================================================================
    // ARBUSTOS PARA ESCONDERSE (en los niveles con vigías)
    // =====================================================================
    readonly List<GameObject> escondites = new List<GameObject>();
    Mesh mallaEscondite;

    public void PonerEscondites(List<Vector3> cerca)
    {
        foreach (GameObject g in escondites) if (g != null) Destroy(g);
        escondites.Clear();
        if (cerca == null || terreno == null) return;
        if (mallaEscondite == null) mallaEscondite = Formas.Bulto(2, 0.22f, 77);
        Material verde = Mat(new Color(0.12f, 0.32f, 0.16f), 0.05f), flores = Mat(new Color(0.95f, 0.85f, 0.3f), 0.1f);
        foreach (Vector3 c in cerca)
        {
            int puestos = 0;
            for (int k = 0; k < 30 && puestos < 2; k++)
            {
                Vector2 d = Random.insideUnitCircle.normalized * Random.Range(5f, 11f);
                if (!PuntoLibre(c.x + d.x, c.z + d.y, 1.4f, 25f, out Vector3 p)) continue;
                GameObject g = new GameObject("Arbusto_Escondite");
                g.transform.SetParent(transform, false);
                g.transform.position = p;
                Pieza("Hojas", g.transform, mallaEscondite, verde, new Vector3(0f, 0.8f, 0f), new Vector3(2.8f, 2.1f, 2.8f), true);
                Pieza("Hojas2", g.transform, mallaEscondite, verde, new Vector3(0.7f, 0.6f, 0.5f), new Vector3(1.8f, 1.5f, 1.8f), true);
                for (int f = 0; f < 5; f++)
                {
                    float a = f * 1.26f;
                    Pieza("Flor", g.transform, mallaEscondite, flores, new Vector3(Mathf.Sin(a) * 1.25f, 1.1f + (f % 2) * 0.4f, Mathf.Cos(a) * 1.25f), Vector3.one * 0.14f);
                }
                BoxCollider bc = g.AddComponent<BoxCollider>();
                bc.isTrigger = true; bc.center = new Vector3(0f, 1f, 0f); bc.size = new Vector3(2.4f, 2f, 2.4f);
                g.AddComponent<ZonaSegura>();
                escondites.Add(g);
                puestos++;
            }
        }
    }

    /// Le da "cuerpo" a una pieza: Valeria ya no la puede atravesar.
    static GameObject Solido(GameObject g)
    {
        if (g != null && g.GetComponent<Collider>() == null) g.AddComponent<BoxCollider>();
        return g;
    }

    static GameObject Pieza(string nombre, Transform padre, Mesh malla, Material mat, Vector3 pos, Vector3 escala, bool sombra = false)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(padre, false);
        g.transform.localPosition = pos;
        g.transform.localScale = escala;
        g.AddComponent<MeshFilter>().sharedMesh = malla;
        MeshRenderer r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = sombra ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    void BuscarAnclas()
    {
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            string n = t.name;
            if (n.StartsWith("Casa_") || n.StartsWith("Estanque_") || n == "Inicio" || n == "Meta" || n.StartsWith("Escondite") || n.StartsWith("Personaje_"))
                anclas.Add(t.position);
        }
        foreach (Caminante c in FindObjectsByType<Caminante>(FindObjectsSortMode.None)) anclas.Add(c.transform.position);
    }

    // ---------- dónde hay agua (para no poner plantas encima) ----------
    void MarcarAgua()
    {
        int nx = Mathf.CeilToInt(tTam.x / Celda) + 1, nz = Mathf.CeilToInt(tTam.z / Celda) + 1;
        celdasAgua = new bool[nx, nz];
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!EsAgua(r)) continue;
            MeshFilter mf = r.GetComponent<MeshFilter>();
            Mesh m = mf != null ? mf.sharedMesh : null;
            bool grande = r.bounds.size.x > 40f || r.bounds.size.z > 40f;
            if (m != null && m.isReadable && grande) Rasterizar(m, r.transform);
            else zonasAgua.Add(r.bounds);
        }
        // los estanques completos (con sus muros) también cuentan
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name.StartsWith("Estanque_"))
            {
                Renderer[] rs = t.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                Bounds b = rs[0].bounds;
                foreach (Renderer r in rs) b.Encapsulate(r.bounds);
                b.Expand(2f);
                zonasAgua.Add(b);
            }
    }

    static bool EsAgua(Renderer r)
    {
        string n = r.gameObject.name;
        return n.Contains("Agua") || n == "Rio" || n.StartsWith("Rio_");
    }

    readonly List<Vector3> aguaRio = new List<Vector3>();

    /// El punto del río más cercano (sobre la superficie del agua).
    public bool PuntoDeAgua(Vector3 cerca, float maxDist, out Vector3 punto)
    {
        punto = cerca; float mejor = maxDist * maxDist; bool hay = false;
        foreach (Vector3 v in aguaRio)
        {
            float d = (v.x - cerca.x) * (v.x - cerca.x) + (v.z - cerca.z) * (v.z - cerca.z);
            if (d < mejor) { mejor = d; punto = v; hay = true; }
        }
        return hay;
    }

    void Rasterizar(Mesh m, Transform t)
    {
        Vector3[] v = m.vertices; int[] tri = m.triangles;
        for (int i = 0; i < v.Length; i += 3) aguaRio.Add(t.TransformPoint(v[i]));
        int nx = celdasAgua.GetLength(0), nz = celdasAgua.GetLength(1);
        for (int i = 0; i + 2 < tri.Length; i += 3)
        {
            Vector3 a = t.TransformPoint(v[tri[i]]), b = t.TransformPoint(v[tri[i + 1]]), c = t.TransformPoint(v[tri[i + 2]]);
            int x0 = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - tPos.x) / Celda) - 1, 0, nx - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - tPos.x) / Celda) + 1, 0, nx - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.z, Mathf.Min(b.z, c.z)) - tPos.z) / Celda) - 1, 0, nz - 1);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(a.z, Mathf.Max(b.z, c.z)) - tPos.z) / Celda) + 1, 0, nz - 1);
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    if (celdasAgua[x, z]) continue;
                    Vector2 p = new Vector2(tPos.x + (x + 0.5f) * Celda, tPos.z + (z + 0.5f) * Celda);
                    if (DentroTri(p, a, b, c, Celda)) celdasAgua[x, z] = true;
                }
        }
    }

    static bool DentroTri(Vector2 p, Vector3 a, Vector3 b, Vector3 c, float margen)
    {
        // punto dentro del triángulo (en el plano XZ), con un poco de margen para la orilla
        float d1 = Lado(p, a, b), d2 = Lado(p, b, c), d3 = Lado(p, c, a);
        bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
        if (!(neg && pos)) return true;
        return DistSeg(p, a, b) < margen || DistSeg(p, b, c) < margen || DistSeg(p, c, a) < margen;
    }
    static float Lado(Vector2 p, Vector3 a, Vector3 b) => (p.x - b.x) * (a.z - b.z) - (a.x - b.x) * (p.y - b.z);
    static float DistSeg(Vector2 p, Vector3 a, Vector3 b)
    {
        Vector2 A = new Vector2(a.x, a.z), B = new Vector2(b.x, b.z), AB = B - A;
        float t = Mathf.Clamp01(Vector2.Dot(p - A, AB) / Mathf.Max(0.0001f, AB.sqrMagnitude));
        return Vector2.Distance(p, A + AB * t);
    }

    public bool HayAgua(float x, float z)
    {
        if (celdasAgua != null)
        {
            int cx = Mathf.FloorToInt((x - tPos.x) / Celda), cz = Mathf.FloorToInt((z - tPos.z) / Celda);
            if (cx >= 0 && cz >= 0 && cx < celdasAgua.GetLength(0) && cz < celdasAgua.GetLength(1) && celdasAgua[cx, cz]) return true;
        }
        foreach (Bounds b in zonasAgua)
            if (x > b.min.x && x < b.max.x && z > b.min.z && z < b.max.z) return true;
        return false;
    }

    void BuscarCapaCamino()
    {
        TerrainLayer[] capas = terreno.terrainData.terrainLayers;
        if (capas == null) return;
        for (int i = 0; i < capas.Length; i++)
        {
            if (capas[i] == null) continue;
            string n = capas[i].name.ToLower();
            if (n.Contains("camino") || n.Contains("path") || n.Contains("tierra") || n.Contains("dirt") || n.Contains("sendero") || n.Contains("road"))
            { capaCamino = i; return; }
        }
    }

    bool EsCamino(float x, float z)
    {
        if (capaCamino < 0) return false;
        TerrainData d = terreno.terrainData;
        int ax = Mathf.Clamp(Mathf.FloorToInt((x - tPos.x) / tTam.x * d.alphamapWidth), 0, d.alphamapWidth - 1);
        int az = Mathf.Clamp(Mathf.FloorToInt((z - tPos.z) / tTam.z * d.alphamapHeight), 0, d.alphamapHeight - 1);
        float[,,] a = d.GetAlphamaps(ax, az, 1, 1);
        return a[0, 0, capaCamino] > 0.35f;
    }

    /// ¿Se puede poner algo aquí? (suelo, poca pendiente, sin agua, sin casas ni personajes)
    bool PuntoLibre(float x, float z, float radio, float maxPendiente, out Vector3 punto)
    {
        punto = Vector3.zero;
        if (!DentroTerreno(x, z, 6f)) return false;
        if (Pendiente(x, z) > maxPendiente) return false;
        if (HayAgua(x, z) || EsCamino(x, z) || PuebloNuevo.EnPlaza(x, z)) return false;
        float y = Altura(x, z);
        punto = new Vector3(x, y, z);
        foreach (Collider c in Physics.OverlapSphere(punto + Vector3.up * (radio + 0.2f), radio, ~0, QueryTriggerInteraction.Ignore))
            if (!(c is TerrainCollider)) return false;
        return true;
    }

    Vector2 PuntoAlAzar(float probCerca, float radioMin, float radioMax)
    {
        if (anclas.Count > 0 && Random.value < probCerca)
        {
            Vector3 a = anclas[Random.Range(0, anclas.Count)];
            Vector2 d = Random.insideUnitCircle.normalized * Random.Range(radioMin, radioMax);
            return new Vector2(a.x + d.x, a.z + d.y);
        }
        return new Vector2(tPos.x + Random.Range(0.06f, 0.94f) * tTam.x, tPos.z + Random.Range(0.06f, 0.94f) * tTam.z);
    }

    // =====================================================================
    // ÁRBOLES
    // =====================================================================
    void MejorarArboles()
    {
        if (ZonasNuevas.Arboles(transform)) return;
        Mesh[] nubes = { Formas.Bulto(2, 0.22f, 11), Formas.Bulto(2, 0.26f, 23), Formas.Bulto(2, 0.2f, 37) };
        Color[] verdes =
        {
            new Color(0.22f, 0.5f, 0.2f), new Color(0.3f, 0.56f, 0.22f), new Color(0.17f, 0.42f, 0.22f),
            new Color(0.38f, 0.58f, 0.24f), new Color(0.26f, 0.47f, 0.28f),
        };
        Color eucalipto = new Color(0.36f, 0.5f, 0.42f);
        Color corteza = new Color(0.42f, 0.32f, 0.24f), cortezaEuca = new Color(0.62f, 0.56f, 0.5f);

        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (!t.name.StartsWith("Arbol") || t.Find("Tronco") == null) continue;
            bool euca = Random.value < 0.3f;
            t.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * t.rotation;
            t.localScale *= Random.Range(0.85f, 1.3f);
            Color verde = euca ? eucalipto * Random.Range(0.9f, 1.1f) : verdes[Random.Range(0, verdes.Length)];
            Material mCopa = Mat(new Color(verde.r, verde.g, verde.b), 0.1f);

            Transform tronco = t.Find("Tronco");
            Renderer rt = tronco.GetComponent<Renderer>();
            if (rt != null) rt.sharedMaterial = Mat(euca ? cortezaEuca : corteza, 0.05f);
            if (euca)
            {
                Vector3 s = tronco.localScale; tronco.localScale = new Vector3(s.x * 0.7f, s.y * 1.7f, s.z * 0.7f);
                tronco.localPosition = new Vector3(tronco.localPosition.x, tronco.localPosition.y * 1.7f, tronco.localPosition.z);
            }

            var copas = new List<Transform>();
            foreach (Transform h in t) if (h.name.StartsWith("Copa")) copas.Add(h);
            foreach (Transform c in copas)
            {
                MeshFilter mf = c.GetComponent<MeshFilter>();
                Renderer r = c.GetComponent<Renderer>();
                if (mf == null || r == null) continue;
                mf.sharedMesh = nubes[Random.Range(0, nubes.Length)];
                r.sharedMaterial = mCopa;
                c.localRotation = Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0f, 360f), Random.Range(-10f, 10f));
                if (euca)
                {
                    Vector3 s = c.localScale; c.localScale = new Vector3(s.x * 0.75f, s.y * 1.5f, s.z * 0.75f);
                    c.localPosition = new Vector3(c.localPosition.x, c.localPosition.y * 1.6f, c.localPosition.z);
                }
                // racimos extra alrededor de cada copa: el árbol se ve frondoso
                int extra = euca ? 1 : Random.Range(2, 4);
                for (int k = 0; k < extra; k++)
                {
                    GameObject g = Pieza("Copa_Extra", t, nubes[Random.Range(0, nubes.Length)], mCopa, Vector3.zero, Vector3.one, true);
                    Vector3 s = c.localScale;
                    Vector3 off = new Vector3(Random.Range(-0.45f, 0.45f) * s.x, Random.Range(-0.3f, 0.25f) * s.y, Random.Range(-0.45f, 0.45f) * s.z);
                    g.transform.localPosition = c.localPosition + off;
                    g.transform.localScale = s * Random.Range(0.55f, 0.75f);
                    g.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                }
            }
            arboles.Add(t); fasesArbol.Add(Random.Range(0f, 6.28f)); rotArbol.Add(t.localRotation);
        }
    }

    // =====================================================================
    // AGUA QUE SE MUEVE
    // =====================================================================
    void AguaQueSeMueve()
    {
        Texture2D ondas = Formas.TexturaOndas(128);
        Texture2D relieve = Formas.NormalOndas(128);
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!EsAgua(r) || r is ParticleSystemRenderer) continue;
            aguas.Add(new AguaViva(r, ondas, relieve));
        }
    }

    class AguaViva
    {
        readonly Material m;
        readonly Vector2 dir;
        readonly bool rio;
        readonly MeshFilter mf;
        readonly Vector3[] baseV;
        readonly Vector3[] v;
        readonly Mesh malla;
        Vector2 off;
        int cuadro;

        public AguaViva(Renderer r, Texture2D ondas, Texture2D relieve)
        {
            // el río que se sana ya tiene su propia copia: hay que usar esa para que cambie de color
            m = r.GetComponent<RioQueSeSana>() != null ? r.sharedMaterial : r.material;
            Shader nuevo = Resources.Load<Shader>("Agua");
            if (nuevo != null && nuevo.isSupported) { m.shader = nuevo; m.renderQueue = -1; }
            Bounds b = r.bounds;
            rio = b.size.x > 40f || b.size.z > 40f;
            dir = b.size.x > b.size.z ? new Vector2(1f, 0.15f) : new Vector2(0.15f, 1f);
            if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") == null)
            {
                m.SetTexture("_BaseMap", ondas);
                Vector2 rep = new Vector2(Mathf.Max(1f, b.size.x / 6f), Mathf.Max(1f, b.size.z / 6f));
                m.SetTextureScale("_BaseMap", rep);
            }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.93f);
            // relieve de olas: el sol y el cielo brillan sobre el agua como en la realidad
            if (m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", relieve);
                m.EnableKeyword("_NORMALMAP");
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 0.8f);
            }

            mf = r.GetComponent<MeshFilter>();
            Mesh orig = mf != null ? mf.sharedMesh : null;
            // el agua nueva ya se mueve en la tarjeta gráfica: no hace falta mover la malla
            if (nuevo == null && orig != null && orig.isReadable && orig.vertexCount > 40 && orig.vertexCount < 12000)
            {
                malla = UnityEngine.Object.Instantiate(orig);
                mf.sharedMesh = malla;
                baseV = malla.vertices;
                v = new Vector3[baseV.Length];
            }
        }

        public void Mover(float t, float dt)
        {
            if (m == null) return;
            if (rio) off += dir * (0.06f * dt);
            else off = new Vector2(Mathf.Sin(t * 0.15f) * 0.12f, Mathf.Cos(t * 0.11f) * 0.12f);
            m.SetTextureOffset("_BaseMap", off);
            if (malla == null || ((++cuadro) & 1) == 0) return;
            for (int i = 0; i < baseV.Length; i++)
            {
                Vector3 p = baseV[i];
                p.y += Mathf.Sin(p.x * 0.7f + t * 1.6f) * 0.03f + Mathf.Sin(p.z * 0.9f + t * 1.2f) * 0.025f;
                v[i] = p;
            }
            malla.vertices = v;
            malla.RecalculateNormals();
        }
    }

    // =====================================================================
    // PLANTAS, FLORES Y PIEDRAS
    // =====================================================================
    class Tipo
    {
        public string nombre; public Mesh[] mallas; public Color[] colores; public int cantidad;
        public float tamMin, tamMax, radio, pendiente, cerca; public bool sombra; public float hundir;
    }

    void Esparcir()
    {
        var tipos = new List<Tipo>
        {
            new Tipo { nombre = "Ichu", mallas = new[] { Formas.Briznas(9, 1), Formas.Briznas(12, 2) },
                colores = new[] { new Color(0.78f, 0.7f, 0.36f), new Color(0.7f, 0.66f, 0.32f), new Color(0.6f, 0.62f, 0.3f) },
                cantidad = 1100, tamMin = 0.6f, tamMax = 1.2f, radio = 0.4f, pendiente = 35f, cerca = 0.45f },
            new Tipo { nombre = "Arbusto", mallas = new[] { Formas.Bulto(1, 0.25f, 5), Formas.Bulto(1, 0.3f, 9) },
                colores = new[] { new Color(0.2f, 0.42f, 0.18f), new Color(0.28f, 0.48f, 0.2f), new Color(0.18f, 0.36f, 0.22f), new Color(0.36f, 0.45f, 0.2f) },
                cantidad = 520, tamMin = 0.5f, tamMax = 1.3f, radio = 0.7f, pendiente = 30f, cerca = 0.6f, sombra = true, hundir = 0.25f },
            new Tipo { nombre = "Roca", mallas = new[] { Formas.Bulto(1, 0.35f, 3), Formas.Bulto(0, 0.3f, 7), Formas.Bulto(1, 0.4f, 13) },
                colores = new[] { new Color(0.5f, 0.5f, 0.48f), new Color(0.42f, 0.41f, 0.4f), new Color(0.58f, 0.55f, 0.5f) },
                cantidad = 320, tamMin = 0.35f, tamMax = 1.6f, radio = 0.8f, pendiente = 45f, cerca = 0.35f, sombra = true, hundir = 0.35f },
            new Tipo { nombre = "Flor", mallas = new[] { Formas.Flor(5), Formas.Flor(6) },
                colores = new[] { new Color(0.92f, 0.2f, 0.35f), new Color(1f, 0.8f, 0.2f), new Color(0.65f, 0.35f, 0.9f),
                                  new Color(0.98f, 0.96f, 0.92f), new Color(1f, 0.5f, 0.2f) },
                cantidad = 1000, tamMin = 0.6f, tamMax = 1.1f, radio = 0.25f, pendiente = 25f, cerca = 0.7f },
        };

        // grupos por tipo, color y zona (así se dibujan rápido y se ocultan cuando no se ven)
        var grupos = new Dictionary<string, List<CombineInstance>>();
        var mats = new Dictionary<string, Material>();
        var sombras = new Dictionary<string, bool>();
        const float Zona = 70f;
        foreach (Tipo tp in tipos)
        {
            int puestos = 0, intentos = 0;
            while (puestos < tp.cantidad && intentos < tp.cantidad * 4)
            {
                intentos++;
                Vector2 q = PuntoAlAzar(tp.cerca, 3f, 30f);
                if (!PuntoLibre(q.x, q.y, tp.radio, tp.pendiente, out Vector3 p)) continue;
                int racimo = tp.nombre == "Flor" || tp.nombre == "Ichu" ? Random.Range(2, 6) : 1;
                for (int k = 0; k < racimo; k++)
                {
                    Vector3 pp = p;
                    if (k > 0)
                    {
                        Vector2 d = Random.insideUnitCircle * 1.6f;
                        if (HayAgua(p.x + d.x, p.z + d.y)) continue;
                        pp = new Vector3(p.x + d.x, Altura(p.x + d.x, p.z + d.y), p.z + d.y);
                    }
                    float s = Random.Range(tp.tamMin, tp.tamMax);
                    Vector3 esc = tp.nombre == "Roca" ? new Vector3(s * Random.Range(0.8f, 1.4f), s * Random.Range(0.5f, 0.9f), s * Random.Range(0.8f, 1.3f))
                                : tp.nombre == "Arbusto" ? new Vector3(s, s * Random.Range(0.6f, 0.85f), s) : Vector3.one * s;
                    pp.y -= tp.hundir * esc.y;
                    int ci = Random.Range(0, tp.colores.Length);
                    int mi = Random.Range(0, tp.mallas.Length);
                    bool unir = Fusion.Pintura != null;      // todos los colores de una zona se dibujan juntos
                    string clave = tp.nombre + (unir ? "" : "_" + ci + "_" + mi) + "_" + Mathf.FloorToInt(pp.x / Zona) + "_" + Mathf.FloorToInt(pp.z / Zona);
                    if (!grupos.TryGetValue(clave, out List<CombineInstance> lista))
                    {
                        lista = new List<CombineInstance>(); grupos[clave] = lista;
                        mats[clave] = unir ? Fusion.Pintura : Mat(tp.colores[ci], tp.nombre == "Roca" ? 0.25f : 0.08f);
                        sombras[clave] = tp.sombra;
                    }
                    lista.Add(new CombineInstance
                    {
                        mesh = unir ? Fusion.Tenida(tp.mallas[mi], tp.colores[ci]) : tp.mallas[mi],
                        transform = Matrix4x4.TRS(pp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), esc)
                    });
                    puestos++;
                }
            }
        }

        GameObject raiz = new GameObject("Plantas_y_Piedras");
        raiz.transform.SetParent(transform, false);
        foreach (var g in grupos)
        {
            List<CombineInstance> lista = g.Value;
            int lote = Fusion.Pintura != null ? 900 : 120;
            for (int i = 0; i < lista.Count; i += lote)
            {
                int n = Mathf.Min(lote, lista.Count - i);
                Mesh m = new Mesh { name = g.Key };
                m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.CombineMeshes(lista.GetRange(i, n).ToArray(), true, true);
                m.RecalculateBounds();
                Pieza(g.Key, raiz.transform, m, mats[g.Key], Vector3.zero, Vector3.one, sombras[g.Key]);
            }
        }
    }

    // =====================================================================
    // TRUCHAS EN LAS PISCIGRANJAS
    // =====================================================================
    class Pez
    {
        public Transform t, cola; public Vector3 centro; public Vector2 mitad; public float y, vel, rumbo, giro, fase, cambio, salto = -1f, proximoSalto; public bool sano = true;
        public bool enRio, pato; public Vector3 desde; public float entrada = 1f;
    }

    void CrearPeces()
    {
        GameObject molde = BuscarMoldeTrucha();
        Material plata = Mat(new Color(0.55f, 0.62f, 0.66f), 0.6f);
        Material rosa = Mat(new Color(0.85f, 0.55f, 0.55f), 0.5f);
        Mesh cuerpo = Formas.Bulto(1, 0.05f, 2);
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r.gameObject.name != "Agua_Estanque") continue;
            Bounds b = r.bounds;
            bool sano = r.transform.parent != null && r.transform.parent.name == "Estanque_4";
            if (!sano) continue;   // solo nadan las del estanque 4 (las demás murieron por el cianuro)
            int n = Random.Range(10, 15);
            for (int i = 0; i < n; i++)
            {
                GameObject g;
                Transform cola = null;
                if (molde != null)
                {
                    g = Instantiate(molde);
                    g.SetActive(true);
                    foreach (Collider c in g.GetComponentsInChildren<Collider>()) Destroy(c);
                    foreach (MonoBehaviour mb in g.GetComponentsInChildren<MonoBehaviour>()) Destroy(mb);
                    cola = BuscarHijo(g.transform, "Cola");
                    if (molde.name.Contains("Muerta")) PintarTrucha(g);
                }
                else
                {
                    g = new GameObject("Trucha");
                    Pieza("Cuerpo", g.transform, cuerpo, plata, new Vector3(0f, 0.06f, 0f), new Vector3(0.1f, 0.12f, 0.38f));
                    Pieza("Franja", g.transform, cuerpo, rosa, new Vector3(0f, 0.06f, 0.01f), new Vector3(0.105f, 0.04f, 0.3f));
                    cola = Pieza("Cola", g.transform, cuerpo, plata, new Vector3(0f, 0.06f, -0.2f), new Vector3(0.02f, 0.12f, 0.1f)).transform;
                }
                g.name = "Trucha_Nadando";
                g.transform.SetParent(transform, true);
                g.transform.localScale = Vector3.one * Random.Range(1.6f, 2.4f);
                Pez p = new Pez
                {
                    t = g.transform, cola = cola, centro = b.center,
                    mitad = new Vector2(b.extents.x * 0.8f, b.extents.z * 0.8f),
                    y = b.max.y - Random.Range(0.02f, 0.1f), proximoSalto = Random.Range(3f, 25f),
                    vel = Random.Range(0.6f, 1.4f), rumbo = Random.Range(0f, 360f), fase = Random.Range(0f, 6.28f), sano = sano,
                };
                if (!sano) p.proximoSalto = 9e9f;   // las enfermas no saltan
                g.transform.position = new Vector3(b.center.x + Random.Range(-p.mitad.x, p.mitad.x), p.y, b.center.z + Random.Range(-p.mitad.y, p.mitad.y));
                peces.Add(p);
            }
        }
    }

    GameObject BuscarMoldeTrucha()
    {
        foreach (NadarTrucha n in FindObjectsByType<NadarTrucha>(FindObjectsInactive.Include, FindObjectsSortMode.None)) return n.gameObject;
        GameObject muerta = null;
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name.ToLower().Contains("trucha") && BuscarHijo(t, "Cuerpo") != null && t.parent != null && !t.name.StartsWith("Modelo_"))
            {
                if (!t.name.Contains("Muerta")) return t.gameObject;
                if (muerta == null) muerta = t.gameObject;
            }
        return muerta;
    }

    /// Colores de trucha arcoíris (por si el molde era una trucha gris).
    void PintarTrucha(GameObject g)
    {
        foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
        {
            string n = r.gameObject.name;
            Color c = n.EndsWith("_04") || n.EndsWith("_05") ? new Color(0.05f, 0.05f, 0.06f)
                    : n.EndsWith("_01") ? new Color(0.62f, 0.64f, 0.55f)
                    : n.EndsWith("_03") || n.EndsWith("_02") ? new Color(0.45f, 0.5f, 0.38f)
                    : new Color(0.56f, 0.62f, 0.5f);
            r.sharedMaterial = Mat(c, 0.55f);
        }
        // la franja rosada típica de la trucha arcoíris
        Pieza("Franja", g.transform, Formas.Bulto(1, 0f, 2), Mat(new Color(0.92f, 0.5f, 0.55f), 0.5f), new Vector3(0f, 0.065f, 0.01f), new Vector3(0.108f, 0.035f, 0.3f));
    }

    static Transform BuscarHijo(Transform t, string nombre)
    {
        if (t.name == nombre) return t;
        foreach (Transform h in t) { Transform r = BuscarHijo(h, nombre); if (r != null) return r; }
        return null;
    }

    void MoverPeces(float t, float dt)
    {
        foreach (Pez p in peces)
        {
            if (p.t == null) continue;
            Vector3 pos = p.t.position;
            if (p.entrada < 1f)
            {
                // la truchita salta desde la orilla y cae al agua
                p.entrada += dt / 1.1f;
                float k = Mathf.Clamp01(p.entrada);
                Vector3 hacia = p.centro + (p.desde - p.centro).normalized * 0.4f;
                Vector3 q = Vector3.Lerp(p.desde, new Vector3(hacia.x, p.y, hacia.z), k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.4f;
                Vector3 dirSalto = q - pos;
                p.t.position = q;
                if (dirSalto.sqrMagnitude > 0.0001f) p.t.rotation = Quaternion.LookRotation(dirSalto);
                if (k >= 1f) p.rumbo = p.t.eulerAngles.y;
                continue;
            }
            // gira suave al azar y da la vuelta antes de llegar a la pared
            p.cambio -= dt;
            if (p.cambio < 0f) { p.giro = Random.Range(-60f, 60f); p.cambio = Random.Range(1f, 3.5f); p.vel = p.pato ? Random.Range(0.2f, 0.6f) : p.sano ? Random.Range(0.7f, 1.6f) : Random.Range(0.15f, 0.45f); }
            Vector3 alCentro = p.centro - pos; alCentro.y = 0f;
            Vector3 frente = Quaternion.Euler(0f, p.rumbo, 0f) * Vector3.forward;
            bool cercaPared = p.enRio
                ? !HayAgua(pos.x + frente.x * 1.2f, pos.z + frente.z * 1.2f) || (pos - p.centro).sqrMagnitude > p.mitad.x * p.mitad.x * 4f
                : Mathf.Abs(pos.x - p.centro.x) > p.mitad.x * 0.85f || Mathf.Abs(pos.z - p.centro.z) > p.mitad.y * 0.85f;
            if (cercaPared)
            {
                float hacia = Quaternion.LookRotation(alCentro).eulerAngles.y;
                p.rumbo = Mathf.MoveTowardsAngle(p.rumbo, hacia, 120f * dt);
            }
            else p.rumbo += p.giro * dt;
            float ondula = Mathf.Sin(t * 7f * p.vel + p.fase);
            Vector3 adelante = Quaternion.Euler(0f, p.rumbo, 0f) * Vector3.forward;
            pos += adelante * p.vel * dt;
            // de vez en cuando una trucha salta fuera del agua
            float cabeceo = 0f;
            p.proximoSalto -= dt;
            if (p.salto < 0f && p.proximoSalto < 0f && !p.pato) { p.salto = 0f; p.proximoSalto = Random.Range(6f, 20f); }
            float alto = 0f;
            if (p.salto >= 0f)
            {
                p.salto += dt / 0.9f;
                alto = Mathf.Sin(p.salto * Mathf.PI) * 0.9f;
                cabeceo = Mathf.Lerp(-40f, 40f, p.salto);
                pos += adelante * p.vel * dt * 1.5f;
                if (p.salto >= 1f) p.salto = -1f;
            }
            pos.y = p.y + alto + Mathf.Sin(t * 0.8f + p.fase) * 0.03f;
            p.t.position = pos;
            p.t.rotation = Quaternion.Euler(cabeceo, p.rumbo + ondula * (p.pato ? 2f : 8f), 0f);
            if (p.cola != null) p.cola.localRotation = Quaternion.Euler(0f, ondula * 28f, 0f);
        }
    }

    // =====================================================================
    // AVES: bandadas, cóndor y cuervos
    // =====================================================================
    class Ave { public Transform t, alaI, alaD; public Vector3 desfase; public float fase; }
    class Bandada
    {
        public List<Ave> aves = new List<Ave>(); public Vector3 centro; public float radio, altura, vel, ang, aleteo; public bool planea;
    }

    void CrearAves()
    {
        Mesh cuerpo = Formas.Bulto(1, 0.05f, 4);
        Mesh ala = Formas.Ala();
        Vector3 medio = tPos + new Vector3(tTam.x * 0.5f, 0f, tTam.z * 0.5f);

        // bandadas de pajaritos
        Color[] plumas = { new Color(0.35f, 0.25f, 0.18f), new Color(0.2f, 0.22f, 0.3f), new Color(0.55f, 0.4f, 0.25f) };
        for (int f = 0; f < 5; f++)
        {
            Vector2 q = PuntoAlAzar(0.7f, 5f, 40f);
            Bandada b = new Bandada
            {
                centro = new Vector3(q.x, 0f, q.y), radio = Random.Range(18f, 35f), altura = Random.Range(18f, 30f),
                vel = Random.Range(0.25f, 0.4f) * (Random.value < 0.5f ? 1f : -1f), ang = Random.Range(0f, 6.28f), aleteo = 14f,
            };
            Material m = Mat(plumas[f % plumas.Length], 0.1f);
            for (int i = 0; i < 7; i++)
                b.aves.Add(CrearAve("Pajaro", cuerpo, ala, m, m, 0.35f, new Vector3(Random.Range(-4f, 4f), Random.Range(-1.5f, 1.5f), Random.Range(-4f, 4f))));
            bandadas.Add(b);
        }

        // el cóndor de los Andes: grande, planea alto
        Bandada condor = new Bandada { centro = medio, radio = tTam.x * 0.25f, altura = 60f, vel = 0.06f, ang = 1f, aleteo = 2f, planea = true };
        condor.aves.Add(CrearAve("Condor", cuerpo, ala, Mat(new Color(0.08f, 0.08f, 0.09f), 0.2f), Mat(new Color(0.92f, 0.92f, 0.9f), 0.2f), 1.6f, Vector3.zero));
        bandadas.Add(condor);

        // cuervos que rondan donde hay cianuro: algo malo pasa ahí
        Material negro = Mat(new Color(0.05f, 0.05f, 0.07f), 0.35f);
        var lugaresMalos = new List<Vector3>();
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name.StartsWith("Bidon_Cianuro") || t.name.StartsWith("Mapa_Mina")) lugaresMalos.Add(t.position);
        int grupos = Mathf.Min(3, lugaresMalos.Count);
        for (int g = 0; g < grupos; g++)
        {
            Vector3 c = lugaresMalos[(g * 3) % lugaresMalos.Count];
            Bandada b = new Bandada { centro = c, radio = Random.Range(7f, 11f), altura = Random.Range(9f, 14f), vel = 0.45f, ang = g * 2f, aleteo = 9f };
            for (int i = 0; i < 4; i++)
                b.aves.Add(CrearAve("Cuervo", cuerpo, ala, negro, negro, 0.55f, new Vector3(Random.Range(-3f, 3f), Random.Range(-1f, 1f), Random.Range(-3f, 3f))));
            bandadas.Add(b);
        }
    }

    Ave CrearAve(string nombre, Mesh cuerpo, Mesh ala, Material m, Material puntas, float tam, Vector3 desfase)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(transform, false);
        g.transform.localScale = Vector3.one * tam;
        Pieza("Cuerpo", g.transform, cuerpo, m, Vector3.zero, new Vector3(0.22f, 0.2f, 0.6f));
        Pieza("Cabeza", g.transform, cuerpo, puntas, new Vector3(0f, 0.06f, 0.32f), new Vector3(0.14f, 0.14f, 0.16f));
        Transform ai = new GameObject("AlaI").transform; ai.SetParent(g.transform, false); ai.localPosition = new Vector3(-0.08f, 0.04f, 0f);
        Transform ad = new GameObject("AlaD").transform; ad.SetParent(g.transform, false); ad.localPosition = new Vector3(0.08f, 0.04f, 0f);
        Pieza("Ala", ai, ala, m, Vector3.zero, new Vector3(-1f, 1f, 1f));
        Pieza("Ala", ad, ala, m, Vector3.zero, Vector3.one);
        Pieza("Punta", ai, cuerpo, puntas, new Vector3(-0.85f, 0f, -0.05f), new Vector3(0.18f, 0.03f, 0.12f));
        Pieza("Punta", ad, cuerpo, puntas, new Vector3(0.85f, 0f, -0.05f), new Vector3(0.18f, 0.03f, 0.12f));
        return new Ave { t = g.transform, alaI = ai, alaD = ad, desfase = desfase, fase = Random.Range(0f, 6.28f) };
    }

    void MoverAves(float t, float dt)
    {
        foreach (Bandada b in bandadas)
        {
            b.ang += b.vel * dt;
            Vector3 c = b.centro + new Vector3(Mathf.Cos(b.ang), 0f, Mathf.Sin(b.ang)) * b.radio;
            float suelo = DentroTerreno(c.x, c.z, 1f) ? Altura(c.x, c.z) : tPos.y;
            c.y = suelo + b.altura + Mathf.Sin(t * 0.3f + b.ang) * 3f;
            Vector3 tangente = new Vector3(-Mathf.Sin(b.ang), 0f, Mathf.Cos(b.ang)) * Mathf.Sign(b.vel);
            foreach (Ave a in b.aves)
            {
                if (a.t == null) continue;
                Vector3 onda = new Vector3(Mathf.Sin(t * 0.7f + a.fase), Mathf.Sin(t * 1.1f + a.fase) * 0.5f, Mathf.Cos(t * 0.6f + a.fase)) * 0.8f;
                a.t.position = c + Quaternion.LookRotation(tangente) * a.desfase + onda;
                a.t.rotation = Quaternion.LookRotation(tangente) * Quaternion.Euler(0f, 0f, b.vel > 0 ? -18f : 18f);
                float aleteo = b.planea ? Mathf.Sin(t * b.aleteo + a.fase) * 6f + 5f : Mathf.Sin(t * b.aleteo + a.fase) * 40f;
                a.alaI.localRotation = Quaternion.Euler(0f, 0f, -aleteo);
                a.alaD.localRotation = Quaternion.Euler(0f, 0f, aleteo);
            }
        }
    }

    // =====================================================================
    // ALPACAS
    // =====================================================================
    class Alpaca
    {
        public Transform t, cuello, patas0, patas1, patas2, patas3; public Vector3 casa, destino; public float espera, fase, vel;
        public int especie;          // 0 alpaca, 1 oveja, 2 gallina
        public float radio = 9f;
    }

    void CrearAlpacas()
    {
        Color[] lanas = { new Color(0.96f, 0.94f, 0.88f), new Color(0.6f, 0.42f, 0.28f), new Color(0.85f, 0.74f, 0.58f),
                          new Color(0.22f, 0.18f, 0.16f), new Color(0.7f, 0.68f, 0.66f) };
        Mesh bulto = Formas.Bulto(1, 0.12f, 8);
        Mesh caja = Formas.Caja();
        int manadas = 10;
        for (int m = 0; m < manadas; m++)
        {
            Vector3 casa = Vector3.zero; bool ok = false;
            for (int k = 0; k < 40 && !ok; k++)
            {
                Vector2 q = PuntoAlAzar(0.8f, 18f, 45f);
                ok = PuntoLibre(q.x, q.y, 2.5f, 18f, out casa);
            }
            if (!ok) continue;
            int n = Random.Range(2, 5);
            for (int i = 0; i < n; i++)
            {
                Color lana = lanas[Random.Range(0, lanas.Length)];
                Material ml = Mat(lana, 0.05f), mo = Mat(new Color(0.08f, 0.06f, 0.06f), 0.4f);
                Material borla = Mat(new[] { new Color(0.9f, 0.2f, 0.35f), new Color(1f, 0.6f, 0.1f), new Color(0.2f, 0.6f, 0.9f) }[Random.Range(0, 3)], 0.1f);
                GameObject g = new GameObject("Alpaca");
                g.transform.SetParent(transform, false);
                Pieza("Cuerpo", g.transform, bulto, ml, new Vector3(0f, 0.95f, 0f), new Vector3(0.55f, 0.55f, 0.95f), true);
                Transform cuello = new GameObject("Cuello").transform; cuello.SetParent(g.transform, false); cuello.localPosition = new Vector3(0f, 1.05f, 0.38f);
                Pieza("Cuello", cuello, bulto, ml, new Vector3(0f, 0.35f, 0.05f), new Vector3(0.24f, 0.75f, 0.26f), true);
                Pieza("Cabeza", cuello, bulto, ml, new Vector3(0f, 0.75f, 0.14f), new Vector3(0.26f, 0.26f, 0.36f));
                Pieza("Hocico", cuello, bulto, ml, new Vector3(0f, 0.7f, 0.3f), new Vector3(0.16f, 0.14f, 0.16f));
                Pieza("OjoI", cuello, bulto, mo, new Vector3(-0.1f, 0.8f, 0.24f), Vector3.one * 0.05f);
                Pieza("OjoD", cuello, bulto, mo, new Vector3(0.1f, 0.8f, 0.24f), Vector3.one * 0.05f);
                Pieza("OrejaI", cuello, bulto, ml, new Vector3(-0.08f, 0.95f, 0.08f), new Vector3(0.06f, 0.18f, 0.05f));
                Pieza("OrejaD", cuello, bulto, ml, new Vector3(0.08f, 0.95f, 0.08f), new Vector3(0.06f, 0.18f, 0.05f));
                Pieza("BorlaI", cuello, bulto, borla, new Vector3(-0.09f, 1.03f, 0.08f), Vector3.one * 0.07f);
                Pieza("BorlaD", cuello, bulto, borla, new Vector3(0.09f, 1.03f, 0.08f), Vector3.one * 0.07f);
                Pieza("Cola", g.transform, bulto, ml, new Vector3(0f, 1.05f, -0.48f), new Vector3(0.14f, 0.14f, 0.12f));
                Transform[] patas = new Transform[4];
                Vector3[] donde = { new Vector3(-0.17f, 0.75f, 0.3f), new Vector3(0.17f, 0.75f, 0.3f), new Vector3(-0.17f, 0.75f, -0.3f), new Vector3(0.17f, 0.75f, -0.3f) };
                for (int p = 0; p < 4; p++)
                {
                    Transform pt = new GameObject("Pata" + p).transform; pt.SetParent(g.transform, false); pt.localPosition = donde[p];
                    Pieza("Pata", pt, caja, ml, new Vector3(0f, -0.37f, 0f), new Vector3(0.11f, 0.75f, 0.11f));
                    patas[p] = pt;
                }
                BoxCollider bc = g.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 0.95f, 0f); bc.size = new Vector3(0.55f, 0.6f, 0.95f);
                float esc = Random.Range(0.85f, 1.1f) * (Random.value < 0.25f ? 0.65f : 1f);   // algunas crías
                g.transform.localScale = Vector3.one * esc;
                Vector3 pos = casa + new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(-4f, 4f));
                pos.y = Altura(pos.x, pos.z);
                g.transform.position = pos;
                g.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                alpacas.Add(new Alpaca
                {
                    t = g.transform, cuello = cuello, patas0 = patas[0], patas1 = patas[1], patas2 = patas[2], patas3 = patas[3],
                    casa = casa, destino = pos, espera = Random.Range(0f, 6f), fase = Random.Range(0f, 6.28f), vel = Random.Range(0.8f, 1.2f),
                });
            }
        }
    }

    Vector3 LugarParaManada(float cerca, float rMin, float rMax, float radio)
    {
        for (int k = 0; k < 40; k++)
        {
            Vector2 q = PuntoAlAzar(cerca, rMin, rMax);
            if (PuntoLibre(q.x, q.y, radio, 18f, out Vector3 p)) return p;
        }
        return new Vector3(float.NaN, 0f, 0f);
    }

    Transform[] Patas(Transform padre, Mesh caja, Material m, Vector3[] donde, float largo, float grueso)
    {
        Transform[] patas = new Transform[donde.Length];
        for (int p = 0; p < donde.Length; p++)
        {
            Transform pt = new GameObject("Pata" + p).transform; pt.SetParent(padre, false); pt.localPosition = donde[p];
            Pieza("Pata", pt, caja, m, new Vector3(0f, -largo * 0.5f, 0f), new Vector3(grueso, largo, grueso));
            patas[p] = pt;
        }
        return patas;
    }

    void Soltar(GameObject g, Transform cuello, Transform[] patas, Vector3 casa, int especie, float radio, float vel, float dispersion)
    {
        Vector3 pos = casa + new Vector3(Random.Range(-dispersion, dispersion), 0f, Random.Range(-dispersion, dispersion));
        pos.y = Altura(pos.x, pos.z);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        alpacas.Add(new Alpaca
        {
            t = g.transform, cuello = cuello, patas0 = patas[0], patas1 = patas[1],
            patas2 = patas.Length > 2 ? patas[2] : null, patas3 = patas.Length > 3 ? patas[3] : null,
            casa = casa, destino = pos, espera = Random.Range(0f, 5f), fase = Random.Range(0f, 6.28f), vel = vel,
            especie = especie, radio = radio,
        });
    }

    void CrearOvejas()
    {
        Mesh lana = Formas.Bulto(2, 0.18f, 21), bulto = Formas.Bulto(1, 0.08f, 8), caja = Formas.Caja();
        Material blanca = Mat(new Color(0.95f, 0.94f, 0.9f), 0.02f), gris = Mat(new Color(0.75f, 0.73f, 0.7f), 0.02f);
        Material cara = Mat(new Color(0.12f, 0.1f, 0.1f), 0.2f), ojo = Mat(new Color(0.95f, 0.9f, 0.7f), 0.5f);
        for (int m = 0; m < 6; m++)
        {
            Vector3 casa = LugarParaManada(0.7f, 20f, 50f, 3f);
            if (float.IsNaN(casa.x)) continue;
            int n = Random.Range(3, 6);
            for (int i = 0; i < n; i++)
            {
                GameObject g = new GameObject("Oveja"); g.transform.SetParent(transform, false);
                Pieza("Lana", g.transform, lana, Random.value < 0.8f ? blanca : gris, new Vector3(0f, 0.62f, 0f), new Vector3(0.62f, 0.55f, 0.85f), true);
                Transform cuello = new GameObject("Cuello").transform; cuello.SetParent(g.transform, false); cuello.localPosition = new Vector3(0f, 0.7f, 0.38f);
                Pieza("Cabeza", cuello, bulto, cara, new Vector3(0f, 0.02f, 0.14f), new Vector3(0.2f, 0.22f, 0.3f));
                Pieza("Copete", cuello, lana, blanca, new Vector3(0f, 0.13f, 0.08f), new Vector3(0.2f, 0.12f, 0.18f));
                Pieza("OrejaI", cuello, bulto, cara, new Vector3(-0.13f, 0.06f, 0.08f), new Vector3(0.14f, 0.05f, 0.07f));
                Pieza("OrejaD", cuello, bulto, cara, new Vector3(0.13f, 0.06f, 0.08f), new Vector3(0.14f, 0.05f, 0.07f));
                Pieza("OjoI", cuello, bulto, ojo, new Vector3(-0.08f, 0.06f, 0.22f), Vector3.one * 0.04f);
                Pieza("OjoD", cuello, bulto, ojo, new Vector3(0.08f, 0.06f, 0.22f), Vector3.one * 0.04f);
                Transform[] patas = Patas(g.transform, caja, cara,
                    new[] { new Vector3(-0.15f, 0.4f, 0.25f), new Vector3(0.15f, 0.4f, 0.25f), new Vector3(-0.15f, 0.4f, -0.25f), new Vector3(0.15f, 0.4f, -0.25f) }, 0.4f, 0.08f);
                g.transform.localScale = Vector3.one * Random.Range(0.85f, 1.1f);
                Soltar(g, cuello, patas, casa, 1, 10f, Random.Range(0.6f, 0.9f), 4f);
            }
        }
    }

    void CrearGallinas()
    {
        Mesh bulto = Formas.Bulto(1, 0.06f, 6), caja = Formas.Caja();
        Material[] plumas = { Mat(new Color(0.95f, 0.93f, 0.88f), 0.1f), Mat(new Color(0.62f, 0.35f, 0.18f), 0.1f), Mat(new Color(0.2f, 0.18f, 0.18f), 0.2f) };
        Material cresta = Mat(new Color(0.9f, 0.15f, 0.12f), 0.3f), pico = Mat(new Color(1f, 0.72f, 0.15f), 0.3f), negro = Mat(new Color(0.05f, 0.05f, 0.05f), 0.5f);
        foreach (Transform casaT in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (!casaT.name.StartsWith("Casa_")) continue;
            Vector3 casa = Vector3.zero; bool ok = false;
            for (int k = 0; k < 25 && !ok; k++)
            {
                Vector2 d = Random.insideUnitCircle.normalized * Random.Range(5f, 10f);
                ok = PuntoLibre(casaT.position.x + d.x, casaT.position.z + d.y, 1f, 20f, out casa);
            }
            if (!ok) continue;
            int n = Random.Range(4, 8);
            for (int i = 0; i < n; i++)
            {
                Material pl = plumas[Random.Range(0, plumas.Length)];
                GameObject g = new GameObject("Gallina"); g.transform.SetParent(transform, false);
                Pieza("Cuerpo", g.transform, bulto, pl, new Vector3(0f, 0.25f, 0f), new Vector3(0.24f, 0.24f, 0.32f), true);
                Pieza("Cola", g.transform, bulto, pl, new Vector3(0f, 0.34f, -0.15f), new Vector3(0.1f, 0.2f, 0.1f));
                Transform cuello = new GameObject("Cuello").transform; cuello.SetParent(g.transform, false); cuello.localPosition = new Vector3(0f, 0.32f, 0.1f);
                Pieza("Cabeza", cuello, bulto, pl, new Vector3(0f, 0.1f, 0.06f), Vector3.one * 0.13f);
                Pieza("Cresta", cuello, bulto, cresta, new Vector3(0f, 0.18f, 0.06f), new Vector3(0.03f, 0.07f, 0.08f));
                Pieza("Pico", cuello, bulto, pico, new Vector3(0f, 0.09f, 0.14f), new Vector3(0.04f, 0.035f, 0.07f));
                Pieza("OjoI", cuello, bulto, negro, new Vector3(-0.055f, 0.12f, 0.09f), Vector3.one * 0.025f);
                Pieza("OjoD", cuello, bulto, negro, new Vector3(0.055f, 0.12f, 0.09f), Vector3.one * 0.025f);
                Transform[] patas = Patas(g.transform, caja, pico, new[] { new Vector3(-0.05f, 0.15f, 0f), new Vector3(0.05f, 0.15f, 0f) }, 0.15f, 0.025f);
                Soltar(g, cuello, patas, casa, 2, 4f, Random.Range(0.8f, 1.3f), 2f);
            }
        }
    }

    void CrearPerros()
    {
        Mesh bulto = Formas.Bulto(1, 0.08f, 12), caja = Formas.Caja();
        Color[] pelos = { new Color(0.85f, 0.72f, 0.5f), new Color(0.25f, 0.2f, 0.18f), new Color(0.95f, 0.93f, 0.88f), new Color(0.6f, 0.4f, 0.25f) };
        Material negro = Mat(new Color(0.05f, 0.05f, 0.05f), 0.5f), lengua = Mat(new Color(0.9f, 0.4f, 0.45f), 0.4f);
        int puestos = 0;
        foreach (Transform casaT in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (!casaT.name.StartsWith("Casa_") || puestos >= 7) continue;
            Vector3 casa = Vector3.zero; bool ok = false;
            for (int k = 0; k < 25 && !ok; k++)
            {
                Vector2 d = Random.insideUnitCircle.normalized * Random.Range(6f, 12f);
                ok = PuntoLibre(casaT.position.x + d.x, casaT.position.z + d.y, 0.8f, 20f, out casa);
            }
            if (!ok) continue;
            Material pelo = Mat(pelos[Random.Range(0, pelos.Length)], 0.1f);
            GameObject g = new GameObject("Perro"); g.transform.SetParent(transform, false);
            Pieza("Cuerpo", g.transform, bulto, pelo, new Vector3(0f, 0.42f, 0f), new Vector3(0.28f, 0.26f, 0.6f), true);
            Pieza("Cola", g.transform, bulto, pelo, new Vector3(0f, 0.55f, -0.33f), new Vector3(0.06f, 0.2f, 0.06f));
            Transform cuello = new GameObject("Cuello").transform; cuello.SetParent(g.transform, false); cuello.localPosition = new Vector3(0f, 0.52f, 0.25f);
            Pieza("Cabeza", cuello, bulto, pelo, new Vector3(0f, 0.08f, 0.1f), new Vector3(0.22f, 0.2f, 0.24f));
            Pieza("Hocico", cuello, bulto, pelo, new Vector3(0f, 0.04f, 0.24f), new Vector3(0.12f, 0.1f, 0.14f));
            Pieza("Nariz", cuello, bulto, negro, new Vector3(0f, 0.06f, 0.31f), Vector3.one * 0.05f);
            Pieza("Lengua", cuello, bulto, lengua, new Vector3(0f, -0.01f, 0.27f), new Vector3(0.05f, 0.02f, 0.07f));
            Pieza("OjoI", cuello, bulto, negro, new Vector3(-0.06f, 0.13f, 0.2f), Vector3.one * 0.035f);
            Pieza("OjoD", cuello, bulto, negro, new Vector3(0.06f, 0.13f, 0.2f), Vector3.one * 0.035f);
            Pieza("OrejaI", cuello, bulto, pelo, new Vector3(-0.09f, 0.2f, 0.06f), new Vector3(0.06f, 0.12f, 0.05f));
            Pieza("OrejaD", cuello, bulto, pelo, new Vector3(0.09f, 0.2f, 0.06f), new Vector3(0.06f, 0.12f, 0.05f));
            Transform[] patas = Patas(g.transform, caja, pelo,
                new[] { new Vector3(-0.09f, 0.32f, 0.2f), new Vector3(0.09f, 0.32f, 0.2f), new Vector3(-0.09f, 0.32f, -0.2f), new Vector3(0.09f, 0.32f, -0.2f) }, 0.32f, 0.07f);
            Soltar(g, cuello, patas, casa, 3, 14f, Random.Range(1.4f, 2f), 2f);
            puestos++;
        }
    }

    /// Patos nadando en el río (se quedan siempre en el agua).
    void CrearPatos()
    {
        if (aguaRio.Count == 0) return;
        Mesh bulto = Formas.Bulto(1, 0.05f, 31);
        Material blanco = Mat(new Color(0.95f, 0.95f, 0.92f), 0.3f), cafe = Mat(new Color(0.5f, 0.38f, 0.25f), 0.3f);
        Material verde = Mat(new Color(0.1f, 0.4f, 0.25f), 0.6f), pico = Mat(new Color(1f, 0.6f, 0.1f), 0.3f), negro = Mat(new Color(0.05f, 0.05f, 0.05f), 0.5f);
        for (int gpo = 0; gpo < 4; gpo++)
        {
            Vector3 c = aguaRio[Random.Range(0, aguaRio.Count)];
            int n = Random.Range(3, 6);
            for (int i = 0; i < n; i++)
            {
                bool macho = Random.value < 0.5f;
                GameObject g = new GameObject("Pato"); g.transform.SetParent(transform, false);
                Pieza("Cuerpo", g.transform, bulto, macho ? blanco : cafe, new Vector3(0f, 0.08f, 0f), new Vector3(0.22f, 0.16f, 0.34f));
                Pieza("Cola", g.transform, bulto, macho ? blanco : cafe, new Vector3(0f, 0.13f, -0.17f), new Vector3(0.1f, 0.08f, 0.1f));
                Pieza("Cabeza", g.transform, bulto, macho ? verde : cafe, new Vector3(0f, 0.25f, 0.13f), Vector3.one * 0.12f);
                Pieza("Pico", g.transform, bulto, pico, new Vector3(0f, 0.23f, 0.21f), new Vector3(0.05f, 0.025f, 0.08f));
                Pieza("OjoI", g.transform, bulto, negro, new Vector3(-0.045f, 0.27f, 0.17f), Vector3.one * 0.02f);
                Pieza("OjoD", g.transform, bulto, negro, new Vector3(0.045f, 0.27f, 0.17f), Vector3.one * 0.02f);
                g.transform.position = c + new Vector3(Random.Range(-1.5f, 1.5f), 0f, Random.Range(-1.5f, 1.5f));
                peces.Add(new Pez
                {
                    t = g.transform, centro = c, mitad = new Vector2(6f, 6f), y = c.y - 0.02f, vel = 0.4f,
                    rumbo = Random.Range(0f, 360f), fase = Random.Range(0f, 6.28f), enRio = true, pato = true, proximoSalto = 9e9f,
                });
            }
        }
    }

    void MoverAlpacas(float t, float dt)
    {
        Vector3 val = JugadorValeria.Instancia != null ? JugadorValeria.Instancia.transform.position : new Vector3(9e5f, 0f, 9e5f);
        foreach (Alpaca a in alpacas)
        {
            if (a.t == null) continue;
            Vector3 pos = a.t.position;
            Vector3 hacia = a.destino - pos; hacia.y = 0f;
            bool camina = a.espera <= 0f && hacia.magnitude > 0.4f;
            float paso = 0f;
            if (camina)
            {
                Vector3 dir = hacia.normalized;
                // si algo le bloquea el paso, busca otro lugar
                if (Physics.Raycast(pos + Vector3.up * 0.9f, dir, out RaycastHit h, 1.4f, ~0, QueryTriggerInteraction.Ignore) && !(h.collider is TerrainCollider) && !h.collider.transform.IsChildOf(a.t))
                { a.destino = pos; a.espera = 1f; }
                else
                {
                    Vector3 n = pos + dir * a.vel * dt;
                    if (!HayAgua(n.x, n.z) && Pendiente(n.x, n.z) < 28f) pos = n; else { a.destino = pos; a.espera = 1f; }
                    a.t.rotation = Quaternion.Slerp(a.t.rotation, Quaternion.LookRotation(dir), dt * 3f);
                    paso = Mathf.Sin(t * (a.especie == 2 ? 16f : a.especie == 3 ? 12f : 7f) * a.vel + a.fase);
                }
            }
            else
            {
                a.espera -= dt;
                if (a.espera <= 0f && hacia.magnitude <= 0.4f)
                {
                    Vector2 r = Random.insideUnitCircle * a.radio;
                    a.destino = a.casa + new Vector3(r.x, 0f, r.y);
                    a.espera = Random.Range(3f, 9f) * (Random.value < 0.5f ? 1f : 0f);
                }
            }
            pos.y = Altura(pos.x, pos.z);
            a.t.position = pos;
            if (a.patas0 != null) a.patas0.localRotation = Quaternion.Euler(paso * 25f, 0f, 0f);
            if (a.patas3 != null) a.patas3.localRotation = Quaternion.Euler(paso * 25f, 0f, 0f);
            if (a.patas1 != null) a.patas1.localRotation = Quaternion.Euler(-paso * 25f, 0f, 0f);
            if (a.patas2 != null) a.patas2.localRotation = Quaternion.Euler(-paso * 25f, 0f, 0f);
            // pasta con la cabeza abajo cuando está quieta; mira a Valeria si se acerca
            bool curiosa = (val - pos).sqrMagnitude < 36f;
            float cabeza;
            if (a.especie == 2)   // la gallina picotea rapidito
                cabeza = camina ? 0f : Mathf.Max(0f, Mathf.Sin(t * 9f + a.fase)) * 60f;
            else if (a.especie == 3)   // el perro olfatea el suelo o mira a Valeria moviendo la cabeza
                cabeza = camina ? 10f : curiosa ? -15f + Mathf.Sin(t * 6f) * 5f : 35f + Mathf.Sin(t * 4f + a.fase) * 10f;
            else
                cabeza = camina ? 0f : curiosa ? -10f : (a.especie == 1 ? 35f : 55f) + Mathf.Sin(t * 1.5f + a.fase) * 8f;
            a.cuello.localRotation = Quaternion.Slerp(a.cuello.localRotation, Quaternion.Euler(cabeza, 0f, 0f), dt * (a.especie == 2 ? 14f : 2f));
        }
    }

    // =====================================================================
    // MARIPOSAS, LUCIÉRNAGAS, BURBUJAS Y LUCES RARAS
    // =====================================================================
    class Bicho { public Transform t, a1, a2; public Vector3 casa, vel; public float fase, radio, vida; public Renderer r; }

    void CrearBichos()
    {
        Mesh ala = Formas.Ala();
        Mesh punto = Formas.Bulto(0, 0f, 1);
        Color[] colores = { new Color(1f, 0.85f, 0.2f), new Color(0.95f, 0.45f, 0.15f), new Color(0.35f, 0.65f, 1f), new Color(0.95f, 0.95f, 0.98f), new Color(0.85f, 0.35f, 0.85f) };
        for (int i = 0; i < 64; i++)
        {
            Vector2 q = PuntoAlAzar(0.9f, 2f, 18f);
            if (!PuntoLibre(q.x, q.y, 0.2f, 40f, out Vector3 p)) continue;
            Material m = Mat(colores[Random.Range(0, colores.Length)], 0.1f);
            GameObject g = new GameObject("Mariposa"); g.transform.SetParent(transform, false);
            Transform a1 = new GameObject("A1").transform; a1.SetParent(g.transform, false);
            Transform a2 = new GameObject("A2").transform; a2.SetParent(g.transform, false);
            Pieza("Ala", a1, ala, m, Vector3.zero, new Vector3(-0.12f, 0.12f, 0.12f));
            Pieza("Ala", a2, ala, m, Vector3.zero, new Vector3(0.12f, 0.12f, 0.12f));
            g.transform.position = p + Vector3.up * 1f;
            mariposas.Add(new Bicho { t = g.transform, a1 = a1, a2 = a2, casa = p + Vector3.up * 1f, fase = Random.Range(0f, 6.28f), radio = Random.Range(2f, 5f) });
        }

        // luciérnagas junto al agua y las casas (salen al atardecer y de noche)
        Material luz = Mat(new Color(0.85f, 1f, 0.45f), 0f, true);
        for (int i = 0; i < 130; i++)
        {
            Vector2 q = PuntoAlAzar(0.85f, 2f, 22f);
            if (!DentroTerreno(q.x, q.y, 6f)) continue;
            Vector3 p = new Vector3(q.x, Altura(q.x, q.y) + Random.Range(0.5f, 2.2f), q.y);
            GameObject g = Pieza("Luciernaga", transform, punto, luz, Vector3.zero, Vector3.one * 0.07f);
            g.transform.position = p;
            luciernagas.Add(new Bicho { t = g.transform, casa = p, fase = Random.Range(0f, 6.28f), radio = Random.Range(1f, 3f), r = g.GetComponent<Renderer>() });
        }
    }

    void CrearMisterio()
    {
        Mesh punto = Formas.Bulto(1, 0f, 1);
        // burbujas verdes que salen del río envenenado
        Renderer toxico = null;
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (r.gameObject.name == "Rio_Agua_Toxica") toxico = r;
        if (toxico != null)
        {
            Material verde = Mat(new Color(0.45f, 1f, 0.2f), 0.9f, true);
            MeshFilter mf = toxico.GetComponent<MeshFilter>();
            Mesh m = mf != null ? mf.sharedMesh : null;
            if (m != null && m.isReadable)
            {
                Vector3[] v = m.vertices;
                for (int i = 0; i < 70; i++)
                {
                    Vector3 p = toxico.transform.TransformPoint(v[Random.Range(0, v.Length)]);
                    GameObject g = Pieza("Burbuja_Toxica", transform, punto, verde, Vector3.zero, Vector3.one * 0.12f);
                    g.transform.position = p;
                    burbujas.Add(new Bicho { t = g.transform, casa = p, fase = Random.Range(0f, 3f), r = g.GetComponent<Renderer>(), a1 = toxico.transform });
                }
            }
        }

        // luces extrañas en los cerros: aparecen de noche y se apagan si te acercas
        Material farol = Mat(new Color(1f, 0.55f, 0.15f), 0f, true);
        for (int i = 0; i < 6; i++)
        {
            Vector3 p = Vector3.zero; bool ok = false;
            for (int k = 0; k < 60 && !ok; k++)
            {
                float x = tPos.x + Random.Range(0.1f, 0.9f) * tTam.x, z = tPos.z + Random.Range(0.1f, 0.9f) * tTam.z;
                float y = Altura(x, z);
                if (y > tPos.y + tTam.y * 0.18f && !HayAgua(x, z)) { p = new Vector3(x, y + 1.3f, z); ok = true; }
            }
            if (!ok) continue;
            GameObject g = Pieza("Luz_Extrana", transform, punto, farol, Vector3.zero, Vector3.one * 0.45f);
            g.transform.position = p;
            lucesRaras.Add(new Bicho { t = g.transform, casa = p, fase = Random.Range(0f, 6.28f), radio = 8f, r = g.GetComponent<Renderer>(), vida = 1f });
        }
    }

    void MoverBichos(float t, float dt, int momento)
    {
        Vector3 val = JugadorValeria.Instancia != null ? JugadorValeria.Instancia.transform.position : new Vector3(9e5f, 0f, 9e5f);
        bool dia = momento == 0;
        foreach (Bicho b in mariposas)
        {
            if (b.t == null) continue;
            if (b.t.gameObject.activeSelf != dia) b.t.gameObject.SetActive(dia);
            if (!dia) continue;
            float s = t * 0.4f + b.fase;
            b.t.position = b.casa + new Vector3(Mathf.Sin(s) * b.radio, Mathf.Sin(s * 2.3f) * 0.5f, Mathf.Sin(s * 1.3f) * b.radio * 0.7f);
            b.t.rotation = Quaternion.Euler(0f, Mathf.Atan2(Mathf.Cos(s), Mathf.Cos(s * 1.3f) * 0.9f) * Mathf.Rad2Deg, 0f);
            float al = Mathf.Sin(t * 22f + b.fase) * 60f;
            b.a1.localRotation = Quaternion.Euler(0f, 0f, -al); b.a2.localRotation = Quaternion.Euler(0f, 0f, al);
        }
        bool oscuro = momento > 0 || (Juego.I != null && Juego.I.EnMenu);
        foreach (Bicho b in luciernagas)
        {
            if (b.t == null) continue;
            if (b.t.gameObject.activeSelf != oscuro) b.t.gameObject.SetActive(oscuro);
            if (!oscuro) continue;
            float s = t * 0.5f + b.fase;
            b.t.position = b.casa + new Vector3(Mathf.Sin(s) * b.radio, Mathf.Sin(s * 1.7f) * 0.6f, Mathf.Cos(s * 0.8f) * b.radio);
            float brillo = Mathf.Clamp01(Mathf.Sin(t * 2.2f + b.fase * 3f) * 1.5f);
            b.t.localScale = Vector3.one * (0.02f + 0.07f * brillo);
        }
        foreach (Bicho b in burbujas)
        {
            if (b.t == null) continue;
            bool ver = b.a1 != null && b.a1.gameObject.activeInHierarchy;
            if (b.t.gameObject.activeSelf != ver) b.t.gameObject.SetActive(ver);
            if (!ver) continue;
            float k = Mathf.Repeat(t * 0.6f + b.fase, 3f);   // sube, crece y revienta
            b.t.position = b.casa + Vector3.up * (k * 0.25f);
            b.t.localScale = Vector3.one * (k < 2.6f ? 0.05f + k * 0.05f : 0f);
        }
        bool noche = momento == 2 || (Juego.I != null && Juego.I.EnMenu);
        foreach (Bicho b in lucesRaras)
        {
            if (b.t == null) continue;
            float d = (val - b.t.position).magnitude;
            float objetivo = noche ? (d < 30f ? 0f : 1f) : 0f;
            b.vida = Mathf.MoveTowards(b.vida, objetivo, dt * (objetivo < b.vida ? 2.5f : 0.3f));
            bool ver = b.vida > 0.01f;
            if (b.t.gameObject.activeSelf != ver) b.t.gameObject.SetActive(ver);
            if (!ver) continue;
            float s = t * 0.12f + b.fase;
            Vector3 p = b.casa + new Vector3(Mathf.Sin(s) * b.radio, 0f, Mathf.Cos(s * 0.7f) * b.radio);
            if (DentroTerreno(p.x, p.z, 1f)) p.y = Altura(p.x, p.z) + 1.3f + Mathf.Sin(t * 1.3f + b.fase) * 0.15f;
            b.t.position = p;
            float parpadeo = 0.85f + Mathf.Sin(t * 9f + b.fase) * 0.08f + Mathf.Sin(t * 23f) * 0.05f;
            b.t.localScale = Vector3.one * 0.45f * b.vida * parpadeo;
        }
    }

    // =====================================================================
    // LA META: un círculo de pilares de luz dorada con el letrero "META"
    // =====================================================================
    Transform metaObjetivo, portal, anilloPortal;
    readonly List<Transform> pilares = new List<Transform>();
    readonly List<Bicho> chispas = new List<Bicho>();
    TextMesh letreroMeta;

    public void MostrarMeta(Transform meta) { metaObjetivo = meta; }

    void ConstruirPortal()
    {
        portal = new GameObject("Portal_Meta").transform;
        portal.SetParent(transform, false);
        Mesh caja = Formas.Caja(), punto = Formas.Bulto(1, 0f, 1);
        Material oro = Mat(new Color(1f, 0.78f, 0.28f), 0f, true), claro = Mat(new Color(1f, 0.95f, 0.7f), 0f, true);
        const int n = 12; const float radio = 2.4f;
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n;
            GameObject p = Pieza("Pilar", portal, caja, oro, new Vector3(Mathf.Sin(a) * radio, 1.2f, Mathf.Cos(a) * radio), new Vector3(0.12f, 2.4f, 0.12f));
            pilares.Add(p.transform);
        }
        anilloPortal = new GameObject("Anillo").transform; anilloPortal.SetParent(portal, false);
        for (int i = 0; i < 20; i++)
        {
            float a = i * Mathf.PI * 2f / 20f;
            Pieza("Luz", anilloPortal, punto, claro, new Vector3(Mathf.Sin(a) * radio, 0f, Mathf.Cos(a) * radio), Vector3.one * 0.22f);
        }
        Pieza("Suelo", portal, punto, oro, new Vector3(0f, 0.03f, 0f), new Vector3(radio * 2f, 0.04f, radio * 2f));
        for (int i = 0; i < 18; i++)
        {
            GameObject c = Pieza("Chispa", portal, punto, claro, Vector3.zero, Vector3.one * 0.12f);
            chispas.Add(new Bicho { t = c.transform, fase = Random.Range(0f, 1f), radio = Random.Range(0.3f, radio * 0.9f), vida = Random.Range(0f, 6.28f) });
        }
        GameObject l = new GameObject("Letrero");
        l.transform.SetParent(portal, false); l.transform.localPosition = Vector3.up * 3.6f;
        letreroMeta = l.AddComponent<TextMesh>();
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        letreroMeta.font = f; l.GetComponent<MeshRenderer>().sharedMaterial = f.material;
        letreroMeta.text = "META"; letreroMeta.fontSize = 90; letreroMeta.characterSize = 0.07f;
        letreroMeta.anchor = TextAnchor.MiddleCenter; letreroMeta.fontStyle = FontStyle.Bold;
        letreroMeta.color = new Color(1f, 0.85f, 0.35f);
    }

    void MoverPortal(float t)
    {
        bool ver = metaObjetivo != null && Juego.I != null && Juego.I.Jugando;
        if (ver && portal == null) ConstruirPortal();
        if (portal == null) return;
        if (portal.gameObject.activeSelf != ver) portal.gameObject.SetActive(ver);
        if (!ver) return;
        Vector3 p = metaObjetivo.position;
        if (DentroTerreno(p.x, p.z, 0f)) p.y = Mathf.Max(p.y, Altura(p.x, p.z));
        portal.position = p;
        // más brillante cuando la meta es lo que toca
        Objetivo a = Juego.I.Actual;
        bool toca = a != null && a.tipo == "meta";
        float alto = toca ? 1f + Mathf.Sin(t * 3f) * 0.12f : 0.35f;
        for (int i = 0; i < pilares.Count; i++)
        {
            float k = alto * (0.85f + Mathf.Sin(t * 4f + i) * 0.15f);
            pilares[i].localScale = new Vector3(0.12f, 2.4f * k, 0.12f);
            pilares[i].localPosition = new Vector3(pilares[i].localPosition.x, 1.2f * k, pilares[i].localPosition.z);
        }
        anilloPortal.localRotation = Quaternion.Euler(0f, t * 40f, 0f);
        anilloPortal.localPosition = Vector3.up * (1.2f + Mathf.Sin(t * 1.5f) * 0.6f) * alto;
        foreach (Bicho c in chispas)
        {
            float k = Mathf.Repeat(t * 0.35f + c.fase, 1f);
            c.t.localPosition = new Vector3(Mathf.Sin(c.vida + t * 0.5f) * c.radio, k * 3.5f * alto, Mathf.Cos(c.vida + t * 0.5f) * c.radio);
            c.t.localScale = Vector3.one * 0.12f * (1f - k) * (toca ? 1f : 0.5f);
        }
        letreroMeta.gameObject.SetActive(toca);
        Camera cam = Camera.main;
        if (cam != null) letreroMeta.transform.rotation = Quaternion.LookRotation(letreroMeta.transform.position - cam.transform.position);
    }

    // =====================================================================
    // CELEBRACIÓN: lluvia de luces de colores alrededor de Valeria
    // =====================================================================
    readonly List<Bicho> confeti = new List<Bicho>();

    public void Celebrar(Vector3 donde)
    {
        Mesh punto = Formas.Bulto(0, 0f, 1);
        Color[] colores = { new Color(1f, 0.8f, 0.3f), new Color(0.65f, 0.5f, 1f), new Color(0.55f, 1f, 0.35f), new Color(1f, 0.45f, 0.4f), new Color(0.4f, 0.85f, 1f) };
        for (int i = 0; i < 70; i++)
        {
            GameObject g = Pieza("Confeti", transform, punto, Mat(colores[i % colores.Length], 0f, true), Vector3.zero, Vector3.one * Random.Range(0.08f, 0.16f));
            g.transform.position = donde + Vector3.up * 1f;
            Vector3 v = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized * Random.Range(1.5f, 4.5f) + Vector3.up * Random.Range(4f, 8f);
            confeti.Add(new Bicho { t = g.transform, vel = v, vida = Random.Range(2.2f, 3.2f) });
        }
    }

    void MoverConfeti(float dt)
    {
        for (int i = confeti.Count - 1; i >= 0; i--)
        {
            Bicho b = confeti[i];
            b.vida -= dt;
            if (b.t == null || b.vida <= 0f) { if (b.t != null) Destroy(b.t.gameObject); confeti.RemoveAt(i); continue; }
            b.vel += Vector3.down * 6f * dt;
            b.vel *= 1f - dt * 0.8f;
            b.t.position += b.vel * dt;
            b.t.Rotate(200f * dt, 300f * dt, 0f);
            if (b.vida < 0.6f) b.t.localScale *= 1f - dt * 3f;
        }
    }

    // =====================================================================
    // SE VE MÁS 3D: post-proceso de cine
    // =====================================================================
    Volume volumen;
    DepthOfField desenfoque;

    void PostProceso()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            UniversalAdditionalCameraData datos = cam.GetUniversalAdditionalCameraData();
            if (datos != null)
            {
                datos.renderPostProcessing = true;
                datos.antialiasing = AntialiasingMode.FastApproximateAntialiasing;   // bordes suaves
            }
        }
        if (Juego.I != null && Juego.I.sol != null)
        {
            Juego.I.sol.shadows = LightShadows.Soft;
            Juego.I.sol.shadowStrength = 0.75f;
        }

        GameObject g = new GameObject("PostProceso_Cine");
        g.transform.SetParent(transform, false);
        volumen = g.AddComponent<Volume>();
        volumen.isGlobal = true;
        volumen.priority = 5f;
        VolumeProfile perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        volumen.profile = perfil;

        Bloom bloom = perfil.Add<Bloom>(true);              // las luces doradas, las luciérnagas y la luna brillan de verdad
        bloom.threshold.Override(0.9f);
        bloom.intensity.Override(0.6f);
        bloom.scatter.Override(0.65f);

        Tonemapping tono = perfil.Add<Tonemapping>(true);
        tono.mode.Override(TonemappingMode.Neutral);

        ColorAdjustments color = perfil.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.15f);
        color.contrast.Override(14f);
        color.saturation.Override(14f);

        Vignette vineta = perfil.Add<Vignette>(true);
        vineta.intensity.Override(0.22f);
        vineta.smoothness.Override(0.45f);

        desenfoque = perfil.Add<DepthOfField>(true);         // en el menú, el fondo se desenfoca como en el cine
        desenfoque.mode.Override(DepthOfFieldMode.Gaussian);
        desenfoque.gaussianStart.Override(9f);
        desenfoque.gaussianEnd.Override(35f);
        desenfoque.active = false;
    }

    // =====================================================================
    // LLUVIA CON RELÁMPAGOS (nivel 14)
    // =====================================================================
    bool lloviendo;
    Mesh mallaLluvia;
    GameObject lluviaObj;
    Vector3[] gotas, vertLluvia;
    float proximoRayo = 6f, rayo, solNormal = -1f;
    const int Gotas = 700;

    public void Lluvia(bool si)
    {
        lloviendo = si;
        if (si && lluviaObj == null)
        {
            lluviaObj = new GameObject("Lluvia");
            lluviaObj.transform.SetParent(transform, false);
            mallaLluvia = new Mesh { name = "lluvia" };
            mallaLluvia.MarkDynamic();
            gotas = new Vector3[Gotas];
            vertLluvia = new Vector3[Gotas * 4];
            int[] tri = new int[Gotas * 6];
            for (int i = 0; i < Gotas; i++)
            {
                gotas[i] = new Vector3(Random.Range(-18f, 18f), Random.Range(-4f, 16f), Random.Range(-18f, 18f));
                int k = i * 4, t = i * 6;
                tri[t] = k; tri[t + 1] = k + 2; tri[t + 2] = k + 1; tri[t + 3] = k + 1; tri[t + 4] = k + 2; tri[t + 5] = k + 3;
            }
            mallaLluvia.vertices = vertLluvia;
            mallaLluvia.triangles = tri;
            lluviaObj.AddComponent<MeshFilter>().sharedMesh = mallaLluvia;
            MeshRenderer r = lluviaObj.AddComponent<MeshRenderer>();
            r.sharedMaterial = MatTransparente(new Color(0.75f, 0.85f, 1f, 0.35f));
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        if (lluviaObj != null) lluviaObj.SetActive(si);
        if (!si && solNormal >= 0f && Juego.I != null && Juego.I.sol != null) Juego.I.sol.intensity = solNormal;
        solNormal = -1f;
    }

    void MoverLluvia(float dt)
    {
        if (!lloviendo || lluviaObj == null) return;
        Camera c = Camera.main;
        if (c == null) return;
        Vector3 centro = c.transform.position;
        Vector3 der = c.transform.right * 0.012f;
        Vector3 caida = new Vector3(1.5f, -16f, 0.8f);
        Vector3 largo = caida.normalized * 0.55f;
        for (int i = 0; i < Gotas; i++)
        {
            Vector3 g = gotas[i] + caida * dt;
            if (g.y < -5f) g = new Vector3(Random.Range(-18f, 18f), 15f, Random.Range(-18f, 18f));
            gotas[i] = g;
            Vector3 p = centro + g;
            int k = i * 4;
            vertLluvia[k] = p - der; vertLluvia[k + 1] = p + der;
            vertLluvia[k + 2] = p - der - largo; vertLluvia[k + 3] = p + der - largo;
        }
        mallaLluvia.vertices = vertLluvia;
        mallaLluvia.bounds = new Bounds(centro, Vector3.one * 60f);

        // relámpagos: el cielo se ilumina de golpe dos veces
        Light sol = Juego.I != null ? Juego.I.sol : null;
        if (sol == null) return;
        if (solNormal < 0f) solNormal = sol.intensity;
        proximoRayo -= dt;
        if (proximoRayo <= 0f) { rayo = 0.5f; proximoRayo = Random.Range(6f, 13f); }
        if (rayo > 0f)
        {
            rayo -= dt;
            bool destello = (rayo > 0.4f) || (rayo > 0.12f && rayo < 0.22f);
            sol.intensity = destello ? solNormal + 2.5f : solNormal;
        }
        else sol.intensity = solNormal * 0.55f;   // tormenta: más oscuro
    }

    // =====================================================================
    // TRUCHITAS QUE SE SUELTAN EN EL RÍO (nivel 17)
    // =====================================================================
    public void SoltarTruchas(Vector3 donde)
    {
        GameObject molde = BuscarMoldeTrucha();
        Mesh cuerpo = Formas.Bulto(1, 0.05f, 2);
        for (int i = 0; i < 6; i++)
        {
            GameObject g;
            Transform cola = null;
            if (molde != null)
            {
                g = Instantiate(molde); g.SetActive(true);
                foreach (Collider c in g.GetComponentsInChildren<Collider>()) Destroy(c);
                foreach (MonoBehaviour mb in g.GetComponentsInChildren<MonoBehaviour>()) Destroy(mb);
                cola = BuscarHijo(g.transform, "Cola");
                if (molde.name.Contains("Muerta")) PintarTrucha(g);
            }
            else
            {
                g = new GameObject("Truchita");
                Pieza("Cuerpo", g.transform, cuerpo, Mat(new Color(0.56f, 0.62f, 0.5f), 0.55f), new Vector3(0f, 0.06f, 0f), new Vector3(0.1f, 0.12f, 0.38f));
            }
            g.name = "Truchita_Libre";
            g.transform.SetParent(transform, true);
            g.transform.localScale = Vector3.one * Random.Range(1f, 1.5f);
            Vector3 agua = donde;
            bool hayRio = PuntoDeAgua(donde + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f)), 30f, out agua);
            Vector3 salida = donde + Vector3.up * 0.6f + new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.6f, 0.6f));
            Pez p = new Pez
            {
                t = g.transform, cola = cola, centro = agua, mitad = new Vector2(4f, 4f), y = agua.y - 0.04f,
                vel = Random.Range(0.8f, 1.6f), rumbo = Random.Range(0f, 360f), fase = Random.Range(0f, 6.28f),
                sano = true, proximoSalto = Random.Range(3f, 10f), enRio = hayRio,
                desde = salida, entrada = -i * 0.25f,   // saltan una tras otra
            };
            g.transform.position = salida;
            peces.Add(p);
        }
        Celebrar(donde);
    }

    // =====================================================================
    // FUEGOS ARTIFICIALES (al ganar de noche y en la gran cena)
    // =====================================================================
    class Cohete { public Transform t; public Vector3 vel; public float vida; public Color color; }
    readonly List<Cohete> cohetes = new List<Cohete>();
    readonly List<Bicho> chispasFuego = new List<Bicho>();
    float fuegosHasta, proximoCohete;
    Vector3 centroFuegos;

    public void Fuegos(Vector3 centro, float segundos)
    {
        centroFuegos = centro;
        fuegosHasta = Time.unscaledTime + segundos;
        proximoCohete = 0f;
    }

    void MoverFuegos(float dt)
    {
        Mesh punto = null;
        if (Time.unscaledTime < fuegosHasta)
        {
            proximoCohete -= dt;
            if (proximoCohete <= 0f)
            {
                proximoCohete = Random.Range(0.25f, 0.7f);
                Color[] col = { new Color(1f, 0.8f, 0.3f), new Color(0.65f, 0.5f, 1f), new Color(0.5f, 1f, 0.4f), new Color(1f, 0.4f, 0.45f), new Color(0.4f, 0.85f, 1f) };
                Color c = col[Random.Range(0, col.Length)];
                punto = Formas.Bulto(0, 0f, 1);
                GameObject g = Pieza("Cohete", transform, punto, Mat(c, 0f, true), Vector3.zero, Vector3.one * 0.18f);
                g.transform.position = centroFuegos + new Vector3(Random.Range(-14f, 14f), 0f, Random.Range(-14f, 14f));
                cohetes.Add(new Cohete { t = g.transform, vel = new Vector3(Random.Range(-1f, 1f), Random.Range(20f, 26f), Random.Range(-1f, 1f)), vida = Random.Range(1.1f, 1.5f), color = c });
            }
        }
        for (int i = cohetes.Count - 1; i >= 0; i--)
        {
            Cohete k = cohetes[i];
            k.vida -= dt; k.vel += Vector3.down * 9f * dt;
            k.t.position += k.vel * dt;
            if (k.vida > 0f) continue;
            // ¡estalla!
            if (punto == null) punto = Formas.Bulto(0, 0f, 1);
            Material m = Mat(k.color, 0f, true);
            for (int s = 0; s < 36; s++)
            {
                GameObject c = Pieza("Chispa", transform, punto, m, Vector3.zero, Vector3.one * 0.16f);
                c.transform.position = k.t.position;
                chispasFuego.Add(new Bicho { t = c.transform, vel = Random.onUnitSphere * Random.Range(7f, 11f), vida = Random.Range(1.2f, 1.8f) });
            }
            Destroy(k.t.gameObject); cohetes.RemoveAt(i);
        }
        for (int i = chispasFuego.Count - 1; i >= 0; i--)
        {
            Bicho b = chispasFuego[i];
            b.vida -= dt;
            if (b.vida <= 0f || b.t == null) { if (b.t != null) Destroy(b.t.gameObject); chispasFuego.RemoveAt(i); continue; }
            b.vel = b.vel * (1f - dt * 1.8f) + Vector3.down * 2.5f * dt;
            b.t.position += b.vel * dt;
            b.t.localScale = Vector3.one * 0.16f * Mathf.Clamp01(b.vida);
        }
    }

    // =====================================================================
    // LETREROS (explican qué es cada construcción)
    // =====================================================================
    readonly List<Transform> letreros = new List<Transform>();

    public void Letrero(Transform sobre, string titulo, string texto, float alto = 3f)
    {
        if (sobre == null || sobre.Find("Letrero") != null) return;
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GameObject g = new GameObject("Letrero");
        g.transform.SetParent(sobre, false);
        g.transform.position = sobre.position + Vector3.up * alto;
        Vector3 e = sobre.lossyScale;
        g.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, e.x), 1f / Mathf.Max(0.01f, e.y), 1f / Mathf.Max(0.01f, e.z));
        TextMesh tm = g.AddComponent<TextMesh>();
        tm.font = f; g.GetComponent<MeshRenderer>().sharedMaterial = f.material;
        tm.text = "<b>" + titulo + "</b>\n<size=44>" + texto + "</size>";
        tm.richText = true; tm.fontSize = 64; tm.characterSize = 0.03f;
        tm.anchor = TextAnchor.LowerCenter; tm.alignment = TextAlignment.Center;
        tm.color = new Color(1f, 0.9f, 0.55f);
        letreros.Add(g.transform);
    }

    // =====================================================================
    // CHACRITAS (nivel 19: de aquí salen las papas, los choclos, las habas y la leña)
    // =====================================================================
    readonly HashSet<string> chacrasHechas = new HashSet<string>();

    /// tipo: 0 papas · 1 choclos (maíz) · 2 habas · 3 leña
    public void Chacra(Vector3 centro, int tipo)
    {
        string clave = Mathf.RoundToInt(centro.x) + "_" + Mathf.RoundToInt(centro.z);
        if (terreno == null || !chacrasHechas.Add(clave)) return;
        GameObject raiz = new GameObject(tipo == 3 ? "Leñera" : "Chacra");
        raiz.transform.SetParent(transform, false);
        raiz.transform.position = centro;
        float yaw = Random.Range(0f, 360f);
        Quaternion giro = Quaternion.Euler(0f, yaw, 0f);
        Mesh caja = Formas.Caja(), bulto = Formas.Bulto(1, 0.15f, 17), redondo = Formas.Bulto(1, 0f, 3);
        Material tierra = Mat(new Color(0.4f, 0.27f, 0.16f), 0.05f), tierraOscura = Mat(new Color(0.3f, 0.2f, 0.12f), 0.05f);
        Material palo = Mat(new Color(0.45f, 0.32f, 0.2f), 0.1f), hoja = Mat(new Color(0.22f, 0.55f, 0.2f), 0.15f);

        // pone una pieza en coordenadas de la chacra, apoyada en el suelo
        System.Func<string, Mesh, Material, Vector3, Vector3, float, GameObject> P = (n, m, mat, local, esc, giroY) =>
        {
            Vector3 w = centro + giro * local;
            float y = Altura(w.x, w.z);
            GameObject g = Pieza(n, raiz.transform, m, mat, Vector3.zero, esc, true);
            g.transform.position = new Vector3(w.x, y + local.y, w.z);
            g.transform.rotation = giro * Quaternion.Euler(0f, giroY, 0f);
            return g;
        };

        const float ancho = 6f, largo = 7f;
        if (tipo != 3)
        {
            // cerco de palos
            for (int i = 0; i <= 6; i++)
            {
                float k = i / 6f;
                Solido(P("Estaca", caja, palo, new Vector3(-ancho / 2 - 0.3f, 0.5f, -largo / 2 + largo * k), new Vector3(0.1f, 1f, 0.1f), 0f));
                Solido(P("Estaca", caja, palo, new Vector3(ancho / 2 + 0.3f, 0.5f, -largo / 2 + largo * k), new Vector3(0.1f, 1f, 0.1f), 0f));
            }
            for (int lado = -1; lado <= 1; lado += 2)
                for (int r = 0; r < 2; r++)
                    Solido(P("Travesaño", caja, palo, new Vector3(lado * (ancho / 2 + 0.3f), 0.45f + r * 0.35f, 0f), new Vector3(0.06f, 0.06f, largo), 0f));
            // surcos y plantas
            int surcos = 5;
            for (int f = 0; f < surcos; f++)
            {
                float x = -ancho / 2 + 0.6f + f * (ancho - 1.2f) / (surcos - 1);
                P("Surco", caja, f % 2 == 0 ? tierra : tierraOscura, new Vector3(x, 0.08f, 0f), new Vector3(0.7f, 0.25f, largo - 0.4f), 0f);
                for (int k = 0; k < 6; k++)
                {
                    float z = -largo / 2 + 0.8f + k * (largo - 1.6f) / 5f;
                    if (tipo == 0)
                    {
                        // papa: mata baja con florcitas moradas y blancas
                        P("Mata_Papa", bulto, hoja, new Vector3(x, 0.38f, z), new Vector3(0.6f, 0.4f, 0.6f), Random.Range(0f, 360f));
                        P("Flor", redondo, Mat(k % 2 == 0 ? new Color(0.7f, 0.45f, 0.9f) : new Color(0.97f, 0.97f, 0.95f), 0.2f), new Vector3(x + 0.1f, 0.62f, z), Vector3.one * 0.09f, 0f);
                        if (k % 3 == 0) P("Papa", bulto, Mat(new Color(0.72f, 0.52f, 0.3f), 0.15f), new Vector3(x + 0.35f, 0.22f, z + 0.2f), new Vector3(0.14f, 0.1f, 0.12f), 0f);
                    }
                    else if (tipo == 1)
                    {
                        // maíz: caña alta, hojas largas y su choclo
                        P("Caña", caja, Mat(new Color(0.45f, 0.62f, 0.25f), 0.15f), new Vector3(x, 1.1f, z), new Vector3(0.06f, 2f, 0.06f), 0f);
                        GameObject h1 = P("Hoja", caja, hoja, new Vector3(x + 0.25f, 1.2f, z), new Vector3(0.6f, 0.03f, 0.12f), Random.Range(0f, 360f));
                        h1.transform.rotation *= Quaternion.Euler(0f, 0f, -25f);
                        GameObject h2 = P("Hoja", caja, hoja, new Vector3(x - 0.25f, 1.6f, z), new Vector3(0.6f, 0.03f, 0.12f), Random.Range(0f, 360f));
                        h2.transform.rotation *= Quaternion.Euler(0f, 0f, 25f);
                        P("Choclo", bulto, Mat(new Color(1f, 0.85f, 0.25f), 0.3f), new Vector3(x + 0.1f, 1.35f, z), new Vector3(0.1f, 0.25f, 0.1f), 0f);
                        P("Penacho", redondo, Mat(new Color(0.85f, 0.7f, 0.4f), 0.1f), new Vector3(x, 2.15f, z), new Vector3(0.12f, 0.2f, 0.12f), 0f);
                    }
                    else
                    {
                        // habas: mata mediana con vainas verdes
                        P("Mata_Haba", bulto, Mat(new Color(0.3f, 0.5f, 0.22f), 0.15f), new Vector3(x, 0.55f, z), new Vector3(0.5f, 0.7f, 0.5f), Random.Range(0f, 360f));
                        P("Vaina", bulto, Mat(new Color(0.55f, 0.78f, 0.3f), 0.3f), new Vector3(x + 0.2f, 0.6f, z + 0.05f), new Vector3(0.05f, 0.2f, 0.06f), 0f);
                        P("Florecita", redondo, Mat(new Color(0.95f, 0.95f, 0.95f), 0.2f), new Vector3(x - 0.15f, 0.85f, z), Vector3.one * 0.07f, 0f);
                    }
                }
            }
            string[] nombres = { "Chacra de papas", "Chacra de maíz", "Chacra de habas" };
            GameObject cartel = Solido(P("Cartel", caja, palo, new Vector3(-ancho / 2 - 0.6f, 0.7f, -largo / 2 - 0.6f), new Vector3(0.12f, 1.4f, 0.12f), 0f));
            Letrero(cartel.transform, nombres[tipo], "Recoge aquí con [F]", 1.2f);
        }
        else
        {
            // leñera: troncos apilados, un tocón con su hacha y astillas
            Material tronco = Mat(new Color(0.5f, 0.34f, 0.2f), 0.1f), corte = Mat(new Color(0.85f, 0.7f, 0.45f), 0.1f);
            for (int fila = 0; fila < 3; fila++)
                for (int i = 0; i < 5 - fila; i++)
                {
                    GameObject t = Solido(P("Tronco", bulto, tronco, new Vector3(-1f + i * 0.45f + fila * 0.22f, 0.2f + fila * 0.36f, 0f), new Vector3(0.36f, 0.36f, 1.8f), 0f));
                    t.transform.rotation = giro * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                }
            Solido(P("Tocon", caja, tronco, new Vector3(1.8f, 0.3f, 0.8f), new Vector3(0.6f, 0.6f, 0.6f), 20f));
            P("Corte", caja, corte, new Vector3(1.8f, 0.61f, 0.8f), new Vector3(0.55f, 0.02f, 0.55f), 20f);
            GameObject mango = P("Hacha_Mango", caja, palo, new Vector3(1.8f, 0.95f, 0.8f), new Vector3(0.05f, 0.7f, 0.05f), 0f);
            mango.transform.rotation *= Quaternion.Euler(0f, 0f, 20f);
            P("Hacha_Hoja", caja, Mat(new Color(0.6f, 0.62f, 0.65f), 0.7f), new Vector3(1.72f, 0.7f, 0.8f), new Vector3(0.2f, 0.12f, 0.03f), 0f);
            for (int i = 0; i < 8; i++)
                P("Astilla", caja, corte, new Vector3(1.8f + Random.Range(-0.9f, 0.9f), 0.03f, 0.8f + Random.Range(-0.9f, 0.9f)), new Vector3(0.25f, 0.04f, 0.08f), Random.Range(0f, 360f));
            GameObject cartel = Solido(P("Cartel", caja, palo, new Vector3(-1.8f, 0.7f, -1f), new Vector3(0.12f, 1.4f, 0.12f), 0f));
            Letrero(cartel.transform, "Leña para la pachamanca", "Recoge aquí con [F]", 1.2f);
        }
    }

    // =====================================================================
    // LA GRAN CENA DEL PUEBLO (niveles 19 y 20)
    // =====================================================================
    GameObject cena, comidaCena;
    public readonly List<Vector3> Asientos = new List<Vector3>();
    public Vector3 CentroCena { get; private set; }

    public void MostrarCena(Vector3 centro, bool ver, bool comida)
    {
        if (ver && cena == null) ConstruirCena(centro);
        if (cena != null) cena.SetActive(ver);
        if (comidaCena != null) comidaCena.SetActive(ver && comida);
    }

    void ConstruirCena(Vector3 centro)
    {
        CentroCena = centro;
        cena = new GameObject("Gran_Cena");
        cena.transform.SetParent(transform, false);
        cena.transform.position = centro;
        Mesh caja = Formas.Caja(), bulto = Formas.Bulto(1, 0.1f, 9), redondo = Formas.Bulto(2, 0f, 1);
        Material madera = Mat(new Color(0.55f, 0.36f, 0.22f), 0.2f), mantel = Mat(new Color(0.85f, 0.2f, 0.25f), 0.1f);
        Material franja = Mat(new Color(1f, 0.8f, 0.2f), 0.1f), plato = Mat(new Color(0.95f, 0.93f, 0.88f), 0.6f), barro = Mat(new Color(0.6f, 0.35f, 0.2f), 0.2f);
        Transform r = cena.transform;
        // mesa larga con mantel andino
        Solido(Pieza("Mesa", r, caja, madera, new Vector3(0f, 0.75f, 0f), new Vector3(1.4f, 0.08f, 7f), true));
        // cuerpo invisible de la mesa completa (de las patas al mantel), para que nadie la atraviese
        GameObject bloque = new GameObject("Mesa_Solida");
        bloque.transform.SetParent(r, false);
        BoxCollider bm = bloque.AddComponent<BoxCollider>();
        bm.center = new Vector3(0f, 0.42f, 0f); bm.size = new Vector3(1.5f, 0.84f, 7.1f);
        Pieza("Mantel", r, caja, mantel, new Vector3(0f, 0.8f, 0f), new Vector3(1.5f, 0.02f, 7.1f));
        for (int k = -1; k <= 1; k += 2) Pieza("Franja", r, caja, franja, new Vector3(0.35f * k, 0.815f, 0f), new Vector3(0.12f, 0.02f, 7.1f));
        for (int k = -1; k <= 1; k += 2)
            for (int z = -1; z <= 1; z += 2) Pieza("Pata", r, caja, madera, new Vector3(0.6f * k, 0.37f, 3.2f * z), new Vector3(0.1f, 0.74f, 0.1f));
        // bancas a los lados
        for (int k = -1; k <= 1; k += 2)
        {
            Solido(Pieza("Banca", r, caja, madera, new Vector3(1.25f * k, 0.45f, 0f), new Vector3(0.45f, 0.08f, 6.8f), true));
            GameObject bb = new GameObject("Banca_Solida");
            bb.transform.SetParent(r, false);
            BoxCollider cb = bb.AddComponent<BoxCollider>();
            cb.center = new Vector3(1.25f * k, 0.25f, 0f); cb.size = new Vector3(0.45f, 0.5f, 6.8f);
            for (int z = -1; z <= 1; z += 2) Pieza("PataBanca", r, caja, madera, new Vector3(1.25f * k, 0.22f, 3f * z), new Vector3(0.35f, 0.44f, 0.08f));
        }
        Asientos.Clear();
        for (int k = -1; k <= 1; k += 2)
            for (int i = 0; i < 4; i++) Asientos.Add(centro + new Vector3(1.25f * k, 0f, -2.4f + i * 1.6f));
        Asientos.Add(centro + new Vector3(0f, 0f, 4.2f));   // cabecera (para Valeria)

        // la comida aparece en la noche de la cena
        comidaCena = new GameObject("Comida");
        comidaCena.transform.SetParent(r, false);
        Transform c = comidaCena.transform;
        Material papa = Mat(new Color(0.75f, 0.55f, 0.3f), 0.2f), choclo = Mat(new Color(1f, 0.85f, 0.25f), 0.3f), habas = Mat(new Color(0.45f, 0.7f, 0.3f), 0.3f);
        Material trucha = Mat(new Color(0.85f, 0.55f, 0.5f), 0.5f), palta = Mat(new Color(0.35f, 0.55f, 0.2f), 0.3f), chicha = Mat(new Color(0.55f, 0.15f, 0.35f), 0.6f);
        for (int i = 0; i < 8; i++)
        {
            float lado = i < 4 ? -0.45f : 0.45f; float z = -2.4f + (i % 4) * 1.6f;
            Pieza("Plato", c, redondo, plato, new Vector3(lado, 0.83f, z), new Vector3(0.36f, 0.03f, 0.36f));
            Pieza("Papa", c, bulto, papa, new Vector3(lado - 0.06f, 0.88f, z), Vector3.one * 0.1f);
            Pieza("Choclo", c, bulto, choclo, new Vector3(lado + 0.06f, 0.88f, z + 0.04f), new Vector3(0.06f, 0.06f, 0.16f));
            Pieza("Trucha", c, bulto, trucha, new Vector3(lado, 0.87f, z - 0.08f), new Vector3(0.07f, 0.05f, 0.2f));
            Pieza("Vaso", c, caja, chicha, new Vector3(lado * 0.4f, 0.9f, z + 0.3f), new Vector3(0.07f, 0.14f, 0.07f));
        }
        for (int i = -1; i <= 1; i++)
        {
            Pieza("Olla", c, redondo, barro, new Vector3(0f, 0.95f, i * 2.2f), new Vector3(0.45f, 0.32f, 0.45f), true);
            Pieza("Papas", c, bulto, papa, new Vector3(0f, 1.1f, i * 2.2f), new Vector3(0.32f, 0.12f, 0.32f));
        }
        Pieza("Paltas", c, bulto, palta, new Vector3(0f, 0.92f, 1.1f), new Vector3(0.25f, 0.12f, 0.25f));
        Pieza("Habas", c, bulto, habas, new Vector3(0f, 0.92f, -1.1f), new Vector3(0.25f, 0.1f, 0.25f));

        // faroles y banderines de colores
        Material poste = Mat(new Color(0.35f, 0.25f, 0.18f), 0.1f), luzCalida = Mat(new Color(1f, 0.75f, 0.4f), 0f, true);
        Color[] colores = { new Color(0.9f, 0.2f, 0.3f), new Color(1f, 0.8f, 0.2f), new Color(0.2f, 0.6f, 0.9f), new Color(0.4f, 0.8f, 0.3f), new Color(0.7f, 0.4f, 0.9f) };
        Vector3[] postes = { new Vector3(-2.2f, 0f, -3.8f), new Vector3(2.2f, 0f, -3.8f), new Vector3(-2.2f, 0f, 3.8f), new Vector3(2.2f, 0f, 3.8f) };
        foreach (Vector3 pp in postes)
        {
            Solido(Pieza("Poste", r, caja, poste, pp + new Vector3(0f, 1.4f, 0f), new Vector3(0.12f, 2.8f, 0.12f), true));
            Pieza("Farol", r, redondo, luzCalida, pp + new Vector3(0f, 2.9f, 0f), Vector3.one * 0.3f);
        }
        for (int lado = 0; lado < 2; lado++)
        {
            Vector3 a = postes[lado == 0 ? 0 : 1] + Vector3.up * 2.7f, b = postes[lado == 0 ? 2 : 3] + Vector3.up * 2.7f;
            for (int i = 0; i <= 14; i++)
            {
                float k = i / 14f;
                Vector3 p = Vector3.Lerp(a, b, k) + Vector3.down * Mathf.Sin(k * Mathf.PI) * 0.4f;
                GameObject bnd = Pieza("Banderin", r, caja, Mat(colores[i % colores.Length], 0.1f), p, new Vector3(0.02f, 0.28f, 0.22f));
                bnd.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            }
        }
        for (int i = 0; i < 2; i++)
        {
            GameObject lz = new GameObject("Luz_Cena");
            lz.transform.SetParent(r, false);
            lz.transform.localPosition = new Vector3(0f, 3f, i == 0 ? -2.5f : 2.5f);
            Light l = lz.AddComponent<Light>();
            l.type = LightType.Point; l.range = 12f; l.intensity = 2.2f; l.color = new Color(1f, 0.75f, 0.45f); l.shadows = LightShadows.None;
        }
    }

    // =====================================================================
    // CADA CUADRO
    // =====================================================================
    void Update()
    {
        if (!listo) return;
        float t = Time.time, dt = Time.deltaTime;
        if (dt <= 0f) { t = Time.unscaledTime; dt = Time.unscaledDeltaTime; }
        int momento = Momento();

        foreach (AguaViva a in aguas) a.Mover(t, dt);
        MoverPeces(t, dt);
        MoverAves(t, dt);
        MoverAlpacas(t, dt);
        MoverBichos(t, dt, momento);
        MoverPortal(t);
        MoverLluvia(dt);
        MoverFuegos(Time.unscaledDeltaTime);
        Camera camL = Camera.main;
        if (camL != null)
            foreach (Transform l in letreros)
                if (l != null && l.gameObject.activeInHierarchy) l.rotation = Quaternion.LookRotation(l.position - camL.transform.position);
        if (desenfoque != null) desenfoque.active = Juego.I != null && Juego.I.EnMenu;
        if (ZonaSegura.JugadorEscondido && Juego.I != null && Juego.I.Jugando && GuardiaVigia.Todos.Count > 0 && Interfaz.I != null)
            Interfaz.I.Ayuda("Estás escondida: los encapuchados no te ven");
        MoverConfeti(Time.unscaledDeltaTime);

        // los árboles se mecen con el viento
        for (int i = 0; i < arboles.Count; i++)
        {
            Transform a = arboles[i];
            if (a == null) continue;
            float f = fasesArbol[i];
            a.localRotation = rotArbol[i] * Quaternion.Euler(Mathf.Sin(t * 0.9f + f) * 1.2f, 0f, Mathf.Sin(t * 0.7f + f * 1.3f) * 1.5f);
        }

        // en el menú, un farol cálido ilumina a Valeria en la noche
        if (farolMenu != null)
        {
            bool menu = Juego.I != null && Juego.I.EnMenu && JugadorValeria.Instancia != null;
            farolMenu.intensity = Mathf.MoveTowards(farolMenu.intensity, menu ? 2.2f + Mathf.Sin(t * 6f) * 0.15f : 0f, Time.unscaledDeltaTime * 3f);
            if (menu)
            {
                Transform v = JugadorValeria.Instancia.transform;
                farolMenu.transform.position = v.position + v.forward * 1.2f + v.right * 0.8f + Vector3.up * 2f;
            }
        }
    }
}

// =========================================================================
// FORMAS HECHAS POR CÓDIGO (estilo low-poly)
// =========================================================================
public static class Formas
{
    /// Esfera facetada con bultos (copas de árbol, arbustos, rocas, cuerpos).
    public static Mesh Bulto(int subdiv, float ruido, int semilla)
    {
        var v = new List<Vector3>();
        var caras = new List<int[]>();
        float a = (1f + Mathf.Sqrt(5f)) / 2f;
        Vector3[] b =
        {
            new Vector3(-1, a, 0), new Vector3(1, a, 0), new Vector3(-1, -a, 0), new Vector3(1, -a, 0),
            new Vector3(0, -1, a), new Vector3(0, 1, a), new Vector3(0, -1, -a), new Vector3(0, 1, -a),
            new Vector3(a, 0, -1), new Vector3(a, 0, 1), new Vector3(-a, 0, -1), new Vector3(-a, 0, 1),
        };
        foreach (Vector3 p in b) v.Add(p.normalized);
        int[] f =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
        };
        for (int i = 0; i < f.Length; i += 3) caras.Add(new[] { f[i], f[i + 1], f[i + 2] });
        for (int s = 0; s < subdiv; s++)
        {
            var nuevas = new List<int[]>();
            var medios = new Dictionary<long, int>();
            foreach (int[] c in caras)
            {
                int m0 = Medio(c[0], c[1], v, medios), m1 = Medio(c[1], c[2], v, medios), m2 = Medio(c[2], c[0], v, medios);
                nuevas.Add(new[] { c[0], m0, m2 }); nuevas.Add(new[] { c[1], m1, m0 }); nuevas.Add(new[] { c[2], m2, m1 }); nuevas.Add(new[] { m0, m1, m2 });
            }
            caras = nuevas;
        }
        // bultos con ruido estable
        System.Random rnd = new System.Random(semilla);
        float fx = (float)rnd.NextDouble() * 10f, fy = (float)rnd.NextDouble() * 10f, fz = (float)rnd.NextDouble() * 10f;
        for (int i = 0; i < v.Count; i++)
        {
            Vector3 p = v[i];
            float n = Mathf.Sin(p.x * 3.1f + fx) * Mathf.Sin(p.y * 2.7f + fy) * Mathf.Sin(p.z * 3.3f + fz);
            v[i] = p * (1f + n * ruido) * 0.5f;
        }
        // caras planas (vértices separados) para el look facetado
        var vf = new List<Vector3>(); var tri = new List<int>();
        foreach (int[] c in caras)
        {
            int k = vf.Count;
            vf.Add(v[c[0]]); vf.Add(v[c[1]]); vf.Add(v[c[2]]);
            tri.Add(k); tri.Add(k + 1); tri.Add(k + 2);
        }
        Mesh m = new Mesh { name = "bulto" };
        m.SetVertices(vf); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    static int Medio(int a, int b, List<Vector3> v, Dictionary<long, int> medios)
    {
        long k = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
        if (medios.TryGetValue(k, out int i)) return i;
        v.Add(((v[a] + v[b]) * 0.5f).normalized);
        medios[k] = v.Count - 1;
        return v.Count - 1;
    }

    public static Mesh Caja()
    {
        var v = new List<Vector3>(); var t = new List<int>();
        Vector3[] n = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
        foreach (Vector3 d in n)
        {
            Vector3 u = Mathf.Abs(d.y) > 0.5f ? Vector3.forward : Vector3.up;
            Vector3 r = Vector3.Cross(u, d);
            int k = v.Count;
            Vector3 c = d * 0.5f;
            v.Add(c + (-r - u) * 0.5f); v.Add(c + (r - u) * 0.5f); v.Add(c + (r + u) * 0.5f); v.Add(c + (-r + u) * 0.5f);
            t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3);
        }
        Mesh m = new Mesh { name = "caja" };
        m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    /// Ala de dos caras (se ve de arriba y de abajo). Sale hacia +X.
    public static Mesh Ala()
    {
        Vector3[] p = { new Vector3(0f, 0f, 0.18f), new Vector3(0.95f, 0f, 0.02f), new Vector3(0.75f, 0f, -0.22f), new Vector3(0f, 0f, -0.14f) };
        var v = new List<Vector3>(p); v.AddRange(p);
        int[] t = { 0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6 };
        Mesh m = new Mesh { name = "ala" };
        m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    /// Mata de ichu: hojitas delgadas y altas que salen del centro.
    public static Mesh Briznas(int n, int semilla)
    {
        System.Random r = new System.Random(semilla);
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i < n; i++)
        {
            float ang = (float)r.NextDouble() * 6.28f, incl = 0.15f + (float)r.NextDouble() * 0.35f, alto = 0.35f + (float)r.NextDouble() * 0.35f;
            Vector3 dir = new Vector3(Mathf.Cos(ang) * incl, 1f, Mathf.Sin(ang) * incl).normalized;
            Vector3 lado = new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang)) * 0.03f;
            Vector3 b0 = -lado, b1 = lado, punta = dir * alto;
            int k = v.Count;
            v.Add(b0); v.Add(b1); v.Add(punta); v.Add(b0); v.Add(b1); v.Add(punta);
            t.Add(k); t.Add(k + 2); t.Add(k + 1); t.Add(k + 3); t.Add(k + 4); t.Add(k + 5);
        }
        Mesh m = new Mesh { name = "ichu" };
        m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    /// Florcita: pétalos en estrella a unos 25 cm del suelo.
    public static Mesh Flor(int petalos)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        float alto = 0.22f;
        for (int i = 0; i < petalos; i++)
        {
            float a0 = i * 6.28f / petalos, a1 = a0 + 3.14f / petalos;
            Vector3 c = new Vector3(0f, alto, 0f);
            Vector3 p0 = c + new Vector3(Mathf.Cos(a0 - 0.35f) * 0.05f, 0.01f, Mathf.Sin(a0 - 0.35f) * 0.05f);
            Vector3 p1 = c + new Vector3(Mathf.Cos(a0) * 0.11f, 0.025f, Mathf.Sin(a0) * 0.11f);
            Vector3 p2 = c + new Vector3(Mathf.Cos(a0 + 0.35f) * 0.05f, 0.01f, Mathf.Sin(a0 + 0.35f) * 0.05f);
            int k = v.Count;
            v.Add(c); v.Add(p0); v.Add(p1); v.Add(p2);
            // pétalos mirando hacia arriba (la cámara siempre los ve desde arriba)
            t.Add(k); t.Add(k + 2); t.Add(k + 1); t.Add(k); t.Add(k + 3); t.Add(k + 2);
        }
        // tallo (dos caras con vértices separados)
        int s = v.Count;
        Vector3 b0 = new Vector3(-0.012f, 0f, 0f), b1 = new Vector3(0.012f, 0f, 0f), pu = new Vector3(0f, alto, 0f);
        v.Add(b0); v.Add(b1); v.Add(pu); v.Add(b0); v.Add(b1); v.Add(pu);
        t.Add(s); t.Add(s + 2); t.Add(s + 1); t.Add(s + 3); t.Add(s + 4); t.Add(s + 5);
        Mesh m = new Mesh { name = "flor" };
        m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    /// Relieve de olas (normal map) que se repite sin costuras: hace brillar el agua con el sol.
    public static Texture2D NormalOndas(int tam)
    {
        Texture2D t = new Texture2D(tam, tam, TextureFormat.RGBA32, true, true);
        t.wrapMode = TextureWrapMode.Repeat;
        float k = 6.2832f / tam;
        System.Func<float, float, float> h = (x, y) =>
            Mathf.Sin(x * k * 3f + Mathf.Sin(y * k * 2f) * 1.5f) * 0.5f + Mathf.Sin(y * k * 4f + Mathf.Sin(x * k * 3f) * 1.2f) * 0.35f
            + Mathf.Sin((x + y) * k * 5f) * 0.15f + Mathf.Sin((x - y) * k * 7f) * 0.1f;
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                float dx = (h(x + 1, y) - h(x - 1, y)) * 4f, dy = (h(x, y + 1) - h(x, y - 1)) * 4f;
                Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                t.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
            }
        t.Apply();
        return t;
    }

    /// Ondas claras que se repiten sin costuras (para el agua).
    public static Texture2D TexturaOndas(int tam)
    {
        Texture2D t = new Texture2D(tam, tam, TextureFormat.RGBA32, true);
        t.wrapMode = TextureWrapMode.Repeat;
        float k = 6.2832f / tam;
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                float n = Mathf.Sin(x * k * 3f + Mathf.Sin(y * k * 2f) * 1.5f) * 0.5f
                        + Mathf.Sin(y * k * 4f + Mathf.Sin(x * k * 3f) * 1.2f) * 0.35f
                        + Mathf.Sin((x + y) * k * 5f) * 0.15f;
                float v = 0.82f + n * 0.12f;
                if (n > 0.72f) v = 1f;               // destellos
                t.SetPixel(x, y, new Color(v, v, Mathf.Min(1f, v + 0.04f), 1f));
            }
        t.Apply();
        return t;
    }
}
