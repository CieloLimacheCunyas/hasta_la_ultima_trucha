// Hasta la Última Trucha – El cerebro del juego.
// Maneja los 20 niveles: objetivos, vidas, tiempo, día/atardecer/noche, música,
// estrellas, guardado, fichas, logros y el final.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Juego : MonoBehaviour
{
    public static Juego I { get; private set; }

    [Header("Cielos y sol")]
    public Material cieloDia;
    public Material cieloAtardecer;
    public Material cieloNoche;
    public Light sol;

    [Header("Música")]
    public AudioClip musMenu;
    public AudioClip musExploracion;
    public AudioClip musTriste;
    public AudioClip musTension;
    public AudioClip musFinal;

    [Header("Efectos")]
    public AudioClip sfxCorrecto;
    public AudioClip sfxIncorrecto;
    public AudioClip sfxNivelCompletado;
    public AudioClip sfxPerder;
    public AudioClip sfxRioSanado;
    public AudioClip sfxAlarma;
    public AudioClip sfxFicha;
    public AudioClip sfxEscaner;
    public AudioClip sfxCianuro;
    public AudioClip sfxFoto;
    public AudioClip sfxMuestra;
    public AudioClip sfxDano;

    [Header("Reglas")]
    public int vidasMax = 3;

    // ---------- estado ----------
    public int Nivel { get; private set; }
    public int Vidas { get; private set; }
    public float CalidadAgua { get; private set; }      // 0..100
    public float Confianza { get; set; }                 // 0..100 (nivel 6)
    public bool EnMenu { get; private set; } = true;
    public bool Jugando => !EnMenu && !terminado;
    public float TiempoRestante { get; private set; }    // < 0 = sin reloj
    public readonly List<Objetivo> Objetivos = new List<Objetivo>();
    public int SiguienteSanacion { get; private set; } = 1;
    public static float Dificultad => PlayerPrefs.GetInt("dificultad", 1) == 0 ? 0.75f : PlayerPrefs.GetInt("dificultad", 1) == 2 ? 1.35f : 1f;

    // ---------- referencias del valle ----------
    Transform zonas;
    readonly Dictionary<int, MarcadorNivel> marcadores = new Dictionary<int, MarcadorNivel>();
    JugadorValeria valeria;
    CamaraSeguir camara;
    GuardiaVigia[] guardias = new GuardiaVigia[0];
    HuirDelJugador ocin;
    DronChalwa dron;
    SeguirJugador kamil;
    PuntoHerramienta[] puntos = new PuntoHerramienta[0];
    Interactuable[] interactuables = new Interactuable[0];
    RioQueSeSana rio;
    ParticleSystem[] niebla = new ParticleSystem[0];
    TrajeProteccion traje;
    Transform remy;
    Interfaz ui;
    AudioSource musicaA, musicaB, efectos, alarma;
    bool usandoA = true, terminado;
    int vidasPerdidas;
    bool rioSanado;

    void Awake()
    {
        I = this;
        musicaA = NuevaFuente(true); musicaB = NuevaFuente(true);
        efectos = NuevaFuente(false);
        alarma = NuevaFuente(true);
    }

    AudioSource NuevaFuente(bool loop)
    {
        AudioSource a = gameObject.AddComponent<AudioSource>();
        a.loop = loop; a.playOnAwake = false; a.spatialBlend = 0f;
        return a;
    }

    void Start()
    {
        GameObject z = GameObject.Find("Zonas_del_Valle");
        zonas = z != null ? z.transform : null;
        if (zonas != null)
        {
            foreach (MarcadorNivel m in zonas.GetComponentsInChildren<MarcadorNivel>(true)) marcadores[m.numero] = m;
            guardias = zonas.GetComponentsInChildren<GuardiaVigia>(true);
            ocin = zonas.GetComponentInChildren<HuirDelJugador>(true);
            dron = zonas.GetComponentInChildren<DronChalwa>(true);
            kamil = zonas.GetComponentInChildren<SeguirJugador>(true);
            try { PuebloNuevo.Construir(zonas); } catch (System.Exception e) { Debug.LogWarning("Pueblo: " + e.Message + e.StackTrace); }
            CrearEscanerCuartoEstanque();
            try { CrearNivelesNuevos(); } catch (System.Exception e) { Debug.LogWarning("Niveles nuevos: " + e.Message); }
            puntos = zonas.GetComponentsInChildren<PuntoHerramienta>(true);
            PonerLucesQueFaltan();
            interactuables = zonas.GetComponentsInChildren<Interactuable>(true);
            remy = Buscar("Remy");
            foreach (MarcadorNivel m in marcadores.Values)
                if (m.meta != null && m.meta.GetComponent<MetaNivel>() == null)
                    m.meta.gameObject.AddComponent<MetaNivel>().numero = m.numero;
        }
        valeria = JugadorValeria.Instancia != null ? JugadorValeria.Instancia : FindAnyObjectByType<JugadorValeria>();
        if (valeria != null) traje = valeria.GetComponent<TrajeProteccion>();
        if (Camera.main != null) camara = Camera.main.GetComponent<CamaraSeguir>();
        rio = FindAnyObjectByType<RioQueSeSana>();
        GameObject n = GameObject.Find("Niebla_Cianuro");
        if (n != null) niebla = n.GetComponentsInChildren<ParticleSystem>(true);

        // quien ya terminó el nivel 10 (cuando era el final) puede seguir con el 11
        if (PlayerPrefs.GetInt("estrellas_10", 0) > 0 && PlayerPrefs.GetInt("nivel_max", 1) < 11) PlayerPrefs.SetInt("nivel_max", 11);
        AudioListener.volume = PlayerPrefs.GetFloat("vol_general", 0.9f);
        ui = GetComponent<Interfaz>();
        if (ui == null) ui = gameObject.AddComponent<Interfaz>();
        ui.Construir();
        IrAlMenu();
    }

    // =====================================================================
    // MENÚ
    // =====================================================================
    public void IrAlMenu()
    {
        Time.timeScale = 1f;
        EnMenu = true; terminado = false;
        alarma.Stop();
        ActivarJuego(false);
        // en el menú no hay villanos rondando
        foreach (GuardiaVigia g in guardias) if (g != null) g.gameObject.SetActive(false);
        if (ocin != null) ocin.gameObject.SetActive(false);
        if (dron != null) dron.SoltarControl();
        // Valeria espera en el pueblo mientras la cámara gira a su alrededor
        if (valeria != null && marcadores.TryGetValue(1, out MarcadorNivel m1) && m1.inicio != null)
        {
            valeria.Teletransportar(m1.inicio.position + Vector3.up * 0.2f, m1.inicio.rotation);
            if (kamil != null) kamil.transform.position = valeria.transform.position + valeria.transform.right * 1.3f;
        }
        angMenu = valeria != null ? valeria.transform.eulerAngles.y * Mathf.Deg2Rad : 0f;
        if (MundoVivo.I != null) { MundoVivo.I.MostrarMeta(null); MundoVivo.I.PonerEscondites(null); MundoVivo.I.Lluvia(false); }
        PrepararCena(0);
        AplicarMomento(MarcadorNivel.Momento.Noche);   // el menú es de noche: misterio nocturno
        Musica(musMenu);
        ui.MostrarMenu();
    }

    void ActivarJuego(bool si)
    {
        if (valeria != null) valeria.bloqueado = !si;
        if (camara != null) camara.enabled = si;
    }

    public void Jugar(int n)
    {
        n = Mathf.Clamp(n, 1, DatosJuego.TotalNiveles);
        if (n == 1 && PlayerPrefs.GetInt("manual_visto", 0) == 0)
        {
            ui.MostrarManual(() => { PlayerPrefs.SetInt("manual_visto", 1); IniciarNivel(1); });
            return;
        }
        IniciarNivel(n);
    }

    public int NivelDesbloqueado => Mathf.Clamp(PlayerPrefs.GetInt("nivel_max", 1), 1, DatosJuego.TotalNiveles);
    public int Estrellas(int n) => PlayerPrefs.GetInt("estrellas_" + n, 0);
    public int TotalEstrellas { get { int s = 0; for (int i = 1; i <= DatosJuego.TotalNiveles; i++) s += Estrellas(i); return s; } }
    public static bool TieneFicha(string id) => PlayerPrefs.GetInt("ficha_" + id, 0) == 1;
    public int TotalFichas { get { int s = 0; for (int i = 1; i <= DatosJuego.TotalNiveles; i++) if (TieneFicha("ficha_" + i.ToString("00"))) s++; return s; } }
    public static int EstrellasMax => DatosJuego.TotalNiveles * 3;

    // =====================================================================
    // NIVELES
    // =====================================================================
    public void ReiniciarNivel() => IniciarNivel(Nivel);

    public void IniciarNivel(int n)
    {
        Time.timeScale = 1f;
        Nivel = n;
        EnMenu = false; terminado = false;
        Vidas = vidasMax; vidasPerdidas = 0;
        TiempoRestante = -1f;
        SiguienteSanacion = 1;
        Confianza = 30f;
        Objetivos.Clear();
        alarma.Stop();
        GuardiaVigia.Dificultad = Dificultad;
        GuardiaVigia.Alerta = 1f;

        marcadores.TryGetValue(n, out MarcadorNivel m);
        AplicarMomento(m != null ? m.momento : MarcadorNivel.Momento.Dia);
        PrepararMundo(n);
        CrearObjetivos(n, m);
        PonerVigias(n, m);
        if (PlayerPrefs.GetInt("explico_monedas", 0) == 0)
        {
            PlayerPrefs.SetInt("explico_monedas", 1);
            ui.Aviso("Extra: cada nivel esconde una moneda dorada. ¡Búscala!", UIFabrica.Oro);
        }

        // Valeria al inicio del nivel
        if (valeria != null && m != null && m.inicio != null)
        {
            valeria.puntoReaparicion = m.inicio;
            valeria.Preparar();
            valeria.Teletransportar(m.inicio.position + Vector3.up * 0.2f, MirandoA(m.inicio.position, m.meta != null ? m.meta.position : m.inicio.position + Vector3.forward));
        }
        if (kamil != null && valeria != null)
            kamil.transform.position = valeria.transform.position + valeria.transform.right * 1.3f;
        if (traje != null) traje.Reiniciar(n == 4);

        ActivarJuego(true);
        if (camara != null && valeria != null) camara.CambiarObjetivo(valeria.transform, 4.1f, 1.5f);
        Musica(n == 2 ? musTriste : (n == 3 || n >= 7 && n <= 9 || n == 12 || n == 14 || n == 16) ? musTension : (n == 10 || n == 18 || n == 20) ? musFinal : musExploracion);
        PrepararCena(n);
        Fusion.PonerDistancias();
        // las chacritas de donde sale la comida de la pachamanca (se quedan en el valle)
        if (MundoVivo.I != null)
            for (int i = 1; i <= 4; i++)
                foreach (PuntoHerramienta p in puntos)
                    if (p != null && p.id == "cosecha_" + i) MundoVivo.I.Chacra(p.transform.position, i - 1);
        if (MundoVivo.I != null) MundoVivo.I.Lluvia(n == 14);
        if (n == 9 && sfxAlarma != null) { alarma.clip = sfxAlarma; alarma.volume = 0.25f; alarma.Play(); }

        ui.OcultarMenus();
        ui.TituloNivel(n, DatosJuego.NombresNiveles[n], DatosJuego.Capitulos[n], m != null ? m.momento : MarcadorNivel.Momento.Dia, DatosJuego.Misiones[n]);
        if (MundoVivo.I != null) MundoVivo.I.MostrarMeta(m != null ? m.meta : null);
    }

    // ---------------------------------------------------------------------
    // Vigías en todos los niveles, de menos a más difícil:
    //   1 tutorial (ninguno) · 2 uno lento · 3 Ocín · 4 dos · 5 ninguno (manejas el dron)
    //   6 uno · 7-9 todos (el campamento) · 10 dos saboteadores
    // Siempre hay arbustos con flores para esconderse cerca de cada objetivo.
    // ---------------------------------------------------------------------
    //   11 dos · 12 Ocín · 13 dron · 14 tormenta · 15 uno · 16 todos · 17 dos · 18 ninguno
    static readonly int[] VigiasPorNivel = { 0, 0, 1, 0, 2, 0, 1, -1, -1, -1, 2, 2, 0, 0, 0, 1, -1, 2, 0, 0, 0 };
    static readonly float[] SuavidadPorNivel = { 1f, 1f, 0.55f, 1f, 0.6f, 1f, 0.65f, 0.8f, 0.72f, 0.9f, 0.65f, 0.7f, 1f, 1f, 1f, 0.7f, 0.85f, 0.75f, 1f, 1f, 1f };

    void PonerVigias(int n, MarcadorNivel m)
    {
        int cuantos = VigiasPorNivel[Mathf.Clamp(n, 0, VigiasPorNivel.Length - 1)];
        float suave = SuavidadPorNivel[Mathf.Clamp(n, 0, SuavidadPorNivel.Length - 1)];
        var lugares = new List<Vector3>();
        foreach (Objetivo o in Objetivos)
        {
            if (o.opcional) continue;
            foreach (Transform t in o.lugares) if (t != null) lugares.Add(t.position);
        }

        int activos = 0;
        if (cuantos < 0)
        {
            // niveles del campamento: cada uno en su puesto, un poco más justos
            foreach (GuardiaVigia g in guardias)
            {
                if (g == null || !g.gameObject.activeSelf) continue;
                g.VolverAOrigen(); g.suavidad = suave; activos++;
            }
        }
        else if (cuantos > 0 && lugares.Count > 0)
        {
            Vector3 inicio = m != null && m.inicio != null ? m.inicio.position : Vector3.zero;
            Terrain ter = Terrain.activeTerrain;
            int k = 0;
            foreach (GuardiaVigia g in guardias)
            {
                if (g == null || g.name.Contains("Tuerto") || k >= cuantos) continue;
                Vector3 centro = lugares[(k * 2) % lugares.Count];
                Vector3 donde = centro;
                for (int intento = 0; intento < 30; intento++)
                {
                    Vector2 d = Random.insideUnitCircle.normalized * Random.Range(12f, 17f);
                    Vector3 p = centro + new Vector3(d.x, 0f, d.y);
                    if (ter != null)
                    {
                        Vector3 tp = ter.transform.position, tam = ter.terrainData.size;
                        float nx = (p.x - tp.x) / tam.x, nz = (p.z - tp.z) / tam.z;
                        if (nx < 0.03f || nz < 0.03f || nx > 0.97f || nz > 0.97f) continue;
                        if (ter.terrainData.GetSteepness(nx, nz) > 20f) continue;
                        p.y = ter.SampleHeight(p) + tp.y;
                    }
                    if (MundoVivo.I != null && MundoVivo.I.HayAgua(p.x, p.z)) continue;
                    if (m != null && m.inicio != null && (p - inicio).magnitude < 22f) continue;
                    donde = p; break;
                }
                g.Reubicar(donde, 7f);
                g.suavidad = suave;
                g.gameObject.SetActive(true);
                g.Reiniciar();
                k++; activos++;
            }
        }

        if (MundoVivo.I != null)
        {
            if (activos > 0 && m != null && m.meta != null) lugares.Add(m.meta.position);
            MundoVivo.I.PonerEscondites(activos > 0 ? lugares : null);
        }
        if (activos > 0 && (n <= 6 || n == 11 || n == 15))
            ui.Aviso("¡Cuidado! Un encapuchado vigila. No pises su luz amarilla y escóndete en los arbustos con flores.", UIFabrica.Rojo);
    }

    static Quaternion MirandoA(Vector3 desde, Vector3 hacia)
    {
        Vector3 d = hacia - desde; d.y = 0f;
        return d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : Quaternion.identity;
    }

    void PrepararMundo(int n)
    {
        // guardias solo en los niveles del capítulo 3
        foreach (GuardiaVigia g in guardias)
        {
            if (g == null) continue;
            bool tuerto = g.name.Contains("Tuerto");
            bool activo = tuerto ? (n == 8 || n == 9 || n == 16) : (n >= 7 && n <= 9 || n == 16);
            g.gameObject.SetActive(activo);
            if (activo) g.Reiniciar();
        }
        if (n == 9) GuardiaVigia.Alerta = 1.5f;
        if (n == 16) GuardiaVigia.Alerta = 1.15f;

        // Ocín solo en el nivel 3
        if (ocin != null)
        {
            ocin.gameObject.SetActive(n == 3 || n == 12);
            if (n == 3 || n == 12) ocin.Reiniciar();
        }

        // Chalwa sigue a Valeria en el nivel 5; el resto del tiempo, a Remy
        if (dron != null)
        {
            dron.SoltarControl();
            bool conDron = n == 5 || n == 13;
            dron.dueno = conDron && valeria != null ? valeria.transform : remy;
            if (conDron && marcadores.TryGetValue(n, out MarcadorNivel md) && md.inicio != null)
                dron.transform.position = md.inicio.position + Vector3.up * 2f + Vector3.right * 2f;
        }

        // puntos de herramienta del nivel
        foreach (PuntoHerramienta p in puntos)
        {
            if (p == null) continue;
            bool activo = p.nivel == n || (n == 17 && p.tipo == PuntoHerramienta.Tipo.Sanar);
            if (p.tipo == PuntoHerramienta.Tipo.Sanar && n != 10 && n != 17 && rioSanado) { p.Activar(false); continue; }
            if (p.tipo == PuntoHerramienta.Tipo.RecargaTraje && p.gameObject.activeSelf != activo) p.gameObject.SetActive(activo);
            p.Activar(activo);
            p.Reiniciar();
            if (!activo && p.tipo == PuntoHerramienta.Tipo.Sanar && rioSanado && p.alCompletar != null) { p.alCompletar.SetActive(true); PonerLetreroObra(p); }
        }

        // pistas y fichas
        foreach (Interactuable it in interactuables)
        {
            if (it == null) continue;
            if (it.tipo == Interactuable.Tipo.Ficha) it.gameObject.SetActive(!TieneFicha(it.id));
            else it.usado = false;
        }

        // el río: tóxico hasta que lo sanes (nivel 10 y otra vez en el 17, tras el nuevo derrame)
        if (n < 18 && rioSanado && (n == 10 || n == 17 || n >= 11))
        {
            rioSanado = false;
            RioToxico();
            if (rio != null) rio.Reiniciar();
        }
        if (n >= 18 && !rioSanado)   // después de ganar el caso, el río ya está sano
        {
            rioSanado = true;
            if (rio != null) rio.Sanar();
            foreach (ParticleSystem ps in niebla) if (ps != null) ps.Stop();
        }
        CalidadAgua = rioSanado ? 100f : 10f;
        if (n == 10 || n == 17) LucesSanar();
    }

    void RioToxico()
    {
        foreach (ParticleSystem p in niebla) if (p != null) { p.gameObject.SetActive(true); p.Play(); }
    }

    Transform Buscar(string parte)
    {
        if (zonas == null) return null;
        foreach (Interactuable it in zonas.GetComponentsInChildren<Interactuable>(true))
            if (it.name.Contains(parte)) return it.transform;
        foreach (Transform t in zonas.GetComponentsInChildren<Transform>(true))
            if (t.name.Contains(parte)) return t;
        return null;
    }

    Transform Pista(string id)
    {
        foreach (Interactuable it in interactuables) if (it != null && it.id == id) return it.transform;
        return null;
    }

    Transform Punto(string id)
    {
        foreach (PuntoHerramienta p in puntos) if (p != null && p.id == id && (p.nivel == Nivel || (Nivel == 17 && p.tipo == PuntoHerramienta.Tipo.Sanar))) return p.transform;
        return null;
    }

    // =====================================================================
    // NIVELES 11 A 18: se arman al dar Play, reusando lugares del valle
    // =====================================================================
    static float Suelo(float x, float z)
    {
        Terrain t = Terrain.activeTerrain;
        return t != null ? t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y : 20.5f;
    }

    Vector3 PosDe(int nivel, bool inicio, float x, float z)
    {
        if (marcadores.TryGetValue(nivel, out MarcadorNivel m))
        {
            Transform t = inicio ? m.inicio : m.meta;
            if (t != null) return t.position;
        }
        return new Vector3(x, Suelo(x, z), z);
    }

    Vector3 PosNombre(string nombre, float x, float z)
    {
        Transform t = Buscar(nombre);
        return t != null ? t.position : new Vector3(x, Suelo(x, z), z);
    }

    void CrearNivelesNuevos()
    {
        if (marcadores.ContainsKey(11)) return;
        Transform carpeta = zonas.Find("Niveles");
        if (carpeta == null) carpeta = zonas;
        var M = MarcadorNivel.Momento.Dia;
        var A = MarcadorNivel.Momento.Atardecer;
        var N = MarcadorNivel.Momento.Noche;
        NuevoNivel(carpeta, 11, A, PosDe(4, true, 160f, 152f), PosDe(4, false, 136.5f, 208f));
        NuevoNivel(carpeta, 12, N, PosDe(3, true, 160f, 152f), new Vector3(145f, Suelo(145f, 166f), 166f));
        NuevoNivel(carpeta, 13, M, PosDe(8, true, 256f, 248f), new Vector3(238f, Suelo(238f, 236f), 236f));
        NuevoNivel(carpeta, 14, A, PosDe(6, true, 96f, 64f), PosDe(10, false, 69.3f, 94.5f));
        NuevoNivel(carpeta, 15, M, PosDe(6, true, 96f, 64f), PosDe(6, false, 81.3f, 50.4f));
        NuevoNivel(carpeta, 16, N, PosDe(8, true, 256f, 248f), PosDe(9, false, 180f, 220f));
        NuevoNivel(carpeta, 17, M, PosDe(10, true, 162.2f, 184f), PosDe(4, false, 136.5f, 208f));
        NuevoNivel(carpeta, 18, A, PosDe(6, true, 96f, 64f), PosDe(10, false, 69.3f, 94.5f));
        centroCena = LugarAbierto(94f, 66f);
        NuevoNivel(carpeta, 19, A, centroCena + new Vector3(0f, 0f, -9.5f), centroCena + new Vector3(0f, 0f, -5f));
        NuevoNivel(carpeta, 20, N, centroCena + new Vector3(0f, 0f, -8f), centroCena + new Vector3(0f, 0f, 6.6f));

        // puntos dorados nuevos (copias de los que ya existen)
        Clonar("muestra_1", "apelacion_1", 11, 0, "tomar la muestra frente a testigos", null);
        Clonar("muestra_2", "apelacion_2", 11, 1, "tomar la muestra frente a testigos", null);
        Clonar("muestra_3", "apelacion_3", 11, 2, "tomar la muestra frente a testigos", null);

        Vector3 bidones = PosNombre("Bidon_Cianuro", 293f, 273f);
        Vector3 oficina = PosNombre("Mapa_Mina", 308.7f, 271f);
        Vector3 camiones = PosNombre("Personaje_El_Tuerto", 298f, 284f);
        Clonar("tuberia_dron", "cielo_1", 13, 0, "fotografiar los bidones de cianuro", bidones + Vector3.up * 2.5f, 6f, PuntoHerramienta.Tipo.FotoDron);
        Clonar("tuberia_dron", "cielo_2", 13, 1, "fotografiar la oficina de la mina", oficina + Vector3.up * 3f, 6f, PuntoHerramienta.Tipo.FotoDron);
        Clonar("tuberia_dron", "cielo_3", 13, 2, "fotografiar el camino de los camiones", camiones + Vector3.up * 2.5f, 6f, PuntoHerramienta.Tipo.FotoDron);

        Clonar("pista_bidones", "secreto_1", 16, 0, "fotografiar el registro de bidones", null, 6f, PuntoHerramienta.Tipo.Foto);
        Clonar("pista_tuberia", "secreto_2", 16, 1, "fotografiar los planos de la presa", null, 10f, PuntoHerramienta.Tipo.Foto);
        Clonar("pista_libro_cuentas", "secreto_3", 16, 2, "fotografiar el libro secreto", null, 4f, PuntoHerramienta.Tipo.Foto);

        Clonar("muestra_1", "soltar_1", 17, 0, "soltar truchitas", null);
        Clonar("muestra_2", "soltar_2", 17, 1, "soltar truchitas", null);
        Clonar("muestra_3", "soltar_3", 17, 2, "soltar truchitas", null);
        Clonar("muestra_1", "soltar_4", 17, 3, "soltar truchitas", PosDe(5, true, 142.5f, 210f));

        Clonar("muestra_1", "cosecha_1", 19, 0, "recoger papas", LugarAbierto(75f, 46f), 3.5f, PuntoHerramienta.Tipo.Muestra);
        Clonar("muestra_1", "cosecha_2", 19, 1, "recoger choclos", LugarAbierto(126f, 42f), 3.5f, PuntoHerramienta.Tipo.Muestra);
        Clonar("muestra_1", "cosecha_3", 19, 2, "recoger habas", LugarAbierto(56f, 86f), 3.5f, PuntoHerramienta.Tipo.Muestra);
        Clonar("muestra_1", "cosecha_4", 19, 3, "traer leña para la pachamanca", LugarAbierto(128f, 90f), 3.5f, PuntoHerramienta.Tipo.Muestra);

        // monedas doradas de los niveles nuevos
        string[,] fichas =
        {
            { "Muestras con testigos", "Cuando la comunidad acompaña la toma de muestras (monitoreo participativo), nadie puede decir que los resultados se inventaron." },
            { "Cuidar las pruebas", "Las pruebas se guardan anotando quién las tuvo y cuándo. Así se demuestra que nadie las cambió." },
            { "Drones para la ciencia", "Los drones ayudan a vigilar ríos y bosques desde el aire, sin poner en riesgo a las personas." },
            { "¿Qué es un relave?", "Es el barro que queda al sacar el mineral. Si la presa que lo guarda falla, puede contaminar ríos enteros." },
            { "Tu derecho a saber", "En el Perú, la ANA vigila la calidad del agua y la OEFA fiscaliza a las empresas. Puedes pedirles información y hacer denuncias." },
            { "Planos que hablan", "Una presa de relaves necesita estudios de seguridad. Ocultar los riesgos pone en peligro a todo el valle." },
            { "Volver a poblar", "Antes de soltar peces hay que asegurarse de que el agua esté limpia y fría: la trucha necesita mucho oxígeno." },
            { "La última trucha", "Cuidar el agua es tarea de todos: ODS 6 (agua limpia) y ODS 15 (vida de ecosistemas)." },
            { "La pachamanca", "Se cocina bajo tierra con piedras calientes: una tradición andina para compartir en comunidad." },
            { "El agua es vida", "Un río sano es de todos. Cuando la comunidad se une, el agua vuelve a ser vida." },
        };
        Vector2[] dondeFicha =
        {
            new Vector2(170f, 177f), new Vector2(125f, 95f), new Vector2(262f, 238f), new Vector2(95f, 96f),
            new Vector2(60f, 58f), new Vector2(276f, 290f), new Vector2(155f, 196f), new Vector2(112f, 104f),
            new Vector2(68f, 52f), new Vector2(centroCena.x + 6f, centroCena.z + 2f),
        };
        Interactuable molde = null;
        foreach (Interactuable it in zonas.GetComponentsInChildren<Interactuable>(true))
            if (it.tipo == Interactuable.Tipo.Ficha) { molde = it; break; }
        if (molde == null) return;
        for (int i = 0; i < dondeFicha.Length; i++)
        {
            int nivel = 11 + i;
            Vector3 p = LugarLibre(dondeFicha[i].x, dondeFicha[i].y) + Vector3.up * 1.2f;
            GameObject g = Instantiate(molde.gameObject, molde.transform.parent);
            g.name = "Ficha_del_Rio_" + nivel;
            g.transform.position = p;
            Interactuable f = g.GetComponent<Interactuable>();
            f.id = "ficha_" + nivel.ToString("00");
            f.titulo = fichas[i, 0]; f.texto = fichas[i, 1];
            f.usado = false;
        }
    }

    Vector3 centroCena;

    /// Un lugar plano y despejado para la mesa de la gran cena.
    static Vector3 LugarAbierto(float x, float z)
    {
        Terrain t = Terrain.activeTerrain;
        for (int k = 0; k < 120; k++)
        {
            float a = k * 0.7f, r = k * 0.45f;
            float px = x + Mathf.Cos(a) * r, pz = z + Mathf.Sin(a) * r;
            if (PuebloNuevo.EnPlaza(px, pz, 5f) && !PuebloNuevo.EnPlaza(x, z)) continue;   // las chacras no van en la plaza
            Vector3 p = new Vector3(px, Suelo(px, pz), pz);
            if (t != null)
            {
                Vector3 tp = t.transform.position, tam = t.terrainData.size;
                if (t.terrainData.GetSteepness((px - tp.x) / tam.x, (pz - tp.z) / tam.z) > 10f) continue;
            }
            bool libre = true;
            foreach (Collider c in Physics.OverlapBox(p + Vector3.up * 1.5f, new Vector3(3.2f, 1.3f, 5.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                if (!(c is TerrainCollider) && !c.CompareTag("Player")) { libre = false; break; }
            if (libre) return p;
        }
        return new Vector3(x, Suelo(x, z), z);
    }

    // ---------- la gran cena: los vecinos se sientan a la mesa ----------
    static readonly string[] Invitados = { "Rosa", "Teodoro", "Remy", "Juanita", "Hilario", "Lucho", "Marco", "Fiscal" };
    readonly Dictionary<Transform, Vector3> posOriginal = new Dictionary<Transform, Vector3>();
    readonly Dictionary<Transform, Quaternion> rotOriginal = new Dictionary<Transform, Quaternion>();
    readonly List<Transform> sentados = new List<Transform>();

    void PrepararCena(int n)
    {
        if (MundoVivo.I == null) return;
        bool ver = n == 19 || n == 20;
        MundoVivo.I.MostrarCena(centroCena, ver, n == 20);
        // los vecinos vuelven a su lugar
        foreach (Transform t in sentados)
        {
            if (t == null) continue;
            t.position = posOriginal[t]; t.rotation = rotOriginal[t];
            foreach (Caminante c in t.GetComponentsInChildren<Caminante>(true)) c.enabled = true;
        }
        sentados.Clear();
        if (n != 20) return;
        int i = 0;
        foreach (string nombre in Invitados)
        {
            Transform t = Buscar(nombre);
            if (t == null || i >= MundoVivo.I.Asientos.Count - 1) continue;
            if (!posOriginal.ContainsKey(t)) { posOriginal[t] = t.position; rotOriginal[t] = t.rotation; }
            foreach (Caminante c in t.GetComponentsInChildren<Caminante>(true)) c.enabled = false;
            Vector3 a = MundoVivo.I.Asientos[i];
            Vector3 afuera = new Vector3(Mathf.Sign(a.x - centroCena.x) * 0.55f, 0f, 0f);
            Vector3 p = a + afuera; p.y = Suelo(p.x, p.z);
            t.position = p;
            Vector3 mira = centroCena - p; mira.y = 0f;
            mira = new Vector3(mira.x, 0f, 0f);
            if (mira.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(mira);
            sentados.Add(t);
            i++;
        }
    }

    /// Un lugar cerca de (x, z) sin casas ni muros encima.
    static Vector3 LugarLibre(float x, float z)
    {
        for (int k = 0; k < 40; k++)
        {
            float a = k * 0.9f, r = k * 1f;
            float px = x + Mathf.Cos(a) * r, pz = z + Mathf.Sin(a) * r;
            Vector3 p = new Vector3(px, Suelo(px, pz), pz);
            bool libre = true;
            foreach (Collider c in Physics.OverlapSphere(p + Vector3.up * 1.2f, 1f, ~0, QueryTriggerInteraction.Ignore))
                if (!(c is TerrainCollider)) { libre = false; break; }
            if (libre) return p;
        }
        return new Vector3(x, Suelo(x, z), z);
    }

    void NuevoNivel(Transform carpeta, int n, MarcadorNivel.Momento momento, Vector3 inicio, Vector3 meta)
    {
        GameObject g = new GameObject("Nivel_" + n + "_" + DatosJuego.NombresNiveles[n].Replace(" ", "_"));
        g.transform.SetParent(carpeta, false);
        MarcadorNivel m = g.AddComponent<MarcadorNivel>();
        m.numero = n; m.nombre = DatosJuego.NombresNiveles[n]; m.capitulo = DatosJuego.Capitulos[n];
        m.objetivo = DatosJuego.Misiones[n]; m.momento = momento;
        m.inicio = new GameObject("Inicio").transform; m.inicio.SetParent(g.transform, false); m.inicio.position = inicio;
        m.meta = new GameObject("Meta").transform; m.meta.SetParent(g.transform, false); m.meta.position = meta;
        SphereCollider sc = m.meta.gameObject.AddComponent<SphereCollider>();
        sc.isTrigger = true; sc.radius = 2.6f; sc.center = Vector3.up;
        marcadores[n] = m;
    }

    GameObject moldeLuz;   // la luz dorada que se copia para los puntos nuevos

    /// Algunos puntos de la escena (pruebas del campamento, tubería del dron) no tenían luz dorada.
    void PonerLucesQueFaltan()
    {
        if (moldeLuz == null)
            foreach (PuntoHerramienta p in puntos) if (p != null && p.marcador != null) { moldeLuz = p.marcador; break; }
        if (moldeLuz == null) return;
        foreach (PuntoHerramienta p in puntos)
        {
            if (p == null || p.marcador != null || p.tipo == PuntoHerramienta.Tipo.RecargaTraje) continue;
            Vector3 pos = p.transform.position;
            GameObject mk = Instantiate(moldeLuz, moldeLuz.transform.parent);
            mk.name = "Marcador_" + p.id;
            float y = Mathf.Max(pos.y, Suelo(pos.x, pos.z)) + (p.tipo == PuntoHerramienta.Tipo.FotoDron ? 0.5f : 1.4f);
            mk.transform.position = new Vector3(pos.x, y, pos.z);
            foreach (Collider col in mk.GetComponentsInChildren<Collider>()) col.enabled = false;
            p.marcador = mk;
            mk.SetActive(false);
        }
    }

    /// Crea un punto nuevo y limpio (sin copiar el objeto de la escena, que puede tener
    /// otras funciones encima: pista para examinar, punto del dron, etc.).
    void Clonar(string origen, string id, int nivel, int numero, string accion, Vector3? donde, float radio = -1f,
                PuntoHerramienta.Tipo? tipo = null)
    {
        PuntoHerramienta o = null;
        foreach (PuntoHerramienta p in zonas.GetComponentsInChildren<PuntoHerramienta>(true))
        {
            if (p.id == origen && o == null) o = p;
            if (moldeLuz == null && p.marcador != null) moldeLuz = p.marcador;
        }
        if (o == null) { Debug.LogWarning("No encontré el punto " + origen); return; }

        Vector3 pos = donde ?? o.transform.position;
        GameObject g = new GameObject("Punto_" + id);
        g.transform.SetParent(o.transform.parent != null ? o.transform.parent : zonas, true);
        g.transform.position = pos;
        PuntoHerramienta c = g.AddComponent<PuntoHerramienta>();
        c.tipo = tipo ?? o.tipo;
        c.id = id; c.nivel = nivel; c.numero = numero; c.accion = accion;
        c.radio = radio > 0f ? radio : Mathf.Max(o.radio, 3f);
        c.duracion = o.duracion > 0f ? o.duracion : 1.5f;

        // su propia luz dorada, siempre sobre el suelo (aunque el punto esté bajo el agua)
        if (moldeLuz != null)
        {
            GameObject mk = Instantiate(moldeLuz, g.transform.parent);
            mk.name = "Marcador_" + id;
            float y = Mathf.Max(pos.y, Suelo(pos.x, pos.z)) + (c.tipo == PuntoHerramienta.Tipo.FotoDron ? 0.5f : 1.4f);
            mk.transform.position = new Vector3(pos.x, y, pos.z);
            foreach (Collider col in mk.GetComponentsInChildren<Collider>()) col.enabled = false;
            c.marcador = mk;
            mk.SetActive(false);
        }
    }

    /// La piscigranja tiene 4 estanques: si el cuarto no tiene escáner, se lo pone (copiando al primero).
    void CrearEscanerCuartoEstanque()
    {
        PuntoHerramienta uno = null;
        foreach (PuntoHerramienta p in zonas.GetComponentsInChildren<PuntoHerramienta>(true))
        {
            if (p.id == "Estanque_4") return;
            if (p.id == "Estanque_1") uno = p;
        }
        Transform est = Buscar("Estanque_4");
        if (est == null || uno == null) return;
        Transform agua = est.Find("Agua_Estanque");
        GameObject donde = agua != null ? agua.gameObject : est.gameObject;
        PuntoHerramienta n = donde.AddComponent<PuntoHerramienta>();
        n.tipo = PuntoHerramienta.Tipo.Escanear; n.id = "Estanque_4"; n.nivel = 2; n.numero = 3;
        n.accion = "escanear el estanque 4"; n.radio = uno.radio; n.duracion = uno.duracion;
        if (uno.marcador != null)
        {
            GameObject m = Instantiate(uno.marcador, uno.marcador.transform.parent);
            m.name = "Marcador_Escaner_4";
            m.transform.position = donde.transform.position + Vector3.up * 0.6f;
            n.marcador = m;
        }
    }

    Objetivo Obj(string tipo, string texto, int necesarios = 1, bool opcional = false)
    {
        Objetivo o = new Objetivo(tipo, texto, necesarios, opcional);
        Objetivos.Add(o);
        return o;
    }

    void CrearObjetivos(int n, MarcadorNivel m)
    {
        switch (n)
        {
            case 1:
                Obj("hablar", "Habla con Mama Rosa en el pueblo").Lugar("Rosa", Buscar("Rosa"))
                    .Pista("Sigue la flecha dorada. Cuando estés cerca, pulsa [E].");
                Obj("hablar", "Visita a Taita Teodoro en su casa").Lugar("Teodoro", Buscar("Teodoro"))
                    .Pista("Entra a su casa y pulsa [E] junto a él.");
                Obj("pista", "Examina el mapa de caminos antiguos").Lugar("pista_mapa_caminos", Pista("pista_mapa_caminos"))
                    .Pista("Busca el objeto que brilla y pulsa [E].");
                break;
            case 2:
                Obj("hablar", "Habla con el Ing. Remy en la piscigranja").Lugar("Remy", Buscar("Remy"))
                    .Pista("Está junto a los estanques. Acércate y pulsa [E].");
                Obj("escanear", "Escanea los 4 estanques con Chalwa", 4)
                    .Lugar("Estanque_1", Punto("Estanque_1")).Lugar("Estanque_2", Punto("Estanque_2"))
                    .Lugar("Estanque_3", Punto("Estanque_3")).Lugar("Estanque_4", Punto("Estanque_4"))
                    .Pista("Pulsa [Q] para volar con Chalwa. Ponte ENCIMA de cada estanque y pulsa [F].");
                break;
            case 3:
                Obj("atrapar", "¡Atrapa a Ocín, el ladrón de muestras!").Lugar("ocin", ocin != null ? ocin.transform : null)
                    .Pista("Sigue sus huellas verdes. Cuando diga \"¡Uf!\", está cansado: ¡corre con [Shift]!");
                TiempoRestante = 150f / Mathf.Max(0.8f, Dificultad);
                break;
            case 4:
                Obj("hablar", "Habla con el Ing. Remy").Lugar("Remy", Buscar("Remy")).Pista("Acércate y pulsa [E].");
                Obj("muestra", "Toma 3 muestras del río", 3).Pista("Párate en cada luz dorada del río y mantén [F].")
                    .Lugar("muestra_1", Punto("muestra_1")).Lugar("muestra_2", Punto("muestra_2")).Lugar("muestra_3", Punto("muestra_3"));
                break;
            case 5:
                Obj("dron", "Toma el control de Chalwa, el dron").Lugar("on", dron != null ? dron.transform : null)
                    .Pista("Acércate al dron y pulsa [Q].");
                Obj("foto", "Fotografía la tubería oculta con el dron").Lugar("tuberia_dron", Punto("tuberia_dron"))
                    .Pista("Vuela hasta la luz dorada y mantén [F]. Espacio sube, C baja.");
                break;
            case 6:
                Obj("hablar", "Escucha a Doña Maruja y a Don Hilario", 2).Lugar("Maruja", Buscar("Maruja")).Lugar("Hilario", Buscar("Hilario"))
                    .Pista("Acércate a cada uno y pulsa [E].");
                Obj("entrevista", "Responde la entrevista de Radio Pariahuanca").Lugar("ok", Buscar("Lucho"))
                    .Pista("Habla con Lucho [E] y elige respuestas honestas.");
                break;
            case 7:
                Obj("hablar", "Encuentra a Marco Inko en el bosque").Lugar("Marco", Buscar("Marco"))
                    .Pista("Si un encapuchado muestra \"?\", aléjate o escóndete.");
                break;
            case 8:
                Obj("foto", "Fotografía las 3 pruebas", 3).Pista("No pises la luz amarilla de los vigías. Escóndete en los arbustos con flores y espera a que pasen.")
                    .Lugar("pista_bidones", Punto("pista_bidones")).Lugar("pista_tuberia", Punto("pista_tuberia")).Lugar("pista_libro_cuentas", Punto("pista_libro_cuentas"));
                break;
            case 9:
                TiempoRestante = 120f / Mathf.Max(0.8f, Dificultad);
                break;
            case 10:
                Obj("sanar", "Sana el río: barrera, canal, filtro y totora", 4).Pista("Ve a cada luz dorada en orden y mantén [F].")
                    .Lugar("sanar_1", Punto("sanar_1")).Lugar("sanar_2", Punto("sanar_2")).Lugar("sanar_3", Punto("sanar_3")).Lugar("sanar_4", Punto("sanar_4"));
                Obj("audiencia", "Presenta tus pruebas a la Fiscal Elena Armey").Lugar("ok", Buscar("Fiscal")).Pista("Acércate a la fiscal y pulsa [E].");
                break;
            case 11:
                Obj("hablar", "Habla con el Ing. Remy").Lugar("Remy", Buscar("Remy")).Pista("Acércate y pulsa [E].");
                Obj("muestra", "Toma 3 muestras nuevas frente a testigos", 3).Pista("Párate en cada luz dorada del río y mantén [F]. ¡Esquiva la luz amarilla de los vigías!")
                    .Lugar("apelacion_1", Punto("apelacion_1")).Lugar("apelacion_2", Punto("apelacion_2")).Lugar("apelacion_3", Punto("apelacion_3"));
                break;
            case 12:
                Obj("atrapar", "¡Atrapa a Ocín y recupera el disco duro!").Lugar("ocin", ocin != null ? ocin.transform : null)
                    .Pista("Es de noche: sigue sus huellas verdes que brillan. Cuando diga \"¡Uf!\", ¡corre con [Shift]!");
                Obj("hablar", "Lleva el disco duro al Ing. Remy").Lugar("Remy", Buscar("Remy")).Pista("Sigue la flecha dorada hasta la piscigranja y pulsa [E].");
                TiempoRestante = 160f / Mathf.Max(0.8f, Dificultad);
                break;
            case 13:
                Obj("dron", "Toma el control de Chalwa, el dron").Lugar("on", dron != null ? dron.transform : null)
                    .Pista("Acércate al dron y pulsa [Q].");
                Obj("foto", "Fotografía desde el aire: bidones, oficina y camiones", 3)
                    .Lugar("cielo_1", Punto("cielo_1")).Lugar("cielo_2", Punto("cielo_2")).Lugar("cielo_3", Punto("cielo_3"))
                    .Pista("Vuela hasta cada luz dorada y mantén [F]. No te alejes mucho: Chalwa pierde la señal.");
                break;
            case 14:
                Obj("hablar", "Avisa a 3 familias: ¡la presa puede romperse!", 3)
                    .Lugar("Rosa", Buscar("Rosa")).Lugar("Teodoro", Buscar("Teodoro")).Lugar("Hilario", Buscar("Hilario"))
                    .Pista("Corre con [Shift] hasta cada uno y pulsa [E]. ¡Mira el reloj!");
                TiempoRestante = 170f / Mathf.Max(0.8f, Dificultad);
                break;
            case 15:
                Obj("hablar", "Escucha a Don Hilario y a Juanita", 2).Lugar("Hilario", Buscar("Hilario")).Lugar("Juanita", Buscar("Juanita"))
                    .Pista("Acércate a cada uno y pulsa [E].");
                Obj("entrevista", "Gana el debate en Radio Pariahuanca").Lugar("ok", Buscar("Lucho"))
                    .Pista("Habla con Lucho [E]. Responde con pruebas y calma: necesitas 70 % de confianza.");
                break;
            case 16:
                Obj("foto", "Fotografía los 3 documentos secretos", 3)
                    .Lugar("secreto_1", Punto("secreto_1")).Lugar("secreto_2", Punto("secreto_2")).Lugar("secreto_3", Punto("secreto_3"))
                    .Pista("Todos los vigías están despiertos. Escóndete en los arbustos con flores y avanza cuando pase su luz.");
                break;
            case 17:
                Obj("sanar", "Sana el río: barrera, canal, filtro y totora", 4).Pista("Ve a cada luz dorada en orden y mantén [F].")
                    .Lugar("sanar_1", Punto("sanar_1")).Lugar("sanar_2", Punto("sanar_2")).Lugar("sanar_3", Punto("sanar_3")).Lugar("sanar_4", Punto("sanar_4"));
                Obj("muestra", "Suelta truchitas en 4 lugares del río", 4)
                    .Lugar("soltar_1", Punto("soltar_1")).Lugar("soltar_2", Punto("soltar_2")).Lugar("soltar_3", Punto("soltar_3")).Lugar("soltar_4", Punto("soltar_4"))
                    .Pista("Párate en cada luz dorada junto al agua y mantén [F].");
                break;
            case 19:
                Obj("hablar", "Habla con Mama Rosa: ¡hay pachamanca!").Lugar("Rosa", Buscar("Rosa")).Pista("Acércate a Mama Rosa y pulsa [E].");
                Obj("muestra", "Recoge papas, choclos, habas y leña", 4)
                    .Lugar("cosecha_1", Punto("cosecha_1")).Lugar("cosecha_2", Punto("cosecha_2")).Lugar("cosecha_3", Punto("cosecha_3")).Lugar("cosecha_4", Punto("cosecha_4"))
                    .Pista("Están en las chacras alrededor del pueblo. Párate en cada luz dorada y mantén [F].");
                Obj("hablar", "Invita a 3 vecinos a la cena", 3)
                    .Lugar("Hilario", Buscar("Hilario")).Lugar("Lucho", Buscar("Lucho")).Lugar("Teodoro", Buscar("Teodoro"))
                    .Pista("Invita a Don Hilario, a Lucho y a Taita Teodoro [E].");
                break;
            case 20:
                Obj("hablar", "Conversa con 4 amigos en la cena", 4)
                    .Lugar("Rosa", Buscar("Rosa")).Lugar("Teodoro", Buscar("Teodoro")).Lugar("Remy", Buscar("Remy")).Lugar("Juanita", Buscar("Juanita"))
                    .Pista("Todos están en la mesa. Acércate a Mama Rosa, Taita Teodoro, Remy y Juanita y pulsa [E].");
                break;
            case 18:
                Obj("hablar", "Reúne a 3 testigos del pueblo", 3)
                    .Lugar("Rosa", Buscar("Rosa")).Lugar("Teodoro", Buscar("Teodoro")).Lugar("Juanita", Buscar("Juanita"))
                    .Pista("Habla con Mama Rosa, Taita Teodoro y Juanita [E].");
                Obj("audiencia", "Gran audiencia final ante la Fiscal").Lugar("ok", Buscar("Fiscal"))
                    .Pista("Ve al local comunal, habla con la fiscal [E] y elige las 3 pruebas verdaderas.");
                break;
        }

        if (n != 10 && n != 18 && m != null && m.meta != null)
        {
            string meta = n == 7 ? "Llega al borde del campamento sin que te atrapen"
                        : n == 9 || n == 16 ? "¡Escapa al bosque sin que te atrapen!"
                        : n == 14 ? "¡Corre al refugio del local comunal!"
                        : n == 19 ? "Lleva todo a la mesa de la plaza"
                        : n == 20 ? "Ve a la cabecera de la mesa y haz el brindis"
                        : "Entra al círculo de luz dorada (la meta)";
            Obj("meta", meta).Lugar(n.ToString(), m.meta).Pista("Sigue la flecha dorada hasta el anillo de luz.");
        }

        // Ficha del río de este nivel (opcional, da una estrella)
        string idFicha = "ficha_" + n.ToString("00");
        Objetivo f = Obj("ficha", "Extra: busca la moneda dorada", 1, true).Lugar(idFicha, Pista(idFicha));
        if (TieneFicha(idFicha)) f.hechos = 1;
    }

    public Objetivo Actual
    {
        get
        {
            foreach (Objetivo o in Objetivos) if (!o.opcional && !o.Completo) return o;
            return null;
        }
    }

    /// A dónde apunta la flecha guía.
    public Transform LugarObjetivo()
    {
        if (!Jugando) return null;
        Objetivo a = Actual;
        Vector3 desde = valeria != null ? valeria.transform.position : Vector3.zero;
        if (a != null && a.tipo == "sanar")
        {
            Transform paso = Punto("sanar_" + SiguienteSanacion);   // la flecha va al paso que toca
            if (paso != null) return paso;
        }
        return a != null ? a.LugarPendiente(desde) : null;
    }

    // =====================================================================
    // EVENTOS (los envían Valeria, la herramienta, Ocín, el dron, la meta...)
    // =====================================================================
    /// Todos los componentes T dentro de Zonas_del_Valle (también los desactivados).
    public static T[] EnValle<T>() where T : Component
    {
        GameObject z = GameObject.Find("Zonas_del_Valle");
        return z != null ? z.GetComponentsInChildren<T>(true) : new T[0];
    }

    public static void Evento(string tipo, string detalle)
    {
        if (I != null) I.Recibir(tipo, detalle ?? "");
    }

    void Recibir(string tipo, string detalle)
    {
        if (!Jugando) return;
        if (tipo == "meta" && detalle != Nivel.ToString()) return;   // la meta de otro nivel
        Objetivo actual = Actual;

        if (tipo == "meta" && actual != null && actual.tipo != "meta")
        {
            if (detalle == Nivel.ToString()) ui.Aviso("Todavía te falta: " + actual.texto, UIFabrica.Oro);
            return;
        }

        bool avanzo = false;
        foreach (Objetivo o in Objetivos)
        {
            if (o != actual && !o.opcional) continue;
            if (o.Recibir(tipo, detalle))
            {
                avanzo = true;
                if (o.Completo) ui.Aviso("¡Listo!  " + o.texto, o.opcional ? UIFabrica.Oro : UIFabrica.Turquesa);
                else ui.Aviso(o.texto + "  " + o.hechos + "/" + o.necesarios, UIFabrica.Crema);
            }
        }
        if (!avanzo) return;
        Sonar(sfxCorrecto, 0.6f);
        Objetivo siguiente = Actual;
        if (siguiente != null && siguiente != actual)
        {
            ui.Aviso("Ahora: " + siguiente.texto, UIFabrica.Oro);
            if (Nivel == 2 && siguiente.tipo == "escanear" && dron != null && valeria != null)
            {
                dron.dueno = valeria.transform;   // Remy le presta a Chalwa
                ui.Aviso("Remy te presta a Chalwa. Pulsa [Q] para volar con él.", UIFabrica.Turquesa);
            }
        }
        if (Actual == null)
        {
            if (Nivel == 20) StartCoroutine(CenaFinal());
            else if (Nivel != 18) StartCoroutine(Completar());
        }
    }

    // =====================================================================
    // INTERACCIÓN (E): qué pasa al hablar, examinar o recoger
    // =====================================================================
    public void Interactuar(Interactuable it)
    {
        if (it == null || !Jugando) return;

        switch (it.tipo)
        {
            case Interactuable.Tipo.Ficha:
                PlayerPrefs.SetInt("ficha_" + it.id, 1);
                Sonar(sfxFicha != null ? sfxFicha : sfxCorrecto);
                int num = TotalFichas;
                ui.Dialogo(it.titulo, new[] { it.texto }, UIFabrica.Oro, "FICHA DEL RÍO  " + num + "/" + DatosJuego.TotalNiveles, null);
                it.Usar();
                Evento("ficha", it.id);
                Logro("primera_ficha");
                if (num >= DatosJuego.TotalNiveles) Logro("todas_fichas");
                break;

            case Interactuable.Tipo.Pista:
                Sonar(sfxMuestra);
                ui.Dialogo(it.titulo, new[] { it.texto }, UIFabrica.Turquesa, "PISTA", () => { it.usado = true; Evento("pista", it.id); });
                break;

            default:
                string nombre = it.gameObject.name;
                Objetivo a = Actual;
                if ((Nivel == 6 || Nivel == 15) && nombre.Contains("Lucho") && a != null && a.tipo == "entrevista") { EmpezarEntrevista(); return; }
                if ((Nivel == 10 || Nivel == 18) && nombre.Contains("Fiscal") && a != null && a.tipo == "audiencia")
                {
                    // en la gran audiencia la fiscal habla primero
                    string[] antes = Nivel == 18 ? new[] { "Doctora Ríos, esta es la audiencia final. Sus testigos ya están aquí.", "V:Traigo nuevas pruebas, fiscal: muestras con testigos, fotos del dron y los documentos secretos.", "Entonces preséntelas. Elija bien: solo las verdaderas cuentan." } : null;
                    if (antes != null) ui.Dialogo("Fiscal Elena Armey", antes, ColorPersonaje(nombre), "", EmpezarAudiencia);
                    else EmpezarAudiencia();
                    return;
                }
                string[] paginas = DatosJuego.Dialogo(Nivel, nombre);
                if (paginas == null) paginas = new[] { string.IsNullOrEmpty(it.texto) ? "..." : it.texto, DatosJuego.RespuestaValeria };
                string quien = string.IsNullOrEmpty(it.personaje) ? it.titulo : it.personaje;
                ui.Dialogo(quien, paginas, ColorPersonaje(nombre), "", () => Evento("hablar", nombre));
                break;
        }
    }

    static Color ColorPersonaje(string n)
    {
        if (n.Contains("Rosa")) return new Color(0.95f, 0.45f, 0.5f);
        if (n.Contains("Teodoro")) return new Color(0.85f, 0.6f, 0.35f);
        if (n.Contains("Remy")) return new Color(0.4f, 0.7f, 1f);
        if (n.Contains("Marco")) return new Color(0.45f, 0.85f, 0.45f);
        if (n.Contains("Fiscal")) return new Color(0.6f, 0.7f, 1f);
        if (n.Contains("Juvall")) return new Color(0.75f, 0.75f, 0.75f);
        if (n.Contains("Lucho")) return new Color(1f, 0.55f, 0.35f);
        return UIFabrica.Turquesa;
    }

    // ---------- nivel 6: entrevista ----------
    void EmpezarEntrevista()
    {
        Confianza = 30f;
        ui.Entrevista(Nivel == 15 ? DatosJuego.Debate : DatosJuego.Entrevista, final =>
        {
            Confianza = Mathf.Clamp(final, 0, 100);
            PlayerPrefs.SetInt("confianza", Mathf.Max(PlayerPrefs.GetInt("confianza", 0), Mathf.RoundToInt(Confianza)));
            if (Confianza >= 70f)
            {
                if (Confianza >= 100f) Logro("voz_pueblo");
                ui.Aviso("¡El pueblo confía en ti! Confianza " + Mathf.RoundToInt(Confianza) + " %", UIFabrica.Turquesa);
                Evento("entrevista", "ok");
            }
            else
            {
                Sonar(sfxIncorrecto);
                ui.Aviso("Confianza " + Mathf.RoundToInt(Confianza) + " %. Necesitas 70 %: habla otra vez con Lucho.", UIFabrica.Rojo);
            }
        });
    }

    // ---------- nivel 10: primera audiencia · nivel 18: gran audiencia y final ----------
    void EmpezarAudiencia()
    {
        if (Nivel == 10)
        {
            ui.Audiencia(DatosJuego.Pruebas, correctas =>
            {
                if (correctas >= 2)
                {
                    ui.Aviso("¡La fiscal abre el caso! Pero el abogado de la minera ya prepara una apelación...", UIFabrica.Oro);
                    Evento("audiencia", "ok");
                }
                else
                {
                    Sonar(sfxIncorrecto);
                    ui.Aviso("La fiscal no aceptó esas pruebas. Piensa cuáles son reales y vuelve a hablar con ella.", UIFabrica.Rojo);
                }
            });
            return;
        }
        ui.Audiencia(DatosJuego.PruebasFinales, correctas =>
        {
            int fichas = TotalFichas;
            int final = correctas >= 3 && fichas >= 13 ? 0 : correctas >= 2 ? 1 : 2;
            terminado = true;
            ActivarJuego(false);
            int est = 1 + (vidasPerdidas == 0 ? 1 : 0) + (TieneFicha("ficha_" + Nivel.ToString("00")) ? 1 : 0);
            Guardar(Nivel, est);
            if (final == 0) Logro("rio_sanado");
            Sonar(final == 0 ? sfxRioSanado : sfxNivelCompletado);
            if (MundoVivo.I != null && valeria != null) MundoVivo.I.Celebrar(valeria.transform.position);
            Musica(musFinal);
            ui.Final(final, correctas, fichas);
        });
    }

    // ---------- nivel 10: sanar el río por pasos ----------
    public void Sanar(PuntoHerramienta p)
    {
        if (p.numero != SiguienteSanacion)
        {
            string[] pasos = { "", "la barrera de piedras", "el canal de desvío", "el filtro de carbón", "la totora" };
            int s = Mathf.Clamp(SiguienteSanacion, 1, 4);
            ui.Aviso("Así no funciona: primero va " + pasos[s] + ".", UIFabrica.Rojo);
            Sonar(sfxIncorrecto);
            CalidadAgua = Mathf.Max(0f, CalidadAgua - 5f);
            return;
        }
        p.Completar();
        PonerLetreroObra(p);
        SiguienteSanacion++;
        LucesSanar();
        CalidadAgua = Mathf.Min(100f, CalidadAgua + 22.5f);
        Evento("sanar", p.id);
        if (SiguienteSanacion > 4)
        {
            rioSanado = true;
            CalidadAgua = 100f;
            if (rio != null) rio.Sanar();
            foreach (ParticleSystem ps in niebla) if (ps != null) ps.Stop();
            Sonar(sfxRioSanado);
            ui.Aviso(Nivel == 17 ? "¡EL RÍO ESTÁ SANANDO! Ahora suelta las truchitas." : "¡EL RÍO ESTÁ SANANDO! Ahora presenta tus pruebas a la Fiscal.", UIFabrica.Agua);
        }
    }

    static readonly string[,] Obras =
    {
        { "", "" },
        { "Barrera de piedras", "Frena el agua sucia que baja del cerro" },
        { "Canal de desvío", "Lleva el agua contaminada lejos del río" },
        { "Filtro de carbón", "Atrapa el veneno que queda en el agua" },
        { "Totora en las orillas", "Sus raíces limpian el agua y protegen la orilla" },
    };

    void PonerLetreroObra(PuntoHerramienta p)
    {
        if (p == null || p.alCompletar == null || MundoVivo.I == null) return;
        int k = Mathf.Clamp(p.numero, 1, 4);
        MundoVivo.I.Letrero(p.alCompletar.transform, Obras[k, 0], Obras[k, 1], 2.6f);
    }

    /// Solo brilla la luz del paso que toca (barrera → canal → filtro → totora).
    void LucesSanar()
    {
        foreach (PuntoHerramienta p in puntos)
        {
            if (p == null || p.tipo != PuntoHerramienta.Tipo.Sanar || p.marcador == null) continue;
            p.marcador.SetActive(p.enabled && !p.Hecho && p.numero == SiguienteSanacion);
        }
    }

    // =====================================================================
    // VIDAS, FALLAR Y COMPLETAR
    // =====================================================================
    public void PerderVida(string motivo)
    {
        if (!Jugando) return;
        Vidas--; vidasPerdidas++;
        Sonar(sfxDano);
        ui.Dano();
        if (Vidas <= 0) { Fallar(motivo); return; }
        ui.Aviso(motivo + "  (te quedan " + Vidas + (Vidas == 1 ? " vida)" : " vidas)"), UIFabrica.Rojo);
        if (valeria != null) valeria.Reaparecer();
        if (traje != null) traje.Recargar();
    }

    /// Respuesta equivocada: en fácil no quita vida.
    public void Equivocacion(string motivo)
    {
        Sonar(sfxIncorrecto);
        if (PlayerPrefs.GetInt("dificultad", 1) == 0) { ui.Aviso(motivo, UIFabrica.Rojo); return; }
        Vidas--; vidasPerdidas++;
        ui.Dano();
        if (Vidas <= 0) Fallar(motivo);
        else ui.Aviso(motivo + "  (te quedan " + Vidas + (Vidas == 1 ? " vida)" : " vidas)"), UIFabrica.Rojo);
    }

    void Fallar(string motivo)
    {
        terminado = true;
        alarma.Stop();
        ActivarJuego(false);
        Sonar(sfxPerder);
        ui.Perdiste(motivo);
    }

    IEnumerator Completar()
    {
        terminado = true;
        alarma.Stop();
        int est = 1 + (vidasPerdidas == 0 ? 1 : 0) + (TieneFicha("ficha_" + Nivel.ToString("00")) ? 1 : 0);
        Guardar(Nivel, est);
        if (Nivel == 7 && vidasPerdidas == 0) Logro("sin_ser_visto");
        if (Nivel == 14 && vidasPerdidas == 0) Logro("tormenta");
        // pruebas nuevas para la gran audiencia final
        if (Nivel == 11) PlayerPrefs.SetInt("prueba_muestras_testigos", 1);
        if (Nivel == 13) PlayerPrefs.SetInt("prueba_fotos_dron", 1);
        if (Nivel == 16) PlayerPrefs.SetInt("prueba_libro_secreto", 1);

        // pequeña celebración: lluvia de luces, cartel y la cámara gira alrededor de Valeria
        if (valeria != null) valeria.bloqueado = true;
        if (camara != null) camara.enabled = false;
        if (dron != null) dron.SoltarControl();
        Sonar(sfxNivelCompletado);
        ui.Celebrar("¡NIVEL COMPLETADO!", DatosJuego.NombresNiveles[Nivel], est);
        if (MundoVivo.I != null && valeria != null)
        {
            MundoVivo.I.Celebrar(valeria.transform.position);
            MundoVivo.I.Fuegos(valeria.transform.position + valeria.transform.forward * 18f, 3.5f);
        }
        if (MundoVivo.I != null) MundoVivo.I.MostrarMeta(null);
        Vector3 pieValeria = valeria != null ? valeria.transform.position : Vector3.zero;
        Camera c = Camera.main;
        if (c != null && valeria != null)
        {
            Vector3 centro = valeria.transform.position + Vector3.up * 1.2f;
            Vector3 desde = c.transform.position - centro; desde.y = 0f;
            float ang = Mathf.Atan2(desde.x, desde.z);
            float t = 0f;
            while (t < 3.2f)
            {
                t += Time.unscaledDeltaTime;
                float a = ang + t * 0.6f;
                float r = Mathf.Lerp(5.5f, 3.8f, Mathf.SmoothStep(0f, 1f, t / 3.2f));
                Vector3 pos = centro + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r + Vector3.up * Mathf.Lerp(1.6f, 0.9f, t / 3.2f);
                c.transform.position = Vector3.Lerp(c.transform.position, pos, Time.unscaledDeltaTime * 4f);
                c.transform.rotation = Quaternion.Slerp(c.transform.rotation, Quaternion.LookRotation(centro - c.transform.position), Time.unscaledDeltaTime * 6f);
                // Valeria salta de alegría
                if (t < 1.8f) valeria.transform.position = pieValeria + Vector3.up * Mathf.Abs(Mathf.Sin(t * 7f)) * 0.35f;
                else valeria.transform.position = pieValeria;
                yield return null;
            }
            valeria.transform.position = pieValeria;
        }
        else yield return new WaitForSecondsRealtime(2.5f);
        ActivarJuego(false);
        ui.NivelCompletado(Nivel, DatosJuego.NombresNiveles[Nivel], est, vidasPerdidas, TieneFicha("ficha_" + Nivel.ToString("00")));
    }

    // ---------- nivel 20: el gran final ----------
    IEnumerator CenaFinal()
    {
        terminado = true;
        int est = 1 + (vidasPerdidas == 0 ? 1 : 0) + (TieneFicha("ficha_20") ? 1 : 0);
        Guardar(20, est);
        Logro("fiesta");
        if (valeria != null) valeria.bloqueado = true;
        if (camara != null) camara.enabled = false;
        Sonar(sfxRioSanado != null ? sfxRioSanado : sfxNivelCompletado);
        Musica(musFinal);
        if (MundoVivo.I != null)
        {
            MundoVivo.I.MostrarMeta(null);
            MundoVivo.I.Fuegos(centroCena + new Vector3(0f, 0f, 14f), 14f);
            MundoVivo.I.Celebrar(centroCena + Vector3.up * 0.8f);
        }
        ui.Celebrar("¡GRACIAS POR SALVAR EL YURACYACU!", "Hasta la Última Trucha", est);
        // todos brincan de alegría alrededor de la mesa mientras la cámara gira
        var base_ = new Dictionary<Transform, Vector3>();
        foreach (Transform t in sentados) if (t != null) base_[t] = t.position;
        if (valeria != null) base_[valeria.transform] = valeria.transform.position;
        Camera c = Camera.main;
        float tiempo = 0f;
        bool segundoCartel = false;
        while (tiempo < 10f)
        {
            tiempo += Time.unscaledDeltaTime;
            int k = 0;
            foreach (var par in base_)
            {
                float fase = k++ * 0.7f;
                par.Key.position = par.Value + Vector3.up * Mathf.Max(0f, Mathf.Sin(tiempo * 5f + fase)) * 0.3f;
            }
            if (c != null)
            {
                float a = tiempo * 0.35f;
                Vector3 objetivo = centroCena + new Vector3(Mathf.Sin(a) * 10f, 4.5f + Mathf.Sin(tiempo * 0.4f), Mathf.Cos(a) * 10f);
                c.transform.position = Vector3.Lerp(c.transform.position, objetivo, Time.unscaledDeltaTime * 2f);
                c.transform.rotation = Quaternion.Slerp(c.transform.rotation, Quaternion.LookRotation(centroCena + Vector3.up * 1.5f - c.transform.position), Time.unscaledDeltaTime * 3f);
            }
            if (tiempo > 3.6f && !segundoCartel) { segundoCartel = true; ui.Celebrar("EL AGUA ES VIDA", "Gracias por jugar", est); }
            yield return null;
        }
        foreach (var par in base_) par.Key.position = par.Value;
        ActivarJuego(false);
        IrAlMenu();
        ui.Creditos();
    }

    public void SiguienteNivel()
    {
        if (Nivel < DatosJuego.TotalNiveles) IniciarNivel(Nivel + 1);
        else IrAlMenu();
    }

    void Guardar(int n, int estrellas)
    {
        if (estrellas > Estrellas(n)) PlayerPrefs.SetInt("estrellas_" + n, estrellas);
        if (n + 1 > PlayerPrefs.GetInt("nivel_max", 1)) PlayerPrefs.SetInt("nivel_max", Mathf.Min(DatosJuego.TotalNiveles, n + 1));
        if (TotalEstrellas >= EstrellasMax) Logro("perfecto");
        PlayerPrefs.Save();
    }

    public void Logro(string id)
    {
        if (PlayerPrefs.GetInt("logro_" + id, 0) == 1) return;
        PlayerPrefs.SetInt("logro_" + id, 1);
        for (int i = 0; i < DatosJuego.Logros.GetLength(0); i++)
            if (DatosJuego.Logros[i, 0] == id) ui.Logro(DatosJuego.Logros[i, 1]);
    }

    public void BorrarProgreso()
    {
        float vg = PlayerPrefs.GetFloat("vol_general", 0.9f), vm = PlayerPrefs.GetFloat("vol_musica", 0.6f);
        int d = PlayerPrefs.GetInt("dificultad", 1);
        PlayerPrefs.DeleteAll();
        PlayerPrefs.SetFloat("vol_general", vg); PlayerPrefs.SetFloat("vol_musica", vm); PlayerPrefs.SetInt("dificultad", d);
        PlayerPrefs.Save();
    }

    // =====================================================================
    // CADA CUADRO
    // =====================================================================
    void Update()
    {
        float volM = PlayerPrefs.GetFloat("vol_musica", 0.6f);
        musicaA.volume = Mathf.MoveTowards(musicaA.volume, usandoA ? volM : 0f, Time.unscaledDeltaTime * 0.6f);
        musicaB.volume = Mathf.MoveTowards(musicaB.volume, usandoA ? 0f : volM, Time.unscaledDeltaTime * 0.6f);

        if (EnMenu) { VueloDeMenu(); return; }
        if (!Jugando) return;

        if (TiempoRestante > 0f)
        {
            TiempoRestante -= Time.deltaTime;
            if (TiempoRestante <= 0f)
            {
                TiempoRestante = 0f;
                Fallar(Nivel == 3 ? "Ocín escapó con tus muestras."
                     : Nivel == 12 ? "Ocín escapó con el disco duro."
                     : Nivel == 14 ? "La presa se rompió antes de que avisaras a todos."
                     : "Se acabó el tiempo.");
            }
        }
    }

    float angMenu;

    void VueloDeMenu()
    {
        Camera c = Camera.main;
        Terrain t = Terrain.activeTerrain;
        if (c == null || t == null) return;

        // la cámara gira despacio alrededor de Valeria; ella queda a la derecha de la pantalla
        if (valeria != null)
        {
            angMenu += Time.unscaledDeltaTime * 0.12f;
            Vector3 v = valeria.transform.position;
            Vector3 cabeza = v + Vector3.up * 1.3f;
            Vector3 dir = new Vector3(Mathf.Sin(angMenu), 0f, Mathf.Cos(angMenu));
            float dist = 6.5f;
            Vector3 desde = cabeza + dir * dist + Vector3.up * 1.2f;
            if (Physics.Linecast(cabeza, desde, out RaycastHit h, ~0, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(valeria.transform))
                desde = Vector3.Lerp(cabeza, h.point, 0.85f);
            Vector3 alCentro = cabeza - desde; alCentro.y = 0f;
            Vector3 derecha = Vector3.Cross(Vector3.up, alCentro.normalized);
            Vector3 punto = cabeza - derecha * 2.4f;
            c.transform.position = Vector3.Lerp(c.transform.position, desde, Time.unscaledDeltaTime * 2.5f);
            c.transform.rotation = Quaternion.Slerp(c.transform.rotation, Quaternion.LookRotation(punto - c.transform.position), Time.unscaledDeltaTime * 3f);
            return;
        }
        Vector3 tam = t.terrainData.size;
        Vector3 centro = t.transform.position + new Vector3(tam.x * 0.45f, 25f, tam.z * 0.4f);
        float a = Time.unscaledTime * 0.035f;
        Vector3 pos = centro + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * tam.x * 0.38f + Vector3.up * 55f;
        c.transform.position = Vector3.Lerp(c.transform.position, pos, Time.unscaledDeltaTime * 0.8f);
        Quaternion mira = Quaternion.LookRotation(centro - c.transform.position);
        c.transform.rotation = Quaternion.Slerp(c.transform.rotation, mira, Time.unscaledDeltaTime * 1.2f);
    }

    // =====================================================================
    // AMBIENTE Y SONIDO
    // =====================================================================
    void AplicarMomento(MarcadorNivel.Momento m)
    {
        Material cielo = m == MarcadorNivel.Momento.Dia ? cieloDia : m == MarcadorNivel.Momento.Atardecer ? cieloAtardecer : cieloNoche;
        if (cielo != null) RenderSettings.skybox = cielo;
        if (sol != null)
        {
            switch (m)
            {
                case MarcadorNivel.Momento.Dia:
                    sol.intensity = 1.5f; sol.color = new Color(1f, 0.93f, 0.8f);
                    sol.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
                    break;
                case MarcadorNivel.Momento.Atardecer:
                    sol.intensity = 0.95f; sol.color = new Color(1f, 0.62f, 0.4f);
                    sol.transform.rotation = Quaternion.Euler(12f, -65f, 0f);
                    break;
                default:
                    sol.intensity = 1.1f; sol.color = new Color(0.55f, 0.7f, 1f);
                    sol.transform.rotation = Quaternion.Euler(38f, 150f, 0f);
                    break;
            }
        }
        RenderSettings.ambientIntensity = m == MarcadorNivel.Momento.Dia ? 1f : m == MarcadorNivel.Momento.Atardecer ? 0.85f : 0.5f;
        // luz del ambiente: cielo frío, horizonte suave y rebote cálido del suelo (las sombras no quedan grises)
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        switch (m)
        {
            case MarcadorNivel.Momento.Dia:
                RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.88f); RenderSettings.ambientEquatorColor = new Color(0.58f, 0.6f, 0.55f); RenderSettings.ambientGroundColor = new Color(0.34f, 0.3f, 0.2f); break;
            case MarcadorNivel.Momento.Atardecer:
                RenderSettings.ambientSkyColor = new Color(0.48f, 0.46f, 0.66f); RenderSettings.ambientEquatorColor = new Color(0.6f, 0.44f, 0.4f); RenderSettings.ambientGroundColor = new Color(0.28f, 0.2f, 0.18f); break;
            default:
                RenderSettings.ambientSkyColor = new Color(0.3f, 0.4f, 0.62f); RenderSettings.ambientEquatorColor = new Color(0.24f, 0.32f, 0.48f); RenderSettings.ambientGroundColor = new Color(0.08f, 0.1f, 0.14f); break;
        }
        // neblina: da profundidad a los cerros lejanos y un aire de misterio
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        switch (m)
        {
            case MarcadorNivel.Momento.Dia:
                RenderSettings.fogColor = new Color(0.72f, 0.8f, 0.88f); RenderSettings.fogDensity = 0.0032f; break;
            case MarcadorNivel.Momento.Atardecer:
                RenderSettings.fogColor = new Color(0.78f, 0.55f, 0.55f); RenderSettings.fogDensity = 0.0045f; break;
            default:
                RenderSettings.fogColor = new Color(0.09f, 0.15f, 0.26f); RenderSettings.fogDensity = 0.0065f; break;
        }
        DynamicGI.UpdateEnvironment();
    }

    public void Musica(AudioClip c)
    {
        if (c == null) return;
        AudioSource actual = usandoA ? musicaA : musicaB;
        if (actual.clip == c && actual.isPlaying) return;
        usandoA = !usandoA;
        AudioSource nueva = usandoA ? musicaA : musicaB;
        nueva.clip = c; nueva.volume = 0f; nueva.Play();
    }

    public void Sonar(AudioClip c, float vol = 1f)
    {
        if (c != null) efectos.PlayOneShot(c, vol);
    }
}

/// La meta de cada nivel: avisa al Juego cuando Valeria entra.
public class MetaNivel : MonoBehaviour
{
    public int numero;
    void OnTriggerEnter(Collider c)
    {
        if (c.CompareTag("Player")) Juego.Evento("meta", numero.ToString());
    }

    // si ya estaba adentro cuando terminó las tareas (por ejemplo, dentro de una casa)
    void OnTriggerStay(Collider c)
    {
        if (!c.CompareTag("Player") || Juego.I == null) return;
        Objetivo a = Juego.I.Actual;
        if (a != null && a.tipo == "meta") Juego.Evento("meta", numero.ToString());
    }
}
