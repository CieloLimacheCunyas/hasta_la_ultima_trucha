// Hasta la Última Trucha – Ayudantes para crear la interfaz por código (uGUI).
// Paneles redondeados, textos, botones, barras e íconos sin necesitar prefabs.
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public static class UIFabrica
{
    public static Font Fuente;          // texto normal (Poppins si está)
    public static Font FuenteTitulo;    // títulos (Poppins Bold si está)

    // Colores de la identidad del juego
    public static readonly Color Noche = new Color(0.04f, 0.09f, 0.12f, 0.92f);
    public static readonly Color NocheSuave = new Color(0.07f, 0.14f, 0.18f, 0.88f);
    public static readonly Color Turquesa = new Color(0.16f, 0.78f, 0.78f);
    public static readonly Color Oro = new Color(1f, 0.8f, 0.3f);
    public static readonly Color Crema = new Color(1f, 0.97f, 0.9f);
    public static readonly Color Toxico = new Color(0.55f, 0.95f, 0.25f);
    public static readonly Color Rojo = new Color(0.95f, 0.3f, 0.28f);
    public static readonly Color Agua = new Color(0.25f, 0.65f, 1f);

    // Sprites del paquete de UI del juego (los asigna Interfaz; si faltan se dibujan por código)
    public static Sprite PanelOscuro, PanelCuaderno, BotonNormal, BotonNaranja, BarraFondo;

    static Sprite redondo, circulo, estrella, corazon;

    public static Font F(bool titulo = false)
    {
        Font f = titulo ? (FuenteTitulo != null ? FuenteTitulo : Fuente) : Fuente;
        if (f == null) f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return f;
    }

    /// Sprite con esquinas redondeadas que se estira sin deformar (9-slice).
    public static Sprite Redondeado
    {
        get
        {
            if (redondo != null) return redondo;
            const int tam = 64, r = 20;
            Texture2D t = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < tam; y++)
                for (int x = 0; x < tam; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(r - x, x - (tam - 1 - r)));
                    float dy = Mathf.Max(0, Mathf.Max(r - y, y - (tam - 1 - r)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            redondo = Sprite.Create(t, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            return redondo;
        }
    }

    static Sprite degradado, vineta, suave;

    /// Mancha de luz suave (brillos, halos, neblina): sin bordes duros.
    public static Sprite Suave
    {
        get
        {
            if (suave != null) return suave;
            const int tam = 128;
            Texture2D t = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < tam; y++)
                for (int x = 0; x < tam; x++)
                {
                    float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float a = 1f - d; a = a * a * (3f - 2f * a);
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            suave = Sprite.Create(t, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f));
            return suave;
        }
    }

    /// Degradado horizontal: opaco a la izquierda, transparente a la derecha.
    public static Sprite Degradado
    {
        get
        {
            if (degradado != null) return degradado;
            Texture2D t = new Texture2D(128, 4, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < 128; x++)
            {
                float a = 1f - Mathf.SmoothStep(0f, 1f, x / 127f);
                for (int y = 0; y < 4; y++) t.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            t.Apply();
            degradado = Sprite.Create(t, new Rect(0, 0, 128, 4), new Vector2(0.5f, 0.5f));
            return degradado;
        }
    }

    /// Viñeta: transparente al centro, oscura en las orillas.
    public static Sprite Vineta
    {
        get
        {
            if (vineta != null) return vineta;
            const int tam = 128;
            Texture2D t = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < tam; y++)
                for (int x = 0; x < tam; x++)
                {
                    float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0.45f, 1.25f, d)));
                }
            t.Apply();
            vineta = Sprite.Create(t, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f));
            return vineta;
        }
    }

    public static Sprite Circulo
    {
        get
        {
            if (circulo != null) return circulo;
            const int tam = 64;
            Texture2D t = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
            for (int y = 0; y < tam; y++)
                for (int x = 0; x < tam; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(31.5f - d)));
                }
            t.Apply();
            circulo = Sprite.Create(t, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f));
            return circulo;
        }
    }

    static Sprite Dibujar(System.Func<float, float, bool> dentro)
    {
        const int tam = 96;
        Texture2D t = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                // 4 muestras por píxel para bordes suaves
                int n = 0;
                for (int k = 0; k < 4; k++)
                {
                    float u = (x + 0.25f + 0.5f * (k % 2)) / tam * 2f - 1f;
                    float v = (y + 0.25f + 0.5f * (k / 2)) / tam * 2f - 1f;
                    if (dentro(u, v)) n++;
                }
                t.SetPixel(x, y, new Color(1, 1, 1, n / 4f));
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f));
    }

    public static Sprite Estrella
    {
        get
        {
            if (estrella != null) return estrella;
            estrella = Dibujar((u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                float ang = Mathf.Atan2(u, v);
                float seg = Mathf.PI * 2f / 5f;
                float t = Mathf.Abs(Mathf.Repeat(ang + seg / 2f, seg) - seg / 2f) / (seg / 2f); // 0 en la punta, 1 entre puntas
                return r < Mathf.Lerp(0.95f, 0.4f, t);
            });
            return estrella;
        }
    }

    public static Sprite Corazon
    {
        get
        {
            if (corazon != null) return corazon;
            corazon = Dibujar((u, v) =>
            {
                float x = u * 1.25f, y = v * 1.3f + 0.2f;
                float a = x * x + y * y - 1f;
                return a * a * a - x * x * y * y * y <= 0f;
            });
            return corazon;
        }
    }

    public static RectTransform Rect(string nombre, Transform padre)
    {
        GameObject g = new GameObject(nombre, typeof(RectTransform));
        g.transform.SetParent(padre, false);
        return (RectTransform)g.transform;
    }

    /// Coloca un RectTransform con anclas (0..1) y tamaño/posición en píxeles de referencia.
    public static RectTransform Poner(RectTransform r, Vector2 ancla, Vector2 pivote, Vector2 pos, Vector2 tam)
    {
        r.anchorMin = r.anchorMax = ancla;
        r.pivot = pivote;
        r.anchoredPosition = pos;
        r.sizeDelta = tam;
        return r;
    }

    public static RectTransform Llenar(RectTransform r, float margen = 0f)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(margen, margen); r.offsetMax = new Vector2(-margen, -margen);
        return r;
    }

    public static Image Panel(string nombre, Transform padre, Color color, bool redondeado = true, Sprite sprite = null)
    {
        RectTransform r = Rect(nombre, padre);
        Image i = r.gameObject.AddComponent<Image>();
        i.color = color;
        if (sprite != null) { i.sprite = sprite; i.type = Image.Type.Sliced; }
        else if (redondeado) { i.sprite = Redondeado; i.type = Image.Type.Sliced; }
        i.raycastTarget = false;
        return i;
    }

    // Colores "Misterio nocturno"
    public static readonly Color NocheProfunda = new Color(0.03f, 0.09f, 0.15f);
    public static readonly Color Violeta = new Color(0.2f, 0.5f, 0.72f)   /* azul OEFA claro */;

    /// Tarjeta nocturna: fondo azul noche casi sólido (para que las letras se lean
    /// sobre el pasto y el cielo), borde violeta, brillo suave arriba y sombra.
    public static Image Tarjeta(string nombre, Transform padre, float alfa = 0.94f)
    {
        float a = Mathf.Max(alfa, 0.96f);
        Image borde = Panel(nombre, padre, new Color(Violeta.r, Violeta.g, Violeta.b, 0.95f));
        Sombra s = Sombrear(borde, 5f, 0.45f);
        Image fondo = Panel("Fondo", borde.transform, new Color(NocheProfunda.r, NocheProfunda.g, NocheProfunda.b, a));
        Llenar(fondo.rectTransform, 2.5f);
        return borde;
    }

    public static Image Cuaderno(string nombre, Transform padre)
    {
        return PanelCuaderno != null
            ? Panel(nombre, padre, Color.white, true, PanelCuaderno)
            : Panel(nombre, padre, new Color(0.99f, 0.95f, 0.85f));
    }

    public static Image Icono(string nombre, Transform padre, Sprite s, Color color)
    {
        RectTransform r = Rect(nombre, padre);
        Image i = r.gameObject.AddComponent<Image>();
        i.sprite = s != null ? s : Circulo;
        i.color = color;
        i.preserveAspect = true;
        i.raycastTarget = false;
        return i;
    }

    public static Text Texto(string nombre, Transform padre, string texto, int tam, Color color,
                             TextAnchor alineacion = TextAnchor.UpperLeft, bool titulo = false)
    {
        RectTransform r = Rect(nombre, padre);
        Text t = r.gameObject.AddComponent<Text>();
        t.font = F(titulo);
        t.text = texto;
        t.fontSize = tam;
        t.color = color;
        t.alignment = alineacion;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = true;
        t.raycastTarget = false;
        if (titulo) t.fontStyle = FuenteTitulo != null ? FontStyle.Normal : FontStyle.Bold;
        return t;
    }

    public static Sombra Sombrear(Graphic g, float dist = 2f, float alfa = 0.5f)
    {
        Sombra s = g.gameObject.AddComponent<Sombra>();
        s.effectDistance = new Vector2(dist, -dist);
        s.effectColor = new Color(0, 0, 0, alfa);
        return s;
    }

    public static Button Boton(string nombre, Transform padre, string texto, bool principal,
                               UnityEngine.Events.UnityAction alPulsar, int tamLetra = 28)
    {
        Sprite sp = principal ? BotonNaranja : BotonNormal;
        Color fondo = sp != null ? Color.white : (principal ? new Color(0.95f, 0.55f, 0.2f) : new Color(0.2f, 0.7f, 0.68f));
        Image i = Panel(nombre, padre, fondo, true, sp);
        i.raycastTarget = true;
        Button b = i.gameObject.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
        cb.pressedColor = new Color(0.85f, 0.85f, 0.85f);
        cb.selectedColor = Color.white;
        cb.colorMultiplier = 1.2f;
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        b.onClick.AddListener(Interfaz.SonarClic);
        if (alPulsar != null) b.onClick.AddListener(alPulsar);
        Text t = Texto("Texto", i.transform, texto, tamLetra, Color.white, TextAnchor.MiddleCenter, true);
        Llenar(t.rectTransform, 8f);
        t.rectTransform.offsetMin = new Vector2(16f, 10f);
        t.rectTransform.offsetMax = new Vector2(-16f, -4f);
        Sombrear(t, 2f, 0.35f);
        i.gameObject.AddComponent<BotonVivo>();
        return b;
    }

    /// Barra con fondo y relleno (0..1).
    public static Image Barra(string nombre, Transform padre, Sprite rellenoSprite, Color relleno, out RectTransform raiz)
    {
        Image f = BarraFondo != null ? Panel(nombre, padre, Color.white, true, BarraFondo)
                                     : Panel(nombre, padre, new Color(0.05f, 0.1f, 0.15f, 0.9f));
        raiz = f.rectTransform;
        Image r = rellenoSprite != null ? Panel("Relleno", f.transform, Color.white, true, rellenoSprite)
                                        : Panel("Relleno", f.transform, relleno);
        r.rectTransform.anchorMin = Vector2.zero;
        r.rectTransform.anchorMax = new Vector2(1f, 1f);
        r.rectTransform.offsetMin = new Vector2(3, 3);
        r.rectTransform.offsetMax = new Vector2(-3, -3);
        r.rectTransform.pivot = new Vector2(0f, 0.5f);
        return r;
    }

    public static void Valor(Image relleno, float v)
    {
        RectTransform r = relleno.rectTransform;
        r.anchorMax = new Vector2(Mathf.Clamp01(v), 1f);
    }

    public static void AsegurarEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;
        GameObject g = new GameObject("EventSystem");
        g.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        g.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        g.AddComponent<StandaloneInputModule>();
#endif
    }
}

/// Sombra suave para textos y paneles.
public class Sombra : Shadow { }
public class Contorno : Outline { }

/// Botón que crece un poquito al pasar el mouse.
public class BotonVivo : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    Vector3 objetivo = Vector3.one;
    /// Se llama cuando el mouse pasa por encima (el menú muestra la descripción).
    public System.Action alEntrar;
    /// true mientras está elegido (con el mouse o el teclado).
    public bool Activo { get; private set; }
    public bool Resaltado { set { Activo = value; objetivo = value ? Vector3.one * 1.04f : Vector3.one; } }
    public void OnPointerEnter(PointerEventData e) { Activo = true; objetivo = Vector3.one * 1.04f; Interfaz.SonarHover(); alEntrar?.Invoke(); }
    public void OnPointerExit(PointerEventData e) { if (alEntrar == null) { Activo = false; objetivo = Vector3.one; } }
    void OnDisable() { transform.localScale = Vector3.one; objetivo = Vector3.one; }
    void Update() { transform.localScale = Vector3.Lerp(transform.localScale, objetivo, Time.unscaledDeltaTime * 14f); }
}
