// Hasta la Última Trucha – Demo de jugabilidad automática (solo en el Editor).
// Menú "Hasta la Última Trucha/Grabar demo de jugabilidad": entra a Play y Valeria juega sola
// varios niveles (camina, habla, usa el dron, se esconde, sana el río...) mientras se guardan
// los cuadros a 30 por segundo en la carpeta Capturas_Demo/video (al lado de Assets).
// No cambia nada del juego: escribe en un teclado virtual, como si alguien jugara.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

[DefaultExecutionOrder(-500)]
public class DemoJugabilidad : MonoBehaviour
{
    public static string Carpeta => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Capturas_Demo"));
    public static string Bandera => Path.Combine(Carpeta, "GRABAR_DEMO.txt");
    const int FPS = 30;
    const float DT = 1f / FPS;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Montar()
    {
        if (!File.Exists(Bandera)) return;
        string cfg = File.ReadAllText(Bandera);
        try { File.Delete(Bandera); } catch { }
        var go = new GameObject("DemoJugabilidad");
        DontDestroyOnLoad(go);
        go.AddComponent<DemoJugabilidad>().config = cfg;
    }

    string config = "";
    int[] niveles = { 1, 2, 3, 4, 6, 8, 10, 14, 20 };
    int calidad = 88;

    // ---------- teclado virtual ----------
    Keyboard kb;
    readonly HashSet<Key> sostener = new HashSet<Key>();
    readonly HashSet<Key> toques = new HashSet<Key>();
    readonly Dictionary<Key, int> ultimoToque = new Dictionary<Key, int>();

    // ---------- grabación ----------
    bool grabando;
    int cuadro;
    int pendientes;
    string carpetaVideo;
    readonly StringBuilder log = new StringBuilder();

    // ---------- referencias del juego ----------
    Juego juego;
    Interfaz ui;
    JugadorValeria jug;
    CamaraSeguir camSeg;
    DronChalwa dron;
    TrajeProteccion traje;
    FieldInfo fModal, fDialogo, fPaginas, fPagina, fNombre, fYaw, fCerca;

    // ---------- estado del piloto ----------
    Vector3 destinoTramo;
    float tiempoTramo, tiempoNivel, revisarAtasco, esquivar;
    Vector3 posRevision;
    int atascos, ladoEsquivar = 1;
    bool piedraLanzada, recargando;
    float escondidaHasta = -1f;
    float ultimoSaltoOcin = -99f;
    int hechosPrevios, vidasPrevias;
    bool dronPrevio;
    int frame;

    // =====================================================================
    void Start()
    {
        foreach (string linea in config.Split('\n'))
        {
            string l = linea.Trim();
            if (l.StartsWith("niveles="))
            {
                var lista = new List<int>();
                foreach (string s in l.Substring(8).Split(','))
                    if (int.TryParse(s.Trim(), out int n)) lista.Add(n);
                if (lista.Count > 0) niveles = lista.ToArray();
            }
            if (l.StartsWith("calidad=") && int.TryParse(l.Substring(8), out int q)) calidad = Mathf.Clamp(q, 50, 100);
        }

        carpetaVideo = Path.Combine(Carpeta, "video");
        Directory.CreateDirectory(carpetaVideo);
        foreach (string f in Directory.GetFiles(carpetaVideo)) { try { File.Delete(f); } catch { } }

        BindingFlags bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        fModal = typeof(Interfaz).GetField("modal", bf);
        fDialogo = typeof(Interfaz).GetField("dialogoAbierto", bf);
        fPaginas = typeof(Interfaz).GetField("paginas", bf);
        fPagina = typeof(Interfaz).GetField("pagina", bf);
        fNombre = typeof(Interfaz).GetField("otroNombre", bf);
        fYaw = typeof(CamaraSeguir).GetField("yaw", bf);
        fCerca = typeof(JugadorValeria).GetField("cerca", bf);

        Time.captureFramerate = FPS;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        kb = InputSystem.AddDevice<Keyboard>("DemoTeclado");
        kb.MakeCurrent();

        StartCoroutine(Grabar());
        StartCoroutine(Principal());
    }

    void Update() { frame++; }

    void LateUpdate()
    {
        if (kb == null) return;
        var teclas = new List<Key>(sostener);
        foreach (Key k in toques) if (!teclas.Contains(k)) teclas.Add(k);
        toques.Clear();
        kb.MakeCurrent();
        InputSystem.QueueStateEvent(kb, new KeyboardState(teclas.ToArray()));
    }

    void OnDestroy()
    {
        Time.captureFramerate = 0;
        if (kb != null && kb.added) InputSystem.RemoveDevice(kb);
    }

    /// Una pulsación corta (un cuadro). No repite la misma tecla en cuadros seguidos.
    bool Tocar(Key k, int esperaCuadros = 3)
    {
        if (ultimoToque.TryGetValue(k, out int f) && frame - f < esperaCuadros) return false;
        ultimoToque[k] = frame;
        toques.Add(k);
        return true;
    }

    IEnumerator Esperar(float seg)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(seg * FPS));
        for (int i = 0; i < n; i++) yield return null;
    }

    void Log(string tipo, string texto = "")
    {
        string l = cuadro + "|" + tipo + "|" + (texto ?? "").Replace("\n", " ").Replace("|", "/");
        log.AppendLine(l);
        Debug.Log("[DemoJugabilidad] " + l);
    }

    void GuardarLog()
    {
        try { File.WriteAllText(Path.Combine(carpetaVideo, "log.txt"), log.ToString(), Encoding.UTF8); } catch { }
    }

    // =====================================================================
    // GRABAR CADA CUADRO
    // =====================================================================
    IEnumerator Grabar()
    {
        var fin = new WaitForEndOfFrame();
        while (true)
        {
            yield return fin;
            if (!grabando) continue;
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            byte[] jpg = tex.EncodeToJPG(calidad);
            Destroy(tex);
            string ruta = Path.Combine(carpetaVideo, cuadro.ToString("000000") + ".jpg");
            cuadro++;
            Interlocked.Increment(ref pendientes);
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { File.WriteAllBytes(ruta, jpg); } catch { }
                Interlocked.Decrement(ref pendientes);
            });
            if (cuadro % 300 == 0) GuardarLog();
        }
    }

    // =====================================================================
    // EL GUION
    // =====================================================================
    IEnumerator Principal()
    {
        yield return Esperar(1.5f);
        juego = Juego.I;
        ui = Interfaz.I;
        jug = JugadorValeria.Instancia != null ? JugadorValeria.Instancia : FindAnyObjectByType<JugadorValeria>();
        if (Camera.main != null) camSeg = Camera.main.GetComponent<CamaraSeguir>();
        var drones = Juego.EnValle<DronChalwa>();
        dron = drones.Length > 0 ? drones[0] : null;
        traje = jug != null ? jug.GetComponent<TrajeProteccion>() : null;
        if (juego == null || ui == null || jug == null)
        {
            Debug.LogError("[DemoJugabilidad] No encontré el Juego, la Interfaz o a Valeria.");
            yield break;
        }

        int dificultadOriginal = PlayerPrefs.GetInt("dificultad", 1);
        PlayerPrefs.SetInt("dificultad", 0);
        PlayerPrefs.SetInt("manual_visto", 1);
        PlayerPrefs.SetInt("explico_monedas", 1);
        foreach (Prueba p in DatosJuego.Pruebas) if (p.verdadera) PlayerPrefs.SetInt("prueba_" + p.id, 1);
        foreach (Prueba p in DatosJuego.PruebasFinales) if (p.verdadera) PlayerPrefs.SetInt("prueba_" + p.id, 1);

        Log("inicio", Screen.width + "x" + Screen.height);
        grabando = true;
        Log("menu");
        yield return Esperar(4.5f);

        foreach (int n in niveles)
        {
            yield return JugarNivel(n);
            GuardarLog();
        }

        Log("fin");
        yield return Esperar(0.5f);
        grabando = false;
        while (Interlocked.CompareExchange(ref pendientes, 0, 0) > 0) yield return null;
        GuardarLog();
        File.WriteAllText(Path.Combine(carpetaVideo, "LISTO.txt"), cuadro + " cuadros " + Screen.width + "x" + Screen.height);
        PlayerPrefs.SetInt("dificultad", dificultadOriginal);
        PlayerPrefs.Save();
        Time.captureFramerate = 0;
        UnityEditor.EditorApplication.isPlaying = false;
    }

    static int LimiteNivel(int n)
    {
        switch (n)
        {
            case 1: return 85;
            case 2: return 120;
            case 3: return 75;
            case 4: return 100;
            case 6: return 120;
            case 8: return 110;
            case 10: return 130;
            case 14: return 85;
            case 20: return 75;
            default: return 90;
        }
    }

    IEnumerator JugarNivel(int n)
    {
        sostener.Clear();
        juego.IniciarNivel(n);
        Log("nivel", n + "|" + DatosJuego.NombresNiveles[n]);
        tiempoNivel = 0f; tiempoTramo = 0f; atascos = 0; ultimoSaltoOcin = -99f; piedraLanzada = false; recargando = false; escondidaHasta = -1f;
        hechosPrevios = Hechos(); vidasPrevias = juego.Vidas; dronPrevio = false;
        destinoTramo = Vector3.one * 99999f;
        yield return Esperar(3.4f);   // la tarjeta con la misión

        if (n == 1)
        {
            // un vistazo al mapa del valle [M]
            Tocar(Key.M); Log("mapa");
            yield return Esperar(3.8f);
            Tocar(Key.M);
            yield return Esperar(0.6f);
            if (NombreModal() == "Mapa") { ui.CerrarModal(); Time.timeScale = 1f; }
            Log("mapa_fin");
        }
        if (n == 10)
        {
            // el expediente con las pruebas [Tab]
            Tocar(Key.Tab); Log("expediente");
            yield return Esperar(3.8f);
            Tocar(Key.Tab);
            yield return Esperar(0.6f);
            if (NombreModal() == "Expediente") { ui.CerrarModal(); Time.timeScale = 1f; }
            Log("expediente_fin");
        }

        int limite = LimiteNivel(n);
        bool vioMenu = false;
        while (tiempoNivel < limite)
        {
            Eventos();
            string m = NombreModal();
            if (m == "Completado")
            {
                sostener.Clear();
                Log("completado", n.ToString());
                yield return Esperar(4.5f);
                ui.CerrarModal(); Time.timeScale = 1f;
                yield break;
            }
            if (n == 20 && juego.EnMenu)
            {
                sostener.Clear();
                if (!vioMenu) { vioMenu = true; Log("creditos"); }
                yield return Esperar(3f);
                if (NombreModal() != null) { ui.CerrarModal(); Time.timeScale = 1f; }
                yield break;
            }
            if (m != null)
            {
                sostener.Clear();
                int f0 = frame;
                yield return ManejarModal(m);
                tiempoNivel += (frame - f0) * DT * 0.3f;
                continue;
            }
            if (DialogoAbierto())
            {
                sostener.Clear();
                int f0 = frame;
                yield return LeerDialogo();
                tiempoNivel += (frame - f0) * DT * 0.3f;
                continue;
            }
            if (!juego.Jugando)
            {
                sostener.Clear();
                yield return null;
                tiempoNivel += DT;
                continue;
            }
            Paso(n);
            yield return null;
            tiempoNivel += DT;
            tiempoTramo += DT;
        }
        sostener.Clear();
        Log("limite", n.ToString());
        if (NombreModal() != null) { ui.CerrarModal(); Time.timeScale = 1f; }
        yield return Esperar(0.5f);
    }

    int Hechos()
    {
        int s = 0;
        foreach (Objetivo o in juego.Objetivos) s += o.hechos;
        return s;
    }

    /// Anota lo que pasa (para poner sonidos y textos en la edición).
    void Eventos()
    {
        int h = Hechos();
        if (h > hechosPrevios)
        {
            Objetivo a = juego.Actual;
            Log("progreso", a != null ? a.texto : "listo");
        }
        hechosPrevios = h;
        if (juego.Vidas < vidasPrevias) Log("danio", juego.Vidas.ToString());
        vidasPrevias = juego.Vidas;
        bool d = dron != null && dron.Controlado;
        if (d != dronPrevio) Log(d ? "dron_on" : "dron_off");
        dronPrevio = d;
    }

    // =====================================================================
    // VENTANAS Y DIÁLOGOS
    // =====================================================================
    string NombreModal()
    {
        GameObject g = fModal != null ? fModal.GetValue(ui) as GameObject : null;
        return g != null ? g.name : null;
    }

    bool DialogoAbierto() => fDialogo != null && (bool)fDialogo.GetValue(ui);

    IEnumerator LeerDialogo()
    {
        string[] pags = fPaginas.GetValue(ui) as string[];
        int p = (int)fPagina.GetValue(ui);
        string texto = pags != null && p < pags.Length ? pags[p] : "";
        bool v = texto.StartsWith("V:");
        if (v) texto = texto.Substring(2);
        string quien = v ? "Dra. Valeria Ríos" : (fNombre.GetValue(ui) as string ?? "");
        Log("dialogo", quien + ": " + texto);
        float leer = texto.Length / 60f + Mathf.Clamp(texto.Length / 18f, 1.8f, 4.2f);
        yield return Esperar(leer);
        Tocar(Key.E);
        yield return Esperar(0.25f);
    }

    List<Button> Botones()
    {
        var lista = new List<Button>();
        GameObject g = fModal != null ? fModal.GetValue(ui) as GameObject : null;
        if (g == null) return lista;
        foreach (Button b in g.GetComponentsInChildren<Button>()) if (b.interactable && b.gameObject.activeInHierarchy) lista.Add(b);
        return lista;
    }

    static string TextoDe(Button b)
    {
        Text t = b.GetComponentInChildren<Text>();
        return t != null ? t.text : b.name;
    }

    Button BotonQueDiga(string parte)
    {
        foreach (Button b in Botones()) if (TextoDe(b).Contains(parte) || b.name.Contains(parte)) return b;
        return null;
    }

    IEnumerator ManejarModal(string m)
    {
        Log("ventana", m);
        switch (m)
        {
            case "Pregunta":
            {
                yield return Esperar(3f);
                var bs = Botones();
                Pregunta q = null;
                foreach (Pregunta x in DatosJuego.PreguntasEscaner)
                {
                    bool todas = x.opciones.Length > 0;
                    foreach (string o in x.opciones)
                    {
                        bool esta = false;
                        foreach (Button b in bs) if (TextoDe(b).Contains(o)) esta = true;
                        if (!esta) todas = false;
                    }
                    if (todas) { q = x; break; }
                }
                Button elegir = null;
                if (q != null) foreach (Button b in bs) if (TextoDe(b).Contains(q.opciones[q.correcta])) elegir = b;
                if (elegir == null && bs.Count > 0) elegir = bs[0];
                if (elegir != null) { Log("respuesta", TextoDe(elegir)); elegir.onClick.Invoke(); }
                yield return Esperar(3.6f);
                Button c = BotonQueDiga("Continuar");
                if (c != null) c.onClick.Invoke();
                else { ui.CerrarModal(); Time.timeScale = 1f; }
                yield return Esperar(0.3f);
                break;
            }
            case "Entrevista":
            {
                for (int vuelta = 0; vuelta < 12 && NombreModal() == "Entrevista"; vuelta++)
                {
                    yield return Esperar(vuelta == 0 ? 2.5f : 3.2f);
                    var bs = Botones();
                    if (bs.Count == 1)
                    {
                        Log("radio_fin", TextoDe(bs[0]));
                        yield return Esperar(1.5f);
                        bs[0].onClick.Invoke();
                        break;
                    }
                    Button mejor = null; int conf = int.MinValue;
                    foreach (Button b in bs)
                    {
                        string t = TextoDe(b);
                        foreach (PreguntaRadio pr in DatosJuego.Entrevista)
                            foreach (RespuestaRadio r in pr.respuestas) if (r.texto == t && r.confianza > conf) { conf = r.confianza; mejor = b; }
                        foreach (PreguntaRadio pr in DatosJuego.Debate)
                            foreach (RespuestaRadio r in pr.respuestas) if (r.texto == t && r.confianza > conf) { conf = r.confianza; mejor = b; }
                    }
                    if (mejor == null && bs.Count > 0) mejor = bs[0];
                    if (mejor == null) break;
                    Log("radio", TextoDe(mejor));
                    mejor.onClick.Invoke();
                }
                yield return Esperar(0.3f);
                break;
            }
            case "Audiencia":
            {
                yield return Esperar(3f);
                Prueba[] pruebas = juego.Nivel == 18 ? DatosJuego.PruebasFinales : DatosJuego.Pruebas;
                GameObject g = fModal.GetValue(ui) as GameObject;
                for (int k = 0; k < pruebas.Length && g != null; k++)
                {
                    if (!pruebas[k].verdadera) continue;
                    foreach (Button b in g.GetComponentsInChildren<Button>())
                        if (b.name == "Prueba" + k)
                        {
                            b.onClick.Invoke();
                            Log("prueba", pruebas[k].nombre);
                            yield return Esperar(1.1f);
                        }
                }
                yield return Esperar(1.3f);
                Button pres = BotonQueDiga("Presentar");
                if (pres != null) pres.onClick.Invoke();
                else { ui.CerrarModal(); Time.timeScale = 1f; }
                yield return Esperar(0.3f);
                break;
            }
            case "Perdiste":
            {
                yield return Esperar(2.5f);
                Button r = BotonQueDiga("Reintentar");
                if (r != null) r.onClick.Invoke();
                else { ui.CerrarModal(); Time.timeScale = 1f; }
                yield return Esperar(0.5f);
                break;
            }
            case "Final":
            {
                yield return Esperar(6f);
                ui.CerrarModal(); Time.timeScale = 1f;
                break;
            }
            default:
                yield return Esperar(2f);
                if (NombreModal() == m) { ui.CerrarModal(); Time.timeScale = 1f; }
                break;
        }
    }

    // =====================================================================
    // JUGAR: decidir qué teclas apretar en este cuadro
    // =====================================================================
    void Paso(int n)
    {
        sostener.Clear();
        Objetivo a = juego.Actual;
        if (a == null) return;
        Transform obj = juego.LugarObjetivo();
        bool conDron = dron != null && dron.Controlado;
        PuntoHerramienta punto = obj != null ? obj.GetComponent<PuntoHerramienta>() : null;
        bool fotoDron = punto != null && punto.tipo == PuntoHerramienta.Tipo.FotoDron;

        // con el dron: solo para escanear o fotos desde el aire
        if (conDron)
        {
            if (a.tipo == "escanear" && obj != null) { Volar(obj.position, obj.position.y + 3.6f, 1.2f, true, punto); return; }
            if (a.tipo == "foto" && fotoDron && obj != null) { Volar(obj.position, obj.position.y + 0.4f, Mathf.Max(1.2f, punto.radio * 0.5f), false, punto); return; }
            Tocar(Key.Q, 45);
            return;
        }

        // traje (nivel 4): si se está gastando, ir a la estación azul
        if (traje != null && traje.Activo)
        {
            if (traje.Nivel < 0.3f) recargando = true;
            if (recargando)
            {
                if (traje.Nivel > 0.97f) { recargando = false; Log("traje_lleno"); }
                else
                {
                    PuntoHerramienta est = EstacionCercana();
                    if (est != null) { IrA(est.transform.position, 1f, true, true); return; }
                    recargando = false;
                }
            }
        }

        if (Sigilo(n)) return;

        if (obj == null) return;
        switch (a.tipo)
        {
            case "escanear":
            case "dron":
                if (dron == null) return;
                if (IrA(dron.transform.position, 2.6f, true, true)) Tocar(Key.Q, 45);
                break;
            case "foto":
                if (fotoDron)
                {
                    if (dron != null && IrA(dron.transform.position, 2.6f, true, true)) Tocar(Key.Q, 45);
                    break;
                }
                goto case "muestra";
            case "muestra":
            case "sanar":
            {
                float r = punto != null ? punto.radio : 2.5f;
                bool llego = IrA(obj.position, Mathf.Max(0.9f, r * 0.45f), true, true);
                Vector3 d = obj.position - jug.transform.position; d.y = 0f;
                if (llego || d.magnitude < r * 0.8f) { sostener.Clear(); sostener.Add(Key.F); }
                break;
            }
            case "atrapar":
            {
                IrA(obj.position, 0.3f, true, false);
                Vector3 d = obj.position - jug.transform.position; d.y = 0f;
                if (tiempoNivel > 40f && d.magnitude > 7f && tiempoNivel - ultimoSaltoOcin > 10f) { ultimoSaltoOcin = tiempoNivel; Saltar(obj.position, 3.5f); }
                break;
            }
            case "meta":
                IrA(obj.position, 0.2f, true, true);
                break;
            default:
                // hablar, pista, entrevista, audiencia, ficha: acercarse y pulsar E
                if (PuedeHablarCon(obj)) { sostener.Clear(); Tocar(Key.E, 45); break; }
                if (IrA(obj.position, 1.8f, true, true)) { sostener.Clear(); Tocar(Key.E, 45); }
                break;
        }
    }

    /// ¿Valeria ya tiene a su alcance (el aviso [E]) justo lo que busca?
    bool PuedeHablarCon(Transform obj)
    {
        Component c = fCerca != null ? fCerca.GetValue(jug) as Component : null;
        if (c == null || obj == null) return false;
        Transform t = c.transform;
        return t == obj || obj.IsChildOf(t) || t.IsChildOf(obj);
    }

    PuntoHerramienta EstacionCercana()
    {
        PuntoHerramienta mejor = null; float d = Mathf.Infinity;
        foreach (PuntoHerramienta p in Juego.EnValle<PuntoHerramienta>())
        {
            if (p == null || p.tipo != PuntoHerramienta.Tipo.RecargaTraje || !p.enabled || !p.gameObject.activeInHierarchy) continue;
            float x = (p.transform.position - jug.transform.position).sqrMagnitude;
            if (x < d) { d = x; mejor = p; }
        }
        return mejor;
    }

    // ---------- sigilo: agacharse, esconderse en los arbustos y lanzar una piedra ----------
    bool Sigilo(int n)
    {
        GuardiaVigia cerca = null; float dMin = Mathf.Infinity;
        bool alarma = false;
        foreach (GuardiaVigia g in GuardiaVigia.Todos)
        {
            if (g == null || !g.isActiveAndEnabled) continue;
            float d = Vector3.Distance(g.transform.position, jug.transform.position);
            if (d < dMin) { dMin = d; cerca = g; }
            if (d < 22f && (g.estado == GuardiaVigia.Estado.Persecucion || g.Sospecha > 0.45f)) alarma = true;
        }
        if (cerca == null) return false;

        // agacharse cerca de los vigías, pararse lejos de ellos
        if (dMin < 20f && !jug.Agachada) { if (Tocar(Key.C, 20)) Log("agachada"); }
        else if (dMin > 26f && jug.Agachada) Tocar(Key.C, 20);

        // una piedra para distraer (una vez por nivel)
        if (!piedraLanzada && dMin < 14f && cerca.estado == GuardiaVigia.Estado.Patrulla && tiempoNivel > 6f)
        {
            piedraLanzada = true;
            Tocar(Key.G);
            Log("piedra");
        }

        // si sospechan, al arbusto con flores más cercano
        if (alarma || tiempoNivel < escondidaHasta)
        {
            Transform arbusto = ArbustoCercano(14f);
            if (arbusto != null)
            {
                if (escondidaHasta < 0f || tiempoNivel > escondidaHasta + 4f) { escondidaHasta = tiempoNivel + 5f; Log("esconderse"); }
                if (IrA(arbusto.position, 0.5f, false, false))
                {
                    sostener.Clear();
                    if (!alarma && tiempoNivel > escondidaHasta) escondidaHasta = -1f;
                }
                return true;
            }
        }
        return false;
    }

    Transform ArbustoCercano(float max)
    {
        Transform mejor = null; float d = max;
        foreach (ZonaSegura z in FindObjectsByType<ZonaSegura>(FindObjectsSortMode.None))
        {
            if (z == null || !z.name.Contains("Arbusto")) continue;
            float x = Vector3.Distance(z.transform.position, jug.transform.position);
            if (x < d) { d = x; mejor = z.transform; }
        }
        return mejor;
    }

    // ---------- caminar hacia un lugar ----------
    /// Gira la cámara hacia el destino y camina (o corre). Devuelve true al llegar.
    bool IrA(Vector3 destino, float llegar, bool correr, bool saltarCamino)
    {
        Vector3 pos = jug.transform.position;
        Vector3 d = destino - pos; d.y = 0f;
        float dist = d.magnitude;
        if ((destino - destinoTramo).sqrMagnitude > 144f) { destinoTramo = destino; tiempoTramo = 0f; atascos = 0; posRevision = pos; revisarAtasco = 0f; }
        if (dist <= llegar) return true;

        float giro = GirarCamara(d);
        bool sigilo = jug.Agachada;

        if (esquivar > 0f)
        {
            esquivar -= DT;
            sostener.Add(Key.W);
            sostener.Add(ladoEsquivar > 0 ? Key.D : Key.A);
            return false;
        }

        if (Mathf.Abs(giro) < 70f)
        {
            sostener.Add(Key.W);
            if (correr && !sigilo && dist > 6f) sostener.Add(Key.LeftShift);
        }

        // ¿atascada contra una pared?
        revisarAtasco += DT;
        if (revisarAtasco > 1.2f)
        {
            revisarAtasco = 0f;
            if ((jug.transform.position - posRevision).magnitude < 0.6f && Mathf.Abs(giro) < 70f)
            {
                atascos++;
                esquivar = 0.9f; ladoEsquivar = -ladoEsquivar;
                Tocar(Key.Space);
                if (atascos >= 3 && dist > 4f) { Saltar(destino, Mathf.Min(4f, dist - 1f)); atascos = 0; }
            }
            posRevision = jug.transform.position;
        }

        // caminos largos: corte de edición, Valeria aparece más cerca
        if (saltarCamino && tiempoTramo > 6.5f && dist > 18f)
        {
            Saltar(destino, 8f);
            tiempoTramo = 0f;
        }
        return false;
    }

    /// Mueve la cámara (como si el jugador girara el mouse). Devuelve cuántos grados falta girar.
    float GirarCamara(Vector3 dir)
    {
        if (camSeg == null || fYaw == null || dir.sqrMagnitude < 0.0001f) return 0f;
        float actual = (float)fYaw.GetValue(camSeg);
        float meta = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        float nuevo = Mathf.MoveTowardsAngle(actual, meta, 150f * DT);
        fYaw.SetValue(camSeg, nuevo);
        return Mathf.DeltaAngle(nuevo, meta);
    }

    void Saltar(Vector3 destino, float aDistancia)
    {
        Vector3 desde = jug.transform.position;
        Vector3 d = desde - destino; d.y = 0f;
        if (d.sqrMagnitude < 0.01f) d = Vector3.back;
        d.Normalize();
        Vector3 p = LugarLibre(destino, d, aDistancia);
        Quaternion rot = Quaternion.LookRotation(-d);
        jug.Teletransportar(p + Vector3.up * 0.2f, rot);
        if (camSeg != null && fYaw != null) fYaw.SetValue(camSeg, rot.eulerAngles.y);
        if (camSeg != null) camSeg.transform.position = p + Vector3.up * 2.4f + d * 4f;
        Log("corte");
    }

    static Vector3 LugarLibre(Vector3 centro, Vector3 dir, float dist)
    {
        Terrain t = Terrain.activeTerrain;
        for (int k = 0; k < 16; k++)
        {
            float ang = (k % 2 == 0 ? 1 : -1) * (k / 2) * 25f;
            Vector3 dd = Quaternion.Euler(0f, ang, 0f) * dir;
            Vector3 p = centro + dd * dist;
            if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y;
            if (MundoVivo.I != null && MundoVivo.I.HayAgua(p.x, p.z)) continue;
            bool libre = true;
            foreach (Collider c in Physics.OverlapSphere(p + Vector3.up * 1.1f, 0.7f, ~0, QueryTriggerInteraction.Ignore))
                if (!(c is TerrainCollider) && !c.transform.IsChildOf(JugadorValeria.Instancia.transform)) { libre = false; break; }
            if (libre) return p;
        }
        Vector3 q = centro + dir * dist;
        if (t != null) q.y = t.SampleHeight(q) + t.transform.position.y;
        return q;
    }

    // ---------- volar con Chalwa ----------
    void Volar(Vector3 destino, float altura, float llegar, bool escanear, PuntoHerramienta punto)
    {
        Transform dr = dron.transform;
        Vector3 d = destino - dr.position; d.y = 0f;
        float dist = d.magnitude;
        if ((destino - destinoTramo).sqrMagnitude > 9f) { destinoTramo = destino; tiempoTramo = 0f; }
        float giro = GirarCamara(d);
        if (dist > llegar && Mathf.Abs(giro) < 60f)
        {
            sostener.Add(Key.W);
            if (dist > 12f) sostener.Add(Key.LeftShift);
        }
        float dy = altura - dr.position.y;
        if (dy > 0.6f) sostener.Add(Key.Space);
        else if (dy < -0.6f) sostener.Add(Key.C);

        if (tiempoTramo > 7f && dist > 16f)
        {
            Vector3 p = destino - d.normalized * 7f;
            p.y = altura + 1f;
            dr.position = p;
            tiempoTramo = 0f;
            Log("corte");
        }
        if (dist <= llegar * 1.3f && Mathf.Abs(dy) < 1.4f)
        {
            if (escanear) Tocar(Key.F);
            else sostener.Add(Key.F);
        }
    }
}
#endif
