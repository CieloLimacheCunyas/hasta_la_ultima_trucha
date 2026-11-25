// Hasta la Última Trucha – Le da movimiento a todos los personajes de una vez.
// Menú: Hasta la Última Trucha > Dar vida a los personajes
// Usar DESPUÉS de "Colocar personajes". Se puede usar varias veces.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DarVidaPersonajes
{
    const string Raiz = "Assets/HastaLaUltimaTrucha_Recursos";
    const string Efectos = Raiz + "/Audio/Efectos/";

    [MenuItem("Hasta la Última Trucha/Dar vida a los personajes")]
    public static void DarVida()
    {
        Transform zonas = BuscarEnEscena("Zonas_del_Valle");
        if (zonas == null)
        {
            EditorUtility.DisplayDialog("Dar vida", "Primero usa 'Construir el valle' y 'Colocar personajes'.", "Ok");
            return;
        }
        Transform inicio = Buscar(zonas, "Inicio_Jugador");
        var resumen = new List<string>();

        // ---------- Valeria ----------
        GameObject valeria = null;
        foreach (Transform t in TodosEnEscena())
            if (t.name.StartsWith("chr_valeria")) { valeria = t.gameObject; break; }
        if (valeria == null)
        {
            GameObject pref = AssetDatabase.LoadAssetAtPath<GameObject>(Raiz + "/Personajes/chr_valeria.glb");
            if (pref == null) { EditorUtility.DisplayDialog("Dar vida", "No encuentro Personajes/chr_valeria.glb", "Ok"); return; }
            valeria = (GameObject)PrefabUtility.InstantiatePrefab(pref);
            Undo.RegisterCreatedObjectUndo(valeria, "Valeria");
        }
        Undo.RecordObject(valeria.transform, "Valeria");
        valeria.name = "chr_valeria";
        valeria.tag = "Player";
        if (inicio != null) valeria.transform.SetPositionAndRotation(inicio.position + Vector3.up * 0.1f, inicio.rotation);

        CharacterController cc = Asegurar<CharacterController>(valeria);
        cc.height = 1.6f; cc.center = new Vector3(0f, 0.82f, 0f); cc.radius = 0.28f;
        cc.stepOffset = 0.35f; cc.slopeLimit = 50f; cc.skinWidth = 0.04f;

        AnimacionSimple anim = Asegurar<AnimacionSimple>(valeria);
        anim.siempreCaminando = false;

        JugadorValeria jv = Asegurar<JugadorValeria>(valeria);
        jv.puntoReaparicion = inicio;
        jv.velocidadCaminar = 4.5f; jv.velocidadCorrer = 8f;
        jv.pasosTierra = Sonidos("paso_tierra_01", "paso_tierra_02", "paso_tierra_03");
        jv.pasosAgua = Sonidos("paso_agua_01", "paso_agua_02");
        jv.sonidoAtrapada = Sonido("dano");
        jv.sonidoRecoger = Sonido("recoger_muestra");
        jv.sonidoHablar = Sonido("ui_clic");
        resumen.Add("Valeria: WASD, Shift, Espacio, E");

        // ---------- Cámara ----------
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject cg = new GameObject("Main Camera");
            Undo.RegisterCreatedObjectUndo(cg, "Cámara");
            cam = cg.AddComponent<Camera>(); cg.AddComponent<AudioListener>(); cg.tag = "MainCamera";
        }
        CamaraSeguir cs = Asegurar<CamaraSeguir>(cam.gameObject);
        cs.objetivo = valeria.transform;
        Undo.RecordObject(cam.transform, "Cámara");
        cam.transform.position = valeria.transform.position - valeria.transform.forward * 5.5f + Vector3.up * 3f;
        cam.transform.LookAt(valeria.transform.position + Vector3.up * 1.4f);
        resumen.Add("Cámara que sigue a Valeria");

        // ---------- Personajes del valle ----------
        int guardias = 0, aldeanos = 0;
        Transform prov = Buscar(zonas, "Personajes_Provisionales");
        if (prov != null)
        {
            foreach (Transform p in prov)
            {
                string n = p.name;
                Limpiar(p.gameObject);
                if (n.Contains("Encapuchado") || n.Contains("Tuerto"))
                {
                    GuardiaVigia g = Undo.AddComponent<GuardiaVigia>(p.gameObject);
                    Guardia(g, n.Contains("Tuerto") ? "El Tuerto" : "Un encapuchado vigía");
                    if (n.Contains("Tuerto")) { g.distanciaVision = 18f; g.velocidadPersecucion = 5.8f; g.radioPatrulla = 8f; }
                    guardias++;
                }
                else
                {
                    PaseoAldeano a = Undo.AddComponent<PaseoAldeano>(p.gameObject);
                    bool quieto = n.Contains("Fiscal") || n.Contains("Lucho");
                    a.radio = quieto ? 0f : (DentroDeCasa(zonas, p.position) ? 1.3f : 5f);
                    aldeanos++;
                }
            }
        }

        Transform extra = Buscar(zonas, "Personajes_Extra");
        if (extra != null)
        {
            Transform yasun = Buscar(extra, "Yasun_Encapuchado_Saboteador");
            if (yasun != null)
            {
                Limpiar(yasun.gameObject);
                GuardiaVigia g = Undo.AddComponent<GuardiaVigia>(yasun.gameObject);
                Guardia(g, "Yasún");
                g.radioPatrulla = 14f;
                guardias++;
            }

            Transform ocin = Buscar(extra, "Ocin_Encapuchado_Ladron");
            if (ocin != null)
            {
                Limpiar(ocin.gameObject);
                HuirDelJugador h = Undo.AddComponent<HuirDelJugador>(ocin.gameObject);
                h.sonidoAtrapado = Sonido("respuesta_correcta");
                resumen.Add("Ocín huye (¡córrele con Shift!)");
            }

            Transform juv = Buscar(extra, "Lic_Rodrigo_Juvall");
            if (juv != null)
            {
                Limpiar(juv.gameObject);
                PaseoAldeano a = Undo.AddComponent<PaseoAldeano>(juv.gameObject);
                a.radio = 0f;
                aldeanos++;
            }

            Transform kamil = Buscar(extra, "Kamil_Perro");
            if (kamil != null)
            {
                Limpiar(kamil.gameObject);
                Undo.AddComponent<SeguirJugador>(kamil.gameObject);
                resumen.Add("Kamil sigue a Valeria");
            }

            Transform dron = Buscar(extra, "Chalwa_Dron");
            if (dron != null)
            {
                Limpiar(dron.gameObject);
                DronChalwa d = Undo.AddComponent<DronChalwa>(dron.gameObject);
                d.sonidoMotor = Sonido("dron_motor_loop");
                if (prov != null)
                    foreach (Transform p in prov) if (p.name.Contains("Remy")) d.dueno = p;
                resumen.Add("Chalwa flota junto a Remy ([C] para manejarlo)");
            }

            Transform truchas = Buscar(extra, "Truchas_Rio_Limpio");
            if (truchas != null)
            {
                int k = 0;
                foreach (Transform tr in truchas) { Limpiar(tr.gameObject); Undo.AddComponent<NadarTrucha>(tr.gameObject); k++; }
                resumen.Add(k + " truchas nadando");
            }
        }
        resumen.Insert(2, guardias + " guardias que patrullan y persiguen");
        resumen.Insert(3, aldeanos + " aldeanos que pasean y te saludan");

        EditorSceneManager.MarkSceneDirty(valeria.scene);
        Selection.activeGameObject = valeria;
        EditorUtility.DisplayDialog("Dar vida a los personajes",
            "¡Listo!\n\n• " + string.Join("\n• ", resumen) + "\n\nGuarda con Ctrl + S y dale ▶ Play.", "¡A jugar!");
    }

    // ---------- ayudantes ----------

    static void Guardia(GuardiaVigia g, string nombre)
    {
        g.nombreParaMensaje = nombre;
        g.sonidoSospecha = Sonido("guardia_sospecha");
        g.sonidoTeVio = Sonido("guardia_te_vio");
        g.linterna = true;
    }

    /// Quita los scripts de movimiento de una vez anterior.
    static void Limpiar(GameObject g)
    {
        foreach (MonoBehaviour m in g.GetComponents<MonoBehaviour>())
            if (m is Caminante || m is DronChalwa || m is NadarTrucha)
                Undo.DestroyObjectImmediate(m);
    }

    static T Asegurar<T>(GameObject g) where T : Component
    {
        T c = g.GetComponent<T>();
        if (c == null) c = Undo.AddComponent<T>(g);
        else Undo.RecordObject(c, "Configurar");
        return c;
    }

    static AudioClip Sonido(string n)
    {
        AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(Efectos + "sfx_" + n + ".wav");
        if (c == null) Debug.LogWarning("No encuentro el sonido sfx_" + n + ".wav en " + Efectos);
        return c;
    }

    static AudioClip[] Sonidos(params string[] nombres)
    {
        var l = new List<AudioClip>();
        foreach (string n in nombres) { AudioClip c = Sonido(n); if (c != null) l.Add(c); }
        return l.ToArray();
    }

    static bool DentroDeCasa(Transform zonas, Vector3 p)
    {
        foreach (Transform h in zonas.GetComponentsInChildren<Transform>(true))
        {
            string n = h.name;
            if (!(n.StartsWith("Casa_") || n == "Radio_Pariahuanca" || n == "Local_Comunal" || n == "Oficina_Campamento")) continue;
            Vector3 d = h.position - p; d.y = 0f;
            if (d.magnitude < 7f) return true;
        }
        return false;
    }

    static IEnumerable<Transform> TodosEnEscena()
    {
        foreach (GameObject r in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                yield return t;
    }

    static Transform BuscarEnEscena(string nombre)
    {
        foreach (Transform t in TodosEnEscena()) if (t.name == nombre) return t;
        return null;
    }

    static Transform Buscar(Transform raiz, string nombre)
    {
        foreach (Transform h in raiz.GetComponentsInChildren<Transform>(true))
            if (h.name == nombre) return h;
        return null;
    }
}
