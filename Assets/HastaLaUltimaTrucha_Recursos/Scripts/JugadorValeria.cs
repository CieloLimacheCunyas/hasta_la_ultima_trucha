// Hasta la Última Trucha – Control de la Dra. Valeria Ríos.
// WASD o flechas: caminar · Shift: correr · Espacio: saltar · E: hablar / examinar / recoger
// Clic derecho + mouse: girar la cámara · Rueda: acercar / alejar
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class JugadorValeria : MonoBehaviour
{
    public static JugadorValeria Instancia { get; private set; }

    [Header("Movimiento")]
    public float velocidadCaminar = 4.5f;
    public float velocidadCorrer = 8f;
    public float alturaSalto = 1.2f;
    public float gravedad = -22f;
    public float velocidadGiro = 900f;

    [Header("Reaparecer al perder una vida")]
    public Transform puntoReaparicion;

    [Header("Sonidos")]
    public AudioClip[] pasosTierra;
    public AudioClip[] pasosAgua;
    public AudioClip sonidoAtrapada;
    public AudioClip sonidoRecoger;
    public AudioClip sonidoHablar;
    [Tooltip("Altura del agua del río sobre el terreno (para los pasos de agua).")]
    public float nivelAgua = 17.3f;

    [Header("Interacción")]
    public float distanciaInteraccion = 2.6f;

    /// Otros scripts (menú, dron, diálogos) bloquean el control.
    public bool bloqueado { get; set; }
    public bool Corriendo { get; private set; }
    public bool Moviendose { get; private set; }
    /// Camina hacia adelante (W): la cámara se acomoda detrás.
    public bool Avanzando { get; private set; }
    public bool Escondida => ZonaSegura.JugadorEscondido;
    /// Agachada [C]: va lento, no hace ruido y los vigías la ven desde menos lejos.
    public bool Agachada { get; private set; }
    public int Piedras { get; private set; } = 6;
    float esperaPiedra;
    ModeloAnimado modelo;

    CharacterController cc;
    AudioSource audioSrc;
    Transform cam;
    float velY, tiempoPaso, invulnerable;
    Vector3 inicio;
    Quaternion rotInicio;
    Interactuable cerca;
    float cayendo;

    bool Libre => !bloqueado && (Interfaz.I == null || !Interfaz.I.Ocupada);

    void Awake()
    {
        Instancia = this;
        cc = GetComponent<CharacterController>();
        audioSrc = GetComponent<AudioSource>();
        if (audioSrc == null) audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        inicio = transform.position;
        rotInicio = transform.rotation;
    }

    void Start()
    {
        if (Camera.main != null) cam = Camera.main.transform;
    }

    void Update()
    {
        if (invulnerable > 0f) invulnerable -= Time.deltaTime;

        Vector2 inp = Libre ? Entrada.Mover() : Vector2.zero;
        if (Libre && Entrada.Agachar) Agacharse(!Agachada);
        if (Agachada && Libre && (Entrada.Correr || Entrada.Saltar)) Agacharse(false);
        Corriendo = Libre && !Agachada && Entrada.Correr && inp.sqrMagnitude > 0.01f;
        float vel = Corriendo ? velocidadCorrer : Agachada ? 2.1f : velocidadCaminar;
        esperaPiedra -= Time.deltaTime;
        if (Libre && Entrada.Piedra && esperaPiedra <= 0f) LanzarPiedra();

        // dirección según hacia dónde mira la cámara
        Vector3 adelante = cam != null ? cam.forward : Vector3.forward;
        Vector3 derecha = cam != null ? cam.right : Vector3.right;
        adelante.y = 0f; derecha.y = 0f; adelante.Normalize(); derecha.Normalize();
        Vector3 mover = (adelante * inp.y + derecha * inp.x) * vel;

        Moviendose = mover.sqrMagnitude > 0.01f;
        Avanzando = inp.y > 0.3f && Mathf.Abs(inp.x) < 0.5f;
        if (Moviendose)
        {
            Quaternion obj = Quaternion.LookRotation(mover);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, obj, velocidadGiro * Time.deltaTime);
        }

        if (Libre && Entrada.Saltar && cc.isGrounded)
            velY = Mathf.Sqrt(alturaSalto * -2f * gravedad);

        if (cc.enabled) Gravedad(mover);
        Pasos();
        RevisarVacio();

        cerca = null;
        if (Libre) BuscarInteractuable();
        if (Libre && Escondida && GuardiaVigia.Todos.Count > 0) Interfaz.I?.Ayuda("Estás escondida: los encapuchados no pueden verte");
    }

    void Agacharse(bool si)
    {
        // no se puede parar si hay un techo bajo encima
        if (!si && Physics.SphereCast(transform.position + Vector3.up * 0.6f, 0.22f, Vector3.up, out RaycastHit h, 0.85f, ~0, QueryTriggerInteraction.Ignore)
            && !h.collider.transform.IsChildOf(transform)) return;
        Agachada = si;
        cc.height = si ? 1.1f : 1.6f;
        cc.center = new Vector3(0f, si ? 0.57f : 0.82f, 0f);
        if (modelo == null) modelo = GetComponent<ModeloAnimado>();
        if (modelo != null) modelo.Agachado = si;
    }

    void LanzarPiedra()
    {
        esperaPiedra = 0.8f;
        if (Piedras <= 0) { Mostrar("No te quedan piedras. Se recargan al empezar un nivel."); return; }
        Piedras--;
        Vector3 d = cam != null ? cam.forward : transform.forward; d.y = 0f; d.Normalize();
        transform.rotation = Quaternion.LookRotation(d);
        AudioClip golpe = pasosTierra != null && pasosTierra.Length > 0 ? pasosTierra[0] : null;
        PiedraDistraccion.Lanzar(transform, d, golpe);
        Mostrar("Piedras: " + Piedras);
    }

    /// Al empezar un nivel: de pie y con las piedras completas.
    public void Preparar()
    {
        Piedras = 6;
        if (Agachada) { Agachada = false; cc.height = 1.6f; cc.center = new Vector3(0f, 0.82f, 0f); if (modelo != null) modelo.Agachado = false; }
    }

    void Gravedad(Vector3 mover)
    {
        if (cc.isGrounded && velY < 0f) velY = -2f;
        velY += gravedad * Time.deltaTime;
        cc.Move((mover + Vector3.up * velY) * Time.deltaTime);
    }

    void Pasos()
    {
        if (!Moviendose || !cc.isGrounded) { tiempoPaso = 0f; return; }
        tiempoPaso -= Time.deltaTime;
        if (tiempoPaso > 0f) return;
        tiempoPaso = Corriendo ? 0.27f : 0.4f;

        bool enAgua = false;
        Terrain t = Terrain.activeTerrain;
        if (t != null) enAgua = transform.position.y < t.transform.position.y + nivelAgua;
        AudioClip[] lista = enAgua && pasosAgua != null && pasosAgua.Length > 0 ? pasosAgua : pasosTierra;
        if (lista == null || lista.Length == 0) return;
        AudioClip c = lista[Random.Range(0, lista.Length)];
        if (c != null) audioSrc.PlayOneShot(c, Corriendo ? 0.55f : 0.4f);
    }

    // ---------- no salir del mapa ni caer al vacío ----------

    void RevisarVacio()
    {
        Terrain t = Terrain.activeTerrain;
        if (t == null || !cc.enabled) return;
        Vector3 o = t.transform.position, tam = t.terrainData.size, p = transform.position;

        // borde invisible: no puede salir del valle
        const float margen = 4f;
        Vector3 dentro = new Vector3(Mathf.Clamp(p.x, o.x + margen, o.x + tam.x - margen), p.y, Mathf.Clamp(p.z, o.z + margen, o.z + tam.z - margen));
        if ((dentro - p).sqrMagnitude > 0.0001f) { cc.enabled = false; transform.position = dentro; cc.enabled = true; p = dentro; }

        // si quedó debajo del suelo o cae sin parar, pierde una vida al segundo
        float suelo = t.SampleHeight(p) + o.y;
        bool debajo = p.y < suelo - 2.5f;
        bool caidaLibre = !cc.isGrounded && velY < -25f;
        cayendo = debajo || caidaLibre ? cayendo + Time.deltaTime : 0f;
        if (cayendo > 1f)
        {
            cayendo = 0f;
            if (Juego.I != null && Juego.I.Jugando) Juego.I.PerderVida("¡Caíste al vacío!");
            else Reaparecer();
            velY = 0f;
        }
    }

    // ---------- interacción (E) ----------

    void BuscarInteractuable()
    {
        float mejor = Mathf.Infinity;
        foreach (Collider c in Physics.OverlapSphere(transform.position + Vector3.up, distanciaInteraccion, ~0, QueryTriggerInteraction.Collide))
        {
            Interactuable it = c.GetComponentInParent<Interactuable>();
            if (it == null || !it.isActiveAndEnabled) continue;
            if (it.GetComponent<GuardiaVigia>() != null || it.GetComponent<HuirDelJugador>() != null) continue; // los villanos no conversan
            if (it.usado && it.tipo == Interactuable.Tipo.Pista) continue;
            float d = (c.ClosestPoint(transform.position) - transform.position).sqrMagnitude;
            if (d < mejor) { mejor = d; cerca = it; }
        }
        if (cerca == null) return;

        string accion = cerca.tipo == Interactuable.Tipo.Dialogo ? "hablar con " + (string.IsNullOrEmpty(cerca.personaje) ? cerca.titulo : cerca.personaje)
                      : cerca.tipo == Interactuable.Tipo.Ficha ? "recoger la Ficha del río"
                      : "examinar: " + cerca.titulo;
        Interfaz.I?.Ayuda("[E]  " + accion);

        bool recienCerrado = Interfaz.I != null && Time.unscaledTime - Interfaz.I.UltimoCierre < 0.3f;
        if (Entrada.Interactuar && !recienCerrado)
        {
            if (cerca.tipo == Interactuable.Tipo.Dialogo)
            {
                PaseoAldeano pa = cerca.GetComponent<PaseoAldeano>();
                if (pa != null) pa.Conversar(transform);
                if (sonidoHablar != null) audioSrc.PlayOneShot(sonidoHablar, 0.6f);
            }
            if (Juego.I != null) Juego.I.Interactuar(cerca);
        }
    }

    // ---------- vidas y reaparecer ----------

    public void Atrapada(string quien)
    {
        if (invulnerable > 0f) return;
        invulnerable = 3f;
        if (sonidoAtrapada != null) audioSrc.PlayOneShot(sonidoAtrapada);
        if (Juego.I != null) Juego.I.PerderVida("¡" + quien + " te atrapó!");
        else Reaparecer();
    }

    public void Reaparecer()
    {
        invulnerable = 3f;
        StartCoroutine(VolverAlInicio());
    }

    IEnumerator VolverAlInicio()
    {
        bloqueado = true;
        yield return new WaitForSeconds(0.7f);
        if (puntoReaparicion != null) Teletransportar(puntoReaparicion.position + Vector3.up * 0.2f, transform.rotation);
        else Teletransportar(inicio, rotInicio);
        foreach (GuardiaVigia g in GuardiaVigia.Todos)
            if (g != null) g.Reiniciar();
        yield return new WaitForSeconds(0.3f);
        bloqueado = Juego.I != null && !Juego.I.Jugando;
    }

    public void Teletransportar(Vector3 pos, Quaternion rot)
    {
        cc.enabled = false;
        transform.SetPositionAndRotation(pos, rot);
        cc.enabled = true;
        velY = 0f;
    }

    /// Mensaje corto en pantalla.
    public void Mostrar(string texto, float segundos = 2.5f)
    {
        if (Interfaz.I != null) Interfaz.I.Aviso(texto, UIFabrica.Turquesa);
    }
}
