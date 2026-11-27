// Hasta la Última Trucha – El cerebro del juego.
// Maneja los 10 niveles: objetivos, vidas, tiempo, día/atardecer/noche, música,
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
            CrearEscanerCuartoEstanque();
            puntos = zonas.GetComponentsInChildren<PuntoHerramienta>(true);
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
        if (MundoVivo.I != null) { MundoVivo.I.MostrarMeta(null); MundoVivo.I.PonerEscondites(null); }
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
        n = Mathf.Clamp(n, 1, 10);
        if (n == 1 && PlayerPrefs.GetInt("manual_visto", 0) == 0)
        {
            ui.MostrarManual(() => { PlayerPrefs.SetInt("manual_visto", 1); IniciarNivel(1); });
            return;
        }
        IniciarNivel(n);
    }

    public int NivelDesbloqueado => Mathf.Clamp(PlayerPrefs.GetInt("nivel_max", 1), 1, 10);
    public int Estrellas(int n) => PlayerPrefs.GetInt("estrellas_" + n, 0);
    public int TotalEstrellas { get { int s = 0; for (int i = 1; i <= 10; i++) s += Estrellas(i); return s; } }
    public static bool TieneFicha(string id) => PlayerPrefs.GetInt("ficha_" + id, 0) == 1;
    public int TotalFichas { get { int s = 0; for (int i = 1; i <= 10; i++) if (TieneFicha("ficha_" + i.ToString("00"))) s++; return s; } }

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
            valeria.Teletransportar(m.inicio.position + Vector3.up * 0.2f, MirandoA(m.inicio.position, m.meta != null ? m.meta.position : m.inicio.position + Vector3.forward));
        }
        if (kamil != null && valeria != null)
            kamil.transform.position = valeria.transform.position + valeria.transform.right * 1.3f;
        if (traje != null) traje.Reiniciar(n == 4);

        ActivarJuego(true);
        if (camara != null && valeria != null) camara.CambiarObjetivo(valeria.transform, 5.5f, 1.45f);
        Musica(n == 2 ? musTriste : (n == 3 || n >= 7 && n <= 9) ? musTension : n == 10 ? musFinal : musExploracion);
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
    static readonly int[] VigiasPorNivel = { 0, 0, 1, 0, 2, 0, 1, -1, -1, -1, 2 };
    static readonly float[] SuavidadPorNivel = { 1f, 1f, 0.55f, 1f, 0.6f, 1f, 0.65f, 0.8f, 0.72f, 0.9f, 0.65f };

    void PonerVigias(int n, MarcadorNivel m)
    {
        int cuantos = VigiasPorNivel[Mathf.Clamp(n, 0, 10)];
        float suave = SuavidadPorNivel[Mathf.Clamp(n, 0, 10)];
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
        if (activos > 0 && n <= 6)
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
            bool activo = tuerto ? (n == 8 || n == 9) : (n >= 7 && n <= 9);
            g.gameObject.SetActive(activo);
            if (activo) g.Reiniciar();
        }
        if (n == 9) GuardiaVigia.Alerta = 1.5f;

        // Ocín solo en el nivel 3
        if (ocin != null)
        {
            ocin.gameObject.SetActive(n == 3);
            if (n == 3) ocin.Reiniciar();
        }

        // Chalwa sigue a Valeria en el nivel 5; el resto del tiempo, a Remy
        if (dron != null)
        {
            dron.SoltarControl();
            dron.dueno = n == 5 && valeria != null ? valeria.transform : remy;
            if (n == 5 && marcadores.TryGetValue(5, out MarcadorNivel m5) && m5.inicio != null)
                dron.transform.position = m5.inicio.position + Vector3.up * 2f + Vector3.right * 2f;
        }

        // puntos de herramienta del nivel
        foreach (PuntoHerramienta p in puntos)
        {
            if (p == null) continue;
            bool activo = p.nivel == n;
            if (p.tipo == PuntoHerramienta.Tipo.Sanar && n != 10 && rioSanado) { p.Activar(false); continue; }
            if (p.tipo == PuntoHerramienta.Tipo.RecargaTraje && p.gameObject.activeSelf != activo) p.gameObject.SetActive(activo);
            p.Activar(activo);
            p.Reiniciar();
            if (!activo && p.tipo == PuntoHerramienta.Tipo.Sanar && rioSanado && p.alCompletar != null) p.alCompletar.SetActive(true);
        }

        // pistas y fichas
        foreach (Interactuable it in interactuables)
        {
            if (it == null) continue;
            if (it.tipo == Interactuable.Tipo.Ficha) it.gameObject.SetActive(!TieneFicha(it.id));
            else it.usado = false;
        }

        // el río: tóxico hasta que lo sanes en el nivel 10
        if (n == 10 && rioSanado)
        {
            rioSanado = false;
            RioToxico();
            if (rio != null) rio.Reiniciar();
        }
        CalidadAgua = rioSanado ? 100f : 10f;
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
        foreach (PuntoHerramienta p in puntos) if (p != null && p.id == id && p.nivel == Nivel) return p.transform;
        return null;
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
                    .Pista("Pulsa [C] para volar con Chalwa. Ponte ENCIMA de cada estanque y pulsa [F].");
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
                    .Pista("Acércate al dron y pulsa [C].");
                Obj("foto", "Fotografía la tubería oculta con el dron").Lugar("tuberia_dron", Punto("tuberia_dron"))
                    .Pista("Vuela hasta la luz dorada y mantén [F]. Espacio sube, Q baja.");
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
        }

        if (n != 10 && m != null && m.meta != null)
        {
            string meta = n == 7 ? "Llega al borde del campamento sin que te atrapen"
                        : n == 9 ? "¡Escapa al bosque antes de que te atrapen!"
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
                ui.Aviso("Remy te presta a Chalwa. Pulsa [C] para volar con él.", UIFabrica.Turquesa);
            }
        }
        if (Actual == null && Nivel != 10) StartCoroutine(Completar());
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
                ui.Dialogo(it.titulo, new[] { it.texto }, UIFabrica.Oro, "FICHA DEL RÍO  " + num + "/10", null);
                it.Usar();
                Evento("ficha", it.id);
                Logro("primera_ficha");
                if (num >= 10) Logro("todas_fichas");
                break;

            case Interactuable.Tipo.Pista:
                Sonar(sfxMuestra);
                ui.Dialogo(it.titulo, new[] { it.texto }, UIFabrica.Turquesa, "PISTA", () => { it.usado = true; Evento("pista", it.id); });
                break;

            default:
                string nombre = it.gameObject.name;
                Objetivo a = Actual;
                if (Nivel == 6 && nombre.Contains("Lucho") && a != null && a.tipo == "entrevista") { EmpezarEntrevista(); return; }
                if (Nivel == 10 && nombre.Contains("Fiscal") && a != null && a.tipo == "audiencia") { EmpezarAudiencia(); return; }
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
        ui.Entrevista(DatosJuego.Entrevista, final =>
        {
            Confianza = Mathf.Clamp(final, 0, 100);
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

    // ---------- nivel 10: audiencia y final ----------
    void EmpezarAudiencia()
    {
        ui.Audiencia(DatosJuego.Pruebas, correctas =>
        {
            int fichas = TotalFichas;
            int final = correctas >= 3 && fichas >= 7 ? 0 : correctas >= 2 ? 1 : 2;
            terminado = true;
            ActivarJuego(false);
            int est = 1 + (vidasPerdidas == 0 ? 1 : 0) + (TieneFicha("ficha_10") ? 1 : 0);
            Guardar(10, est);
            if (final == 0) Logro("rio_sanado");
            Sonar(final == 0 ? sfxRioSanado : sfxNivelCompletado);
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
        SiguienteSanacion++;
        CalidadAgua = Mathf.Min(100f, CalidadAgua + 22.5f);
        Evento("sanar", p.id);
        if (SiguienteSanacion > 4)
        {
            rioSanado = true;
            CalidadAgua = 100f;
            if (rio != null) rio.Sanar();
            foreach (ParticleSystem ps in niebla) if (ps != null) ps.Stop();
            Sonar(sfxRioSanado);
            ui.Aviso("¡EL RÍO ESTÁ SANANDO! Ahora presenta tus pruebas a la Fiscal.", UIFabrica.Agua);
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

        // pequeña celebración: lluvia de luces, cartel y la cámara gira alrededor de Valeria
        if (valeria != null) valeria.bloqueado = true;
        if (camara != null) camara.enabled = false;
        if (dron != null) dron.SoltarControl();
        Sonar(sfxNivelCompletado);
        ui.Celebrar("¡NIVEL COMPLETADO!", DatosJuego.NombresNiveles[Nivel], est);
        if (MundoVivo.I != null && valeria != null) MundoVivo.I.Celebrar(valeria.transform.position);
        if (MundoVivo.I != null) MundoVivo.I.MostrarMeta(null);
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
                yield return null;
            }
        }
        else yield return new WaitForSecondsRealtime(2.5f);
        ActivarJuego(false);
        ui.NivelCompletado(Nivel, DatosJuego.NombresNiveles[Nivel], est, vidasPerdidas, TieneFicha("ficha_" + Nivel.ToString("00")));
    }

    public void SiguienteNivel()
    {
        if (Nivel < 10) IniciarNivel(Nivel + 1);
        else IrAlMenu();
    }

    void Guardar(int n, int estrellas)
    {
        if (estrellas > Estrellas(n)) PlayerPrefs.SetInt("estrellas_" + n, estrellas);
        if (n + 1 > PlayerPrefs.GetInt("nivel_max", 1)) PlayerPrefs.SetInt("nivel_max", Mathf.Min(10, n + 1));
        if (TotalEstrellas >= 30) Logro("perfecto");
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
                Fallar(Nivel == 3 ? "Ocín escapó con tus muestras." : "Se acabó el tiempo.");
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
                    sol.intensity = 1.25f; sol.color = new Color(1f, 0.96f, 0.88f);
                    sol.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                    break;
                case MarcadorNivel.Momento.Atardecer:
                    sol.intensity = 0.95f; sol.color = new Color(1f, 0.62f, 0.4f);
                    sol.transform.rotation = Quaternion.Euler(12f, -65f, 0f);
                    break;
                default:
                    sol.intensity = 0.28f; sol.color = new Color(0.55f, 0.65f, 1f);
                    sol.transform.rotation = Quaternion.Euler(38f, 150f, 0f);
                    break;
            }
        }
        RenderSettings.ambientIntensity = m == MarcadorNivel.Momento.Dia ? 1f : m == MarcadorNivel.Momento.Atardecer ? 0.85f : 0.5f;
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
                RenderSettings.fogColor = new Color(0.13f, 0.12f, 0.26f); RenderSettings.fogDensity = 0.0075f; break;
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
