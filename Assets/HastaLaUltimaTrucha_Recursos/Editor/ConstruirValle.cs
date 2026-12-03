// Hasta la Última Trucha – Construye todo el valle sobre TU terreno.
// Menú: Hasta la Última Trucha > Construir el valle (casas con interior y niveles)
// • Pueblo: 7 casas con interior y decoración andina, Radio Pariahuanca y camioneta OEFA
// • Piscigranja, campamento minero (oficina con interior) y local comunal con interior
// • Pistas, 10 Fichas del río, personajes provisionales y escondites
// • Los 10 niveles marcados en el mapa (inicio y meta)
// • Árboles, rocas, sonidos, música, luz y efectos de imagen
// No toca tus montañas, el río ni los colores: solo aplana el suelo donde van
// las construcciones. Se puede repetir (borra lo anterior y lo vuelve a crear).
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class ConstruirValle
{
    const string Raiz = "Assets/HastaLaUltimaTrucha_Recursos";
    const string Mat = Raiz + "/Materiales";
    const float Ancho = 400f, Base = 20f;

    static readonly Vector2 Pueblo = new Vector2(0.24f, 0.16f);
    static readonly Vector2 Piscigranja = new Vector2(0.40f, 0.38f);
    static readonly Vector2 Campamento = new Vector2(0.74f, 0.70f);
    static readonly Vector2 Audiencia = new Vector2(0.17f, 0.24f);

    static Transform raizGen;

    [MenuItem("Hasta la Última Trucha/Construir el valle (casas con interior y niveles)")]
    public static void Construir()
    {
        Terrain t = Object.FindAnyObjectByType<Terrain>();
        if (t == null) { EditorUtility.DisplayDialog("Construir el valle", "No hay ningún terreno en la escena.", "OK"); return; }
        if (AssetDatabase.LoadAssetAtPath<Material>(Mat + "/mat_agua_toxica.mat") == null)
        { EditorUtility.DisplayDialog("Construir el valle", "Primero usa: Hasta la Última Trucha > Configurar recursos", "OK"); return; }

        numFicha = 0;
        try
        {
            EditorUtility.DisplayProgressBar("Hasta la Última Trucha", "Preparando el suelo...", 0.05f);
            GameObject viejo = GameObject.Find("Zonas_del_Valle");
            if (viejo != null) Undo.DestroyObjectImmediate(viejo);
            raizGen = new GameObject("Zonas_del_Valle").transform;
            Undo.RegisterCreatedObjectUndo(raizGen.gameObject, "Construir el valle");
            AplanarZonas(t);

            EditorUtility.DisplayProgressBar("Hasta la Última Trucha", "Pueblo con casas e interiores...", 0.2f);
            CrearPueblo(t);
            EditorUtility.DisplayProgressBar("Hasta la Última Trucha", "Piscigranja...", 0.35f);
            CrearPiscigranja(t);
            EditorUtility.DisplayProgressBar("Hasta la Última Trucha", "Campamento minero...", 0.45f);
            CrearCampamento(t);
            EditorUtility.DisplayProgressBar("Hasta la Última Trucha", "Local comunal...", 0.55f);
            CrearLocalComunal(t);
            EditorUtility.DisplayProgressBar("Hasta la Última Trucha", "Árboles y rocas...", 0.65f);
            CrearVegetacion(t);
            EditorUtility.DisplayProgressBar("Hasta la Última Trucha", "Pistas, fichas y personajes...", 0.75f);
            CrearInteraccion(t);
            EditorUtility.DisplayProgressBar("Hasta la Última Trucha", "Marcando los 10 niveles...", 0.85f);
            CrearNiveles(t);
            EditorUtility.DisplayProgressBar("Hasta la Última Trucha", "Luz, efectos y sonidos...", 0.92f);
            CrearAmbiente();
            CrearSonidos(t);
            CrearInicio(t);
        }
        finally { EditorUtility.ClearProgressBar(); }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Construir el valle",
            "¡Valle construido!\n\n• 7 casas, Radio, oficina y local comunal con interior\n• Pistas, 10 Fichas del río y personajes provisionales\n• Escondites en las casas de los aliados\n• Los 10 niveles marcados (se ven en la vista Scene)\n\nTodo quedó dentro de 'Zonas_del_Valle'.", "¡Genial!");
    }

    // aplana un círculo de suelo donde va cada construcción, sin tocar el resto
    static void AplanarZonas(Terrain t)
    {
        TerrainData td = t.terrainData;
        Undo.RegisterCompleteObjectUndo(td, "Aplanar zonas");
        int r = td.heightmapResolution;
        float[,] h = td.GetHeights(0, 0, r, r);
        float baseN = Base / td.size.y;
        Vector2[] zonas = { Pueblo, Piscigranja, Campamento, Audiencia };
        float[] radios = { 0.10f, 0.08f, 0.08f, 0.05f };
        for (int iz = 0; iz < r; iz++)
        {
            float v = iz / (float)(r - 1);
            for (int ix = 0; ix < r; ix++)
            {
                float u = ix / (float)(r - 1);
                float plano = 0f;
                for (int k = 0; k < zonas.Length; k++)
                    plano = Mathf.Max(plano, SS(radios[k], radios[k] * 0.55f, Vector2.Distance(new Vector2(u, v), zonas[k])));
                if (plano > 0f) h[iz, ix] = Mathf.Lerp(h[iz, ix], baseN + 0.004f, plano);
            }
        }
        td.SetHeights(0, 0, h);
    }

    static float SS(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }
    static float RioU(float v) { return 0.5f + 0.13f * Mathf.Sin(v * Mathf.PI * 2.2f + 0.3f); }
    static Vector3 Mundo(Terrain t, Vector2 uv)
    {
        Vector3 p = t.transform.position + new Vector3(uv.x * Ancho, 0f, uv.y * Ancho);
        p.y = t.SampleHeight(p) + t.transform.position.y;
        return p;
    }
    static Vector3 Suelo(Terrain t, Vector3 p) { p.y = t.SampleHeight(p) + t.transform.position.y; return p; }

    static Material CrearMat(string nombre, string tex, Color color, float tiling = 1f, float smooth = 0.1f)
    {
        string ruta = Mat + "/" + nombre + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        bool nuevo = m == null;
        if (nuevo) m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (!string.IsNullOrEmpty(tex))
        {
            Texture2D tx = AssetDatabase.LoadAssetAtPath<Texture2D>(Raiz + "/Texturas/" + tex + ".png");
            if (tx != null) { m.SetTexture("_BaseMap", tx); m.SetTextureScale("_BaseMap", new Vector2(tiling, tiling)); }
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smooth);
        m.enableInstancing = true;
        if (nuevo) AssetDatabase.CreateAsset(m, ruta); else EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Pieza(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Material m, float rotY = 0f, bool collider = true)
    {
        GameObject g = GameObject.CreatePrimitive(tipo);
        g.name = nombre;
        g.transform.SetParent(padre, true);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        g.transform.localScale = escala;
        g.GetComponent<Renderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        g.isStatic = true;
        return g;
    }

    static Transform Grupo(string nombre, Vector3 pos)
    {
        Transform g = new GameObject(nombre).transform;
        g.SetParent(raizGen, false);
        g.position = pos;
        return g;
    }

    // camino de tierra: pueblo -> piscigranja -> (orilla) -> bosque
    static float DistanciaCamino(float u, float v)
    {
        Vector2 p = new Vector2(u, v);
        Vector2[] pts = { Pueblo, Audiencia, Pueblo, Piscigranja, new Vector2(0.36f, 0.55f), new Vector2(0.58f, 0.64f), Campamento };
        float d = 99f;
        for (int i = 0; i < pts.Length - 1; i++) d = Mathf.Min(d, DistSeg(p, pts[i], pts[i + 1]));
        return d;
    }
    static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    // ---------------- construcciones ----------------
    static void CrearPiscigranja(Terrain t)
    {
        Material concreto = CrearMat("mat_concreto", "tex_concreto", Color.white, 1f);
        Material tox = AssetDatabase.LoadAssetAtPath<Material>(Mat + "/mat_agua_toxica.mat");
        Material pez = CrearMat("mat_trucha_muerta", "", new Color(0.78f, 0.8f, 0.82f), 1f, 0.6f);
        Vector3 c = Mundo(t, Piscigranja);
        Transform g = Grupo("Zona_2_Piscigranja", c);
        System.Random rnd = new System.Random(5);
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = Suelo(t, c + new Vector3((i % 2) * 14f - 7f, 0f, (i / 2) * 10f - 5f));
            Transform est = new GameObject("Estanque_" + (i + 1)).transform;
            est.SetParent(g, true);
            Vector3 tam = new Vector3(11f, 1.4f, 7f);
            Pieza(PrimitiveType.Cube, "Muro_N", est, p + new Vector3(0, 0.5f, tam.z / 2), new Vector3(tam.x, tam.y, 0.5f), concreto);
            Pieza(PrimitiveType.Cube, "Muro_S", est, p + new Vector3(0, 0.5f, -tam.z / 2), new Vector3(tam.x, tam.y, 0.5f), concreto);
            Pieza(PrimitiveType.Cube, "Muro_E", est, p + new Vector3(tam.x / 2, 0.5f, 0), new Vector3(0.5f, tam.y, tam.z), concreto);
            Pieza(PrimitiveType.Cube, "Muro_O", est, p + new Vector3(-tam.x / 2, 0.5f, 0), new Vector3(0.5f, tam.y, tam.z), concreto);
            GameObject agua = GameObject.CreatePrimitive(PrimitiveType.Plane);
            agua.name = "Agua_Estanque";
            agua.transform.SetParent(est, true);
            agua.transform.position = p + new Vector3(0, 0.8f, 0);
            agua.transform.localScale = new Vector3(tam.x / 10f, 1f, tam.z / 10f);
            Object.DestroyImmediate(agua.GetComponent<Collider>());
            agua.GetComponent<Renderer>().sharedMaterial = tox;
            if (i == 0) Pista(agua, "pista_agua_estanque", "Agua del estanque", "Muestra de agua verdosa con olor a almendra amarga. Hay que escanearla.");
            for (int k = 0; k < 6; k++)
            {
                Vector3 fp = p + new Vector3((float)(rnd.NextDouble() - 0.5) * 9f, 0.85f, (float)(rnd.NextDouble() - 0.5) * 5f);
                GameObject f = Pieza(PrimitiveType.Capsule, "Trucha_Muerta", est, fp, new Vector3(0.25f, 0.4f, 0.25f), pez, 0f, false);
                f.transform.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 90f);
            }
        }
    }

    static void CrearCampamento(Terrain t)
    {
        Material carpa = CrearMat("mat_carpa_azul", "", new Color(0.18f, 0.43f, 0.71f), 1f, 0.3f);
        Material bidon = CrearMat("mat_bidon_cianuro", "", new Color(0.79f, 0.64f, 0.15f), 1f, 0.4f);
        Material metal = CrearMat("mat_metal", "", new Color(0.35f, 0.37f, 0.4f), 1f, 0.5f);
        Material madera = CrearMat("mat_madera", "tex_madera", Color.white, 1f);
        Material lona = CrearMat("mat_lona_poza", "", new Color(0.15f, 0.17f, 0.2f), 1f, 0.7f);
        Material tox = AssetDatabase.LoadAssetAtPath<Material>(Mat + "/mat_agua_toxica.mat");

        Vector3 c = Mundo(t, Campamento);
        Transform g = Grupo("Zona_5_Campamento_Minero", c);
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = Suelo(t, c + new Vector3(-12f + i * 11f, 0f, 10f));
            Transform tienda = new GameObject("Carpa_" + (i + 1)).transform; tienda.SetParent(g, true);
            Pieza(PrimitiveType.Cube, "Lona", tienda, p + Vector3.up * 1.6f, new Vector3(6f, 3.2f, 5f), carpa, 5f * i);
            Pieza(PrimitiveType.Cube, "Techo", tienda, p + Vector3.up * 3.4f, new Vector3(6.6f, 0.3f, 5.6f), carpa, 5f * i);
        }
        CrearOficina(t, g, c, madera, metal);
        Vector3 gen = Suelo(t, c + new Vector3(4f, 0f, -2f));
        Pieza(PrimitiveType.Cube, "Generador", g, gen + Vector3.up * 0.8f, new Vector3(2.4f, 1.6f, 1.4f), metal, 30f);
        System.Random rnd = new System.Random(9);
        for (int i = 0; i < 10; i++)
        {
            Vector3 p = Suelo(t, c + new Vector3(-6f + (i % 5) * 1.6f, 0f, -8f + (i / 5) * 1.6f + (float)rnd.NextDouble() * 0.3f));
            GameObject bd = Pieza(PrimitiveType.Cylinder, "Bidon_Cianuro", g, p + Vector3.up * 0.6f, new Vector3(0.9f, 0.6f, 0.9f), bidon);
            if (i == 0) Pista(bd, "pista_bidones", "Bidones de cianuro", "Bidones con la etiqueta de cianuro de sodio. Se usa para separar el oro de la roca.");
        }
        // poza de lixiviación
        Vector3 pz = Suelo(t, c + new Vector3(-14f, 0f, -10f));
        Pieza(PrimitiveType.Cube, "Poza_Lona", g, pz + Vector3.up * 0.2f, new Vector3(12f, 0.4f, 8f), lona, 10f);
        GameObject aguaPoza = GameObject.CreatePrimitive(PrimitiveType.Plane);
        aguaPoza.name = "Poza_Cianuro"; aguaPoza.transform.SetParent(g, true);
        aguaPoza.transform.position = pz + Vector3.up * 0.45f; aguaPoza.transform.rotation = Quaternion.Euler(0, 10f, 0);
        aguaPoza.transform.localScale = new Vector3(1.1f, 1f, 0.7f);
        Object.DestroyImmediate(aguaPoza.GetComponent<Collider>());
        aguaPoza.GetComponent<Renderer>().sharedMaterial = tox;

        // tubería oculta hacia el río
        Vector3 ini = pz + new Vector3(-5f, 0.4f, 0f);
        Vector3 fin = Suelo(t, new Vector3(RioU(Campamento.y) * Ancho + 6f, 0f, Campamento.y * Ancho - 30f)) + Vector3.up * 0.3f;
        Vector3 medio = (ini + fin) * 0.5f;
        GameObject tubo = Pieza(PrimitiveType.Cylinder, "Tuberia_Oculta", g, medio, new Vector3(0.6f, Vector3.Distance(ini, fin) * 0.5f, 0.6f), metal);
        tubo.transform.up = (fin - ini).normalized;
        Pista(tubo, "pista_tuberia", "Tubería de vertido", "Una tubería escondida entre los arbustos lleva el agua de la poza de cianuro directo al río.");
    }

    // ======================================================================
    //  EDIFICIOS CON INTERIOR
    // ======================================================================
    static GameObject PL(PrimitiveType tipo, string nombre, Transform padre, Vector3 local, Vector3 escala, Material m, Vector3 rot = default(Vector3), bool collider = true)
    {
        GameObject g = GameObject.CreatePrimitive(tipo);
        g.name = nombre;
        g.transform.SetParent(padre, false);
        g.transform.localPosition = local;
        g.transform.localRotation = Quaternion.Euler(rot);
        g.transform.localScale = escala;
        g.GetComponent<Renderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        g.isStatic = true;
        return g;
    }

    // Construye un edificio hueco: piso, 4 paredes con puerta al frente (+Z local), techo a dos aguas y luz.
    static Transform Edificio(string nombre, Transform padre, Vector3 pos, Vector3 mirarA, Vector3 tam, Material pared, Material techo, Material piso)
    {
        Transform e = new GameObject(nombre).transform;
        e.SetParent(padre, true);
        e.position = pos;
        Vector3 dir = mirarA - pos; dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f) e.rotation = Quaternion.LookRotation(dir);
        float w = tam.x, h = tam.y, d = tam.z, g = 0.3f, pw = 1.8f, ph = 2.6f;
        PL(PrimitiveType.Cube, "Piso", e, new Vector3(0, 0.05f, 0), new Vector3(w, 0.1f, d), piso);
        PL(PrimitiveType.Cube, "Pared_Fondo", e, new Vector3(0, h / 2, -d / 2), new Vector3(w, h, g), pared);
        PL(PrimitiveType.Cube, "Pared_Izq", e, new Vector3(-w / 2, h / 2, 0), new Vector3(g, h, d), pared);
        PL(PrimitiveType.Cube, "Pared_Der", e, new Vector3(w / 2, h / 2, 0), new Vector3(g, h, d), pared);
        float lado = (w - pw) / 2f;
        PL(PrimitiveType.Cube, "Pared_Frente_Izq", e, new Vector3(-(pw / 2 + lado / 2), h / 2, d / 2), new Vector3(lado, h, g), pared);
        PL(PrimitiveType.Cube, "Pared_Frente_Der", e, new Vector3(pw / 2 + lado / 2, h / 2, d / 2), new Vector3(lado, h, g), pared);
        PL(PrimitiveType.Cube, "Dintel", e, new Vector3(0, ph + (h - ph) / 2, d / 2), new Vector3(pw, h - ph, g), pared);
        float a = 22f, rad = a * Mathf.Deg2Rad;
        float largo = (d / 2f) / Mathf.Cos(rad) + 0.5f;
        float sube = (d / 4f) * Mathf.Tan(rad);
        PL(PrimitiveType.Cube, "Techo_Frente", e, new Vector3(0, h + sube, d / 4), new Vector3(w + 0.8f, 0.25f, largo), techo, new Vector3(a, 0, 0));
        PL(PrimitiveType.Cube, "Techo_Fondo", e, new Vector3(0, h + sube, -d / 4), new Vector3(w + 0.8f, 0.25f, largo), techo, new Vector3(-a, 0, 0));
        // tímpanos (triángulos de los costados) aproximados con bloques
        PL(PrimitiveType.Cube, "Timpano_Izq", e, new Vector3(-w / 2, h + sube * 0.5f, 0), new Vector3(g, sube, d * 0.5f), pared);
        PL(PrimitiveType.Cube, "Timpano_Der", e, new Vector3(w / 2, h + sube * 0.5f, 0), new Vector3(g, sube, d * 0.5f), pared);
        // luz cálida interior
        GameObject luz = new GameObject("Luz_Interior");
        luz.transform.SetParent(e, false);
        luz.transform.localPosition = new Vector3(0, h - 0.5f, 0);
        Light l = luz.AddComponent<Light>();
        l.type = UnityEngine.LightType.Point;
        l.color = new Color(1f, 0.78f, 0.5f);
        l.range = Mathf.Max(w, d) * 0.9f;
        l.intensity = 2.2f;
        l.shadows = LightShadows.None;
        return e;
    }

    static Material Tela(int i)
    {
        Color[] c = { new Color(0.85f, 0.15f, 0.2f), new Color(0.95f, 0.55f, 0.15f), new Color(0.75f, 0.15f, 0.55f),
                      new Color(0.2f, 0.55f, 0.35f), new Color(0.98f, 0.82f, 0.2f), new Color(0.15f, 0.4f, 0.75f) };
        return CrearMat("mat_tela_andina_" + (i % c.Length), "", c[i % c.Length], 1f, 0.05f);
    }

    // Decoración andina dentro de una casa (coordenadas locales; la puerta está en +Z)
    static void DecorarCasa(Transform e, Vector3 tam, int variante, System.Random rnd)
    {
        Material madera = CrearMat("mat_madera", "tex_madera", Color.white, 1f);
        Material barro = CrearMat("mat_barro_olla", "", new Color(0.6f, 0.33f, 0.2f), 1f, 0.2f);
        Material saco = CrearMat("mat_saco", "", new Color(0.78f, 0.68f, 0.5f), 1f, 0.05f);
        Material papa = CrearMat("mat_papa", "", new Color(0.62f, 0.48f, 0.3f), 1f, 0.1f);
        Material metal = CrearMat("mat_metal", "", new Color(0.35f, 0.37f, 0.4f), 1f, 0.5f);
        Material farol = CrearMat("mat_farol", "", new Color(1f, 0.85f, 0.45f), 1f, 0.6f);
        farol.EnableKeyword("_EMISSION"); farol.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.3f) * 2f); EditorUtility.SetDirty(farol);
        float w = tam.x, d = tam.z;
        Transform dec = new GameObject("Decoracion").transform; dec.SetParent(e, false);

        // mesa con bancas y farol
        PL(PrimitiveType.Cube, "Mesa", dec, new Vector3(w * 0.22f, 0.75f, -d * 0.1f), new Vector3(1.8f, 0.12f, 1f), madera);
        for (int k = 0; k < 4; k++)
            PL(PrimitiveType.Cube, "Pata", dec, new Vector3(w * 0.22f + (k % 2 == 0 ? -0.8f : 0.8f), 0.37f, -d * 0.1f + (k < 2 ? -0.4f : 0.4f)), new Vector3(0.1f, 0.74f, 0.1f), madera, default(Vector3), false);
        PL(PrimitiveType.Cube, "Banca_1", dec, new Vector3(w * 0.22f, 0.45f, -d * 0.1f - 0.9f), new Vector3(1.8f, 0.1f, 0.35f), madera);
        PL(PrimitiveType.Cube, "Banca_2", dec, new Vector3(w * 0.22f, 0.45f, -d * 0.1f + 0.9f), new Vector3(1.8f, 0.1f, 0.35f), madera);
        PL(PrimitiveType.Cube, "Farol", dec, new Vector3(w * 0.22f + 0.5f, 0.95f, -d * 0.1f), new Vector3(0.22f, 0.3f, 0.22f), farol, default(Vector3), false);

        // cama con manta de colores
        PL(PrimitiveType.Cube, "Cama", dec, new Vector3(-w * 0.3f, 0.3f, -d * 0.25f), new Vector3(1.2f, 0.5f, 2.1f), madera);
        PL(PrimitiveType.Cube, "Manta", dec, new Vector3(-w * 0.3f, 0.58f, -d * 0.25f + 0.2f), new Vector3(1.25f, 0.08f, 1.5f), Tela(variante), default(Vector3), false);
        PL(PrimitiveType.Cube, "Manta_Franja", dec, new Vector3(-w * 0.3f, 0.63f, -d * 0.25f + 0.2f), new Vector3(1.26f, 0.04f, 0.3f), Tela(variante + 2), default(Vector3), false);

        // ollas de barro junto a la pared
        for (int k = 0; k < 3; k++)
        {
            float s = 0.45f + (float)rnd.NextDouble() * 0.25f;
            PL(PrimitiveType.Sphere, "Olla_Barro", dec, new Vector3(w * 0.38f, s * 0.45f, -d * 0.38f + k * 0.7f), new Vector3(s, s * 0.9f, s), barro);
        }
        // sacos de papa
        for (int k = 0; k < 2; k++)
            PL(PrimitiveType.Sphere, "Saco_Papa", dec, new Vector3(-w * 0.38f + k * 0.8f, 0.4f, d * 0.32f), new Vector3(0.7f, 0.8f, 0.6f), saco);
        PL(PrimitiveType.Sphere, "Papa", dec, new Vector3(-w * 0.38f + 0.4f, 0.12f, d * 0.22f), new Vector3(0.18f, 0.14f, 0.2f), papa, default(Vector3), false);

        // telar con franjas en la pared del fondo
        Transform telar = new GameObject("Telar").transform; telar.SetParent(dec, false);
        telar.localPosition = new Vector3(-w * 0.05f, 0f, -d / 2 + 0.35f);
        PL(PrimitiveType.Cylinder, "Palo_1", telar, new Vector3(-0.8f, 1f, 0), new Vector3(0.07f, 1f, 0.07f), madera);
        PL(PrimitiveType.Cylinder, "Palo_2", telar, new Vector3(0.8f, 1f, 0), new Vector3(0.07f, 1f, 0.07f), madera);
        for (int k = 0; k < 6; k++)
            PL(PrimitiveType.Cube, "Franja_Tejido", telar, new Vector3(0, 0.6f + k * 0.2f, 0), new Vector3(1.5f, 0.2f, 0.03f), Tela(variante + k), default(Vector3), false);

        // cuadro en la pared
        PL(PrimitiveType.Cube, "Cuadro", dec, new Vector3(w / 2 - 0.2f, 2.0f, 0.5f), new Vector3(0.05f, 0.7f, 0.9f), Tela(variante + 3), default(Vector3), false);
        PL(PrimitiveType.Cube, "Marco", dec, new Vector3(w / 2 - 0.18f, 2.0f, 0.5f), new Vector3(0.04f, 0.8f, 1.0f), madera, default(Vector3), false);
        // estante
        PL(PrimitiveType.Cube, "Estante", dec, new Vector3(-w / 2 + 0.35f, 1.6f, 0.4f), new Vector3(0.4f, 0.08f, 1.6f), madera);
        PL(PrimitiveType.Cylinder, "Jarra", dec, new Vector3(-w / 2 + 0.35f, 1.8f, 0.0f), new Vector3(0.18f, 0.15f, 0.18f), barro, default(Vector3), false);
        PL(PrimitiveType.Cylinder, "Taza", dec, new Vector3(-w / 2 + 0.35f, 1.72f, 0.6f), new Vector3(0.12f, 0.07f, 0.12f), metal, default(Vector3), false);
    }

    static Transform casaTeodoro, casaRosa, casaMaruja, casaHilario, radio, localComunal, oficina;

    static void CrearPueblo(Terrain t)
    {
        Material adobe = CrearMat("mat_adobe", "tex_adobe", Color.white, 1f);
        Material madera = CrearMat("mat_madera", "tex_madera", Color.white, 1f);
        Material calamina = CrearMat("mat_techo_calamina", "", new Color(0.62f, 0.64f, 0.66f), 1f, 0.5f);
        Material tierra = CrearMat("mat_piso_tierra", "tex_tierra", Color.white, 1f);
        Material blanco = CrearMat("mat_camioneta_oefa", "", new Color(0.95f, 0.95f, 0.95f), 1f, 0.6f);
        Material naranja = CrearMat("mat_naranja_oefa", "", new Color(0.95f, 0.55f, 0.16f), 1f, 0.4f);
        Material metal = CrearMat("mat_metal", "", new Color(0.35f, 0.37f, 0.4f), 1f, 0.5f);

        Vector3 c = Mundo(t, Pueblo);
        Transform g = Grupo("Zona_1_Pueblo", c);
        string[] nombres = { "Casa_Taita_Teodoro", "Casa_Mama_Rosa", "Casa_Dona_Maruja", "Casa_Don_Hilario", "Radio_Pariahuanca", "Casa_Aldeanos_1", "Casa_Aldeanos_2" };
        System.Random rnd = new System.Random(3);
        Vector3 tam = new Vector3(8f, 4f, 7f);
        for (int i = 0; i < nombres.Length; i++)
        {
            float ang = i / (float)nombres.Length * Mathf.PI * 2f + 0.3f;
            Vector3 p = Suelo(t, c + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * (21f + (i % 2) * 4f));
            Transform casa = Edificio(nombres[i], g, p, c, tam, adobe, i % 3 == 0 ? madera : calamina, tierra);
            DecorarCasa(casa, tam, i, rnd);
            if (i == 0) casaTeodoro = casa;
            if (i == 1) casaRosa = casa;
            if (i == 2) casaMaruja = casa;
            if (i == 3) casaHilario = casa;
            if (i == 4)
            {
                radio = casa;
                // antena y micrófono de la radio comunal
                PL(PrimitiveType.Cylinder, "Antena", casa, new Vector3(tam.x * 0.3f, tam.y + 4f, -tam.z * 0.3f), new Vector3(0.12f, 4f, 0.12f), metal);
                PL(PrimitiveType.Cube, "Equipo_Radio", casa, new Vector3(tam.x * 0.22f + 0.4f, 0.95f, -tam.z * 0.1f + 0.2f), new Vector3(0.6f, 0.35f, 0.35f), metal, default(Vector3), false);
                PL(PrimitiveType.Cylinder, "Microfono", casa, new Vector3(tam.x * 0.22f - 0.3f, 1.0f, -tam.z * 0.1f), new Vector3(0.06f, 0.2f, 0.06f), metal, default(Vector3), false);
            }
        }
        // camioneta de la OEFA (punto de guardado)
        Vector3 cam = Suelo(t, c + new Vector3(8f, 0f, -6f));
        Transform camioneta = new GameObject("Camioneta_OEFA").transform;
        camioneta.SetParent(g, true);
        Pieza(PrimitiveType.Cube, "Carroceria", camioneta, cam + Vector3.up * 1.0f, new Vector3(2.2f, 1.4f, 5f), blanco, 20f);
        Pieza(PrimitiveType.Cube, "Cabina", camioneta, cam + Vector3.up * 2.0f + Quaternion.Euler(0, 20f, 0) * new Vector3(0, 0, 0.8f), new Vector3(2.1f, 1f, 2.2f), blanco, 20f);
        Pieza(PrimitiveType.Cube, "Franja", camioneta, cam + Vector3.up * 1.0f, new Vector3(2.25f, 0.3f, 5.05f), naranja, 20f, false);
    }

    static void CrearOficina(Terrain t, Transform g, Vector3 c, Material madera, Material metal)
    {
        Material tierra = CrearMat("mat_piso_tierra", "tex_tierra", Color.white, 1f);
        Material papel = CrearMat("mat_papel", "", new Color(0.95f, 0.92f, 0.82f), 1f, 0.1f);
        Material libro = CrearMat("mat_libro_cuentas", "", new Color(0.45f, 0.12f, 0.12f), 1f, 0.3f);
        Material bidon = CrearMat("mat_bidon_cianuro", "", new Color(0.79f, 0.64f, 0.15f), 1f, 0.4f);
        Vector3 p = Suelo(t, c + new Vector3(14f, 0f, -6f));
        Vector3 tam = new Vector3(7f, 3.4f, 6f);
        oficina = Edificio("Oficina_Campamento", g, p, c, tam, madera, metal, tierra);
        PL(PrimitiveType.Cube, "Escritorio", oficina, new Vector3(0f, 0.8f, -1.6f), new Vector3(2.4f, 0.1f, 1.1f), madera);
        PL(PrimitiveType.Cube, "Escritorio_Base", oficina, new Vector3(0f, 0.4f, -1.6f), new Vector3(2.2f, 0.8f, 0.9f), madera);
        PL(PrimitiveType.Cube, "Silla", oficina, new Vector3(0f, 0.5f, -2.4f), new Vector3(0.6f, 1f, 0.6f), madera);
        GameObject lib = PL(PrimitiveType.Cube, "Libro_de_Cuentas", oficina, new Vector3(0.4f, 0.9f, -1.5f), new Vector3(0.5f, 0.08f, 0.35f), libro, default(Vector3), true);
        Pista(lib, "pista_libro_cuentas", "Libro de cuentas", "Registro de pagos del Consorcio Andino Aurora al Lic. Rodrigo Juvall. ¡Es la prueba que lo conecta con la mina!");
        PL(PrimitiveType.Cube, "Papeles", oficina, new Vector3(-0.6f, 0.86f, -1.5f), new Vector3(0.5f, 0.02f, 0.4f), papel, new Vector3(0, 15f, 0), false);
        PL(PrimitiveType.Cube, "Mapa_Mina", oficina, new Vector3(-tam.x / 2 + 0.2f, 2f, 0f), new Vector3(0.04f, 1.2f, 1.8f), papel, default(Vector3), false);
        PL(PrimitiveType.Cube, "Caja_Fuerte", oficina, new Vector3(tam.x / 2 - 0.7f, 0.5f, -tam.z / 2 + 0.7f), new Vector3(0.8f, 1f, 0.8f), metal);
        for (int i = 0; i < 2; i++)
            PL(PrimitiveType.Cylinder, "Bidon", oficina, new Vector3(tam.x / 2 - 0.7f, 0.6f, 0.6f + i * 1f), new Vector3(0.8f, 0.6f, 0.8f), bidon);
    }

    static void CrearLocalComunal(Terrain t)
    {
        Material adobe = CrearMat("mat_adobe", "tex_adobe", Color.white, 1f);
        Material madera = CrearMat("mat_madera", "tex_madera", Color.white, 1f);
        Material piso = CrearMat("mat_piso_concreto", "tex_concreto", Color.white, 2f);
        Material pizarra = CrearMat("mat_pizarra", "", new Color(0.12f, 0.25f, 0.2f), 1f, 0.3f);
        Material blanco = CrearMat("mat_blanco", "", new Color(0.96f, 0.96f, 0.96f), 1f, 0.2f);
        Material rojo = CrearMat("mat_rojo_bandera", "", new Color(0.82f, 0.1f, 0.15f), 1f, 0.2f);
        Material papel = CrearMat("mat_papel", "", new Color(0.95f, 0.92f, 0.82f), 1f, 0.1f);

        Vector3 c = Mundo(t, Audiencia);
        Transform g = Grupo("Zona_6_Local_Comunal", c);
        Vector3 tam = new Vector3(16f, 6f, 12f);
        localComunal = Edificio("Local_Comunal", g, c, Mundo(t, Pueblo), tam, adobe, madera, piso);
        // segunda luz
        GameObject luz2 = new GameObject("Luz_Interior_2");
        luz2.transform.SetParent(localComunal, false);
        luz2.transform.localPosition = new Vector3(0, tam.y - 0.6f, -tam.z * 0.3f);
        Light l = luz2.AddComponent<Light>(); l.type = UnityEngine.LightType.Point; l.color = new Color(1f, 0.85f, 0.6f); l.range = 12f; l.intensity = 2f; l.shadows = LightShadows.None;

        // mesa de la fiscal al fondo y su silla
        PL(PrimitiveType.Cube, "Mesa_Fiscal", localComunal, new Vector3(0, 0.85f, -tam.z / 2 + 2f), new Vector3(4f, 0.12f, 1.3f), madera);
        PL(PrimitiveType.Cube, "Mesa_Fiscal_Frente", localComunal, new Vector3(0, 0.42f, -tam.z / 2 + 2.6f), new Vector3(4f, 0.84f, 0.1f), madera);
        PL(PrimitiveType.Cube, "Silla_Fiscal", localComunal, new Vector3(0, 0.6f, -tam.z / 2 + 1.1f), new Vector3(0.7f, 1.2f, 0.7f), madera);
        // pizarra de pruebas
        PL(PrimitiveType.Cube, "Pizarra_de_Pruebas", localComunal, new Vector3(-3.5f, 2.6f, -tam.z / 2 + 0.2f), new Vector3(4.5f, 2.2f, 0.06f), pizarra, default(Vector3), false);
        for (int k = 0; k < 5; k++)
            PL(PrimitiveType.Cube, "Hoja_Prueba", localComunal, new Vector3(-5.2f + k * 0.85f, 2.6f + (k % 2) * 0.5f, -tam.z / 2 + 0.25f), new Vector3(0.55f, 0.7f, 0.02f), papel, default(Vector3), false);
        // bandera del Perú (rojo-blanco-rojo)
        PL(PrimitiveType.Cube, "Bandera_Rojo_1", localComunal, new Vector3(3.2f, 3f, -tam.z / 2 + 0.2f), new Vector3(0.6f, 1.2f, 0.03f), rojo, default(Vector3), false);
        PL(PrimitiveType.Cube, "Bandera_Blanco", localComunal, new Vector3(3.8f, 3f, -tam.z / 2 + 0.2f), new Vector3(0.6f, 1.2f, 0.03f), blanco, default(Vector3), false);
        PL(PrimitiveType.Cube, "Bandera_Rojo_2", localComunal, new Vector3(4.4f, 3f, -tam.z / 2 + 0.2f), new Vector3(0.6f, 1.2f, 0.03f), rojo, default(Vector3), false);
        // bancas para la comunidad
        for (int fila = 0; fila < 4; fila++)
            for (int col = 0; col < 2; col++)
                PL(PrimitiveType.Cube, "Banca", localComunal, new Vector3(col == 0 ? -3.2f : 3.2f, 0.45f, -1f + fila * 1.6f), new Vector3(4.5f, 0.12f, 0.45f), madera);
        // tejidos andinos en las paredes
        for (int k = 0; k < 3; k++)
        {
            PL(PrimitiveType.Cube, "Tejido_Izq", localComunal, new Vector3(-tam.x / 2 + 0.2f, 3f, -3f + k * 3f), new Vector3(0.03f, 1.6f, 1.1f), Tela(k), default(Vector3), false);
            PL(PrimitiveType.Cube, "Tejido_Der", localComunal, new Vector3(tam.x / 2 - 0.2f, 3f, -3f + k * 3f), new Vector3(0.03f, 1.6f, 1.1f), Tela(k + 3), default(Vector3), false);
        }
        // mapa del río en la pared
        PL(PrimitiveType.Cube, "Mapa_del_Rio", localComunal, new Vector3(tam.x / 2 - 0.22f, 2.6f, 3.6f), new Vector3(0.03f, 1.4f, 2f), papel, default(Vector3), false);
    }

    // ======================================================================
    //  INTERACCIÓN: pistas, fichas del río, personajes y escondites
    // ======================================================================
    static Interactuable Pista(GameObject g, string id, string titulo, string texto)
    {
        Interactuable it = g.AddComponent<Interactuable>();
        it.tipo = Interactuable.Tipo.Pista; it.id = id; it.titulo = titulo; it.texto = texto;
        return it;
    }

    static Font fuente;
    static void Etiqueta(Transform padre, string texto, float altura)
    {
        if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GameObject e = new GameObject("Etiqueta");
        e.transform.SetParent(padre, false);
        e.transform.localPosition = new Vector3(0, altura, 0);
        TextMesh tm = e.AddComponent<TextMesh>();
        tm.text = texto; tm.font = fuente; tm.fontSize = 48; tm.characterSize = 0.05f;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = Color.white;
        e.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
    }

    static void Personaje(string nombre, Transform padre, Vector3 pos, Color color, string saludo)
    {
        Material m = CrearMat("mat_personaje_" + nombre.Replace(" ", "_").Replace("\"", ""), "", color, 1f, 0.2f);
        Material piel = CrearMat("mat_piel", "", new Color(0.78f, 0.55f, 0.4f), 1f, 0.2f);
        Transform p = new GameObject("Personaje_" + nombre.Replace(" ", "_").Replace("\"", "")).transform;
        p.SetParent(padre, true);
        p.position = pos;
        PL(PrimitiveType.Capsule, "Cuerpo_Provisional", p, new Vector3(0, 0.9f, 0), new Vector3(0.6f, 0.9f, 0.6f), m);
        PL(PrimitiveType.Sphere, "Cabeza", p, new Vector3(0, 2.0f, 0), new Vector3(0.45f, 0.5f, 0.45f), piel, default(Vector3), false);
        Etiqueta(p, nombre, 2.6f);
        Interactuable it = p.gameObject.AddComponent<Interactuable>();
        it.tipo = Interactuable.Tipo.Dialogo; it.id = "dialogo_" + p.name; it.personaje = nombre; it.titulo = nombre; it.texto = saludo;
    }

    static int numFicha = 0;
    static void Ficha(Transform padre, Vector3 pos, string titulo, string texto)
    {
        numFicha++;
        Material oro = CrearMat("mat_ficha_rio", "", new Color(1f, 0.82f, 0.25f), 1f, 0.8f);
        oro.EnableKeyword("_EMISSION"); oro.SetColor("_EmissionColor", new Color(1f, 0.75f, 0.2f) * 2f); EditorUtility.SetDirty(oro);
        GameObject f = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        f.name = "Ficha_del_Rio_" + numFicha.ToString("00");
        f.transform.SetParent(padre, true);
        f.transform.position = pos + Vector3.up * 1.2f;
        f.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        f.transform.localScale = new Vector3(0.6f, 0.05f, 0.6f);
        f.GetComponent<Renderer>().sharedMaterial = oro;
        Collider col = f.GetComponent<Collider>(); col.isTrigger = true;
        Interactuable it = f.AddComponent<Interactuable>();
        it.tipo = Interactuable.Tipo.Ficha; it.id = "ficha_" + numFicha.ToString("00"); it.titulo = titulo; it.texto = texto; it.flotar = true;
    }

    static void Escondite(Transform casa, Vector3 tam)
    {
        GameObject z = new GameObject("Escondite_Zona_Segura");
        z.transform.SetParent(casa, false);
        z.transform.localPosition = new Vector3(0, 1.2f, 0);
        BoxCollider b = z.AddComponent<BoxCollider>();
        b.isTrigger = true;
        b.size = new Vector3(tam.x - 0.8f, 2.4f, tam.z - 0.8f);
        z.AddComponent<ZonaSegura>();
    }

    static Vector3 Dentro(Transform casa, Vector3 local) { return casa.TransformPoint(local); }

    static void CrearInteraccion(Terrain t)
    {
        Transform g = Grupo("Interaccion", Vector3.zero);
        Transform pers = new GameObject("Personajes_Provisionales").transform; pers.SetParent(g, false);
        Transform fichas = new GameObject("Fichas_del_Rio").transform; fichas.SetParent(g, false);
        Vector3 casa = new Vector3(8f, 4f, 7f);

        // escondites en las casas de los aliados
        Escondite(casaTeodoro, casa); Escondite(casaRosa, casa); Escondite(casaMaruja, casa); Escondite(casaHilario, casa);

        // pistas dentro de las casas
        GameObject mapa = PL(PrimitiveType.Cube, "Mapa_Caminos_Antiguos", casaTeodoro, new Vector3(-casa.x / 2 + 0.2f, 2.1f, -1.4f), new Vector3(0.04f, 0.9f, 1.3f), CrearMat("mat_papel", "", new Color(0.95f, 0.92f, 0.82f), 1f, 0.1f), default(Vector3), true);
        Pista(mapa, "pista_mapa_caminos", "Mapa de caminos antiguos", "El mapa de Taita Teodoro muestra un sendero viejo que sube por el bosque hasta la cabecera del río.");
        GameObject fotos = PL(PrimitiveType.Cube, "Fotos_Niebla_Verde", casaRosa, new Vector3(casa.x * 0.22f - 0.3f, 0.85f, -casa.z * 0.1f + 0.2f), new Vector3(0.45f, 0.02f, 0.32f), CrearMat("mat_foto", "", new Color(0.6f, 0.75f, 0.35f), 1f, 0.4f), new Vector3(0, -20f, 0), true);
        Pista(fotos, "pista_fotos_niebla", "Fotos de la niebla verde", "Mama Rosa fotografió una niebla verde bajando del cerro la noche antes de que murieran las truchas.");

        // personajes (provisionales hasta tener los modelos de Eliana)
        Personaje("Taita Teodoro Malichi", pers, Dentro(casaTeodoro, new Vector3(1.6f, 0.1f, 1.2f)), new Color(0.55f, 0.35f, 0.2f), "Hija, la niebla verde bajó del cerro. Nunca vi morir tantas truchas.");
        Personaje("Mama Rosa Suyana", pers, Dentro(casaRosa, new Vector3(1.6f, 0.1f, 1.2f)), new Color(0.85f, 0.2f, 0.25f), "Doctora, ya nadie nos cree. Usted es nuestra última esperanza.");
        Personaje("Doña Maruja Mioné", pers, Dentro(casaMaruja, new Vector3(1.6f, 0.1f, 1.2f)), new Color(0.3f, 0.6f, 0.35f), "Mi estanque quedó lleno de peces muertos. ¿Me ayuda a limpiarlo?");
        Personaje("Don Hilario Achimel", pers, Dentro(casaHilario, new Vector3(1.6f, 0.1f, 1.2f)), new Color(0.3f, 0.45f, 0.75f), "Si el veneno llega a mis paltas, perdemos toda la cosecha.");
        Personaje("Lucho \"La Voz del pueblo\"", pers, Dentro(radio, new Vector3(-1.2f, 0.1f, 0.8f)), new Color(0.9f, 0.3f, 0.2f), "Aquí Radio Pariahuanca. Doctora, ¿qué le dice al pueblo?");
        Personaje("Fiscal Elena Armey", pers, Dentro(localComunal, new Vector3(-1.4f, 0.1f, -4.9f)), new Color(0.12f, 0.2f, 0.4f), "Doctora Ríos, presente sus pruebas ante la comunidad.");
        Personaje("Ing. Remy Villa", pers, Mundo(t, Piscigranja) + new Vector3(-10f, 0f, 8f), new Color(0.2f, 0.5f, 0.85f), "Traje el analizador de la ANA. Tomemos muestras de los estanques.");
        Personaje("Marco Inko", pers, Mundo(t, new Vector2(0.42f, 0.52f)), new Color(0.3f, 0.65f, 0.3f), "¡Yo conozco el monte! Le muestro el camino al campamento.");
        Personaje("Juanita Konni", pers, Mundo(t, Pueblo) + new Vector3(-3f, 0f, 4f), new Color(0.98f, 0.8f, 0.2f), "¿Las truchas van a volver, doctora?");
        // encapuchados provisionales en el campamento
        Vector3 cc = Mundo(t, Campamento);
        Personaje("Encapuchado vigía 1", pers, Suelo(t, cc + new Vector3(-18f, 0f, -14f)), new Color(0.1f, 0.1f, 0.12f), "");
        Personaje("Encapuchado vigía 2", pers, Suelo(t, cc + new Vector3(16f, 0f, 14f)), new Color(0.1f, 0.1f, 0.12f), "");
        Personaje("\"El Tuerto\"", pers, Suelo(t, cc + new Vector3(2f, 0f, 4f)), new Color(0.75f, 0.6f, 0.1f), "");

        // 10 fichas del río (una por nivel)
        Ficha(fichas, Dentro(casaTeodoro, new Vector3(-2.5f, 0.1f, 1.5f)), "Ficha 1: La herida", "En abril de 2026 murieron más de 2 millones de truchas en el río Yuracyacu, Pariahuanca (Junín), según reportes.");
        Ficha(fichas, Mundo(t, Piscigranja) + new Vector3(12f, 0f, -10f), "Ficha 2: El veneno", "La Policía confirmó cianuro en el agua y en los peces, y descartó pesticidas o raticidas.");
        Ficha(fichas, Dentro(casaRosa, new Vector3(-2.5f, 0.1f, 1.5f)), "Ficha 3: Las familias", "Las pérdidas de los piscicultores se calcularon en S/ 7.2 millones.");
        Ficha(fichas, Mundo(t, new Vector2(RioU(0.5f) - 0.06f, 0.5f)), "Ficha 4: El agua prohibida", "Se prohibió usar el agua del río para tomar, regar y criar peces.");
        Ficha(fichas, Mundo(t, new Vector2(RioU(0.62f) + 0.06f, 0.62f)), "Ficha 5: El cianuro", "El cianuro se usa en la minería para separar el oro y la plata de la roca.");
        Ficha(fichas, Dentro(radio, new Vector3(-2.5f, 0.1f, 1.5f)), "Ficha 6: Los cultivos", "Unas 90 hectáreas de palta de exportación quedaron en riesgo por el agua contaminada.");
        Ficha(fichas, Mundo(t, new Vector2(0.55f, 0.6f)), "Ficha 7: ODS 15", "El ODS 15 busca proteger los ecosistemas terrestres, los bosques y su biodiversidad.");
        Ficha(fichas, Dentro(oficina, new Vector3(-2f, 0.1f, 1.5f)), "Ficha 8: Cuidar la cabecera", "Las cabeceras de cuenca son donde nace el agua: si se contaminan, se envenena todo el río.");
        Ficha(fichas, Mundo(t, new Vector2(RioU(0.86f) + 0.05f, 0.86f)), "Ficha 9: Plantas que limpian", "La totora y los juncos ayudan a filtrar el agua y a recuperar las orillas de los ríos.");
        Ficha(fichas, Dentro(localComunal, new Vector3(-6f, 0.1f, 4f)), "Ficha 10: ODS 6", "El ODS 6 busca agua limpia y saneamiento para todos. Ante un derrame: no toques el agua y avisa a la OEFA, la ANA o la municipalidad.");
    }

    // ======================================================================
    //  LOS 10 NIVELES EN EL MAPA
    // ======================================================================
    static void Nivel(Transform padre, int n, string nombre, string capitulo, MarcadorNivel.Momento momento, Vector3 inicio, Vector3 meta, string objetivo)
    {
        GameObject go = new GameObject("Nivel_" + n.ToString("00") + "_" + nombre.Replace(" ", "_"));
        go.transform.SetParent(padre, false);
        go.transform.position = inicio;
        MarcadorNivel m = go.AddComponent<MarcadorNivel>();
        m.numero = n; m.nombre = nombre; m.capitulo = capitulo; m.momento = momento; m.objetivo = objetivo;
        Transform i = new GameObject("Inicio").transform; i.SetParent(go.transform, false); i.position = inicio;
        Transform f = new GameObject("Meta").transform; f.SetParent(go.transform, false); f.position = meta;
        BoxCollider b = f.gameObject.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = new Vector3(5f, 4f, 5f); b.center = new Vector3(0, 2f, 0);
        m.inicio = i; m.meta = f;
    }

    static void CrearNiveles(Terrain t)
    {
        Transform g = Grupo("Niveles", Vector3.zero);
        Vector3 pueblo = Mundo(t, Pueblo), pisci = Mundo(t, Piscigranja), camp = Mundo(t, Campamento);
        Vector3 entrada = Mundo(t, new Vector2(0.32f, 0.08f));
        Vector3 rioMedio = Mundo(t, new Vector2(RioU(0.52f) - 0.07f, 0.52f));
        Vector3 tuberia = Mundo(t, new Vector2(RioU(0.66f) + 0.06f, 0.66f));
        Vector3 bosque = Mundo(t, new Vector2(0.45f, 0.55f));
        Vector3 bordeCamp = Mundo(t, new Vector2(0.64f, 0.62f));
        Vector3 rioPuzle = Mundo(t, new Vector2(RioU(0.45f) - 0.06f, 0.45f));
        Vector3 local = Dentro(localComunal, new Vector3(0, 0.1f, 2f));
        Vector3 teodoro = Dentro(casaTeodoro, new Vector3(0, 0.1f, 1f));
        Vector3 ofi = Dentro(oficina, new Vector3(0, 0.1f, 0f));
        Vector3 radioP = Dentro(radio, new Vector3(0, 0.1f, 1f));

        const string C1 = "Capítulo 1: La Herida", C2 = "Capítulo 2: El rastro del veneno", C3 = "Capítulo 3: El Fantasma de la Mina", C4 = "Capítulo 4: Sanar el río";
        Nivel(g, 1, "Llegada", C1, MarcadorNivel.Momento.Dia, entrada, teodoro, "Tutorial: camina por el pueblo, habla con Mama Rosa y Taita Teodoro y ponte el traje.");
        Nivel(g, 2, "La piscigranja", C1, MarcadorNivel.Momento.Dia, pueblo, pisci, "Escanea el agua, el sedimento y una trucha. Responde: ¿qué mató a los peces?");
        Nivel(g, 3, "El ladrón de muestras", C1, MarcadorNivel.Momento.Noche, pisci, teodoro, "De noche, persigue al Encapuchado Ocín por el pueblo o escóndete en una casa aliada.");
        Nivel(g, 4, "El río enfermo", C2, MarcadorNivel.Momento.Dia, pisci, rioMedio, "Sube por la orilla del río escapando de la Marea Tóxica. El traje dura poco.");
        Nivel(g, 5, "Bajo el agua", C2, MarcadorNivel.Momento.Dia, rioMedio, tuberia, "Guía al dron Chalwa bajo el agua siguiendo el veneno hasta la tubería oculta.");
        Nivel(g, 6, "La voz del pueblo", C2, MarcadorNivel.Momento.Dia, pueblo, radioP, "Ayuda a Doña Maruja y Don Hilario y responde la entrevista de Radio Pariahuanca.");
        Nivel(g, 7, "El bosque de los vigías", C3, MarcadorNivel.Momento.Atardecer, bosque, bordeCamp, "Cruza el bosque sin que te vean los vigías. Usa el pasto alto y lanza piedras.");
        Nivel(g, 8, "El campamento", C3, MarcadorNivel.Momento.Noche, bordeCamp, ofi, "Fotografía los bidones, la tubería y el libro de cuentas en la oficina.");
        Nivel(g, 9, "La gran huida", C3, MarcadorNivel.Momento.Noche, ofi, bosque, "¡Suena la alarma! Escapa con Marco Inko antes de que te atrapen.");
        Nivel(g, 10, "La última trucha", C4, MarcadorNivel.Momento.Atardecer, rioPuzle, local, "Sana el río (barrera, canal, filtro y totora) y presenta tus pruebas ante la Fiscal Elena Armey.");
    }

    // ---------------- árboles y rocas ----------------
    static void CrearVegetacion(Terrain t)
    {
        Material tronco = CrearMat("mat_tronco", "tex_madera", new Color(0.75f, 0.6f, 0.45f), 0.5f);
        Material[] copas = {
            CrearMat("mat_copa_1", "", new Color(0.31f, 0.58f, 0.25f), 1f, 0.05f),
            CrearMat("mat_copa_2", "", new Color(0.38f, 0.68f, 0.29f), 1f, 0.05f),
            CrearMat("mat_copa_3", "", new Color(0.25f, 0.48f, 0.22f), 1f, 0.05f) };
        Material roca = CrearMat("mat_roca", "tex_roca", Color.white, 0.5f, 0.15f);

        Transform arboles = Grupo("Arboles", Vector3.zero);
        Transform rocas = Grupo("Rocas", Vector3.zero);
        System.Random rnd = new System.Random(21);
        Vector2[] evitar = { Pueblo, Piscigranja, Campamento, Audiencia };
        int puestos = 0, intentos = 0;
        while (puestos < 230 && intentos < 4000)
        {
            intentos++;
            float u = (float)rnd.NextDouble(), v = (float)rnd.NextDouble();
            float borde = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            if (borde < 0.06f) continue;
            if (Mathf.Abs(u - RioU(v)) < 0.06f) continue;
            if (DistanciaCamino(u, v) < 0.02f) continue;
            bool cerca = false;
            foreach (Vector2 z in evitar) if (Vector2.Distance(new Vector2(u, v), z) < 0.09f) cerca = true;
            if (cerca) continue;
            // más denso en el bosque de los vigías (v 0.5 - 0.85)
            float densidad = (v > 0.5f && v < 0.86f) ? 1f : 0.25f;
            if (rnd.NextDouble() > densidad) continue;
            Vector3 p = Mundo(t, new Vector2(u, v));
            if (t.terrainData.GetSteepness(u, v) > 32f) continue;
            float s = 0.8f + (float)rnd.NextDouble() * 0.7f;
            Transform a = new GameObject("Arbol").transform;
            a.SetParent(arboles, true);
            a.position = p;
            Pieza(PrimitiveType.Cylinder, "Tronco", a, p + Vector3.up * 2f * s, new Vector3(0.6f, 2f, 0.6f) * s, tronco);
            Material mc = copas[rnd.Next(copas.Length)];
            Pieza(PrimitiveType.Sphere, "Copa", a, p + Vector3.up * 5f * s, new Vector3(4.2f, 3.6f, 4.2f) * s, mc, 0f, false);
            Pieza(PrimitiveType.Sphere, "Copa2", a, p + Vector3.up * 6.6f * s + new Vector3(0.6f, 0, 0.4f) * s, new Vector3(2.8f, 2.4f, 2.8f) * s, mc, 0f, false);
            puestos++;
        }
        for (int i = 0; i < 70; i++)
        {
            float u = (float)rnd.NextDouble(), v = (float)rnd.NextDouble();
            if (Mathf.Abs(u - RioU(v)) < 0.03f) continue;
            Vector3 p = Mundo(t, new Vector2(u, v));
            float s = 1f + (float)rnd.NextDouble() * 3f;
            GameObject r = Pieza(PrimitiveType.Sphere, "Roca", rocas, p + Vector3.up * 0.2f * s, new Vector3(1.4f, 0.8f, 1.1f) * s, roca, (float)rnd.NextDouble() * 360f);
            r.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 20f, (float)rnd.NextDouble() * 360f, 0f);
        }
    }

    // ---------------- cielo, luz, efectos ----------------
    static void CrearAmbiente()
    {
        Material cielo = AssetDatabase.LoadAssetAtPath<Material>(Mat + "/mat_sky_dia.mat");
        if (cielo != null) RenderSettings.skybox = cielo;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.76f, 0.88f, 0.95f);
        RenderSettings.fogStartDistance = 120f;
        RenderSettings.fogEndDistance = 520f;

        Light sol = null;
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == UnityEngine.LightType.Directional) { sol = l; break; }
        if (sol == null) { sol = new GameObject("Directional Light").AddComponent<Light>(); sol.type = UnityEngine.LightType.Directional; }
        sol.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
        sol.color = new Color(1f, 0.95f, 0.84f);
        sol.intensity = 1.25f;
        sol.shadows = LightShadows.Soft;
        RenderSettings.sun = sol;

        Volume vol = Object.FindAnyObjectByType<Volume>();
        if (vol == null) { vol = new GameObject("Global Volume").AddComponent<Volume>(); }
        vol.isGlobal = true;
        string rutaPerfil = Mat + "/Perfil_Efectos_Valle.asset";
        VolumeProfile perfil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(rutaPerfil);
        if (perfil == null) { perfil = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(perfil, rutaPerfil); }
        Bloom bloom; if (!perfil.TryGet(out bloom)) { bloom = perfil.Add<Bloom>(true); AssetDatabase.AddObjectToAsset(bloom, perfil); }
        bloom.intensity.Override(0.8f); bloom.threshold.Override(0.95f);
        ColorAdjustments ca; if (!perfil.TryGet(out ca)) { ca = perfil.Add<ColorAdjustments>(true); AssetDatabase.AddObjectToAsset(ca, perfil); }
        ca.saturation.Override(25f); ca.postExposure.Override(0.15f);
        Vignette vg; if (!perfil.TryGet(out vg)) { vg = perfil.Add<Vignette>(true); AssetDatabase.AddObjectToAsset(vg, perfil); }
        vg.intensity.Override(0.25f);
        Tonemapping tm; if (!perfil.TryGet(out tm)) { tm = perfil.Add<Tonemapping>(true); AssetDatabase.AddObjectToAsset(tm, perfil); }
        tm.mode.Override(TonemappingMode.Neutral);
        EditorUtility.SetDirty(perfil);
        vol.sharedProfile = perfil;

        foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            UniversalAdditionalCameraData d = c.GetUniversalAdditionalCameraData();
            if (d != null) d.renderPostProcessing = true;
            c.farClipPlane = Mathf.Max(c.farClipPlane, 1200f);
        }
        DynamicGI.UpdateEnvironment();
    }

    static AudioSource Fuente(string nombre, Transform padre, Vector3 pos, string clip, float vol, bool tresD, float maxDist)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(padre, true);
        g.transform.position = pos;
        AudioSource s = g.AddComponent<AudioSource>();
        s.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clip);
        s.loop = true; s.playOnAwake = true; s.volume = vol;
        s.spatialBlend = tresD ? 1f : 0f;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 4f; s.maxDistance = maxDist;
        return s;
    }

    static void CrearSonidos(Terrain t)
    {
        Transform g = Grupo("Sonidos_Zonas", Vector3.zero);
        string fx = Raiz + "/Audio/Efectos/";
        Fuente("Sonido_Moscas", g, Mundo(t, Piscigranja) + Vector3.up, fx + "sfx_moscas_loop.wav", 0.6f, true, 30f);
        Fuente("Sonido_Generador", g, Mundo(t, Campamento) + Vector3.up, fx + "sfx_generador_loop.wav", 0.7f, true, 45f);
        Fuente("Sonido_Pajaros", g, Mundo(t, new Vector2(0.4f, 0.68f)) + Vector3.up * 6f, fx + "sfx_pajaros_loop.wav", 0.6f, true, 90f);
        Fuente("Sonido_Pajaros_Pueblo", g, Mundo(t, Pueblo) + Vector3.up * 6f, fx + "sfx_pajaros_loop.wav", 0.4f, true, 60f);
        Fuente("Sonido_Viento", g, Vector3.zero, fx + "sfx_viento_loop.wav", 0.15f, false, 500f);
        Fuente("Musica", g, Vector3.zero, Raiz + "/Audio/Musica/mus_exploracion_rio.ogg", 0.35f, false, 500f);
    }

    static void CrearInicio(Terrain t)
    {
        Vector3 p = Mundo(t, new Vector2(0.32f, 0.08f)) + Vector3.up * 0.2f;
        GameObject ini = new GameObject("Inicio_Jugador");
        ini.transform.SetParent(raizGen, false);
        ini.transform.position = p;
        ini.transform.LookAt(new Vector3(Mundo(t, Pueblo).x, p.y, Mundo(t, Pueblo).z));
    }
}
#endif
