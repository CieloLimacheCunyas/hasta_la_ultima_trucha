// Hasta la Última Trucha – Pone los personajes de Eliana en el valle.
// Menú: Hasta la Última Trucha > Colocar personajes
// - Cambia cada cápsula provisional por su modelo (conserva su posición y su diálogo).
// - Los que no tienen modelo usan chr_aldeano pintado de otro color.
// - Quita los nombres flotantes.
// - Agrega a Ocín, Yasún, el Lic. Rodrigo Juvall, Kamil, Chalwa y truchas en el río.
// Se puede usar varias veces: cada vez rehace lo mismo.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ColocarPersonajes
{
    const string Raiz = "Assets/HastaLaUltimaTrucha_Recursos";
    const string CarpetaModelos = Raiz + "/Personajes";
    const string CarpetaMat = Raiz + "/Materiales/Personajes";
    const float NivelAgua = 17f;

    static readonly Vector2 Pueblo = new Vector2(0.24f, 0.16f);
    static readonly Vector2 Campamento = new Vector2(0.74f, 0.70f);
    static float RioU(float v) { return 0.5f + 0.13f * Mathf.Sin(v * Mathf.PI * 2.2f + 0.3f); }

    // Personajes sin modelo propio: aldeano con color de ropa distinto
    static readonly Dictionary<string, Color> ColorRopa = new Dictionary<string, Color>
    {
        { "Maruja",  new Color(0.30f, 0.60f, 0.35f) },
        { "Hilario", new Color(0.30f, 0.45f, 0.75f) },
        { "Lucho",   new Color(0.90f, 0.30f, 0.20f) },
        { "Fiscal",  new Color(0.12f, 0.20f, 0.40f) },
        { "Remy",    new Color(0.95f, 0.95f, 0.95f) }, // mandil blanco de ingeniero
        { "Juanita", new Color(0.98f, 0.75f, 0.20f) },
    };

    [MenuItem("Hasta la Última Trucha/Colocar personajes")]
    public static void Colocar()
    {
        Terrain t = Object.FindAnyObjectByType<Terrain>();
        GameObject zonas = GameObject.Find("Zonas_del_Valle");
        if (t == null || zonas == null)
        {
            EditorUtility.DisplayDialog("Colocar personajes",
                "Primero usa 'Construir el valle (casas con interior y niveles)'.", "Ok");
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaModelos + "/chr_aldeano.glb") == null)
        {
            EditorUtility.DisplayDialog("Colocar personajes",
                "No encuentro los modelos en\n" + CarpetaModelos +
                "\n\nRevisa que los 13 archivos .glb estén ahí y que glTFast esté instalado.", "Ok");
            return;
        }
        CrearCarpeta(Raiz + "/Materiales", "Personajes");

        Transform inicio = Buscar(zonas.transform, "Inicio_Jugador");
        Transform provisionales = Buscar(zonas.transform, "Personajes_Provisionales");
        int cambiados = 0;
        Transform remy = null;

        // 1) Cambiar cada cápsula por su modelo
        if (provisionales != null)
        {
            foreach (Transform p in new List<Transform>(Hijos(provisionales)))
            {
                string n = p.name;
                string modelo = "chr_aldeano";
                Color? ropa = null;
                float escala = 1f;

                if (n.Contains("Teodoro")) modelo = "chr_teodoro";
                else if (n.Contains("Rosa")) modelo = "chr_rosa";
                else if (n.Contains("Marco")) modelo = "chr_marco";
                else if (n.Contains("Tuerto")) modelo = "chr_el_tuerto";
                else if (n.Contains("Encapuchado")) modelo = "chr_encapuchado_vigia";
                else
                    foreach (var kv in ColorRopa)
                        if (n.Contains(kv.Key)) { ropa = kv.Value; if (kv.Key == "Juanita") escala = 0.8f; }

                if (n.Contains("Remy")) remy = p;

                // borrar cápsula, cabeza y nombre flotante (o el modelo de una vez anterior)
                foreach (Transform h in new List<Transform>(Hijos(p)))
                    Undo.DestroyObjectImmediate(h.gameObject);

                GameObject m = Poner(modelo, p, Vector3.zero, Quaternion.identity, escala);
                if (m == null) continue;
                if (ropa.HasValue) Pintar(m, ropa.Value, n);

                // que mire hacia la puerta si está dentro de una casa; si no, hacia el inicio
                Transform casa = CasaCercana(zonas.transform, p.position);
                Vector3 dir = casa != null ? casa.forward
                            : (inicio != null ? inicio.position - p.position : Vector3.forward);
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f) { Undo.RecordObject(p, "Girar"); p.rotation = Quaternion.LookRotation(dir); }

                Collider(p.gameObject, escala);
                cambiados++;
            }
        }

        // 2) Personajes y animales extra
        Transform interaccion = Buscar(zonas.transform, "Interaccion") ?? zonas.transform;
        Transform viejo = Buscar(zonas.transform, "Personajes_Extra");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo.gameObject);
        Transform extra = new GameObject("Personajes_Extra").transform;
        Undo.RegisterCreatedObjectUndo(extra.gameObject, "Personajes extra");
        extra.SetParent(interaccion, false);

        Vector3 pueblo = Mundo(t, Pueblo);
        Vector3 camp = Mundo(t, Campamento);

        GameObject ocin = Poner("chr_encapuchado_ladron", extra, Suelo(t, pueblo + new Vector3(7f, 0f, -6f)), Quaternion.Euler(0, -40f, 0), 1f);
        if (ocin) { ocin.name = "Ocin_Encapuchado_Ladron"; Collider(ocin, 1f); }

        GameObject yasun = Poner("chr_encapuchado_saboteador", extra, Suelo(t, camp + new Vector3(-9f, 0f, -8f)), Quaternion.Euler(0, 140f, 0), 1f);
        if (yasun) { yasun.name = "Yasun_Encapuchado_Saboteador"; Collider(yasun, 1f); }

        Transform local = Buscar(zonas.transform, "Local_Comunal");
        if (local != null)
        {
            Vector3 pos = local.TransformPoint(new Vector3(3f, 0.1f, -3.2f));
            Vector3 mira = local.TransformPoint(new Vector3(-1.4f, 0.1f, -4.9f)) - pos; mira.y = 0f;
            GameObject juv = Poner("chr_lic_rodrigo_juvall", extra, pos, Quaternion.LookRotation(mira), 1f);
            if (juv)
            {
                juv.name = "Lic_Rodrigo_Juvall";
                Collider(juv, 1f);
                Interactuable it = juv.AddComponent<Interactuable>();
                it.tipo = Interactuable.Tipo.Dialogo; it.id = "dialogo_Lic_Rodrigo_Juvall";
                it.personaje = it.titulo = "Lic. Rodrigo Juvall";
                it.texto = "Yo firmé todos los permisos en regla. No hay nada que probar aquí, doctora.";
            }
        }

        if (inicio != null)
        {
            Vector3 pos = Suelo(t, inicio.position + inicio.right * 1.3f + inicio.forward * 0.4f);
            GameObject kamil = Poner("mdl_kamil_perro", extra, pos, inicio.rotation, 1f);
            if (kamil) kamil.name = "Kamil_Perro";
        }

        if (remy != null)
        {
            Vector3 pos = remy.position + remy.right * 1.6f + Vector3.up * 1.7f;
            GameObject dron = Poner("mdl_chalwa_dron", extra, pos, remy.rotation, 1f);
            if (dron) dron.name = "Chalwa_Dron";
        }

        // truchas nadando en la parte limpia del río
        Transform rio = new GameObject("Truchas_Rio_Limpio").transform;
        rio.SetParent(extra, false);
        Random.State estado = Random.state;
        Random.InitState(26);
        Vector3 tam = t.terrainData.size;
        for (int i = 0; i < 9; i++)
        {
            float v = Mathf.Lerp(0.76f, 0.96f, i / 8f) + Random.Range(-0.01f, 0.01f);
            float u = RioU(v) + Random.Range(-0.018f, 0.018f);
            Vector3 pos = t.transform.position + new Vector3(u * tam.x, NivelAgua - 0.6f, v * tam.z);
            Vector3 corriente = new Vector3(RioU(v + 0.01f) - RioU(v), 0f, 0.01f); // río abajo/arriba
            Quaternion rot = Quaternion.LookRotation(Random.value < 0.5f ? corriente : -corriente);
            GameObject tr = Poner("mdl_trucha", rio, pos, rot, Random.Range(0.85f, 1.25f));
            if (tr)
            {
                tr.name = "Trucha_" + (i + 1).ToString("00");
                tr.GetComponent<AnimacionSimple>().velocidadCola = Random.Range(7f, 11f);
            }
        }
        Random.state = estado;

        EditorSceneManager.MarkSceneDirty(zonas.scene);
        EditorUtility.DisplayDialog("Colocar personajes",
            $"¡Listo!\n\n• {cambiados} cápsulas cambiadas por personajes\n" +
            "• Ocín, Yasún y el Lic. Rodrigo Juvall\n• Kamil y Chalwa\n• 9 truchas en el río limpio\n\n" +
            "Todos tienen Animacion Simple. Guarda la escena con Ctrl + S.", "¡Genial!");
    }

    // ---------- ayudantes ----------

    static GameObject Poner(string modelo, Transform padre, Vector3 pos, Quaternion rot, float escala)
    {
        GameObject pref = AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaModelos + "/" + modelo + ".glb");
        if (pref == null) { Debug.LogWarning("No encuentro el modelo " + modelo + ".glb en " + CarpetaModelos); return null; }
        GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(pref, padre);
        Undo.RegisterCreatedObjectUndo(g, "Poner " + modelo);
        if (padre != null && padre.GetComponent<Interactuable>() != null)
        {
            g.transform.localPosition = Vector3.zero;
            g.transform.localRotation = Quaternion.identity;
            g.name = "Modelo_" + modelo;
        }
        else
        {
            g.transform.SetPositionAndRotation(pos, rot);
        }
        g.transform.localScale = Vector3.one * escala;
        g.AddComponent<AnimacionSimple>();
        return g;
    }

    static void Pintar(GameObject modelo, Color ropa, string nombre)
    {
        string limpio = nombre.Replace("Personaje_", "").Replace("\"", "");
        string ruta = CarpetaMat + "/mat_ropa_" + limpio + ".mat";
        Material mat = null;
        foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>(true))
        {
            string n = r.gameObject.name;
            bool esRopa = n.Contains("pieza_00") || n.Contains("pieza_07") || n.Contains("pieza_09");
            if (!esRopa || r.sharedMaterial == null) continue;
            if (mat == null)
            {
                mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
                if (mat == null) { mat = new Material(r.sharedMaterial); AssetDatabase.CreateAsset(mat, ruta); }
                foreach (string prop in new[] { "baseColorFactor", "_BaseColor", "_Color" })
                    if (mat.HasProperty(prop)) mat.SetColor(prop, ropa);
                EditorUtility.SetDirty(mat);
            }
            r.sharedMaterial = mat;
        }
    }

    static void Collider(GameObject g, float escala)
    {
        CapsuleCollider c = g.GetComponent<CapsuleCollider>();
        if (c == null) c = Undo.AddComponent<CapsuleCollider>(g);
        c.center = new Vector3(0f, 0.85f * escala, 0f);
        c.height = 1.7f * escala;
        c.radius = 0.35f * escala;
    }

    static Transform CasaCercana(Transform zonas, Vector3 p)
    {
        Transform mejor = null; float dMin = 9f;
        foreach (Transform h in zonas.GetComponentsInChildren<Transform>(true))
        {
            string n = h.name;
            bool esEdificio = n.StartsWith("Casa_") || n == "Radio_Pariahuanca" || n == "Local_Comunal" || n == "Oficina_Campamento";
            if (!esEdificio) continue;
            Vector3 d = h.position - p; d.y = 0f;
            if (d.magnitude < dMin) { dMin = d.magnitude; mejor = h; }
        }
        return mejor;
    }

    static Transform Buscar(Transform raiz, string nombre)
    {
        foreach (Transform h in raiz.GetComponentsInChildren<Transform>(true))
            if (h.name == nombre) return h;
        return null;
    }

    static IEnumerable<Transform> Hijos(Transform p) { foreach (Transform h in p) yield return h; }

    static Vector3 Mundo(Terrain t, Vector2 uv)
    {
        Vector3 tam = t.terrainData.size;
        return Suelo(t, t.transform.position + new Vector3(uv.x * tam.x, 0f, uv.y * tam.z));
    }

    static Vector3 Suelo(Terrain t, Vector3 p) { p.y = t.SampleHeight(p) + t.transform.position.y; return p; }

    static void CrearCarpeta(string padre, string nombre)
    {
        if (!AssetDatabase.IsValidFolder(padre + "/" + nombre)) AssetDatabase.CreateFolder(padre, nombre);
    }
}
