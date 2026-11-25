// Hasta la Última Trucha – Pone el agua del río, la niebla de cianuro y el sonido.
// Menú: Hasta la Última Trucha > Poner el agua del río
// Abajo: agua verde tóxica (se puede sanar). Arriba: agua turquesa limpia.
// Se puede repetir: borra el agua anterior y la vuelve a crear.
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PonerAgua
{
    const string Raiz = "Assets/HastaLaUltimaTrucha_Recursos";
    const string Mat = Raiz + "/Materiales";
    const float NivelAgua = 17f;     // el río fue cavado hasta 13 m y el valle está a 20 m
    const float CorteLimpio = 0.72f; // desde aquí hacia arriba del mapa el agua es limpia

    static float RioU(float v) { return 0.5f + 0.13f * Mathf.Sin(v * Mathf.PI * 2.2f + 0.3f); }

    [MenuItem("Hasta la Última Trucha/Poner el agua del río")]
    public static void Poner()
    {
        Terrain t = Object.FindAnyObjectByType<Terrain>();
        Material tox = AssetDatabase.LoadAssetAtPath<Material>(Mat + "/mat_agua_toxica.mat");
        Material lim = AssetDatabase.LoadAssetAtPath<Material>(Mat + "/mat_agua_limpia.mat");
        if (t == null || tox == null || lim == null)
        {
            EditorUtility.DisplayDialog("Poner el agua", "Falta el terreno o los materiales.\nPrimero usa: Hasta la Última Trucha > Configurar recursos", "OK");
            return;
        }

        GameObject viejo = GameObject.Find("Rio");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);

        Vector3 o = t.transform.position;
        Vector3 tam = t.terrainData.size;
        float y = o.y + NivelAgua;

        GameObject rio = new GameObject("Rio");
        Undo.RegisterCreatedObjectUndo(rio, "Poner el agua del río");

        // --- agua tóxica (abajo): una cinta que sigue el cauce ---
        GameObject aguaT = Cinta("Rio_Agua_Toxica", rio.transform, o, tam, y, 0f, CorteLimpio, tox);
        aguaT.AddComponent<MovimientoAgua>();
        RioQueSeSana sana = aguaT.AddComponent<RioQueSeSana>();
        sana.aguaToxica = tox;
        sana.aguaLimpia = lim;
        AudioClip sanado = AssetDatabase.LoadAssetAtPath<AudioClip>(Raiz + "/Audio/Efectos/sfx_rio_sanado.wav");
        if (sanado != null)
        {
            AudioSource s = aguaT.AddComponent<AudioSource>();
            s.clip = sanado; s.playOnAwake = false; s.spatialBlend = 0f;
            sana.sonidoSanado = s;
        }

        // --- agua limpia (arriba) ---
        GameObject aguaL = Cinta("Rio_Agua_Limpia", rio.transform, o, tam, y, CorteLimpio, 1f, lim);
        aguaL.AddComponent<MovimientoAgua>();

        // --- niebla de cianuro sobre el río tóxico ---
        Material niebla = AssetDatabase.LoadAssetAtPath<Material>(Mat + "/mat_particula_niebla.mat");
        if (niebla != null)
        {
            Transform grupo = new GameObject("Niebla_Cianuro").transform;
            grupo.SetParent(rio.transform, false);
            for (int i = 0; i < 9; i++)
            {
                float v = 0.05f + i * (CorteLimpio - 0.08f) / 8f;
                Vector3 p = new Vector3(o.x + RioU(v) * tam.x, y + 1.2f, o.z + v * tam.z);
                CrearNiebla(grupo, "Niebla_" + (i + 1), p, niebla);
            }
        }

        // --- sonido del río ---
        AudioClip agua = AssetDatabase.LoadAssetAtPath<AudioClip>(Raiz + "/Audio/Efectos/sfx_rio_corriendo_loop.wav");
        AudioClip burbujas = AssetDatabase.LoadAssetAtPath<AudioClip>(Raiz + "/Audio/Efectos/sfx_niebla_burbujeo_loop.wav");
        Transform sonidos = new GameObject("Sonidos_Rio").transform;
        sonidos.SetParent(rio.transform, false);
        for (int i = 0; i < 5; i++)
        {
            float v = 0.1f + i * 0.2f;
            Fuente(sonidos, "Sonido_Rio_" + (i + 1), new Vector3(o.x + RioU(v) * tam.x, y + 1f, o.z + v * tam.z), agua, 0.8f, 70f);
        }
        Fuente(sonidos, "Sonido_Niebla", new Vector3(o.x + RioU(0.4f) * tam.x, y + 1f, o.z + 0.4f * tam.z), burbujas, 0.5f, 35f);

        Selection.activeGameObject = aguaT;
        EditorSceneManager.MarkSceneDirty(t.gameObject.scene);
        EditorUtility.DisplayDialog("Poner el agua",
            "¡Río listo!\n\n• Abajo: agua verde tóxica con niebla\n• Arriba: agua turquesa limpia\n• Sonido del río a lo largo del cauce\n\nPrueba: Play > clic derecho en el componente RioQueSeSana > 'Probar: sanar el río'.", "Genial");
    }

    // Malla en forma de cinta que sigue la curva del río, del tramo v0 al v1.
    static GameObject Cinta(string nombre, Transform padre, Vector3 o, Vector3 tam, float y, float v0, float v1, Material m)
    {
        const int pasos = 120;
        const float medioAncho = 0.042f; // en fracción del mapa (≈17 m a cada lado)
        Vector3[] vert = new Vector3[(pasos + 1) * 2];
        Vector2[] uv = new Vector2[vert.Length];
        int[] tri = new int[pasos * 6];
        float largo = 0f;
        Vector3 anterior = Vector3.zero;
        for (int i = 0; i <= pasos; i++)
        {
            float v = Mathf.Lerp(v0, v1, i / (float)pasos);
            float uc = RioU(v);
            // dirección del río para abrir la cinta en perpendicular
            float dv = 0.001f;
            Vector2 dir = new Vector2((RioU(v + dv) - RioU(v - dv)) * tam.x, 2f * dv * tam.z).normalized;
            Vector2 normal = new Vector2(dir.y, -dir.x);
            Vector3 centro = new Vector3(o.x + uc * tam.x, y, o.z + v * tam.z);
            Vector3 lado = new Vector3(normal.x, 0f, normal.y) * medioAncho * tam.x;
            vert[i * 2] = centro - lado;
            vert[i * 2 + 1] = centro + lado;
            if (i > 0) largo += Vector3.Distance(centro, anterior);
            anterior = centro;
            uv[i * 2] = new Vector2(0f, largo / (medioAncho * tam.x * 2f));
            uv[i * 2 + 1] = new Vector2(1f, largo / (medioAncho * tam.x * 2f));
        }
        for (int i = 0; i < pasos; i++)
        {
            int a = i * 2;
            tri[i * 6 + 0] = a; tri[i * 6 + 1] = a + 2; tri[i * 6 + 2] = a + 1;
            tri[i * 6 + 3] = a + 1; tri[i * 6 + 4] = a + 2; tri[i * 6 + 5] = a + 3;
        }
        Mesh malla = new Mesh();
        malla.name = nombre;
        malla.vertices = vert; malla.uv = uv; malla.triangles = tri;
        malla.RecalculateNormals(); malla.RecalculateTangents(); malla.RecalculateBounds();
        // si la cara quedó hacia abajo, se invierte
        if (malla.normals[0].y < 0f)
        {
            for (int i = 0; i < tri.Length; i += 3) { int tmp = tri[i + 1]; tri[i + 1] = tri[i + 2]; tri[i + 2] = tmp; }
            malla.triangles = tri; malla.RecalculateNormals(); malla.RecalculateTangents();
        }
        string ruta = Mat + "/malla_" + nombre + ".asset";
        AssetDatabase.DeleteAsset(ruta);
        AssetDatabase.CreateAsset(malla, ruta);

        GameObject g = new GameObject(nombre);
        g.transform.SetParent(padre, true);
        g.AddComponent<MeshFilter>().sharedMesh = malla;
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    static void CrearNiebla(Transform padre, string nombre, Vector3 pos, Material m)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, true);
        go.transform.position = pos;
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = 7f;
        main.startSpeed = 0.25f;
        main.startSize = new ParticleSystem.MinMaxCurve(5f, 9f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startColor = new Color(0.49f, 1f, 0.31f, 0.45f);
        main.maxParticles = 120;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 10f;
        ParticleSystem.ShapeModule sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(12f, 1f, 26f);
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient gr = new Gradient();
        gr.SetKeys(new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(gr);
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = m;
    }

    static void Fuente(Transform padre, string nombre, Vector3 pos, AudioClip clip, float vol, float maxDist)
    {
        if (clip == null) return;
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(padre, true);
        g.transform.position = pos;
        AudioSource s = g.AddComponent<AudioSource>();
        s.clip = clip; s.loop = true; s.playOnAwake = true; s.volume = vol;
        s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 4f; s.maxDistance = maxDist;
    }
}
#endif
