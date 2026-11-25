// Hasta la Última Trucha – Deja el juego completo listo para jugar.
// Menú: Hasta la Última Trucha > Preparar el juego completo
// Hace todo en orden (se puede usar varias veces):
//  1. Si hacen falta, coloca a los personajes y les da vida.
//  2. Mueve el inicio de cada nivel a un lugar plano (Nivel 1: junto a la camioneta).
//  3. Cambia las truchas muertas de los estanques por modelos de trucha.
//  4. Crea las muestras, estaciones del traje y la sanación del río (barrera, canal, filtro, totora).
//  5. Pone los puntos del escáner y de las fotos.
//  6. Crea el objeto "Juego" con el sistema de niveles, la interfaz, el menú y la flecha guía.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class PrepararJuego
{
    const string Raiz = "Assets/HastaLaUltimaTrucha_Recursos";
    const string Mat = Raiz + "/Materiales";
    const float NivelAgua = 17f;
    static float RioU(float v) { return 0.5f + 0.13f * Mathf.Sin(v * Mathf.PI * 2.2f + 0.3f); }

    static Terrain t;
    static Transform zonas, grupo;
    static readonly List<string> hecho = new List<string>();

    [MenuItem("Hasta la Última Trucha/Preparar el juego completo", false, 0)]
    public static void Preparar()
    {
        hecho.Clear();
        t = Object.FindAnyObjectByType<Terrain>();
        GameObject z = GameObject.Find("Zonas_del_Valle");
        if (t == null || z == null)
        {
            EditorUtility.DisplayDialog("Preparar el juego", "Falta el valle. Usa primero 'Construir el valle (casas con interior y niveles)'.", "Ok");
            return;
        }
        zonas = z.transform;

        try
        {
            EditorUtility.DisplayProgressBar("Preparar el juego", "Revisando personajes...", 0.1f);
            Personajes();
            EditorUtility.DisplayProgressBar("Preparar el juego", "Buscando lugares planos para empezar...", 0.25f);
            Inicios();
            EditorUtility.DisplayProgressBar("Preparar el juego", "Truchas de los estanques...", 0.35f);
            TruchasMuertas();
            EditorUtility.DisplayProgressBar("Preparar el juego", "Creando los puntos de cada nivel...", 0.55f);
            PuntosDeNiveles();
            EditorUtility.DisplayProgressBar("Preparar el juego", "Creando el sistema de juego y la interfaz...", 0.8f);
            ObjetoJuego();
        }
        finally { EditorUtility.ClearProgressBar(); }

        EditorSceneManager.MarkSceneDirty(zonas.gameObject.scene);
        EditorUtility.DisplayDialog("Preparar el juego",
            "¡Juego listo!\n\n• " + string.Join("\n• ", hecho) +
            "\n\nGuarda con Ctrl + S y dale ▶ Play.\nEmpieza en el MENÚ PRINCIPAL.", "¡A jugar!");
    }

    // ---------------------------------------------------------------
    // 1. Personajes
    // ---------------------------------------------------------------
    static void Personajes()
    {
        bool hayCapsulas = false;
        foreach (Transform h in zonas.GetComponentsInChildren<Transform>(true))
            if (h.name == "Cuerpo_Provisional") { hayCapsulas = true; break; }
        if (hayCapsulas)
        {
            ColocarPersonajes.Colocar();
            hecho.Add("Personajes de Eliana colocados");
        }
        JugadorValeria jv = Object.FindAnyObjectByType<JugadorValeria>();
        bool sinVida = jv == null || Object.FindAnyObjectByType<GuardiaVigia>() == null;
        if (hayCapsulas || sinVida)
        {
            DarVidaPersonajes.DarVida();
            hecho.Add("Movimiento de los personajes");
        }
    }

    // ---------------------------------------------------------------
    // 2. Inicios planos
    // ---------------------------------------------------------------
    static void Inicios()
    {
        Transform camioneta = Buscar("Camioneta_OEFA");
        Transform inicioJugador = Buscar("Inicio_Jugador");
        int movidos = 0;
        foreach (MarcadorNivel m in zonas.GetComponentsInChildren<MarcadorNivel>(true))
        {
            if (m.inicio == null) continue;
            Vector3 centro = m.numero == 1 && camioneta != null ? camioneta.position + camioneta.right * 6f : m.inicio.position;
            // si el inicio está dentro de una casa, no se mueve
            if (m.numero != 1 && DentroDeEdificio(m.inicio.position)) continue;
            Vector3 plano = LugarPlano(centro, m.numero == 1 ? 30f : 22f);
            Undo.RecordObject(m.inicio, "Inicio plano");
            m.inicio.position = plano;
            Vector3 hacia = (m.meta != null ? m.meta.position : plano + Vector3.forward) - plano; hacia.y = 0f;
            if (hacia.sqrMagnitude > 0.1f) m.inicio.rotation = Quaternion.LookRotation(hacia);
            if (m.numero == 1 && inicioJugador != null)
            {
                Undo.RecordObject(inicioJugador, "Inicio");
                inicioJugador.SetPositionAndRotation(m.inicio.position, m.inicio.rotation);
            }
            movidos++;
        }
        hecho.Add("Inicio del nivel 1 junto a la camioneta, en un lugar plano (" + movidos + " inicios revisados)");
    }

    static bool DentroDeEdificio(Vector3 p)
    {
        foreach (Transform h in zonas.GetComponentsInChildren<Transform>(true))
        {
            string n = h.name;
            if (!(n.StartsWith("Casa_") || n == "Radio_Pariahuanca" || n == "Local_Comunal" || n == "Oficina_Campamento")) continue;
            Vector3 d = h.position - p; d.y = 0f;
            if (d.magnitude < 6f) return true;
        }
        return false;
    }

    /// El punto más plano y despejado cerca de 'centro' (sin casas, árboles ni agua).
    static Vector3 LugarPlano(Vector3 centro, float radio)
    {
        TerrainData td = t.terrainData;
        Vector3 o = t.transform.position, tam = td.size;
        Vector3 mejor = Suelo(centro);
        float mejorPuntaje = Mathf.Infinity;
        for (float x = -radio; x <= radio; x += 2f)
            for (float z = -radio; z <= radio; z += 2f)
            {
                Vector3 p = centro + new Vector3(x, 0f, z);
                float u = (p.x - o.x) / tam.x, v = (p.z - o.z) / tam.z;
                if (u < 0.02f || u > 0.98f || v < 0.02f || v > 0.98f) continue;
                float incl = td.GetSteepness(u, v);
                p = Suelo(p);
                if (p.y < o.y + NivelAgua + 0.8f) continue;                      // no en el río
                if (Physics.CheckSphere(p + Vector3.up * 1.2f, 1f, ~0, QueryTriggerInteraction.Ignore)) continue; // nada encima
                float puntaje = incl * 3f + new Vector2(x, z).magnitude * 0.25f;
                if (puntaje < mejorPuntaje) { mejorPuntaje = puntaje; mejor = p; }
            }
        return mejor + Vector3.up * 0.05f;
    }

    // ---------------------------------------------------------------
    // 3. Truchas muertas
    // ---------------------------------------------------------------
    static void TruchasMuertas()
    {
        GameObject pref = AssetDatabase.LoadAssetAtPath<GameObject>(Raiz + "/Personajes/mdl_trucha.glb");
        if (pref == null) return;
        Material gris = null;
        int n = 0;
        foreach (Transform h in new List<Transform>(zonas.GetComponentsInChildren<Transform>(true)))
        {
            if (h == null || h.name != "Trucha_Muerta") continue;
            bool yaEsModelo = h.GetComponentInChildren<MeshFilter>() != null && h.GetComponent<MeshFilter>() == null;
            if (yaEsModelo) { n++; continue; }
            Vector3 pos = h.position;
            Transform padre = h.parent;
            float giro = h.eulerAngles.y;
            Undo.DestroyObjectImmediate(h.gameObject);

            GameObject f = (GameObject)PrefabUtility.InstantiatePrefab(pref, padre);
            Undo.RegisterCreatedObjectUndo(f, "Trucha muerta");
            f.name = "Trucha_Muerta";
            f.transform.position = new Vector3(pos.x, pos.y + 0.05f, pos.z);
            f.transform.rotation = Quaternion.Euler(0f, giro + Random.Range(0f, 360f), 165f); // panza arriba
            f.transform.localScale = Vector3.one * Random.Range(0.9f, 1.2f);
            foreach (Renderer r in f.GetComponentsInChildren<Renderer>())
            {
                if (r.sharedMaterial == null) continue;
                if (gris == null)
                {
                    string ruta = Mat + "/mat_trucha_muerta.mat";
                    gris = AssetDatabase.LoadAssetAtPath<Material>(ruta);
                    if (gris == null) { gris = new Material(r.sharedMaterial); AssetDatabase.CreateAsset(gris, ruta); }
                    foreach (string p in new[] { "baseColorFactor", "_BaseColor", "_Color" })
                        if (gris.HasProperty(p)) gris.SetColor(p, new Color(0.62f, 0.66f, 0.64f));
                    EditorUtility.SetDirty(gris);
                }
                Material[] ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) ms[i] = gris;
                r.sharedMaterials = ms;
            }
            n++;
        }
        if (n > 0) hecho.Add(n + " truchas muertas en los estanques");
    }

    // ---------------------------------------------------------------
    // 4 y 5. Puntos de cada nivel
    // ---------------------------------------------------------------
    static void PuntosDeNiveles()
    {
        // borrar lo de una vez anterior
        Transform viejo = Buscar("Puntos_Juego");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo.gameObject);
        foreach (PuntoHerramienta p in zonas.GetComponentsInChildren<PuntoHerramienta>(true))
            Undo.DestroyObjectImmediate(p);
        grupo = new GameObject("Puntos_Juego").transform;
        Undo.RegisterCreatedObjectUndo(grupo.gameObject, "Puntos");
        grupo.SetParent(zonas, false);

        Material brillo = MatColor("mat_marcador_brillo", new Color(1f, 0.85f, 0.3f), true);
        Material azul = MatColor("mat_estacion_traje", new Color(0.25f, 0.7f, 1f), true);
        Material vial = MatColor("mat_vial_muestra", new Color(0.4f, 1f, 0.9f), true);
        Material piedra = MatColor("mat_barrera_piedra", new Color(0.55f, 0.55f, 0.52f), false);
        Material madera = MatColor("mat_canal_madera", new Color(0.55f, 0.38f, 0.22f), false);
        Material carbon = MatColor("mat_filtro_carbon", new Color(0.12f, 0.12f, 0.13f), false);
        Material totora = MatColor("mat_totora", new Color(0.35f, 0.6f, 0.25f), false);
        Material totoraFlor = MatColor("mat_totora_flor", new Color(0.45f, 0.3f, 0.15f), false);

        // --- Nivel 2: escáner en los 3 estanques ---
        int e = 0;
        for (int i = 1; i <= 3; i++)
        {
            Transform est = Buscar("Estanque_" + i);
            if (est == null) continue;
            Transform agua = est.Find("Agua_Estanque");
            Transform donde = agua != null ? agua : est;
            PuntoHerramienta p = Undo.AddComponent<PuntoHerramienta>(donde.gameObject);
            p.tipo = PuntoHerramienta.Tipo.Escanear; p.id = "Estanque_" + i; p.nivel = 2; p.numero = i - 1;
            p.accion = "escanear el estanque " + i; p.radio = 8.5f; p.duracion = 1.5f;
            // luz dorada flotando sobre el estanque para que se vea dónde escanear
            GameObject marca = new GameObject("Marcador_Escaner_" + i);
            marca.transform.SetParent(grupo, false);
            marca.transform.position = donde.position + Vector3.up * 0.6f;
            GameObject m = Marcador(marca.transform, brillo, new Color(1f, 0.85f, 0.3f), false);
            Cartel(m.transform, "F");
            p.marcador = m;
            e++;
        }

        // --- Nivel 4: muestras de agua y estaciones del traje ---
        float[] vs = { 0.42f, 0.465f, 0.505f };
        for (int i = 0; i < 3; i++)
        {
            Vector3 pos = Orilla(vs[i], -0.047f);
            GameObject g = new GameObject("Muestra_" + (i + 1));
            g.transform.SetParent(grupo, false); g.transform.position = pos;
            GameObject m = Marcador(g.transform, vial, new Color(0.4f, 1f, 0.9f), true);
            PuntoHerramienta p = g.AddComponent<PuntoHerramienta>();
            p.tipo = PuntoHerramienta.Tipo.Muestra; p.id = "muestra_" + (i + 1); p.nivel = 4;
            p.accion = "tomar una muestra de agua"; p.radio = 3.2f; p.duracion = 1.5f; p.marcador = m;
        }
        float[] es = { 0.40f, 0.455f, 0.50f };
        for (int i = 0; i < es.Length; i++)
        {
            Vector3 pos = Orilla(es[i], -0.075f);
            GameObject g = new GameObject("Estacion_Traje_" + (i + 1));
            g.transform.SetParent(grupo, false); g.transform.position = pos;
            Pieza(PrimitiveType.Cylinder, "Poste", g.transform, new Vector3(0, 1f, 0), new Vector3(0.25f, 1f, 0.25f), azul);
            Pieza(PrimitiveType.Cylinder, "Base", g.transform, new Vector3(0, 0.05f, 0), new Vector3(3.2f, 0.04f, 3.2f), azul);
            Light l = new GameObject("Luz").AddComponent<Light>();
            l.transform.SetParent(g.transform, false); l.transform.localPosition = Vector3.up * 2.3f;
            l.type = UnityEngine.LightType.Point; l.color = new Color(0.3f, 0.7f, 1f); l.range = 7f; l.intensity = 3f;
            PuntoHerramienta p = g.AddComponent<PuntoHerramienta>();
            p.tipo = PuntoHerramienta.Tipo.RecargaTraje; p.id = "traje_" + (i + 1); p.nivel = 4; p.radio = 3.5f;
            p.marcador = null;
        }

        // --- Nivel 5 y 8: fotos ---
        Transform tubo = Buscar("Tuberia_Oculta");
        if (tubo != null)
        {
            PuntoHerramienta d = Undo.AddComponent<PuntoHerramienta>(tubo.gameObject);
            d.tipo = PuntoHerramienta.Tipo.FotoDron; d.id = "tuberia_dron"; d.nivel = 5;
            d.accion = "fotografiar la tubería con el dron"; d.radio = 14f; d.duracion = 1.2f;
            PuntoHerramienta f = Undo.AddComponent<PuntoHerramienta>(tubo.gameObject);
            f.tipo = PuntoHerramienta.Tipo.Foto; f.id = "pista_tuberia"; f.nivel = 8;
            f.accion = "fotografiar la tubería"; f.radio = 10f; f.duracion = 1f;
        }
        FotoDePista("pista_bidones", "fotografiar los bidones de cianuro", 6f);
        FotoDePista("pista_libro_cuentas", "fotografiar el libro de cuentas", 3f);

        // --- Nivel 10: sanar el río ---
        string[] nombres = { "Barrera de piedras", "Canal de desvío", "Filtro de carbón", "Totora en las orillas" };
        float[] vSan = { 0.435f, 0.448f, 0.461f, 0.474f };
        for (int i = 0; i < 4; i++)
        {
            float v = vSan[i];
            Vector3 orilla = Orilla(v, -0.05f);
            GameObject g = new GameObject("Sanar_" + (i + 1) + "_" + nombres[i].Replace(" ", "_"));
            g.transform.SetParent(grupo, false); g.transform.position = orilla;
            GameObject m = Marcador(g.transform, brillo, new Color(1f, 0.85f, 0.3f), false);
            Cartel(m.transform, (i + 1).ToString());

            GameObject obra = new GameObject("Obra");
            obra.transform.SetParent(g.transform, false);
            Vector3 centroRio = Agua(v);
            Vector3 lado = Lado(v);
            switch (i)
            {
                case 0: // barrera de piedras atravesando el río
                    for (int k = -6; k <= 6; k++)
                        PiezaMundo(PrimitiveType.Sphere, "Piedra", obra.transform, centroRio + lado * (k * 1.3f) + Vector3.up * 0.2f,
                                   Vector3.one * Random.Range(1f, 1.5f), piedra);
                    break;
                case 1: // canal de madera que desvía el agua hacia la orilla
                    for (int k = 0; k < 6; k++)
                    {
                        Vector3 c = orilla + lado * (-2f - k * 2f);
                        PiezaMundo(PrimitiveType.Cube, "Tabla_A", obra.transform, Suelo(c + Adelante(v) * 0.7f) + Vector3.up * 0.3f, new Vector3(0.2f, 0.6f, 2.1f), madera, lado);
                        PiezaMundo(PrimitiveType.Cube, "Tabla_B", obra.transform, Suelo(c - Adelante(v) * 0.7f) + Vector3.up * 0.3f, new Vector3(0.2f, 0.6f, 2.1f), madera, lado);
                    }
                    break;
                case 2: // bloques de filtro de carbón en el agua
                    for (int k = -3; k <= 3; k++)
                    {
                        PiezaMundo(PrimitiveType.Cube, "Carbon", obra.transform, centroRio + lado * (k * 2f) + Vector3.up * 0.15f, new Vector3(1.6f, 0.9f, 1.6f), carbon, lado);
                        PiezaMundo(PrimitiveType.Cube, "Marco", obra.transform, centroRio + lado * (k * 2f) + Vector3.up * 0.65f, new Vector3(1.8f, 0.15f, 1.8f), madera, lado);
                    }
                    break;
                case 3: // totora en las dos orillas
                    for (int k = 0; k < 40; k++)
                    {
                        float vv = v + Random.Range(-0.03f, 0.03f);
                        float lad = Random.value < 0.5f ? -1f : 1f;
                        Vector3 p = Orilla(vv, lad * Random.Range(0.036f, 0.046f));
                        float alto = Random.Range(1.2f, 2.2f);
                        PiezaMundo(PrimitiveType.Cylinder, "Totora", obra.transform, p + Vector3.up * alto * 0.5f, new Vector3(0.07f, alto * 0.5f, 0.07f), totora);
                        PiezaMundo(PrimitiveType.Capsule, "Flor", obra.transform, p + Vector3.up * (alto + 0.1f), new Vector3(0.12f, 0.2f, 0.12f), totoraFlor);
                    }
                    break;
            }
            obra.SetActive(false);

            PuntoHerramienta p2 = g.AddComponent<PuntoHerramienta>();
            p2.tipo = PuntoHerramienta.Tipo.Sanar; p2.id = "sanar_" + (i + 1); p2.nivel = 10; p2.numero = i + 1;
            p2.accion = "construir: " + nombres[i] + " (paso " + (i + 1) + " de 4)";
            p2.radio = 4.5f; p2.duracion = 2f; p2.marcador = m; p2.alCompletar = obra;
        }
        hecho.Add("Escáner en " + e + " estanques, 3 muestras, 3 estaciones del traje, fotos y 4 pasos para sanar el río");
    }

    static void FotoDePista(string id, string accion, float radio)
    {
        foreach (Interactuable it in zonas.GetComponentsInChildren<Interactuable>(true))
        {
            if (it.id != id) continue;
            PuntoHerramienta f = Undo.AddComponent<PuntoHerramienta>(it.gameObject);
            f.tipo = PuntoHerramienta.Tipo.Foto; f.id = id; f.nivel = 8; f.accion = accion; f.radio = radio; f.duracion = 1f;
            return;
        }
    }

    // ---------------------------------------------------------------
    // 6. El objeto Juego
    // ---------------------------------------------------------------
    static void ObjetoJuego()
    {
        GameObject viejo = GameObject.Find("Juego");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);
        GameObject g = new GameObject("Juego");
        Undo.RegisterCreatedObjectUndo(g, "Juego");

        Juego j = g.AddComponent<Juego>();
        j.cieloDia = AssetDatabase.LoadAssetAtPath<Material>(Mat + "/mat_sky_dia.mat");
        j.cieloAtardecer = AssetDatabase.LoadAssetAtPath<Material>(Mat + "/mat_sky_atardecer.mat");
        j.cieloNoche = AssetDatabase.LoadAssetAtPath<Material>(Mat + "/mat_sky_noche.mat");
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == UnityEngine.LightType.Directional) { j.sol = l; break; }
        j.musMenu = Musica("mus_menu_andina");
        j.musExploracion = Musica("mus_exploracion_rio");
        j.musTriste = Musica("mus_triste_piscigranja");
        j.musTension = Musica("mus_tension_campamento");
        j.musFinal = Musica("mus_final_esperanza");
        j.sfxCorrecto = Sfx("respuesta_correcta");
        j.sfxIncorrecto = Sfx("respuesta_incorrecta");
        j.sfxNivelCompletado = Sfx("nivel_completado");
        j.sfxPerder = Sfx("perder");
        j.sfxRioSanado = Sfx("rio_sanado");
        j.sfxAlarma = Sfx("alarma_loop");
        j.sfxFicha = Sfx("respuesta_correcta");
        j.sfxEscaner = Sfx("escaner_resultado");
        j.sfxCianuro = Sfx("cianuro_detectado");
        j.sfxFoto = Sfx("camara_foto");
        j.sfxMuestra = Sfx("recoger_muestra");
        j.sfxDano = Sfx("dano");

        Interfaz ui = g.AddComponent<Interfaz>();
        ui.fuente = AssetDatabase.LoadAssetAtPath<Font>(Raiz + "/UI/Fuentes/fnt_Poppins-Medium.ttf");
        ui.fuenteTitulo = AssetDatabase.LoadAssetAtPath<Font>(Raiz + "/UI/Fuentes/fnt_Poppins-Bold.ttf");
        ui.panelOscuro = Spr("Paneles/ui_panel_oscuro");
        ui.panelCuaderno = Spr("Paneles/ui_panel_cuaderno");
        ui.botonNormal = Spr("Paneles/ui_boton_normal");
        ui.botonNaranja = Spr("Paneles/ui_boton_naranja");
        ui.barraFondo = Spr("Paneles/ui_barra_fondo");
        ui.barraAgua = Spr("Paneles/ui_barra_traje");
        ui.barraTraje = Spr("Paneles/ui_barra_traje");
        ui.barraConfianza = Spr("Paneles/ui_barra_confianza");
        ui.barraToxica = Spr("Paneles/ui_barra_agua_toxica");
        ui.logo = Spr("ui_logo_juego");
        ui.estrellaLlena = Spr("Iconos/ui_estrella_llena");
        ui.estrellaVacia = Spr("Iconos/ui_estrella_vacia");
        ui.iconoSalud = Spr("Iconos/ui_icono_salud");
        ui.iconoAgua = Spr("Iconos/ui_icono_calidad_agua");
        ui.iconoTraje = Spr("Iconos/ui_icono_traje");
        ui.iconoEscaner = Spr("Iconos/ui_icono_escaner");
        ui.iconoCamara = Spr("Iconos/ui_icono_camara");
        ui.iconoMuestra = Spr("Iconos/ui_icono_muestra");
        ui.iconoExpediente = Spr("Iconos/ui_icono_expediente");
        ui.iconoConfianza = Spr("Iconos/ui_icono_confianza");
        ui.iconoPlanta = Spr("Iconos/ui_icono_planta");
        ui.iconoDron = Spr("Iconos/ui_icono_dron");
        ui.iconoTrucha = Spr("Iconos/ui_icono_trucha");
        ui.iconoCandado = Spr("Iconos/ui_icono_candado");
        ui.iconoMapa = Spr("Iconos/ui_icono_mapa");
        ui.iconoPausa = Spr("Iconos/ui_icono_pausa");
        ui.iconoOjo = Spr("Iconos/ui_icono_ojo");
        ui.sonidoClic = Sfx("ui_clic");
        ui.sonidoHover = Sfx("ui_hover");

        FlechaGuia fg = g.AddComponent<FlechaGuia>();
        fg.materialFlecha = MatColor("mat_flecha_guia", new Color(1f, 0.82f, 0.25f), true);
        fg.materialFaro = AssetDatabase.LoadAssetAtPath<Material>(Mat + "/mat_particula_brillo.mat");
        if (fg.materialFaro == null) fg.materialFaro = MatColor("mat_faro", new Color(1f, 0.85f, 0.35f), true);

        // Valeria: traje y herramienta
        JugadorValeria jv = Object.FindAnyObjectByType<JugadorValeria>();
        if (jv != null)
        {
            TrajeProteccion tr = jv.GetComponent<TrajeProteccion>();
            if (tr == null) tr = Undo.AddComponent<TrajeProteccion>(jv.gameObject);
            tr.sonidoPocoTiempo = Sfx("traje_poco_tiempo");
            tr.sonidoRecarga = Sfx("traje_poner");
            if (jv.GetComponent<HerramientaValeria>() == null) Undo.AddComponent<HerramientaValeria>(jv.gameObject);
            Undo.RecordObject(jv, "Valeria");
            jv.velocidadCaminar = 4.5f; jv.velocidadCorrer = 8f;
            jv.sonidoAtrapada = Sfx("dano");
        }
        hecho.Add("Sistema de 10 niveles, vidas, objetivos, menú, pausa, opciones, manual, logros y final");
    }

    // ---------------------------------------------------------------
    // ayudantes
    // ---------------------------------------------------------------
    static Transform Buscar(string nombre)
    {
        foreach (Transform h in zonas.GetComponentsInChildren<Transform>(true))
            if (h.name == nombre) return h;
        return null;
    }

    static Vector3 Suelo(Vector3 p) { p.y = t.SampleHeight(p) + t.transform.position.y; return p; }

    static Vector3 Mundo(float u, float v)
    {
        Vector3 tam = t.terrainData.size;
        return Suelo(t.transform.position + new Vector3(u * tam.x, 0f, v * tam.z));
    }

    /// Punto a un lado del río (desplazamiento en u respecto al centro).
    static Vector3 Orilla(float v, float desplazamiento)
    {
        Vector3 p = Mundo(RioU(v) + desplazamiento, v);
        float agua = t.transform.position.y + NivelAgua;
        if (p.y < agua) p.y = agua;
        return p;
    }

    static Vector3 Agua(float v)
    {
        Vector3 tam = t.terrainData.size;
        return t.transform.position + new Vector3(RioU(v) * tam.x, NivelAgua, v * tam.z);
    }

    static Vector3 Adelante(float v)
    {
        Vector3 tam = t.terrainData.size;
        Vector3 d = new Vector3((RioU(v + 0.005f) - RioU(v)) * tam.x, 0f, 0.005f * tam.z);
        return d.normalized;
    }

    static Vector3 Lado(float v) { return Vector3.Cross(Vector3.up, Adelante(v)).normalized; }

    static GameObject Marcador(Transform padre, Material m, Color luz, bool vial)
    {
        GameObject g = new GameObject("Marcador");
        g.transform.SetParent(padre, false);
        g.transform.localPosition = Vector3.up * 1.1f;
        if (vial)
        {
            Pieza(PrimitiveType.Cylinder, "Vial", g.transform, Vector3.zero, new Vector3(0.22f, 0.35f, 0.22f), m);
            Pieza(PrimitiveType.Sphere, "Tapa", g.transform, Vector3.up * 0.4f, Vector3.one * 0.26f, m);
        }
        else
        {
            Pieza(PrimitiveType.Cylinder, "Anillo", g.transform, Vector3.zero, new Vector3(1.6f, 0.03f, 1.6f), m);
            Pieza(PrimitiveType.Cube, "Rombo", g.transform, Vector3.up * 0.9f, Vector3.one * 0.5f, m, new Vector3(45f, 0f, 45f));
        }
        Light l = new GameObject("Luz").AddComponent<Light>();
        l.transform.SetParent(g.transform, false); l.transform.localPosition = Vector3.up * 0.6f;
        l.type = UnityEngine.LightType.Point; l.color = luz; l.range = 5f; l.intensity = 2.5f;
        return g;
    }

    static void Cartel(Transform padre, string texto)
    {
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GameObject e = new GameObject("Numero");
        e.transform.SetParent(padre, false);
        e.transform.localPosition = new Vector3(0f, 1.9f, 0f);
        TextMesh tm = e.AddComponent<TextMesh>();
        tm.text = texto; tm.font = f; tm.fontSize = 80; tm.characterSize = 0.08f; tm.fontStyle = FontStyle.Bold;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = new Color(1f, 0.9f, 0.5f);
        e.GetComponent<MeshRenderer>().sharedMaterial = f.material;
    }

    static GameObject Pieza(PrimitiveType tipo, string nombre, Transform padre, Vector3 local, Vector3 escala, Material m, Vector3 rot = default(Vector3))
    {
        GameObject g = GameObject.CreatePrimitive(tipo);
        g.name = nombre;
        g.transform.SetParent(padre, false);
        g.transform.localPosition = local;
        g.transform.localRotation = Quaternion.Euler(rot);
        g.transform.localScale = escala;
        g.GetComponent<Renderer>().sharedMaterial = m;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    static GameObject PiezaMundo(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Material m, Vector3? mirar = null)
    {
        GameObject g = GameObject.CreatePrimitive(tipo);
        g.name = nombre;
        g.transform.SetParent(padre, true);
        g.transform.position = pos;
        if (mirar.HasValue && mirar.Value.sqrMagnitude > 0.01f) g.transform.rotation = Quaternion.LookRotation(mirar.Value);
        g.transform.localScale = escala;
        g.GetComponent<Renderer>().sharedMaterial = m;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    static Material MatColor(string nombre, Color c, bool brilla)
    {
        string ruta = Mat + "/" + nombre + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            Shader sh = Shader.Find(brilla ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, ruta);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static AudioClip Musica(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(Raiz + "/Audio/Musica/" + n + ".ogg");
    static AudioClip Sfx(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(Raiz + "/Audio/Efectos/sfx_" + n + ".wav");

    static Sprite Spr(string ruta)
    {
        string p = Raiz + "/UI/" + ruta + ".png";
        TextureImporter ti = AssetImporter.GetAtPath(p) as TextureImporter;
        if (ti != null && ti.textureType != TextureImporterType.Sprite)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            if (ruta.Contains("barra")) ti.spriteBorder = new Vector4(20, 18, 20, 18);
            else if (ruta.Contains("boton")) ti.spriteBorder = new Vector4(44, 44, 44, 44);
            else if (ruta.Contains("panel")) ti.spriteBorder = new Vector4(48, 48, 48, 48);
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(p);
    }
}
