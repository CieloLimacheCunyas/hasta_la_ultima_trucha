// Hasta la Última Trucha – Toda la interfaz del juego, creada por código:
// HUD (vidas, objetivos, fichas, agua, traje, reloj), cuadros de diálogo con retrato,
// avisos, título de cada nivel, preguntas del escáner, entrevista de radio, audiencia,
// menú principal, pausa, opciones, selección de niveles, Fichas del río, logros,
// Cuaderno de campo (manual), nivel completado, perdiste, final y créditos.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Interfaz : MonoBehaviour
{
    public static Interfaz I { get; private set; }

    [Header("Fuentes")]
    public Font fuente;
    public Font fuenteTitulo;

    [Header("Paneles y botones")]
    public Sprite panelOscuro;
    public Sprite panelCuaderno;
    public Sprite botonNormal;
    public Sprite botonNaranja;
    public Sprite barraFondo;
    public Sprite barraAgua;
    public Sprite barraTraje;
    public Sprite barraConfianza;
    public Sprite barraToxica;

    [Header("Íconos")]
    public Sprite logo;
    public Sprite estrellaLlena;
    public Sprite estrellaVacia;
    public Sprite iconoSalud;
    public Sprite iconoAgua;
    public Sprite iconoTraje;
    public Sprite iconoEscaner;
    public Sprite iconoCamara;
    public Sprite iconoMuestra;
    public Sprite iconoExpediente;
    public Sprite iconoConfianza;
    public Sprite iconoPlanta;
    public Sprite iconoDron;
    public Sprite iconoTrucha;
    public Sprite iconoCandado;
    public Sprite iconoMapa;
    public Sprite iconoPausa;
    public Sprite iconoOjo;

    [Header("Sonidos")]
    public AudioClip sonidoClic;
    public AudioClip sonidoHover;

    /// Hay algo en pantalla que no deja jugar (diálogo, menú, pregunta, pausa).
    public bool Ocupada => dialogoAbierto || modal != null || menu != null;
    public float UltimoCierre { get; private set; } = -10f;
    /// Hay una ventana (modal) abierta encima del menú.
    public bool HayVentana => modal != null;

    RectTransform raiz;
    AudioSource audioUI;

    // HUD
    GameObject hud;
    RectTransform tarjetaObjetivos;
    Text tNivel, tCapitulo;
    readonly List<Image> puntosObj = new List<Image>();
    readonly List<Text> textosObj = new List<Text>();
    readonly List<Image> corazones = new List<Image>();
    Text tFichas, tAgua, tReloj;
    Image rellenoAgua, rellenoTraje;
    GameObject grupoTraje, grupoReloj, grupoControles, miniControles;
    Text pistaObj;
    GameObject panelDron;
    DronChalwa dronHud;
    float tControles; int nivelControles = -1; bool controlesFijos;
    readonly List<RectTransform> teclasControles = new List<RectTransform>();
    Image vineta, flashRojo, flashBlanco;
    float tRojo, tBlanco;

    // ayuda contextual y progreso de la herramienta
    GameObject ayudaObj; Text ayudaTexto; string ayudaPedida; int ayudaFrame = -1;
    GameObject progresoObj; Image progresoAnillo; Text progresoTexto; int progresoFrame = -1;

    // avisos
    readonly Queue<KeyValuePair<string, Color>> colaAvisos = new Queue<KeyValuePair<string, Color>>();
    GameObject avisoObj; Text avisoTexto; Image avisoBarra; float avisoT;

    // título de nivel
    CanvasGroup titulo; Text tituloCap, tituloNombre, tituloMomento, tituloMision; float tituloT = -1f;
    CanvasGroup celebra; Text celebraTitulo, celebraNombre; float celebraT = -1f; int celebraN;
    readonly List<Image> celebraEstrellas = new List<Image>();

    // diálogo
    bool dialogoAbierto;
    GameObject dialogo; Text dNombre, dEtiqueta, dTexto, dSeguir, dInicial, dPaginas; Image dRetrato; RectTransform dAro;
    string otroNombre, otraEtiqueta, otraInicial; Color otroColor; int paginaPintada = -1;
    string[] paginas; int pagina; float letras; Action alCerrarDialogo; int frameAbierto;

    // pantallas encima de todo
    GameObject modal, menu;

    // =====================================================================
    // CONSTRUIR
    // =====================================================================
    public void Construir()
    {
        I = this;
        UIFabrica.Fuente = fuente;
        UIFabrica.FuenteTitulo = fuenteTitulo;
        UIFabrica.PanelOscuro = panelOscuro;
        UIFabrica.PanelCuaderno = panelCuaderno;
        UIFabrica.BotonNormal = botonNormal;
        UIFabrica.BotonNaranja = botonNaranja;
        UIFabrica.BarraFondo = barraFondo;
        UIFabrica.AsegurarEventSystem();

        audioUI = gameObject.AddComponent<AudioSource>();
        audioUI.playOnAwake = false; audioUI.spatialBlend = 0f;

        GameObject c = new GameObject("Interfaz_Canvas");
        Canvas canvas = c.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler cs = c.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;
        c.AddComponent<GraphicRaycaster>();
        raiz = (RectTransform)c.transform;

        ConstruirHUD();
        ConstruirAyuda();
        ConstruirDialogo();
        ConstruirAvisos();
        ConstruirTitulo();
        ConstruirFlashes();
    }

    // ---------- HUD ----------
    void ConstruirHUD()
    {
        hud = UIFabrica.Rect("HUD", raiz).gameObject;
        UIFabrica.Llenar((RectTransform)hud.transform);

        // Tarjeta de objetivos (arriba a la izquierda)
        Image t = UIFabrica.Tarjeta("Objetivos", hud.transform, 0.9f);
        tarjetaObjetivos = UIFabrica.Poner(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(640, 200));
        tarjetaObjetivos.localScale = Vector3.one * 0.8f;
        tNivel = UIFabrica.Texto("Nivel", t.transform, "", 30, UIFabrica.Oro, TextAnchor.UpperLeft, true);
        UIFabrica.Poner(tNivel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -22), new Vector2(590, 40));
        tNivel.resizeTextForBestFit = true; tNivel.resizeTextMinSize = 18; tNivel.resizeTextMaxSize = 30; tNivel.verticalOverflow = VerticalWrapMode.Truncate;
        tCapitulo = UIFabrica.Texto("Capitulo", t.transform, "", 20, new Color(0.7f, 0.86f, 0.96f));
        UIFabrica.Poner(tCapitulo.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -60), new Vector2(550, 30));
        for (int i = 0; i < 6; i++)
        {
            Image p = UIFabrica.Icono("Punto" + i, t.transform, UIFabrica.Circulo, Color.white);
            UIFabrica.Poner(p.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(42, -112 - i * 44), new Vector2(18, 18));
            Text x = UIFabrica.Texto("Obj" + i, t.transform, "", 24, Color.white);
            UIFabrica.Poner(x.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(64, -112 - i * 44), new Vector2(560, 40));
            x.alignment = TextAnchor.MiddleLeft;
            puntosObj.Add(p); textosObj.Add(x);
        }
        // "cómo hacerlo" debajo del objetivo actual
        pistaObj = UIFabrica.Texto("Pista", t.transform, "", 20, new Color(0.74f, 0.88f, 0.97f), TextAnchor.UpperLeft);
        pistaObj.fontStyle = FontStyle.Italic;
        UIFabrica.Poner(pistaObj.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -130), new Vector2(560, 50));

        // Vidas, fichas y agua (arriba a la derecha)
        Image d = UIFabrica.Tarjeta("Estado", hud.transform, 0.9f);
        UIFabrica.Poner(d.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(380, 196));
        d.rectTransform.localScale = Vector3.one * 0.8f;
        for (int i = 0; i < 3; i++)
        {
            Image h = UIFabrica.Icono("Vida" + i, d.transform, iconoSalud != null ? iconoSalud : UIFabrica.Corazon, iconoSalud != null ? Color.white : UIFabrica.Rojo);
            UIFabrica.Poner(h.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26 + i * 62, -20), new Vector2(54, 54));
            corazones.Add(h);
        }
        Image ficha = UIFabrica.Icono("FichaIcono", d.transform, UIFabrica.Circulo, UIFabrica.Oro);
        UIFabrica.Poner(ficha.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-120, -30), new Vector2(34, 34));
        tFichas = UIFabrica.Texto("Fichas", d.transform, "0/10", 28, UIFabrica.Oro, TextAnchor.MiddleLeft, true);
        UIFabrica.Poner(tFichas.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -24), new Vector2(92, 46));
        Image ia = UIFabrica.Icono("AguaIcono", d.transform, iconoAgua, UIFabrica.Agua);
        UIFabrica.Poner(ia.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -96), new Vector2(48, 48));
        tAgua = UIFabrica.Texto("AguaTexto", d.transform, "Agua del río", 21, Color.white);
        UIFabrica.Poner(tAgua.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(84, -92), new Vector2(280, 28));
        rellenoAgua = UIFabrica.Barra("BarraAgua", d.transform, barraToxica, UIFabrica.Toxico, out RectTransform ba);
        UIFabrica.Poner(ba, new Vector2(0, 1), new Vector2(0, 1), new Vector2(84, -124), new Vector2(270, 28));
        Text pista = UIFabrica.Texto("Pausa", d.transform, "Esc  pausa", 17, new Color(0.68f, 0.84f, 0.95f, 0.8f), TextAnchor.MiddleRight);
        UIFabrica.Poner(pista.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-22, 12), new Vector2(200, 26));

        // Reloj (arriba al centro)
        Image r = UIFabrica.Tarjeta("Reloj", hud.transform, 0.92f);
        grupoReloj = r.gameObject;
        UIFabrica.Poner(r.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(260, 78));
        tReloj = UIFabrica.Texto("Tiempo", r.transform, "", 40, Color.white, TextAnchor.MiddleCenter, true);
        UIFabrica.Llenar(tReloj.rectTransform);

        // Traje (abajo a la izquierda)
        Image tr = UIFabrica.Tarjeta("Traje", hud.transform, 0.9f);
        grupoTraje = tr.gameObject;
        UIFabrica.Poner(tr.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 28), new Vector2(420, 100));
        Image it = UIFabrica.Icono("TrajeIcono", tr.transform, iconoTraje, UIFabrica.Turquesa);
        UIFabrica.Poner(it.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(64, 64));
        Text tt = UIFabrica.Texto("TrajeTexto", tr.transform, "TRAJE DE PROTECCIÓN", 19, Color.white, TextAnchor.UpperLeft, true);
        UIFabrica.Poner(tt.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(96, -16), new Vector2(300, 28));
        rellenoTraje = UIFabrica.Barra("BarraTraje", tr.transform, barraTraje, UIFabrica.Turquesa, out RectTransform bt);
        UIFabrica.Poner(bt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(96, -52), new Vector2(300, 30));

        // Controles (abajo a la derecha): teclas dibujadas como teclas de verdad
        ConstruirControles();
        hud.SetActive(false);
    }

    static readonly string[,] Controles =
    {
        { "W A S D", "Caminar" }, { "Shift", "Correr" }, { "Espacio", "Saltar" }, { "Clic der.", "Cámara" },
        { "E", "Hablar" }, { "F", "Herramienta" }, { "Q", "Dron Chalwa" }, { "Esc", "Pausa" },
        { "C", "Agacharse" }, { "G", "Lanzar piedra" }, { "M", "Mapa" }, { "Tab", "Expediente" },
    };

    static readonly string[,] ControlesDron =
    {
        { "W A S D", "Volar" }, { "Espacio", "Subir" }, { "C", "Bajar" }, { "Shift", "Más rápido" },
        { "F", "Foto / escanear" }, { "Clic der.", "Cámara" }, { "Q", "Volver a Valeria" }, { "Esc", "Pausa" },
    };

    void ConstruirControles()
    {
        const float alto = 176f, ancho = 1000f;
        Image panel = UIFabrica.Tarjeta("Controles", hud.transform, 0.92f);
        const float altoCompleto = alto + 60f;   // tres filas de teclas
        grupoControles = panel.gameObject;
        UIFabrica.Poner(panel.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 20), new Vector2(ancho, altoCompleto));   // tamaño base
        Text titulo = UIFabrica.Texto("Titulo", panel.transform, "CÓMO SE JUEGA", 18, UIFabrica.Oro, TextAnchor.UpperLeft, true);
        UIFabrica.Poner(titulo.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -12), new Vector2(300, 26));
        Text cerrar = UIFabrica.Texto("Cerrar", panel.transform, "[H] ocultar", 16, new Color(0.7f, 0.86f, 0.96f), TextAnchor.UpperRight);
        UIFabrica.Poner(cerrar.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -13), new Vector2(200, 24));
        int n = Controles.GetLength(0);
        for (int i = 0; i < n; i++)
        {
            int col = i % 4, fila = i / 4;
            RectTransform celda = UIFabrica.Rect("Control" + i, panel.transform);
            UIFabrica.Poner(celda, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20 + col * 244, -48 - fila * 60), new Vector2(236, 54));
            string tecla = Controles[i, 0];
            float anchoTecla = Mathf.Max(48f, 20f + tecla.Length * 12f);
            Tecla(celda, tecla, new Vector2(0, 0), anchoTecla);
            Text t = UIFabrica.Texto("Que", celda, Controles[i, 1], 20, Color.white, TextAnchor.MiddleLeft);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIFabrica.Poner(t.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(anchoTecla + 12f, 0f), new Vector2(236f - anchoTecla - 12f, 50f));
            teclasControles.Add(celda);
        }

        // panel especial mientras manejas a Chalwa
        Image pd = UIFabrica.Tarjeta("ControlesDron", hud.transform, 0.95f);
        panelDron = pd.gameObject;
        UIFabrica.Poner(pd.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 20), new Vector2(ancho, alto));   // tamaño base
        Text td = UIFabrica.Texto("Titulo", pd.transform, "MANEJAS A CHALWA, EL DRON", 18, new Color(0.45f, 0.95f, 1f), TextAnchor.UpperLeft, true);
        UIFabrica.Poner(td.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -12), new Vector2(500, 26));
        Text sd = UIFabrica.Texto("Sigue", pd.transform, "Sigue la flecha dorada", 16, new Color(1f, 0.85f, 0.45f), TextAnchor.UpperRight);
        UIFabrica.Poner(sd.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -13), new Vector2(300, 24));
        for (int i = 0; i < ControlesDron.GetLength(0); i++)
        {
            int col = i % 4, fila = i / 4;
            RectTransform celda = UIFabrica.Rect("Dron" + i, pd.transform);
            UIFabrica.Poner(celda, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20 + col * 244, -48 - fila * 60), new Vector2(236, 54));
            string tecla = ControlesDron[i, 0];
            float anchoTecla = Mathf.Max(48f, 20f + tecla.Length * 12f);
            Tecla(celda, tecla, Vector2.zero, anchoTecla);
            Text t = UIFabrica.Texto("Que", celda, ControlesDron[i, 1], 20, Color.white, TextAnchor.MiddleLeft);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIFabrica.Poner(t.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(anchoTecla + 12f, 0f), new Vector2(236f - anchoTecla - 12f, 50f));
        }
        panelDron.SetActive(false);

        // versión chiquita cuando el panel se oculta
        Image mini = UIFabrica.Tarjeta("ControlesMini", hud.transform, 0.9f);
        miniControles = mini.gameObject;
        UIFabrica.Poner(mini.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 20), new Vector2(210, 58));
        RectTransform c = UIFabrica.Rect("Celda", mini.transform);
        UIFabrica.Poner(c, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(190, 46));
        Tecla(c, "H", Vector2.zero, 40f);
        Text tm = UIFabrica.Texto("Que", c, "Controles", 18, Color.white, TextAnchor.MiddleLeft, true);
        UIFabrica.Poner(tm.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(52, 0), new Vector2(140, 40));
        miniControles.SetActive(false);
        foreach (GameObject g in new[] { grupoControles, panelDron, miniControles }) g.transform.localScale = Vector3.one * 0.75f;
    }

    /// Una tecla con relieve: cara clara, borde inferior oscuro y la letra encima.
    static void Tecla(RectTransform padre, string texto, Vector2 pos, float ancho)
    {
        Image base_ = UIFabrica.Panel("TeclaBase", padre, new Color(0.12f, 0.31f, 0.47f));
        UIFabrica.Poner(base_.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), pos + new Vector2(0, -3), new Vector2(ancho, 40));
        Image cara = UIFabrica.Panel("TeclaCara", padre, new Color(0.96f, 0.94f, 1f));
        UIFabrica.Poner(cara.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), pos + new Vector2(0, 1), new Vector2(ancho, 36));
        Text t = UIFabrica.Texto("Letra", cara.transform, texto, 18, new Color(0.04f, 0.13f, 0.21f), TextAnchor.MiddleCenter, true);
        UIFabrica.Llenar(t.rectTransform);
    }

    void ActualizarControles(Juego j)
    {
        if (j.Nivel != nivelControles) { nivelControles = j.Nivel; tControles = j.Nivel <= 2 ? 14f : 0f; }
        if (Entrada.VerControles) { controlesFijos = !(controlesFijos || tControles > 0f); tControles = 0f; }
        tControles -= Time.unscaledDeltaTime;
        if (dronHud == null) dronHud = FindAnyObjectByType<DronChalwa>();
        bool conDron = dronHud != null && dronHud.Controlado;
        bool ver = !conDron && (controlesFijos || tControles > 0f);
        if (grupoControles.activeSelf != ver) grupoControles.SetActive(ver);
        if (panelDron.activeSelf != conDron) panelDron.SetActive(conDron);
        bool mini = !ver && !conDron;
        if (miniControles.activeSelf != mini) miniControles.SetActive(mini);
        // las teclas "respiran" un poquito, una tras otra
        for (int i = 0; i < teclasControles.Count; i++)
        {
            float s = 1f + Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 2f - i * 0.6f)) * 0.04f;
            teclasControles[i].localScale = new Vector3(s, s, 1f);
        }
    }

    void ConstruirAyuda()
    {
        Image a = UIFabrica.Tarjeta("Ayuda", raiz, 0.94f);
        ayudaObj = a.gameObject;
        UIFabrica.Poner(a.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 250), new Vector2(620, 70));
        ayudaTexto = UIFabrica.Texto("Texto", a.transform, "", 26, Color.white, TextAnchor.MiddleCenter, true);
        UIFabrica.Llenar(ayudaTexto.rectTransform, 8f);
        ayudaObj.SetActive(false);

        RectTransform p = UIFabrica.Rect("Progreso", raiz);
        progresoObj = p.gameObject;
        UIFabrica.Poner(p, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(150, 150));
        Image fondo = UIFabrica.Icono("Fondo", p, UIFabrica.Circulo, new Color(0, 0, 0, 0.55f));
        UIFabrica.Llenar(fondo.rectTransform);
        progresoAnillo = UIFabrica.Icono("Anillo", p, UIFabrica.Circulo, UIFabrica.Turquesa);
        UIFabrica.Llenar(progresoAnillo.rectTransform, 6f);
        progresoAnillo.type = Image.Type.Filled;
        progresoAnillo.fillMethod = Image.FillMethod.Radial360;
        progresoAnillo.fillOrigin = 2;
        Image centro = UIFabrica.Icono("Centro", p, UIFabrica.Circulo, new Color(0.04f, 0.09f, 0.12f, 0.95f));
        UIFabrica.Llenar(centro.rectTransform, 20f);
        progresoTexto = UIFabrica.Texto("Pct", p, "", 30, Color.white, TextAnchor.MiddleCenter, true);
        UIFabrica.Llenar(progresoTexto.rectTransform);
        progresoObj.SetActive(false);
    }

    void ConstruirAvisos()
    {
        Image a = UIFabrica.Tarjeta("Aviso", raiz, 0.95f);
        avisoObj = a.gameObject;
        UIFabrica.Poner(a.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(900, 78));
        avisoBarra = UIFabrica.Panel("Color", a.transform, UIFabrica.Turquesa);
        UIFabrica.Poner(avisoBarra.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(12, 46));
        avisoTexto = UIFabrica.Texto("Texto", a.transform, "", 26, Color.white, TextAnchor.MiddleCenter, true);
        UIFabrica.Llenar(avisoTexto.rectTransform, 10f);
        avisoTexto.rectTransform.offsetMin = new Vector2(40, 8);
        avisoObj.SetActive(false);
    }

    void ConstruirTitulo()
    {
        RectTransform r = UIFabrica.Rect("Titulo", raiz);
        UIFabrica.Llenar(r);
        titulo = r.gameObject.AddComponent<CanvasGroup>();
        titulo.blocksRaycasts = false;
        Image franja = UIFabrica.Icono("Franja", r, UIFabrica.Suave, new Color(0.04f, 0.04f, 0.13f, 0.92f));
        franja.preserveAspect = false;
        UIFabrica.Poner(franja.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(3000, 700));
        tituloCap = UIFabrica.Texto("Capitulo", r, "", 30, UIFabrica.Turquesa, TextAnchor.MiddleCenter, true);
        UIFabrica.Poner(tituloCap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 165), new Vector2(1600, 50));
        tituloNombre = UIFabrica.Texto("Nombre", r, "", 92, Color.white, TextAnchor.MiddleCenter, true);
        UIFabrica.Poner(tituloNombre.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 75), new Vector2(1800, 130));
        UIFabrica.Sombrear(tituloNombre, 4f, 0.6f);
        tituloMomento = UIFabrica.Texto("Momento", r, "", 28, UIFabrica.Oro, TextAnchor.MiddleCenter, true);
        UIFabrica.Poner(tituloMomento.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(1600, 50));
        // tu misión, en una tarjeta que se lee bien
        Image tm = UIFabrica.Tarjeta("Mision", r, 0.97f);
        UIFabrica.Poner(tm.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -135), new Vector2(1160, 150));
        Text tmT = UIFabrica.Texto("Titulo", tm.transform, "TU MISIÓN", 22, UIFabrica.Oro, TextAnchor.UpperCenter, true);
        UIFabrica.Poner(tmT.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(1000, 30));
        tituloMision = UIFabrica.Texto("Texto", tm.transform, "", 30, Color.white, TextAnchor.UpperCenter);
        tituloMision.lineSpacing = 1.05f;
        UIFabrica.Poner(tituloMision.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -52), new Vector2(1080, 90));
        titulo.alpha = 0f;

        // cartel de nivel completado
        RectTransform c = UIFabrica.Rect("Celebracion", raiz);
        UIFabrica.Llenar(c);
        celebra = c.gameObject.AddComponent<CanvasGroup>();
        celebra.blocksRaycasts = false;
        Image cf = UIFabrica.Icono("Fondo", c, UIFabrica.Suave, new Color(0.05f, 0.04f, 0.14f, 0.85f));
        cf.preserveAspect = false;
        UIFabrica.Poner(cf.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(2600, 620));
        Image brillo = UIFabrica.Icono("Brillo", c, UIFabrica.Suave, new Color(1f, 0.78f, 0.3f, 0.35f));
        brillo.preserveAspect = false;
        UIFabrica.Poner(brillo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1500, 300));
        celebraTitulo = UIFabrica.Texto("Titulo", c, "", 96, UIFabrica.Oro, TextAnchor.MiddleCenter, true);
        UIFabrica.Poner(celebraTitulo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1800, 130));
        UIFabrica.Sombrear(celebraTitulo, 4f, 0.6f);
        celebraNombre = UIFabrica.Texto("Nombre", c, "", 36, Color.white, TextAnchor.MiddleCenter, true);
        UIFabrica.Poner(celebraNombre.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 85), new Vector2(1600, 50));
        for (int i = 0; i < 3; i++)
        {
            Image e = UIFabrica.Icono("Estrella" + i, c, estrellaLlena != null ? estrellaLlena : UIFabrica.Estrella, UIFabrica.Oro);
            UIFabrica.Poner(e.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 120, -10), new Vector2(100, 100));
            celebraEstrellas.Add(e);
        }
        celebra.alpha = 0f;
    }

    public void Celebrar(string titulo_, string nombre, int estrellas)
    {
        celebraTitulo.text = titulo_;
        celebraNombre.text = nombre;
        celebraN = estrellas;
        celebraT = 0f;
    }

    void ConstruirFlashes()
    {
        vineta = UIFabrica.Panel("NieblaToxica", raiz, new Color(0.45f, 1f, 0.2f, 0f), false);
        UIFabrica.Llenar(vineta.rectTransform);
        flashRojo = UIFabrica.Panel("Dano", raiz, new Color(1f, 0.1f, 0.1f, 0f), false);
        UIFabrica.Llenar(flashRojo.rectTransform);
        flashBlanco = UIFabrica.Panel("Flash", raiz, new Color(1f, 1f, 1f, 0f), false);
        UIFabrica.Llenar(flashBlanco.rectTransform);
    }

    // ---------- diálogo ----------
    void ConstruirDialogo()
    {
        Image d = UIFabrica.Tarjeta("Dialogo", raiz, 0.96f);
        dialogo = d.gameObject;
        UIFabrica.Poner(d.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1240, 270));

        Image aro = UIFabrica.Icono("Aro", d.transform, UIFabrica.Circulo, Color.white);
        dAro = aro.rectTransform;
        UIFabrica.Poner(aro.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(34, 8), new Vector2(190, 190));
        dRetrato = UIFabrica.Icono("Retrato", aro.transform, UIFabrica.Circulo, UIFabrica.Turquesa);
        UIFabrica.Llenar(dRetrato.rectTransform, 7f);
        dInicial = UIFabrica.Texto("Inicial", dRetrato.transform, "", 96, Color.white, TextAnchor.MiddleCenter, true);
        UIFabrica.Llenar(dInicial.rectTransform);
        UIFabrica.Sombrear(dInicial, 3f, 0.4f);

        dEtiqueta = UIFabrica.Texto("Etiqueta", d.transform, "", 18, UIFabrica.Turquesa, TextAnchor.UpperLeft, true);
        UIFabrica.Poner(dEtiqueta.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(260, -26), new Vector2(900, 26));
        dNombre = UIFabrica.Texto("Nombre", d.transform, "", 36, UIFabrica.Oro, TextAnchor.UpperLeft, true);
        UIFabrica.Poner(dNombre.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(260, -50), new Vector2(940, 50));
        dTexto = UIFabrica.Texto("Texto", d.transform, "", 29, Color.white);
        UIFabrica.Poner(dTexto.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(260, -106), new Vector2(940, 120));
        dTexto.lineSpacing = 1.1f;
        dPaginas = UIFabrica.Texto("Paginas", d.transform, "", 20, new Color(1, 1, 1, 0.5f), TextAnchor.LowerLeft);
        UIFabrica.Poner(dPaginas.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(260, 18), new Vector2(300, 30));
        dSeguir = UIFabrica.Texto("Seguir", d.transform, "E  continuar", 22, UIFabrica.Turquesa, TextAnchor.LowerRight, true);
        UIFabrica.Poner(dSeguir.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-34, 18), new Vector2(300, 32));

        Button clic = d.gameObject.AddComponent<Button>();
        d.raycastTarget = true;
        clic.transition = Selectable.Transition.None;
        clic.onClick.AddListener(AvanzarDialogo);
        dialogo.SetActive(false);
    }

    public void Dialogo(string nombre, string[] textos, Color color, string etiqueta, Action alCerrar)
    {
        if (textos == null || textos.Length == 0) textos = new[] { "..." };
        paginas = textos; pagina = 0; letras = 0f;
        alCerrarDialogo = alCerrar;
        string limpio = nombre.Replace("Taita ", "").Replace("Mama ", "").Replace("Doña ", "").Replace("Don ", "").Replace("Ing. ", "").Replace("Lic. ", "").Replace("Fiscal ", "").Replace("\"", "");
        otroNombre = nombre; otraEtiqueta = etiqueta; otroColor = color;
        otraInicial = limpio.Length > 0 ? limpio.Substring(0, 1).ToUpper() : "?";
        paginaPintada = -1;
        PintarHablante();
        dialogo.SetActive(true);
        dialogoAbierto = true;
        frameAbierto = Time.frameCount;
        Pop(dialogo.transform);
        SonarClic();
    }

    static bool EsValeria(string p) => p.StartsWith("V:");
    static string SinMarca(string p) => EsValeria(p) ? p.Substring(2) : p;

    /// Cambia el retrato y el nombre según quién habla en la página actual.
    void PintarHablante()
    {
        if (paginaPintada == pagina) return;
        paginaPintada = pagina;
        bool v = EsValeria(paginas[pagina]);
        dNombre.text = v ? "Dra. Valeria Ríos" : otroNombre;
        dNombre.color = v ? UIFabrica.Turquesa : UIFabrica.Oro;
        string et = v ? "TÚ" : otraEtiqueta;
        dEtiqueta.text = et;
        dEtiqueta.gameObject.SetActive(!string.IsNullOrEmpty(et));
        dRetrato.color = v ? new Color(0.2f, 0.62f, 0.6f) : otroColor;
        dInicial.text = v ? "V" : otraInicial;
        // Valeria a la derecha, el otro personaje a la izquierda
        float xTexto = v ? 46f : 260f;
        UIFabrica.Poner(dAro, v ? new Vector2(1, 0.5f) : new Vector2(0, 0.5f), v ? new Vector2(1, 0.5f) : new Vector2(0, 0.5f), v ? new Vector2(-34, 8) : new Vector2(34, 8), new Vector2(190, 190));
        dEtiqueta.rectTransform.anchoredPosition = new Vector2(xTexto, -26);
        dNombre.rectTransform.anchoredPosition = new Vector2(xTexto, -50);
        dTexto.rectTransform.anchoredPosition = new Vector2(xTexto, -106);
        dPaginas.rectTransform.anchoredPosition = new Vector2(xTexto, 18);
        dSeguir.rectTransform.anchoredPosition = new Vector2(v ? -250f : -34f, 18);
        Pop(dAro);
    }

    void AvanzarDialogo()
    {
        if (!dialogoAbierto) return;
        string actual = SinMarca(paginas[pagina]);
        if (letras < actual.Length) { letras = actual.Length; return; }
        pagina++;
        letras = 0f;
        SonarClic();
        if (pagina >= paginas.Length)
        {
            dialogo.SetActive(false);
            dialogoAbierto = false;
            UltimoCierre = Time.unscaledTime;
            Action a = alCerrarDialogo; alCerrarDialogo = null;
            a?.Invoke();
        }
    }

    // =====================================================================
    // CADA CUADRO
    // =====================================================================
    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        Juego j = Juego.I;

        // Esc: pausa / volver
        if (Entrada.Pausa && j != null && !j.EnMenu)
        {
            if (modal != null && modalEsPausa) { CerrarModal(); Time.timeScale = 1f; }
            else if (modal == null && !dialogoAbierto && j.Jugando) Pausa();
        }

        TeclasDeVentanas(j);

        // diálogo con efecto máquina de escribir
        if (dialogoAbierto)
        {
            PintarHablante();
            string actual = SinMarca(paginas[pagina]);
            letras = Mathf.Min(actual.Length, letras + dt * 60f);
            dTexto.text = actual.Substring(0, Mathf.FloorToInt(letras));
            dPaginas.text = paginas.Length > 1 ? (pagina + 1) + " / " + paginas.Length : "";
            dSeguir.color = new Color(UIFabrica.Turquesa.r, UIFabrica.Turquesa.g, UIFabrica.Turquesa.b, 0.55f + Mathf.Sin(Time.unscaledTime * 5f) * 0.45f);
            if (Entrada.Interactuar && Time.frameCount > frameAbierto) AvanzarDialogo();
        }

        bool verHud = j != null && !j.EnMenu && menu == null;
        if (hud.activeSelf != verHud) hud.SetActive(verHud);
        if (verHud) ActualizarHUD(j);

        // ayuda y progreso (se muestran solo si alguien los pidió este cuadro)
        bool verAyuda = ayudaFrame >= Time.frameCount - 1 && !Ocupada;
        ayudaObj.SetActive(verAyuda);
        if (verAyuda) ayudaTexto.text = ayudaPedida;
        progresoObj.SetActive(progresoFrame >= Time.frameCount - 1 && !Ocupada);

        // avisos
        if (avisoT > 0f)
        {
            avisoT -= dt;
            float a = Mathf.Clamp01(Mathf.Min(avisoT * 3f, (2.8f - avisoT) * 6f));
            avisoObj.transform.localScale = Vector3.one * (0.9f + 0.1f * a);
            foreach (Graphic g in avisoObj.GetComponentsInChildren<Graphic>()) { Color c = g.color; c.a = a * (g == avisoObj.GetComponent<Image>() ? 0.95f : 1f); g.color = c; }
            if (avisoT <= 0f) avisoObj.SetActive(false);
        }
        else if (colaAvisos.Count > 0)
        {
            var av = colaAvisos.Dequeue();
            avisoTexto.text = av.Key;
            avisoBarra.color = av.Value;
            avisoObj.SetActive(true);
            avisoT = 2.8f;
        }

        // título del nivel
        if (tituloT >= 0f)
        {
            tituloT += dt;
            tituloNombre.rectTransform.anchoredPosition = new Vector2(0, 75 + (1f - Mathf.Clamp01(tituloT * 2f)) * 30f);
            titulo.alpha = Mathf.Clamp01(Mathf.Min(tituloT * 2f, (5.5f - tituloT) * 1.5f));
            if (tituloT > 5.5f) { tituloT = -1f; titulo.alpha = 0f; }
        }

        // cartel de nivel completado: entra grande, las estrellas aparecen una por una
        if (celebraT >= 0f)
        {
            celebraT += dt;
            celebra.alpha = Mathf.Clamp01(Mathf.Min(celebraT * 3f, (3.3f - celebraT) * 3f));
            float pop = celebraT < 0.35f ? Mathf.Lerp(1.6f, 1f, celebraT / 0.35f) : 1f + Mathf.Sin(celebraT * 5f) * 0.02f;
            celebraTitulo.rectTransform.localScale = Vector3.one * pop;
            for (int i = 0; i < celebraEstrellas.Count; i++)
            {
                float k = Mathf.Clamp01((celebraT - 0.6f - i * 0.35f) / 0.25f);
                bool gano = i < celebraN;
                celebraEstrellas[i].color = gano ? UIFabrica.Oro : new Color(0.24f, 0.37f, 0.48f, 0.7f);
                float esc = k <= 0f ? 0f : (k < 1f ? Mathf.Lerp(1.8f, 1f, k) : 1f);
                celebraEstrellas[i].rectTransform.localScale = Vector3.one * esc;
                celebraEstrellas[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, (1f - k) * 90f);
            }
            if (celebraT > 3.3f) { celebraT = -1f; celebra.alpha = 0f; }
        }

        // destellos
        tRojo = Mathf.Max(0f, tRojo - dt * 1.8f);
        tBlanco = Mathf.Max(0f, tBlanco - dt * 2.5f);
        flashRojo.color = new Color(1f, 0.1f, 0.1f, tRojo * 0.45f);
        flashBlanco.color = new Color(1f, 1f, 1f, tBlanco);
    }

    void ActualizarHUD(Juego j)
    {
        int n = j.Nivel;
        tNivel.text = "NIVEL " + n + "  •  " + DatosJuego.NombresNiveles[Mathf.Clamp(n, 0, DatosJuego.TotalNiveles)].ToUpper();
        tCapitulo.text = DatosJuego.Capitulos[Mathf.Clamp(n, 0, DatosJuego.TotalNiveles)];

        Objetivo actual = j.Actual;
        int pasos = 0, listos = 0;
        foreach (Objetivo ob in j.Objetivos) if (!ob.opcional) { pasos++; if (ob.Completo) listos++; }
        tCapitulo.text += "  ·  Paso " + Mathf.Min(listos + 1, pasos) + " de " + pasos;
        float y = -92f;
        bool hayPista = false;
        for (int i = 0; i < puntosObj.Count; i++)
        {
            // solo lo que toca hacer ahora (y el extra): así no se tapa el paisaje
            bool hay = i < j.Objetivos.Count && (j.Objetivos[i] == actual || (j.Objetivos[i].opcional && !j.Objetivos[i].Completo));
            puntosObj[i].gameObject.SetActive(hay);
            textosObj[i].gameObject.SetActive(hay);
            if (!hay) continue;
            Objetivo o = j.Objetivos[i];
            Text tx = textosObj[i];
            string cuenta = o.necesarios > 1 ? "   " + o.hechos + " / " + o.necesarios : "";
            tx.text = o.texto + cuenta;
            tx.font = UIFabrica.F(o == actual);
            float h = Mathf.Max(36f, tx.preferredHeight + 6f);
            tx.rectTransform.sizeDelta = new Vector2(560f, h);
            tx.rectTransform.anchoredPosition = new Vector2(64f, y - h * 0.5f);
            puntosObj[i].rectTransform.anchoredPosition = new Vector2(42f, y - 18f);
            if (o.Completo)
            {
                puntosObj[i].color = o.opcional ? UIFabrica.Oro : UIFabrica.Turquesa;
                tx.color = new Color(0.6f, 0.95f, 0.75f, 0.85f);
            }
            else if (o == actual)
            {
                float p = 0.6f + Mathf.Sin(Time.unscaledTime * 4f) * 0.4f;
                puntosObj[i].color = new Color(1f, 0.8f, 0.3f, p);
                tx.color = new Color(1f, 0.9f, 0.6f);
            }
            else
            {
                puntosObj[i].color = o.opcional ? new Color(1f, 0.8f, 0.3f, 0.7f) : new Color(0.55f, 0.78f, 0.92f, 0.6f);
                tx.color = o.opcional ? new Color(1f, 0.85f, 0.5f) : new Color(0.8f, 0.82f, 0.95f);
            }
            y -= h + 4f;
            if (o == actual && !string.IsNullOrEmpty(o.pista))
            {
                hayPista = true;
                pistaObj.text = o.pista;
                float ph = pistaObj.preferredHeight + 4f;
                pistaObj.rectTransform.sizeDelta = new Vector2(560f, ph);
                pistaObj.rectTransform.anchoredPosition = new Vector2(64f, y + 2f);
                y -= ph + 8f;
            }
        }
        pistaObj.gameObject.SetActive(hayPista);
        tarjetaObjetivos.sizeDelta = new Vector2(640, -y + 12f);

        for (int i = 0; i < corazones.Count; i++)
        {
            bool llena = i < j.Vidas;
            corazones[i].color = llena ? (iconoSalud != null ? Color.white : UIFabrica.Rojo) : new Color(0.3f, 0.3f, 0.35f, 0.6f);
            float latido = llena && j.Vidas == 1 ? 1f + Mathf.Sin(Time.unscaledTime * 8f) * 0.08f : 1f;
            corazones[i].rectTransform.localScale = Vector3.one * latido;
        }
        tFichas.text = j.TotalFichas + "/" + DatosJuego.TotalNiveles;
        UIFabrica.Valor(rellenoAgua, j.CalidadAgua / 100f);
        rellenoAgua.color = barraToxica != null && j.CalidadAgua < 60f ? Color.white : Color.Lerp(UIFabrica.Toxico, UIFabrica.Agua, j.CalidadAgua / 100f);
        if (barraAgua != null && j.CalidadAgua >= 60f) rellenoAgua.sprite = barraAgua;
        else if (barraToxica != null) rellenoAgua.sprite = barraToxica;
        tAgua.text = "Agua del río  " + Mathf.RoundToInt(j.CalidadAgua) + " %";

        grupoReloj.SetActive(j.TiempoRestante >= 0f);
        if (j.TiempoRestante >= 0f)
        {
            int s = Mathf.CeilToInt(j.TiempoRestante);
            tReloj.text = (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
            tReloj.color = s <= 20 ? Color.Lerp(Color.white, UIFabrica.Rojo, 0.5f + Mathf.Sin(Time.unscaledTime * 8f) * 0.5f) : Color.white;
        }

        TrajeProteccion traje = JugadorValeria.Instancia != null ? JugadorValeria.Instancia.GetComponent<TrajeProteccion>() : null;
        bool conTraje = traje != null && traje.Activo;
        grupoTraje.SetActive(conTraje);
        float objetivoVineta = 0f;
        if (conTraje)
        {
            UIFabrica.Valor(rellenoTraje, traje.Nivel);
            rellenoTraje.color = barraTraje != null && traje.Nivel > 0.3f ? Color.white : Color.Lerp(UIFabrica.Rojo, UIFabrica.Turquesa, traje.Nivel);
            if (traje.EnNiebla) objetivoVineta = 0.12f + (1f - traje.Nivel) * 0.25f;
        }
        Color v = vineta.color; v.a = Mathf.MoveTowards(v.a, objetivoVineta, Time.unscaledDeltaTime * 0.6f); vineta.color = v;
        ActualizarControles(j);
    }

    // =====================================================================
    // PEDIDOS DESDE EL JUEGO
    // =====================================================================
    public void Ayuda(string texto) { ayudaPedida = texto; ayudaFrame = Time.frameCount; }

    public void Progreso(float v, string accion)
    {
        progresoFrame = Time.frameCount;
        progresoAnillo.fillAmount = Mathf.Clamp01(v);
        progresoTexto.text = Mathf.RoundToInt(Mathf.Clamp01(v) * 100f) + "%";
    }

    public void Aviso(string texto, Color color)
    {
        if (colaAvisos.Count > 3) colaAvisos.Dequeue();
        colaAvisos.Enqueue(new KeyValuePair<string, Color>(texto, color));
    }

    public void Logro(string nombre) => Aviso("LOGRO DESBLOQUEADO:  " + nombre, UIFabrica.Oro);
    public void Dano() { tRojo = 1f; }
    public void Flash() { tBlanco = 1f; }

    public void TituloNivel(int n, string nombre, string capitulo, MarcadorNivel.Momento m, string mision = "")
    {
        tituloMision.text = mision;
        tituloMision.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(mision));
        tituloCap.text = capitulo.ToUpper();
        tituloNombre.text = n + ".  " + nombre;
        tituloMomento.text = m == MarcadorNivel.Momento.Dia ? "DE DÍA" : m == MarcadorNivel.Momento.Atardecer ? "AL ATARDECER" : "DE NOCHE";
        tituloMomento.color = m == MarcadorNivel.Momento.Dia ? UIFabrica.Oro : m == MarcadorNivel.Momento.Atardecer ? new Color(1f, 0.6f, 0.4f) : new Color(0.6f, 0.7f, 1f);
        tituloT = 0f;
    }

    public static void SonarClic() { if (I != null && I.sonidoClic != null) I.audioUI.PlayOneShot(I.sonidoClic, 0.6f); }
    public static void SonarHover() { if (I != null && I.sonidoHover != null) I.audioUI.PlayOneShot(I.sonidoHover, 0.25f); }

    // =====================================================================
    // VENTANAS (modal)
    // =====================================================================
    bool modalEsPausa;

    RectTransform NuevoModal(string nombre, Vector2 tam, bool cuaderno = false, bool pausar = true)
    {
        CerrarModal();
        RectTransform fondo = UIFabrica.Rect(nombre, raiz);
        UIFabrica.Llenar(fondo);
        Image osc = fondo.gameObject.AddComponent<Image>();
        osc.color = new Color(0.01f, 0.03f, 0.05f, 0.72f);
        modal = fondo.gameObject;
        modalEsPausa = false;
        Image tarjeta = cuaderno ? UIFabrica.Cuaderno("Tarjeta", fondo) : UIFabrica.Tarjeta("Tarjeta", fondo, 0.98f);
        UIFabrica.Poner(tarjeta.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, tam);
        Pop(tarjeta.transform);
        if (pausar) Time.timeScale = 0f;
        return tarjeta.rectTransform;
    }

    public void CerrarModal()
    {
        if (modal != null) Destroy(modal);
        modal = null;
        modalEsPausa = false;
        UltimoCierre = Time.unscaledTime;
    }

    void CerrarYJugar()
    {
        CerrarModal();
        Time.timeScale = 1f;
    }

    static Text Titulo(RectTransform padre, string texto, float y, Color color, int tam = 44)
    {
        Text t = UIFabrica.Texto("Titulo", padre, texto, tam, color, TextAnchor.MiddleCenter, true);
        UIFabrica.Poner(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(padre.sizeDelta.x - 80, tam + 20));
        return t;
    }

    static Text Parrafo(RectTransform padre, string texto, float y, float alto, Color color, int tam = 27, TextAnchor al = TextAnchor.UpperCenter)
    {
        Text t = UIFabrica.Texto("Parrafo", padre, texto, tam, color, al);
        UIFabrica.Poner(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(padre.sizeDelta.x - 110, alto));
        t.lineSpacing = 1.1f;
        return t;
    }

    static Button BotonEn(RectTransform padre, string texto, bool principal, Vector2 pos, Vector2 tam, Action accion, Vector2? ancla = null)
    {
        Button b = UIFabrica.Boton("Boton_" + texto, padre, texto, principal, () => accion());
        Vector2 a = ancla ?? new Vector2(0.5f, 0f);
        UIFabrica.Poner((RectTransform)b.transform, a, new Vector2(0.5f, 0.5f), pos, tam);
        return b;
    }

    // ---------- pregunta del escáner ----------
    public void Pregunta(Pregunta q, Action<bool> resultado)
    {
        RectTransform t = NuevoModal("Pregunta", new Vector2(1100, 770));
        Image ic = UIFabrica.Icono("Icono", t, iconoEscaner, UIFabrica.Turquesa);
        UIFabrica.Poner(ic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(110, 110));
        Titulo(t, "ANALIZADOR DE AGUA  •  ANA", -110, UIFabrica.Turquesa, 30);
        Parrafo(t, q.texto, -160, 120, Color.white, 32);
        Text explicacion = Parrafo(t, "", -535, 90, UIFabrica.Crema, 24);
        var botones = new List<Button>();
        for (int i = 0; i < q.opciones.Length; i++)
        {
            int k = i;
            Button b = BotonEn(t, (char)('A' + i) + ")  " + q.opciones[i], false, new Vector2(0, -300 - i * 88), new Vector2(900, 78), () => { }, new Vector2(0.5f, 1f));
            botones.Add(b);
            b.onClick.AddListener(() =>
            {
                bool ok = k == q.correcta;
                foreach (Button x in botones) x.interactable = false;
                botones[q.correcta].GetComponent<Image>().color = new Color(0.5f, 1f, 0.6f);
                if (!ok) b.GetComponent<Image>().color = new Color(1f, 0.5f, 0.5f);
                explicacion.text = (ok ? "¡Correcto!  " : "Incorrecto.  ") + q.explicacion;
                explicacion.color = ok ? new Color(0.6f, 1f, 0.7f) : new Color(1f, 0.7f, 0.65f);
                if (Juego.I != null) Juego.I.Sonar(ok ? Juego.I.sfxCorrecto : Juego.I.sfxIncorrecto);
                BotonEn(t, "Continuar", true, new Vector2(0, 60), new Vector2(340, 84), () => { CerrarYJugar(); resultado(ok); });
            });
        }
    }

    // ---------- entrevista de radio ----------
    public void Entrevista(PreguntaRadio[] preguntas, Action<int> alTerminar)
    {
        int confianza = 30;
        int i = 0;
        RectTransform t = NuevoModal("Entrevista", new Vector2(1200, 760));
        Image enVivo = UIFabrica.Icono("EnVivo", t, UIFabrica.Circulo, UIFabrica.Rojo);
        UIFabrica.Poner(enVivo.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(-300, -50), new Vector2(26, 26));
        Titulo(t, "RADIO PARIAHUANCA  •  EN VIVO", -50, Color.white, 32);
        Image ic = UIFabrica.Icono("Confianza", t, iconoConfianza, UIFabrica.Oro);
        UIFabrica.Poner(ic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(-330, -122), new Vector2(56, 56));
        Image barra = UIFabrica.Barra("BarraConfianza", t, barraConfianza, UIFabrica.Oro, out RectTransform rb);
        UIFabrica.Poner(rb, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(20, -122), new Vector2(600, 34));
        Text pct = UIFabrica.Texto("Pct", t, "", 26, UIFabrica.Oro, TextAnchor.MiddleLeft, true);
        UIFabrica.Poner(pct.rectTransform, new Vector2(0.5f, 1), new Vector2(0, 0.5f), new Vector2(340, -122), new Vector2(240, 40));
        Text meta = UIFabrica.Texto("Meta", t, "El pueblo necesita 70 % de confianza", 20, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter);
        UIFabrica.Poner(meta.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -160), new Vector2(800, 30));
        Text quien = UIFabrica.Texto("Lucho", t, "Lucho \"La Voz del pueblo\" pregunta:", 22, new Color(1f, 0.6f, 0.4f), TextAnchor.MiddleCenter, true);
        UIFabrica.Poner(quien.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -205), new Vector2(1000, 34));
        Text pregunta = Parrafo(t, "", -230, 110, Color.white, 32);
        var botones = new List<Button>();
        Action mostrar = null;

        mostrar = () =>
        {
            foreach (Button b in botones) Destroy(b.gameObject);
            botones.Clear();
            UIFabrica.Valor(barra, confianza / 100f);
            pct.text = confianza + " %";
            if (i >= preguntas.Length)
            {
                pregunta.text = confianza >= 70 ? "¡Gracias, doctora! El pueblo ahora sabe la verdad y confía en usted."
                                                : "La gente sigue confundida... Quizá deba intentarlo otra vez.";
                Button fin = BotonEn(t, confianza >= 70 ? "Terminar entrevista" : "Volver a intentarlo luego", true, new Vector2(0, 80), new Vector2(520, 86), () => { CerrarYJugar(); alTerminar(confianza); });
                botones.Add(fin);
                return;
            }
            PreguntaRadio q = preguntas[i];
            pregunta.text = "\"" + q.texto + "\"";
            for (int k = 0; k < q.respuestas.Length; k++)
            {
                RespuestaRadio r = q.respuestas[k];
                Button b = BotonEn(t, r.texto, false, new Vector2(0, -400 - k * 100), new Vector2(1060, 88), () =>
                {
                    confianza = Mathf.Clamp(confianza + r.confianza, 0, 100);
                    if (Juego.I != null) Juego.I.Sonar(r.confianza > 0 ? Juego.I.sfxCorrecto : Juego.I.sfxIncorrecto, 0.6f);
                    i++;
                    mostrar();
                }, new Vector2(0.5f, 1f));
                b.GetComponentInChildren<Text>().fontSize = 24;
                botones.Add(b);
            }
        };
        mostrar();
    }

    // ---------- audiencia ----------
    public void Audiencia(Prueba[] pruebas, Action<int> alPresentar)
    {
        RectTransform t = NuevoModal("Audiencia", new Vector2(1500, 900));
        Image ic = UIFabrica.Icono("Expediente", t, iconoExpediente, UIFabrica.Oro);
        UIFabrica.Poner(ic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(90, 90));
        Titulo(t, "AUDIENCIA ANTE LA FISCAL ELENA ARMEY", -130, UIFabrica.Oro, 38);
        Parrafo(t, "Elige las 3 pruebas que demuestran quién envenenó el río.", -175, 50, Color.white, 26);
        var elegidas = new HashSet<int>();
        Button presentar = null;
        Text contador = null;

        for (int k = 0; k < pruebas.Length; k++)
        {
            int idx = k;
            Prueba p = pruebas[k];
            bool laTiene = !p.verdadera || PlayerPrefs.GetInt("prueba_" + p.id, 0) == 1;
            int col = k % 3, fila = k / 3;
            Image c = UIFabrica.Panel("Prueba" + k, t, laTiene ? new Color(0.12f, 0.22f, 0.28f) : new Color(0.1f, 0.1f, 0.12f));
            UIFabrica.Poner(c.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((col - 1) * 460, -240 - fila * 250), new Vector2(430, 225));
            c.raycastTarget = laTiene;
            Text n = UIFabrica.Texto("Nombre", c.transform, p.nombre, 28, laTiene ? UIFabrica.Oro : new Color(1, 1, 1, 0.3f), TextAnchor.UpperCenter, true);
            UIFabrica.Poner(n.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(390, 40));
            Text dsc = UIFabrica.Texto("Desc", c.transform, laTiene ? p.descripcion : "No conseguiste esta prueba.", 22, laTiene ? Color.white : new Color(1, 1, 1, 0.3f), TextAnchor.UpperCenter);
            UIFabrica.Poner(dsc.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -74), new Vector2(380, 130));
            if (!laTiene && iconoCandado != null)
            {
                Image cand = UIFabrica.Icono("Candado", c.transform, iconoCandado, Color.white);
                UIFabrica.Poner(cand.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(54, 54));
            }
            if (!laTiene) continue;
            Button b = c.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            c.gameObject.AddComponent<BotonVivo>();
            b.onClick.AddListener(() =>
            {
                SonarClic();
                if (elegidas.Contains(idx)) elegidas.Remove(idx);
                else if (elegidas.Count < 3) elegidas.Add(idx);
                c.color = elegidas.Contains(idx) ? new Color(0.95f, 0.6f, 0.2f) : new Color(0.12f, 0.22f, 0.28f);
                contador.text = elegidas.Count + " / 3 pruebas elegidas";
                presentar.interactable = elegidas.Count == 3;
            });
        }
        contador = UIFabrica.Texto("Contador", t, "0 / 3 pruebas elegidas", 24, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter);
        UIFabrica.Poner(contador.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 162), new Vector2(600, 34));
        presentar = BotonEn(t, "Presentar pruebas", true, new Vector2(0, 80), new Vector2(460, 90), () =>
        {
            int correctas = 0;
            foreach (int e in elegidas) if (pruebas[e].verdadera) correctas++;
            CerrarYJugar();
            alPresentar(correctas);
        });
        presentar.interactable = false;
    }

    // ---------- nivel completado ----------
    public void NivelCompletado(int n, string nombre, int estrellas, int vidasPerdidas, bool ficha)
    {
        RectTransform t = NuevoModal("Completado", new Vector2(1100, 960));
        Titulo(t, "¡NIVEL COMPLETADO!", -60, UIFabrica.Oro, 58);
        Parrafo(t, n + ".  " + nombre, -130, 50, Color.white, 32);
        for (int i = 0; i < 3; i++)
        {
            bool llena = i < estrellas;
            Sprite s = llena ? (estrellaLlena != null ? estrellaLlena : UIFabrica.Estrella) : (estrellaVacia != null ? estrellaVacia : UIFabrica.Estrella);
            Image e = UIFabrica.Icono("Estrella" + i, t, s, llena ? (estrellaLlena != null ? Color.white : UIFabrica.Oro) : new Color(1, 1, 1, estrellaVacia != null ? 1f : 0.15f));
            UIFabrica.Poner(e.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 170, -290 + (i == 1 ? 20 : 0)), new Vector2(i == 1 ? 170 : 140, i == 1 ? 170 : 140));
            e.gameObject.AddComponent<Aparecer>().retraso = 0.25f + i * 0.3f;
        }
        string lineas = "<color=#7fe0d8>•</color>  Nivel terminado\n"
                      + (vidasPerdidas == 0 ? "<color=#7fe0d8>•</color>  Sin perder vidas" : "<color=#888888>•  Perdiste " + vidasPerdidas + (vidasPerdidas == 1 ? " vida" : " vidas") + "</color>") + "\n"
                      + (ficha ? "<color=#7fe0d8>•</color>  Encontraste la Ficha del río " + n : "<color=#888888>•  Te faltó la Ficha del río " + n + "</color>");
        Parrafo(t, lineas, -420, 140, Color.white, 27);
        // la historia: qué lograste y qué viene
        string logrado = n < DatosJuego.Logrados.Length ? DatosJuego.Logrados[n] : "";
        Image hist = UIFabrica.Tarjeta("Historia", t, 0.97f);
        UIFabrica.Poner(hist.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -575), new Vector2(980, 170));
        Text ht = UIFabrica.Texto("Titulo", hist.transform, "LO QUE LOGRASTE", 20, UIFabrica.Oro, TextAnchor.UpperLeft, true);
        UIFabrica.Poner(ht.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -16), new Vector2(600, 28));
        Text hx = UIFabrica.Texto("Texto", hist.transform, logrado, 24, Color.white, TextAnchor.UpperLeft);
        UIFabrica.Poner(hx.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -48), new Vector2(930, 70));
        if (n < DatosJuego.TotalNiveles)
        {
            Text hv = UIFabrica.Texto("Viene", hist.transform, "Lo que viene:  " + (n + 1) + ". " + DatosJuego.NombresNiveles[n + 1], 21, new Color(0.7f, 0.86f, 0.96f), TextAnchor.UpperLeft, true);
            UIFabrica.Poner(hv.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -126), new Vector2(930, 30));
        }
        hist.gameObject.AddComponent<Aparecer>().retraso = 1.2f;
        if (n < DatosJuego.TotalNiveles)
        {
            BotonEn(t, "Repetir", false, new Vector2(-320, 80), new Vector2(260, 86), () => { CerrarYJugar(); Juego.I.ReiniciarNivel(); });
            BotonEn(t, "Siguiente nivel", true, new Vector2(20, 80), new Vector2(380, 86), () => { CerrarYJugar(); Juego.I.SiguienteNivel(); });
            BotonEn(t, "Menú", false, new Vector2(330, 80), new Vector2(200, 86), () => { CerrarYJugar(); Juego.I.IrAlMenu(); });
        }
        else BotonEn(t, "Menú", true, new Vector2(0, 80), new Vector2(300, 86), () => { CerrarYJugar(); Juego.I.IrAlMenu(); });
    }

    // ---------- perdiste ----------
    public void Perdiste(string motivo)
    {
        RectTransform t = NuevoModal("Perdiste", new Vector2(900, 560));
        Titulo(t, "¡PERDISTE!", -70, UIFabrica.Rojo, 64);
        Parrafo(t, motivo, -160, 120, Color.white, 30);
        Parrafo(t, "No te rindas: el río te necesita.", -280, 50, new Color(1, 1, 1, 0.6f), 24);
        BotonEn(t, "Reintentar nivel", true, new Vector2(160, 80), new Vector2(380, 90), () => { CerrarYJugar(); Juego.I.ReiniciarNivel(); });
        BotonEn(t, "Menú", false, new Vector2(-190, 80), new Vector2(260, 90), () => { CerrarYJugar(); Juego.I.IrAlMenu(); });
    }

    // ---------- final ----------
    public void Final(int tipo, int correctas, int fichas)
    {
        RectTransform t = NuevoModal("Final", new Vector2(1300, 880));
        Color c = tipo == 0 ? UIFabrica.Agua : tipo == 1 ? UIFabrica.Oro : UIFabrica.Rojo;
        if (iconoTrucha != null)
        {
            Image ic = UIFabrica.Icono("Trucha", t, iconoTrucha, Color.white);
            UIFabrica.Poner(ic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(120, 120));
        }
        Titulo(t, "FINAL:  " + DatosJuego.Finales[tipo], -175, c, 60);
        Parrafo(t, DatosJuego.TextosFinales[tipo], -240, 320, Color.white, 29);
        Parrafo(t, "Pruebas correctas: " + correctas + "/3     •     Fichas del río: " + fichas + "/" + DatosJuego.TotalNiveles + "     •     Estrellas: " + Juego.I.TotalEstrellas + "/" + Juego.EstrellasMax,
                -590, 50, UIFabrica.Crema, 24);
        Parrafo(t, "Este juego está inspirado en un caso real ocurrido en Pariahuanca, Junín. Cuidar el agua es tarea de todos (ODS 6 y ODS 15).",
                -650, 80, new Color(1, 1, 1, 0.6f), 22);
        if (Juego.I.Nivel < DatosJuego.TotalNiveles)
        {
            BotonEn(t, "Créditos", false, new Vector2(-420, 80), new Vector2(260, 90), () => { CerrarYJugar(); Juego.I.IrAlMenu(); Creditos(); });
            BotonEn(t, "¡A celebrar con el pueblo!", true, new Vector2(0, 80), new Vector2(520, 90), () => { CerrarYJugar(); Juego.I.Jugar(Juego.I.Nivel + 1); });
            BotonEn(t, "Menú", false, new Vector2(420, 80), new Vector2(220, 90), () => { CerrarYJugar(); Juego.I.IrAlMenu(); });
        }
        else
        {
            BotonEn(t, "Créditos", false, new Vector2(-200, 80), new Vector2(320, 90), () => { CerrarYJugar(); Juego.I.IrAlMenu(); Creditos(); });
            BotonEn(t, "Menú principal", true, new Vector2(200, 80), new Vector2(380, 90), () => { CerrarYJugar(); Juego.I.IrAlMenu(); });
        }
    }

    // ---------- pausa ----------
    public void Pausa()
    {
        RectTransform t = NuevoModal("Pausa", new Vector2(640, 760));
        modalEsPausa = true;
        Titulo(t, "PAUSA", -60, UIFabrica.Oro, 56);
        string[] textos = { "Continuar", "Reiniciar nivel", "Cuaderno de campo", "Opciones", "Menú principal" };
        Action[] acciones =
        {
            () => CerrarYJugar(),
            () => { CerrarYJugar(); Juego.I.ReiniciarNivel(); },
            () => MostrarManual(() => { Time.timeScale = 1f; }),
            () => Opciones(true),
            () => { CerrarYJugar(); Juego.I.IrAlMenu(); },
        };
        for (int i = 0; i < textos.Length; i++)
            BotonEn(t, textos[i], i == 0, new Vector2(0, -170 - i * 108), new Vector2(460, 90), acciones[i], new Vector2(0.5f, 1f));
    }

    // =====================================================================
    // MENÚ PRINCIPAL Y SUS PANTALLAS
    // =====================================================================
    public void MostrarMenu()
    {
        CerrarModal();
        if (dialogoAbierto) { dialogo.SetActive(false); dialogoAbierto = false; }
        if (menu != null) Destroy(menu);
        RectTransform m = UIFabrica.Rect("Menu", raiz);
        UIFabrica.Llenar(m);
        menu = m.gameObject;
        MenuVivo vivo = menu.AddComponent<MenuVivo>();

        // ---- cielo de misterio nocturno ----
        // viñeta oscura alrededor y un degradado azul noche desde la izquierda
        Image vineta = UIFabrica.Icono("Vineta", m, UIFabrica.Vineta, new Color(0.03f, 0.02f, 0.09f, 0.85f));
        UIFabrica.Llenar(vineta.rectTransform);
        vineta.preserveAspect = false;
        Image degradado = UIFabrica.Icono("Degradado", m, UIFabrica.Degradado, new Color(0.04f, 0.04f, 0.13f, 0.93f));
        degradado.preserveAspect = false;
        UIFabrica.Poner(degradado.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(1150, 2400));

        // luna con halo
        Image halo = UIFabrica.Icono("HaloLuna", m, UIFabrica.Suave, new Color(0.5f, 0.8f, 0.92f, 0.35f));
        UIFabrica.Poner(halo.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(1180, -190), new Vector2(520, 520));
        Image halo2 = UIFabrica.Icono("HaloLuna2", m, UIFabrica.Suave, new Color(0.95f, 0.9f, 1f, 0.35f));
        UIFabrica.Poner(halo2.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(1180, -190), new Vector2(250, 250));
        Image luna = UIFabrica.Icono("Luna", m, UIFabrica.Circulo, new Color(0.98f, 0.95f, 0.86f, 0.95f));
        UIFabrica.Poner(luna.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(1180, -190), new Vector2(150, 150));
        Image sombraLuna = UIFabrica.Icono("SombraLuna", m, UIFabrica.Circulo, new Color(0.04f, 0.13f, 0.21f, 0.9f));
        UIFabrica.Poner(sombraLuna.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(1218, -168), new Vector2(140, 140));
        vivo.halo = halo.rectTransform;

        // estrellas que titilan, luciérnagas que suben y neblina que se arrastra
        RectTransform capa = UIFabrica.Rect("Particulas", m);
        UIFabrica.Llenar(capa);
        vivo.CrearEstrellas(capa, 70);
        vivo.CrearParticulas(capa, 30);
        vivo.CrearNeblina(capa, 4);

        Image brilloLogo = UIFabrica.Icono("BrilloLogo", m, UIFabrica.Suave, new Color(0.22f, 0.6f, 0.78f, 0.35f));
        UIFabrica.Poner(brilloLogo.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(400, -150), new Vector2(900, 420));
        if (logo != null)
        {
            Image l = UIFabrica.Icono("Logo", m, logo, Color.white);
            UIFabrica.Poner(l.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(400, -36), new Vector2(640, 240));
            l.gameObject.AddComponent<Flotar>();
            l.gameObject.AddComponent<Aparecer>().duracion = 0.6f;
        }
        else
        {
            Text tl = UIFabrica.Texto("Logo", m, "HASTA LA ÚLTIMA\nTRUCHA", 76, Color.white, TextAnchor.UpperCenter, true);
            UIFabrica.Poner(tl.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(400, -60), new Vector2(760, 220));
            UIFabrica.Sombrear(tl, 4f, 0.6f);
        }

        Juego j = Juego.I;
        bool hayProgreso = j.NivelDesbloqueado > 1;
        var items = new List<ItemMenu>();
        if (hayProgreso)
            items.Add(new ItemMenu("Continuar  •  Nivel " + j.NivelDesbloqueado, iconoMapa,
                "Sigue tu investigación", "Vuelves al nivel " + j.NivelDesbloqueado + ": " + DatosJuego.NombresNiveles[j.NivelDesbloqueado] + ".",
                () => { CerrarMenu(); j.Jugar(j.NivelDesbloqueado); }));
        items.Add(new ItemMenu(hayProgreso ? "Nueva partida" : "Jugar", iconoTrucha,
            "La herida del Yuracyacu", "Llegas a Pariahuanca como la Dra. Valeria Ríos. Más de 2 millones de truchas murieron... ¿quién envenenó el río?",
            () => { CerrarMenu(); j.Jugar(1); }));
        items.Add(new ItemMenu("Niveles", iconoMapa,
            "Elige un nivel", "Juega cualquiera de los niveles que ya desbloqueaste y consigue las 3 estrellas en cada uno.\nEstrellas: " + j.TotalEstrellas + " / " + Juego.EstrellasMax,
            Niveles));
        items.Add(new ItemMenu("Fichas del río", iconoExpediente,
            "Tu expediente", "Las monedas doradas guardan datos reales del caso. Has encontrado " + j.TotalFichas + " de " + DatosJuego.TotalNiveles + ".",
            Fichas));
        items.Add(new ItemMenu("Logros", estrellaLlena,
            "Logros", "Desafíos especiales: pasar sin ser vista, convencer a todo el pueblo, sanar el río...",
            Logros));
        items.Add(new ItemMenu("Cuaderno de campo", iconoEscaner,
            "Cómo se juega", "Controles, herramientas, peligros y cómo conseguir estrellas.",
            () => MostrarManual(null)));
        items.Add(new ItemMenu("Opciones", iconoOjo,
            "Opciones", "Volumen, música, dificultad, sensibilidad de la cámara y pantalla completa.",
            () => Opciones(false)));
        items.Add(new ItemMenu("Créditos", iconoConfianza,
            "Créditos", "Quiénes hicieron este juego y en qué se inspiraron.",
            Creditos));
        if (Application.platform != RuntimePlatform.WebGLPlayer)
            items.Add(new ItemMenu("Salir", iconoPausa, "Salir", "Cierra el juego. ¡El río te espera de vuelta!", Application.Quit));

        // tarjeta de información (cambia al pasar el mouse)
        Image info = UIFabrica.Tarjeta("Info", m, 0.95f);
        UIFabrica.Poner(info.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 130), new Vector2(640, 190));
        Image infoIcono = UIFabrica.Icono("Icono", info.transform, null, Color.white);
        UIFabrica.Poner(infoIcono.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(84, 84));
        Text infoTitulo = UIFabrica.Texto("Titulo", info.transform, "", 30, UIFabrica.Oro, TextAnchor.UpperLeft, true);
        UIFabrica.Poner(infoTitulo.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(128, -22), new Vector2(490, 42));
        Text infoTexto = UIFabrica.Texto("Texto", info.transform, "", 23, Color.white);
        infoTexto.lineSpacing = 1.1f;
        UIFabrica.Poner(infoTexto.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(128, -68), new Vector2(490, 110));
        vivo.info = info.rectTransform; vivo.infoIcono = infoIcono; vivo.infoTitulo = infoTitulo; vivo.infoTexto = infoTexto;

        // progreso (arriba a la derecha)
        Image prog = UIFabrica.Tarjeta("Progreso", m, 0.9f);
        UIFabrica.Poner(prog.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -36), new Vector2(430, 196));
        int logros = 0;
        for (int i = 0; i < DatosJuego.Logros.GetLength(0); i++) if (PlayerPrefs.GetInt("logro_" + DatosJuego.Logros[i, 0], 0) == 1) logros++;
        FilaProgreso(prog.rectTransform, 0, "Estrellas", j.TotalEstrellas, Juego.EstrellasMax, UIFabrica.Oro);
        FilaProgreso(prog.rectTransform, 1, "Fichas del río", j.TotalFichas, DatosJuego.TotalNiveles, UIFabrica.Oro);
        FilaProgreso(prog.rectTransform, 2, "Logros", logros, DatosJuego.Logros.GetLength(0), UIFabrica.Turquesa);
        prog.gameObject.AddComponent<Aparecer>().retraso = 0.3f;

        // botones con ícono
        Image marcadorSel = UIFabrica.Panel("Seleccion", m, UIFabrica.Oro);
        marcadorSel.rectTransform.anchorMin = marcadorSel.rectTransform.anchorMax = new Vector2(0, 1);
        marcadorSel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        marcadorSel.rectTransform.sizeDelta = new Vector2(10, 40);
        vivo.marcador = marcadorSel.rectTransform;
        for (int i = 0; i < items.Count; i++)
        {
            ItemMenu it = items[i];
            int idx = i;
            RectTransform rb = BotonMenu(m, "Item" + i, it, i == 0, out BotonVivo bv);
            UIFabrica.Poner(rb, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(410, -318 - i * 64), new Vector2(470, 56));
            bv.alEntrar = () => vivo.Seleccionar(idx, false);
            Deslizar d = rb.gameObject.AddComponent<Deslizar>();
            d.retraso = 0.15f + i * 0.06f;
            vivo.Agregar(rb, bv, it);
        }
        vivo.Seleccionar(0, false);

        // consejos que van cambiando
        Image barra = UIFabrica.Tarjeta("BarraConsejos", m, 0.95f);
        UIFabrica.Poner(barra.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 30), new Vector2(1000, 96));
        Image foco = UIFabrica.Icono("Foco", barra.transform, UIFabrica.Circulo, UIFabrica.Oro);
        UIFabrica.Poner(foco.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(34, -30), new Vector2(14, 14));
        Text consejo = UIFabrica.Texto("Consejo", barra.transform, "", 22, new Color(1f, 0.95f, 0.85f), TextAnchor.MiddleLeft);
        UIFabrica.Poner(consejo.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(54, -10), new Vector2(930, 40));
        vivo.consejo = consejo;
        Text pie = UIFabrica.Texto("Pie", barra.transform, "W / S o flechas: elegir   •   Enter: entrar   •   ODS 6 Agua limpia   •   ODS 15 Vida de ecosistemas",
                                   18, new Color(0.7f, 0.86f, 0.96f), TextAnchor.MiddleLeft);
        UIFabrica.Poner(pie.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(54, -52), new Vector2(930, 32));

        // una trucha que salta de vez en cuando

    }

    /// Botón del menú: vidrio oscuro con borde violeta; al elegirlo brilla en dorado.
    RectTransform BotonMenu(RectTransform padre, string nombre, ItemMenu it, bool principal, out BotonVivo bv)
    {
        RectTransform raizB = UIFabrica.Rect(nombre, padre);
        Image brillo = UIFabrica.Icono("Brillo", raizB, UIFabrica.Suave, new Color(1f, 0.8f, 0.3f, 0f));
        brillo.preserveAspect = false;
        UIFabrica.Llenar(brillo.rectTransform, -22f);
        Image borde = UIFabrica.Panel("Borde", raizB, new Color(UIFabrica.Violeta.r, UIFabrica.Violeta.g, UIFabrica.Violeta.b, 0.55f));
        UIFabrica.Llenar(borde.rectTransform);
        borde.raycastTarget = true;
        Image fondo = UIFabrica.Panel("Fondo", borde.transform, new Color(0.06f, 0.06f, 0.16f, 0.88f));
        UIFabrica.Llenar(fondo.rectTransform, 2f);
        Image circulo = UIFabrica.Icono("Circulo", borde.transform, UIFabrica.Circulo, new Color(0.09f, 0.24f, 0.37f));
        UIFabrica.Poner(circulo.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(44, 44));
        Image ic = UIFabrica.Icono("Icono", circulo.transform, it.icono, Color.white);
        UIFabrica.Llenar(ic.rectTransform, 6f);
        Text t = UIFabrica.Texto("Texto", borde.transform, it.texto, 27, new Color(0.93f, 0.92f, 1f), TextAnchor.MiddleLeft, false);
        UIFabrica.Llenar(t.rectTransform);
        t.rectTransform.offsetMin = new Vector2(66f, 4f);
        Text flecha = UIFabrica.Texto("Flecha", borde.transform, "»", 30, UIFabrica.Oro, TextAnchor.MiddleRight, true);
        UIFabrica.Llenar(flecha.rectTransform);
        flecha.rectTransform.offsetMax = new Vector2(-18f, 0f);

        Button b = borde.gameObject.AddComponent<Button>();
        b.targetGraphic = borde;
        ColorBlock cb = b.colors; cb.highlightedColor = Color.white; cb.pressedColor = new Color(0.8f, 0.8f, 0.8f); cb.selectedColor = Color.white; b.colors = cb;
        b.onClick.AddListener(SonarClic);
        b.onClick.AddListener(() => it.accion());
        bv = borde.gameObject.AddComponent<BotonVivo>();
        EstiloBotonMenu e = raizB.gameObject.AddComponent<EstiloBotonMenu>();
        e.bv = bv; e.borde = borde; e.fondo = fondo; e.circulo = circulo; e.texto = t; e.brillo = brillo; e.flecha = flecha; e.principal = principal;
        return raizB;
    }

    void FilaProgreso(RectTransform padre, int fila, string nombre, int valor, int max, Color color)
    {
        float y = -24 - fila * 56;
        Text n = UIFabrica.Texto("N" + fila, padre, nombre, 21, Color.white, TextAnchor.MiddleLeft, true);
        UIFabrica.Poner(n.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, y), new Vector2(200, 30));
        Text v = UIFabrica.Texto("V" + fila, padre, valor + " / " + max, 21, color, TextAnchor.MiddleRight, true);
        UIFabrica.Poner(v.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-26, y), new Vector2(150, 30));
        Image r = UIFabrica.Barra("B" + fila, padre, null, color, out RectTransform rb);
        UIFabrica.Poner(rb, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, y - 30), new Vector2(378, 14));
        UIFabrica.Valor(r, max > 0 ? (float)valor / max : 0f);
    }

    void CerrarMenu()
    {
        if (menu != null) Destroy(menu);
        menu = null;
    }

    public void OcultarMenus()
    {
        CerrarMenu();
        CerrarModal();
        Time.timeScale = 1f;
    }

    void Volver(RectTransform t, bool desdePausa)
    {
        BotonEn(t, "Volver", false, new Vector2(0, 70), new Vector2(300, 84), () =>
        {
            CerrarModal();
            if (desdePausa) Pausa();
            else if (Juego.I.EnMenu) Time.timeScale = 1f;
            else Time.timeScale = 1f;
        });
    }

    // ---------- niveles ----------
    void Niveles()
    {
        RectTransform t = NuevoModal("Niveles", new Vector2(1760, 960), false, false);
        Titulo(t, "ELIGE UN NIVEL", -56, UIFabrica.Oro, 48);
        Juego j = Juego.I;
        for (int n = 1; n <= DatosJuego.TotalNiveles; n++)
        {
            int nivel = n;
            int col = (n - 1) % 7, fila = (n - 1) / 7;
            bool abierto = n <= j.NivelDesbloqueado;
            Image c = UIFabrica.Panel("Nivel" + n, t, abierto ? new Color(0.05f, 0.15f, 0.24f) : new Color(0.08f, 0.08f, 0.13f));
            UIFabrica.Poner(c.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((col - 3f) * 244, -108 - fila * 248), new Vector2(232, 230));
            Text num = UIFabrica.Texto("Num", c.transform, n.ToString(), 60, abierto ? UIFabrica.Oro : new Color(1, 1, 1, 0.2f), TextAnchor.UpperCenter, true);
            UIFabrica.Poner(num.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(220, 76));
            Text nom = UIFabrica.Texto("Nombre", c.transform, DatosJuego.NombresNiveles[n], 22, abierto ? Color.white : new Color(1, 1, 1, 0.3f), TextAnchor.UpperCenter, true);
            UIFabrica.Poner(nom.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(214, 64));
            if (abierto)
            {
                for (int s = 0; s < 3; s++)
                {
                    bool llena = s < j.Estrellas(n);
                    Image e = UIFabrica.Icono("E" + s, c.transform, llena ? (estrellaLlena != null ? estrellaLlena : UIFabrica.Estrella) : (estrellaVacia != null ? estrellaVacia : UIFabrica.Estrella),
                                             llena ? (estrellaLlena != null ? Color.white : UIFabrica.Oro) : new Color(1, 1, 1, estrellaVacia != null ? 1f : 0.15f));
                    UIFabrica.Poner(e.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2((s - 1) * 56, 18), new Vector2(50, 50));
                }
                c.raycastTarget = true;
                Button b = c.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                c.gameObject.AddComponent<BotonVivo>();
                b.onClick.AddListener(() => { SonarClic(); CerrarModal(); CerrarMenu(); Time.timeScale = 1f; Juego.I.Jugar(nivel); });
            }
            else
            {
                Image cand = UIFabrica.Icono("Candado", c.transform, iconoCandado, new Color(1, 1, 1, 0.35f));
                UIFabrica.Poner(cand.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(56, 56));
            }
        }
        Volver(t, false);
    }

    // ---------- fichas del río ----------
    void Fichas()
    {
        RectTransform t = NuevoModal("Fichas", new Vector2(1760, 980), true, false);
        Titulo(t, "FICHAS DEL RÍO  •  " + Juego.I.TotalFichas + "/" + DatosJuego.TotalNiveles, -50, new Color(0.45f, 0.28f, 0.15f), 44);
        Interactuable[] todas = Resources.FindObjectsOfTypeAll<Interactuable>();
        for (int n = 1; n <= DatosJuego.TotalNiveles; n++)
        {
            string id = "ficha_" + n.ToString("00");
            bool tiene = Juego.TieneFicha(id);
            Interactuable f = null;
            foreach (Interactuable it in todas) if (it.id == id) { f = it; break; }
            int col = (n - 1) % 4, fila = (n - 1) / 4;
            Image c = UIFabrica.Panel("F" + n, t, tiene ? new Color(1f, 0.93f, 0.75f) : new Color(0.9f, 0.86f, 0.78f));
            UIFabrica.Poner(c.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((col - 1.5f) * 425, -104 - fila * 152), new Vector2(415, 144));
            Image moneda = UIFabrica.Icono("Moneda", c.transform, UIFabrica.Circulo, tiene ? UIFabrica.Oro : new Color(0.6f, 0.6f, 0.6f, 0.5f));
            UIFabrica.Poner(moneda.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(64, 64));
            Text num = UIFabrica.Texto("Num", moneda.transform, n.ToString(), 30, tiene ? new Color(0.45f, 0.28f, 0.1f) : Color.white, TextAnchor.MiddleCenter, true);
            UIFabrica.Llenar(num.rectTransform);
            string titulo = tiene && f != null ? f.titulo : "Ficha " + n + ":  ???";
            string texto = tiene && f != null ? f.texto : "Búscala en el nivel " + n + ". Brilla y flota.";
            Text a = UIFabrica.Texto("Titulo", c.transform, titulo, 23, new Color(0.35f, 0.2f, 0.1f), TextAnchor.UpperLeft, true);
            UIFabrica.Poner(a.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(92, -8), new Vector2(312, 30));
            Text b = UIFabrica.Texto("Texto", c.transform, texto, 16, new Color(0.25f, 0.2f, 0.15f));
            UIFabrica.Poner(b.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(92, -38), new Vector2(312, 104));
        }
        Volver(t, false);
    }

    // ---------- logros ----------
    void Logros()
    {
        RectTransform t = NuevoModal("Logros", new Vector2(1100, 980), false, false);
        Titulo(t, "LOGROS", -56, UIFabrica.Oro, 48);
        for (int i = 0; i < DatosJuego.Logros.GetLength(0); i++)
        {
            bool ok = PlayerPrefs.GetInt("logro_" + DatosJuego.Logros[i, 0], 0) == 1;
            Image c = UIFabrica.Panel("L" + i, t, ok ? new Color(0.15f, 0.3f, 0.32f) : new Color(0.1f, 0.12f, 0.14f));
            UIFabrica.Poner(c.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -116 - i * 88), new Vector2(940, 80));
            Image e = UIFabrica.Icono("E", c.transform, ok ? (estrellaLlena != null ? estrellaLlena : UIFabrica.Estrella) : (iconoCandado != null ? iconoCandado : UIFabrica.Estrella),
                                     ok ? (estrellaLlena != null ? Color.white : UIFabrica.Oro) : new Color(1, 1, 1, 0.3f));
            UIFabrica.Poner(e.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(56, 56));
            Text a = UIFabrica.Texto("N", c.transform, DatosJuego.Logros[i, 1], 26, ok ? UIFabrica.Oro : new Color(1, 1, 1, 0.5f), TextAnchor.UpperLeft, true);
            UIFabrica.Poner(a.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(90, -8), new Vector2(820, 34));
            Text b = UIFabrica.Texto("D", c.transform, DatosJuego.Logros[i, 2], 20, new Color(1, 1, 1, ok ? 0.85f : 0.45f));
            UIFabrica.Poner(b.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(90, -44), new Vector2(820, 30));
        }
        Volver(t, false);
    }

    // ---------- créditos ----------
    public void Creditos()
    {
        RectTransform t = NuevoModal("Creditos", new Vector2(1100, 820), false, false);
        Titulo(t, "CRÉDITOS", -60, UIFabrica.Oro, 50);
        Parrafo(t,
            "<b>Hasta la Última Trucha: La Herida del Yuracyacu</b>\n\n" +
            "<color=#ffd166>Desarrollo y programación</color>\nNoemi Cielo Limache Cunyas\n\n" +
            "<color=#ffd166>Personajes 3D</color>\nAnyeli Eliana Castro Inga\n\n" +
            "<color=#ffd166>Curso</color>\nDesarrollo de Videojuegos\n\n" +
            "Hecho con Unity 6. Inspirado en Alba, Firewatch, Beyond Blue y Terra Nil.\n" +
            "Los personajes y empresas de la historia son ficticios.",
            -130, 560, Color.white, 27);
        Volver(t, false);
    }

    // ---------- opciones ----------
    void Opciones(bool desdePausa)
    {
        RectTransform t = NuevoModal("Opciones", new Vector2(1000, 900), false, desdePausa);
        Titulo(t, "OPCIONES", -60, UIFabrica.Oro, 50);

        Deslizador(t, "Volumen general", -170, PlayerPrefs.GetFloat("vol_general", 0.9f), v => { PlayerPrefs.SetFloat("vol_general", v); AudioListener.volume = v; });
        Deslizador(t, "Música", -270, PlayerPrefs.GetFloat("vol_musica", 0.6f), v => PlayerPrefs.SetFloat("vol_musica", v));
        Deslizador(t, "Sensibilidad de la cámara", -370, PlayerPrefs.GetFloat("sensibilidad", 0.5f), v =>
        {
            PlayerPrefs.SetFloat("sensibilidad", v);
            CamaraSeguir cs = Camera.main != null ? Camera.main.GetComponent<CamaraSeguir>() : null;
            if (cs != null) cs.sensibilidad = Mathf.Lerp(1f, 6f, v);
        });

        Text dl = UIFabrica.Texto("Dificultad", t, "Dificultad", 26, Color.white, TextAnchor.MiddleLeft, true);
        UIFabrica.Poner(dl.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(-250, -470), new Vector2(400, 40));
        string[] nombres = { "Fácil", "Normal", "Difícil" };
        var botones = new Button[3];
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            botones[i] = BotonEn(t, nombres[i], PlayerPrefs.GetInt("dificultad", 1) == i, new Vector2(-150 + i * 230, -540), new Vector2(210, 76), () =>
            {
                PlayerPrefs.SetInt("dificultad", k);
                GuardiaVigia.Dificultad = Juego.Dificultad;
                Opciones(desdePausa);
            }, new Vector2(0.5f, 1f));
        }
        Text dd = UIFabrica.Texto("Desc", t, "Fácil: los vigías ven menos y equivocarte no quita vidas.   Difícil: ven más lejos y corren más.", 19, new Color(1, 1, 1, 0.55f), TextAnchor.MiddleCenter);
        UIFabrica.Poner(dd.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -605), new Vector2(880, 40));

        BotonEn(t, Screen.fullScreen ? "Salir de pantalla completa" : "Pantalla completa", false, new Vector2(-220, 170), new Vector2(400, 76), () => { Screen.fullScreen = !Screen.fullScreen; });
        BotonEn(t, "Borrar progreso", false, new Vector2(220, 170), new Vector2(360, 76), () =>
        {
            Juego.I.BorrarProgreso();
            Aviso("Progreso borrado", UIFabrica.Rojo);
            if (Juego.I.EnMenu) { CerrarModal(); MostrarMenu(); }
        });
        Volver(t, desdePausa);
    }

    void Deslizador(RectTransform padre, string nombre, float y, float valor, Action<float> cambio)
    {
        Text l = UIFabrica.Texto(nombre, padre, nombre, 26, Color.white, TextAnchor.MiddleLeft, true);
        UIFabrica.Poner(l.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(-250, y), new Vector2(400, 40));

        RectTransform r = UIFabrica.Rect("Slider_" + nombre, padre);
        UIFabrica.Poner(r, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(220, y), new Vector2(420, 34));
        Image fondo = UIFabrica.Panel("Fondo", r, new Color(0.03f, 0.08f, 0.1f, 1f), true, UIFabrica.BarraFondo);
        UIFabrica.Llenar(fondo.rectTransform);
        RectTransform area = UIFabrica.Rect("Area", r); UIFabrica.Llenar(area, 4f);
        Image relleno = UIFabrica.Panel("Relleno", area, UIFabrica.Turquesa);
        UIFabrica.Llenar(relleno.rectTransform);
        RectTransform areaMango = UIFabrica.Rect("AreaMango", r); UIFabrica.Llenar(areaMango);
        areaMango.offsetMin = new Vector2(16, 0); areaMango.offsetMax = new Vector2(-16, 0);
        Image mango = UIFabrica.Icono("Mango", areaMango, UIFabrica.Circulo, UIFabrica.Oro);
        mango.rectTransform.sizeDelta = new Vector2(44, 44);
        mango.raycastTarget = true;

        Slider s = r.gameObject.AddComponent<Slider>();
        s.fillRect = relleno.rectTransform;
        s.handleRect = mango.rectTransform;
        s.targetGraphic = mango;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0f; s.maxValue = 1f;
        s.value = valor;
        s.onValueChanged.AddListener(v => cambio(v));
        fondo.raycastTarget = true;
    }

    // ---------- Cuaderno de campo (manual) ----------
    static readonly string[] PaginasManual =
    {
        "<b>Tu misión</b>\n\nEres la <color=#2b8f8a><b>Dra. Valeria Ríos</b></color>, bióloga. En el río Yuracyacu murieron más de 2 millones de truchas por un derrame de cianuro.\n\nInvestiga qué pasó, consigue pruebas, ayuda al pueblo y <b>sana el río</b> a lo largo de 20 niveles.",
        "<b>Cómo moverte</b>\n\n<b>W A S D</b> o flechas: caminar\n<b>Shift</b>: correr\n<b>Espacio</b>: saltar\n<b>Clic derecho + mouse</b>: girar la cámara\n<b>Rueda del mouse</b>: acercar o alejar\n<b>Esc</b>: pausa",
        "<b>Tus herramientas</b>\n\n<b>E</b>: hablar con las personas, examinar pistas y recoger Fichas del río.\n<b>F</b> (mantener): escanear el agua, tomar muestras, sacar fotos y construir.\n<b>Q</b>: manejar a Chalwa, el dron (cuando estés cerca).",
        "<b>Cómo no perderte</b>\n\nArriba a la izquierda ves tus <b>objetivos</b>. La <color=#c98a00><b>flecha dorada</b></color> junto a Valeria y el <color=#c98a00><b>faro de luz</b></color> te muestran a dónde ir.\n\nCuando terminas las tareas, llega a la <b>meta</b> para pasar de nivel.",
        "<b>Peligros</b>\n\nTienes <color=#d9443f><b>3 vidas</b></color> por nivel.\n• Los <b>encapuchados</b> te buscan con linterna: <color=#c98a00>?</color> sospechan, <color=#d9443f>!</color> te persiguen. Escóndete en las casas.\n• Si corres cerca, te escuchan. Agáchate con <b>C</b>: te ven desde menos lejos, y menos aún entre el pasto.\n• Lanza una piedra con <b>G</b> para distraerlos.\n• La <b>niebla de cianuro</b> gasta tu traje: recárgalo en las estaciones azules.",
        "<b>Estrellas y Fichas</b>\n\nCada nivel da hasta <b>3 estrellas</b>:\n1. Terminar el nivel.\n2. No perder ninguna vida.\n3. Encontrar la <color=#c98a00><b>Ficha del río</b></color> (moneda dorada que flota).\n\nLas 20 fichas cuentan datos sobre el caso y el cuidado del agua, y ayudan a conseguir el mejor final.",
    };

    public void MostrarManual(Action alTerminar)
    {
        int pag = 0;
        RectTransform t = NuevoModal("Manual", new Vector2(1250, 860), true, true);
        Titulo(t, "CUADERNO DE CAMPO", -55, new Color(0.45f, 0.28f, 0.15f), 46);
        Text cuerpo = Parrafo(t, "", -140, 520, new Color(0.18f, 0.14f, 0.1f), 31, TextAnchor.UpperLeft);
        Text num = UIFabrica.Texto("Num", t, "", 22, new Color(0.45f, 0.28f, 0.15f, 0.8f), TextAnchor.MiddleCenter, true);
        UIFabrica.Poner(num.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(300, 34));
        Button ant = null, sig = null;
        Text sigTexto = null;
        Action pintar = () =>
        {
            cuerpo.text = PaginasManual[pag];
            num.text = (pag + 1) + " / " + PaginasManual.Length;
            ant.interactable = pag > 0;
            sigTexto.text = pag == PaginasManual.Length - 1 ? (alTerminar != null && Juego.I.EnMenu ? "¡Empezar!" : "Cerrar") : "Siguiente";
        };
        ant = BotonEn(t, "Anterior", false, new Vector2(-260, 80), new Vector2(300, 86), () => { if (pag > 0) { pag--; pintar(); } });
        sig = BotonEn(t, "Siguiente", true, new Vector2(260, 80), new Vector2(340, 86), () =>
        {
            if (pag < PaginasManual.Length - 1) { pag++; pintar(); return; }
            CerrarModal();
            Time.timeScale = 1f;
            alTerminar?.Invoke();
        });
        sigTexto = sig.GetComponentInChildren<Text>();
        pintar();
    }

    // ---------- pequeñas animaciones ----------
    static void Pop(Transform t)
    {
        Aparecer a = t.gameObject.GetComponent<Aparecer>();
        if (a == null) a = t.gameObject.AddComponent<Aparecer>();
        a.Reiniciar();
    }
}

/// Aparece creciendo con un rebote suave (usa tiempo real: funciona en pausa).
public class Aparecer : MonoBehaviour
{
    public float retraso;
    public float duracion = 0.35f;
    float t;
    public void Reiniciar() { t = 0f; enabled = true; transform.localScale = Vector3.one * 0.6f; }
    void OnEnable() { Reiniciar(); }
    void Update()
    {
        t += Time.unscaledDeltaTime;
        float x = Mathf.Clamp01((t - retraso) / duracion);
        float s = x <= 0f ? 0.001f : 1f + Mathf.Sin(x * Mathf.PI) * 0.12f * (1f - x) + (x < 1f ? -(1f - x) * 0.4f : 0f);
        transform.localScale = Vector3.one * Mathf.Max(0.001f, s);
        if (x >= 1f) { transform.localScale = Vector3.one; enabled = false; }
    }
}

/// Sube y baja suavemente (para el logo del menú).
public class Flotar : MonoBehaviour
{
    Vector2 base0; RectTransform r;
    void Start() { r = (RectTransform)transform; base0 = r.anchoredPosition; }
    void Update() { r.anchoredPosition = base0 + Vector2.up * Mathf.Sin(Time.unscaledTime * 1.6f) * 8f; }
}

/// Una opción del menú principal.
public class ItemMenu
{
    public string texto, titulo, descripcion; public Sprite icono; public Action accion;
    public ItemMenu(string texto, Sprite icono, string titulo, string descripcion, Action accion)
    { this.texto = texto; this.icono = icono; this.titulo = titulo; this.descripcion = descripcion; this.accion = accion; }
}

/// Le da vida al menú: partículas, teclado, tarjeta de información, consejos y la trucha que salta.
public class MenuVivo : MonoBehaviour
{
    public RectTransform info, marcador, trucha, halo;
    readonly List<Image> estrellas = new List<Image>();
    readonly List<float> fasesEstrella = new List<float>();
    readonly List<RectTransform> nieblas = new List<RectTransform>();
    readonly List<float> velNiebla = new List<float>();

    public void CrearEstrellas(RectTransform capa, int n)
    {
        for (int i = 0; i < n; i++)
        {
            float tam = UnityEngine.Random.Range(3f, 8f);
            Image e = UIFabrica.Icono("Estrella" + i, capa, UIFabrica.Circulo, new Color(0.95f, 0.92f, 1f, 0.8f));
            e.rectTransform.anchorMin = e.rectTransform.anchorMax = Vector2.zero;
            e.rectTransform.sizeDelta = new Vector2(tam, tam);
            e.rectTransform.anchoredPosition = new Vector2(UnityEngine.Random.Range(0f, 1920f), UnityEngine.Random.Range(560f, 1075f));
            estrellas.Add(e); fasesEstrella.Add(UnityEngine.Random.Range(0f, 6.28f));
        }
    }

    public void CrearNeblina(RectTransform capa, int n)
    {
        for (int i = 0; i < n; i++)
        {
            Image b = UIFabrica.Icono("Neblina" + i, capa, UIFabrica.Suave, new Color(0.35f, 0.66f, 0.82f, 0.16f));
            b.preserveAspect = false;
            b.rectTransform.anchorMin = b.rectTransform.anchorMax = Vector2.zero;
            b.rectTransform.sizeDelta = new Vector2(UnityEngine.Random.Range(1200f, 1800f), UnityEngine.Random.Range(160f, 260f));
            b.rectTransform.anchoredPosition = new Vector2(UnityEngine.Random.Range(0f, 1920f), UnityEngine.Random.Range(40f, 300f));
            nieblas.Add(b.rectTransform); velNiebla.Add(UnityEngine.Random.Range(12f, 30f) * (i % 2 == 0 ? 1f : -1f));
        }
    }
    public Image infoIcono;
    public Text infoTitulo, infoTexto, consejo;

    readonly List<RectTransform> botones = new List<RectTransform>();
    readonly List<BotonVivo> vivos = new List<BotonVivo>();
    readonly List<ItemMenu> items = new List<ItemMenu>();
    readonly List<RectTransform> particulas = new List<RectTransform>();
    readonly List<Vector3> datos = new List<Vector3>();   // velocidad, fase, amplitud
    int sel;
    float tConsejo = -1f, tTrucha = 3f, tInfo;
    int iConsejo;

    static readonly string[] Consejos =
    {
        "Consejo: mantén [F] cerca de los estanques para escanear el agua.",
        "Consejo: si un encapuchado muestra \"?\", aléjate o escóndete en una casa aliada.",
        "Consejo: correr con [Shift] cerca de los vigías hace ruido.",
        "Consejo: la flecha dorada y el faro de luz te llevan a tu objetivo.",
        "Consejo: cada Ficha del río te da una estrella y un dato real del caso.",
        "Dato: el cianuro se usa en minería para separar el oro de la roca.",
        "Dato: la totora ayuda a limpiar el agua y proteger las orillas.",
    };

    public void Agregar(RectTransform b, BotonVivo v, ItemMenu it) { botones.Add(b); vivos.Add(v); items.Add(it); }

    public void CrearParticulas(RectTransform capa, int n)
    {
        for (int i = 0; i < n; i++)
        {
            bool oro = UnityEngine.Random.value < 0.6f;
            float tam = UnityEngine.Random.Range(6f, 20f);
            Image p = UIFabrica.Icono("P" + i, capa, UIFabrica.Circulo,
                oro ? new Color(1f, 0.85f, 0.4f, UnityEngine.Random.Range(0.25f, 0.7f))
                    : UnityEngine.Random.value < 0.5f ? new Color(0.35f, 0.72f, 0.86f, UnityEngine.Random.Range(0.2f, 0.5f))
                                                      : new Color(0.55f, 1f, 0.3f, UnityEngine.Random.Range(0.15f, 0.4f)));
            p.rectTransform.anchorMin = p.rectTransform.anchorMax = Vector2.zero;
            p.rectTransform.sizeDelta = new Vector2(tam, tam);
            p.rectTransform.anchoredPosition = new Vector2(UnityEngine.Random.Range(0f, 1920f), UnityEngine.Random.Range(0f, 1080f));
            particulas.Add(p.rectTransform);
            datos.Add(new Vector3(UnityEngine.Random.Range(18f, 55f), UnityEngine.Random.Range(0f, 6.28f), UnityEngine.Random.Range(10f, 40f)));
        }
    }

    public void Seleccionar(int i, bool teclado)
    {
        if (botones.Count == 0) return;
        sel = (i + botones.Count) % botones.Count;
        for (int k = 0; k < vivos.Count; k++) if (vivos[k] != null) vivos[k].Resaltado = k == sel;
        ItemMenu it = items[sel];
        if (infoTitulo != null) infoTitulo.text = it.titulo;
        if (infoTexto != null) infoTexto.text = it.descripcion;
        if (infoIcono != null)
        {
            infoIcono.sprite = it.icono != null ? it.icono : UIFabrica.Circulo;
            infoIcono.color = it.icono != null ? Color.white : UIFabrica.Turquesa;
        }
        tInfo = 0f;
        if (teclado) Interfaz.SonarHover();
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        bool hayVentana = Interfaz.I != null && Interfaz.I.HayVentana;

        // teclado
        if (!hayVentana)
        {
            if (Entrada.Arriba) Seleccionar(sel - 1, true);
            if (Entrada.Abajo) Seleccionar(sel + 1, true);
            if (Entrada.Aceptar && sel < items.Count) { Interfaz.SonarClic(); items[sel].accion(); return; }
        }

        // marcador dorado junto al botón elegido
        if (marcador != null && sel < botones.Count && botones[sel] != null)
        {
            Vector2 objetivo = botones[sel].anchoredPosition + new Vector2(-254f, 0f);
            marcador.anchoredPosition = Vector2.Lerp(marcador.anchoredPosition, objetivo, dt * 14f);
            marcador.localScale = new Vector3(1f, 0.8f + Mathf.Sin(Time.unscaledTime * 5f) * 0.2f, 1f);
        }

        // la tarjeta de información aparece suave
        if (info != null)
        {
            tInfo += dt;
            float a = Mathf.Clamp01(tInfo * 5f);
            info.anchoredPosition = new Vector2(-40f + (1f - a) * 40f, 110f);
        }

        // estrellas, neblina y luna
        for (int i = 0; i < estrellas.Count; i++)
        {
            float b = 0.35f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 1.3f + fasesEstrella[i])) * 0.65f;
            Color c = estrellas[i].color; c.a = b * 0.85f; estrellas[i].color = c;
        }
        for (int i = 0; i < nieblas.Count; i++)
        {
            Vector2 p = nieblas[i].anchoredPosition;
            p.x += velNiebla[i] * dt;
            if (p.x > 2900f) p.x = -1000f; if (p.x < -1000f) p.x = 2900f;
            nieblas[i].anchoredPosition = p;
        }
        if (halo != null) halo.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 0.8f) * 0.06f);

        // partículas
        for (int i = 0; i < particulas.Count; i++)
        {
            RectTransform p = particulas[i];
            Vector3 d = datos[i];
            Vector2 pos = p.anchoredPosition;
            pos.y += d.x * dt;
            pos.x += Mathf.Sin(Time.unscaledTime * 0.8f + d.y) * d.z * dt;
            if (pos.y > 1110f) { pos.y = -20f; pos.x = UnityEngine.Random.Range(0f, 1920f); }
            p.anchoredPosition = pos;
            float brillo = 0.7f + Mathf.Sin(Time.unscaledTime * 2f + d.y) * 0.3f;
            p.localScale = Vector3.one * brillo;
        }

        // consejos
        if (consejo != null)
        {
            if (tConsejo < 0f || tConsejo > 6f) { tConsejo = 0f; consejo.text = Consejos[iConsejo % Consejos.Length]; iConsejo++; }
            tConsejo += dt;
            Color c = consejo.color; c.a = Mathf.Clamp01(Mathf.Min(tConsejo * 2f, (6f - tConsejo) * 2f)); consejo.color = c;
        }

        // la trucha salta en un arco
        if (trucha != null)
        {
            tTrucha -= dt;
            float dur = 1.6f;
            if (tTrucha < 0f)
            {
                float x = Mathf.Clamp01(-tTrucha / dur);
                trucha.gameObject.SetActive(true);
                trucha.anchorMin = trucha.anchorMax = Vector2.zero;
                trucha.anchoredPosition = new Vector2(Mathf.Lerp(1000f, 1500f, x), 300f + Mathf.Sin(x * Mathf.PI) * 260f);
                trucha.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(40f, -60f, x));
                if (x >= 1f) tTrucha = UnityEngine.Random.Range(5f, 9f);
            }
            else trucha.gameObject.SetActive(false);
        }
    }
}

/// Cómo se ve un botón del menú: normal (violeta) o elegido (dorado y brillando).
public class EstiloBotonMenu : MonoBehaviour
{
    public BotonVivo bv;
    public Image borde, fondo, circulo, brillo;
    public Text texto, flecha;
    public bool principal;
    float k;

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        k = Mathf.MoveTowards(k, bv != null && bv.Activo ? 1f : 0f, dt * 6f);
        float pulso = 0.85f + Mathf.Sin(Time.unscaledTime * 4f) * 0.15f;
        Color violeta = new Color(UIFabrica.Violeta.r, UIFabrica.Violeta.g, UIFabrica.Violeta.b, principal ? 0.9f : 0.55f);
        borde.color = Color.Lerp(principal ? new Color(1f, 0.72f, 0.3f, 0.85f) : violeta, new Color(1f, 0.82f, 0.35f, 1f), k);
        fondo.color = Color.Lerp(new Color(0.06f, 0.06f, 0.16f, 0.88f), new Color(0.07f, 0.2f, 0.31f, 0.95f), k);
        circulo.color = Color.Lerp(new Color(0.09f, 0.24f, 0.37f), new Color(0.95f, 0.6f, 0.2f), k);
        texto.color = Color.Lerp(new Color(0.93f, 0.92f, 1f), new Color(1f, 0.86f, 0.45f), k);
        brillo.color = new Color(1f, 0.78f, 0.3f, 0.45f * k * pulso);
        Color f = flecha.color; f.a = k; flecha.color = f;
        texto.rectTransform.offsetMin = new Vector2(66f + k * 10f, 4f);
        flecha.rectTransform.offsetMax = new Vector2(-18f - Mathf.Sin(Time.unscaledTime * 6f) * 4f * k, 0f);
    }
}

/// Entra deslizándose desde la izquierda (botones del menú).
public class Deslizar : MonoBehaviour
{
    public float retraso;
    float t; Vector2 final; RectTransform r; bool listo;
    void Start() { r = (RectTransform)transform; final = r.anchoredPosition; r.anchoredPosition = final + new Vector2(-500f, 0f); listo = true; }
    void Update()
    {
        if (!listo) return;
        t += Time.unscaledDeltaTime;
        float x = Mathf.Clamp01((t - retraso) / 0.35f);
        float e = 1f - Mathf.Pow(1f - x, 3f);
        r.anchoredPosition = final + new Vector2(-500f * (1f - e), 0f);
        if (x >= 1f) { r.anchoredPosition = final; enabled = false; }
    }
}
