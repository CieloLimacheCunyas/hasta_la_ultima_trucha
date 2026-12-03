// Hasta la Última Trucha – Encapuchados vigías, El Tuerto y Yasún.
// Patrullan, ven con un cono de visión (y te escuchan si corres cerca),
// se ponen en sospecha (?) y luego te persiguen (!). Si te alcanzan, vuelves al inicio.
// Dentro de las casas aliadas (ZonaSegura) no te ven.
using System.Collections.Generic;
using UnityEngine;

public class GuardiaVigia : Caminante
{
    public static readonly List<GuardiaVigia> Todos = new List<GuardiaVigia>();
    /// 0.75 fácil · 1 normal · 1.35 difícil (lo cambiará el menú de opciones)
    public static float Dificultad = 1f;
    /// Nivel 9 (alarma): los guardias ven más lejos.
    public static float Alerta = 1f;

    public enum Estado { Patrulla, Sospecha, Persecucion, Buscando }

    [Header("Patrulla")]
    [Tooltip("Si está vacío, patrulla en círculo alrededor de donde empieza.")]
    public Transform[] puntos;
    public float radioPatrulla = 11f;
    public float esperaEnPunto = 1.5f;

    [Header("Visión")]
    public float distanciaVision = 15f;
    [Range(20f, 180f)] public float anguloVision = 110f;
    [Tooltip("Segundos que necesita verte para darse cuenta.")]
    public float tiempoParaVer = 1.4f;
    [Tooltip("Te escucha si corres más cerca que esto, aunque no te vea.")]
    public float distanciaOido = 6f;

    [Header("Persecución")]
    public float velocidadPersecucion = 5.4f;
    public float distanciaAtrapar = 1.1f;
    public string nombreParaMensaje = "Un encapuchado";

    [Header("Extras")]
    public bool linterna = true;
    public AudioClip sonidoSospecha;
    public AudioClip sonidoTeVio;

    [Header("Ayudas para el jugador")]
    [Tooltip("Menos de 1 = más fácil (ve menos, tarda más en darse cuenta y corre menos).")]
    public float suavidad = 1f;
    [Tooltip("Muestra en el suelo hasta dónde ve (cono de luz).")]
    public bool verCono = true;

    public Estado estado { get; private set; }
    public float Sospecha { get; private set; }   // 0..1

    readonly List<Vector3> ruta = new List<Vector3>();
    int indice;
    float espera, sinVerte, buscando;
    Vector3 ultimaVez;
    TextMesh icono;
    Light luz;
    AudioSource audioSrc;
    bool listo;
    Vector3 casaOriginal; bool guardoOriginal;
    MeshFilter cono; Material matCono; Mesh mallaCono; float tCono;
    const int RayosCono = 18;

    void OnEnable() { if (!Todos.Contains(this)) Todos.Add(this); }
    void OnDisable() { Todos.Remove(this); }

    protected override void Start()
    {
        base.Start();
        velocidad = Mathf.Max(velocidad, 1.3f);

        if (!guardoOriginal) { casaOriginal = casa; guardoOriginal = true; }
        ArmarRuta(puntos);

        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.spatialBlend = 1f; audioSrc.maxDistance = 30f; audioSrc.playOnAwake = false;

        CrearIcono();
        if (linterna) CrearLinterna();
        CrearCono();
        listo = true;
    }

    void ArmarRuta(Transform[] fijos)
    {
        ruta.Clear(); indice = 0;
        if (fijos != null && fijos.Length > 0)
            foreach (Transform p in fijos) { if (p != null) ruta.Add(p.position); }
        if (ruta.Count == 0)
        {
            float a0 = Random.Range(0f, 360f);
            for (int i = 0; i < 5; i++)
            {
                float a = (a0 + i * 72f + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                float r = radioPatrulla * Random.Range(0.6f, 1f);
                ruta.Add(casa + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r);
            }
        }
    }

    /// El Juego lo manda a vigilar otro lugar (niveles con un solo vigía).
    public void Reubicar(Vector3 centro, float radio)
    {
        if (!guardoOriginal) { casaOriginal = transform.position; guardoOriginal = true; }
        casa = centro; radioPatrulla = radio;
        transform.position = centro;
        if (listo) { ArmarRuta(null); PegarAlSuelo(); }
        estado = Estado.Patrulla; Sospecha = 0f;
    }

    /// Vuelve a su puesto de siempre (niveles 7 a 9).
    public void VolverAOrigen()
    {
        if (!guardoOriginal) return;
        casa = casaOriginal;
        transform.position = casaOriginal;
        if (listo) { ArmarRuta(puntos); PegarAlSuelo(); }
    }

    public void Reiniciar()
    {
        estado = Estado.Patrulla;
        Sospecha = 0f;
        if (!listo) return;          // todavía no empezó: ya está en su lugar
        transform.position = casa;
        indice = 0;
        PegarAlSuelo();
    }

    void Update()
    {
        bool teVe = PuedeVerte(out float dist);
        float vision = distanciaVision * Dificultad * Alerta * suavidad;

        switch (estado)
        {
            case Estado.Patrulla:
            case Estado.Sospecha:
                if (teVe)
                {
                    float cerca = 1f + (1f - Mathf.Clamp01(dist / vision)) * 2f;      // más cerca = más rápido
                    float corre = valeria != null && valeria.Corriendo ? 1.5f : 1f;
                    Sospecha += Time.deltaTime / (tiempoParaVer / Mathf.Max(0.3f, suavidad)) * cerca * corre * Dificultad;
                    if (estado == Estado.Patrulla) { estado = Estado.Sospecha; Sonar(sonidoSospecha); }
                    MirarAlJugador();
                    if (Sospecha >= 1f) EmpezarPersecucion();
                }
                else
                {
                    Sospecha = Mathf.Max(0f, Sospecha - Time.deltaTime * 0.35f);
                    if (estado == Estado.Sospecha && Sospecha <= 0f) estado = Estado.Patrulla;
                    if (estado == Estado.Sospecha) MoverHacia(ultimaVez, velocidad * 0.7f, 1.5f); // va a mirar
                    else Patrullar();
                }
                break;

            case Estado.Persecucion:
                if (teVe) { sinVerte = 0f; ultimaVez = jugador.position; }
                else sinVerte += Time.deltaTime;

                MoverHacia(ultimaVez, velocidadPersecucion * Mathf.Lerp(1f, Dificultad, 0.6f) * Mathf.Lerp(1f, suavidad, 0.5f), 0.2f);
                if (jugador != null && DistanciaAlJugador() < distanciaAtrapar && !ZonaSegura.JugadorEscondido)
                {
                    if (valeria != null) valeria.Atrapada(nombreParaMensaje);
                    estado = Estado.Patrulla; Sospecha = 0f;
                }
                else if (sinVerte > 3f || ZonaSegura.JugadorEscondido)
                {
                    estado = Estado.Buscando; buscando = 4f;
                }
                break;

            case Estado.Buscando:
                buscando -= Time.deltaTime;
                if (teVe) { EmpezarPersecucion(); break; }
                if (MoverHacia(ultimaVez, velocidad, 1f))
                    transform.Rotate(0f, 120f * Time.deltaTime, 0f);    // mira alrededor
                if (buscando <= 0f) { estado = Estado.Patrulla; Sospecha = 0.3f; }
                break;
        }

        ActualizarIcono();
        ActualizarCono();
    }

    float Alcance => distanciaVision * Dificultad * Alerta * suavidad * Sigilo();

    /// Agachada se ve menos; agachada entre el pasto, mucho menos (el círculo de luz también se achica).
    float Sigilo()
    {
        if (valeria == null || !valeria.Agachada || estado == Estado.Persecucion) return 1f;
        return PastoVivo.HayPasto(valeria.transform.position) ? 0.4f : 0.65f;
    }

    /// Una piedra cayó cerca: va a mirar. Devuelve true si la oyó.
    public bool OirRuido(Vector3 donde, float alcance)
    {
        if (!isActiveAndEnabled || estado == Estado.Persecucion || Vector3.Distance(transform.position, donde) > alcance) return false;
        ultimaVez = donde; buscando = 7f; estado = Estado.Buscando;
        Sonar(sonidoSospecha);
        return true;
    }

    // ---------- cono de visión en el suelo: así se sabe por dónde NO pasar ----------
    void CrearCono()
    {
        if (!verCono || MundoVivo.I == null) return;
        GameObject g = new GameObject("Cono_Vision");
        g.transform.SetParent(transform, false);
        cono = g.AddComponent<MeshFilter>();
        mallaCono = new Mesh { name = "cono" };
        mallaCono.MarkDynamic();
        cono.sharedMesh = mallaCono;
        MeshRenderer r = g.AddComponent<MeshRenderer>();
        matCono = MundoVivo.I.MatTransparente(new Color(1f, 0.9f, 0.4f, 0.22f));
        r.sharedMaterial = matCono;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    void ActualizarCono()
    {
        if (cono == null && MundoVivo.I != null && verCono && listo) CrearCono();
        if (cono == null) return;
        Color c = estado == Estado.Persecucion ? new Color(1f, 0.2f, 0.15f, 0.32f)
                : Color.Lerp(new Color(1f, 0.92f, 0.4f, 0.2f), new Color(1f, 0.5f, 0.1f, 0.3f), Sospecha);
        matCono.SetColor("_BaseColor", c);
        if (matCono.HasProperty("_EmissionColor")) matCono.SetColor("_EmissionColor", new Color(c.r, c.g, c.b) * 0.5f);
        tCono -= Time.deltaTime;
        if (tCono > 0f) return;
        tCono = 0.08f;

        // abanico que se corta donde hay paredes, y sigue el terreno
        Terrain t = Terrain.activeTerrain;
        float alcance = Alcance, ang = anguloVision;
        Vector3 ojos = transform.position + Vector3.up * 1.2f;
        Vector3[] v = new Vector3[RayosCono + 2];
        int[] tri = new int[RayosCono * 3];
        v[0] = Vector3.up * 0.15f;
        for (int i = 0; i <= RayosCono; i++)
        {
            float a = (-ang * 0.5f + ang * i / RayosCono);
            Vector3 dirW = Quaternion.Euler(0f, transform.eulerAngles.y + a, 0f) * Vector3.forward;
            float d = alcance;
            if (Physics.Raycast(ojos, dirW, out RaycastHit h, alcance, ~0, QueryTriggerInteraction.Ignore)
                && !(h.collider is TerrainCollider) && !h.collider.CompareTag("Player"))
                d = h.distance;
            Vector3 w = transform.position + dirW * d;
            w.y = (t != null ? t.SampleHeight(w) + t.transform.position.y : transform.position.y) + 0.15f;
            v[i + 1] = transform.InverseTransformPoint(w);
            if (i < RayosCono) { tri[i * 3] = 0; tri[i * 3 + 1] = i + 1; tri[i * 3 + 2] = i + 2; }
        }
        mallaCono.Clear();
        mallaCono.vertices = v;
        mallaCono.triangles = tri;
        mallaCono.RecalculateNormals();
        mallaCono.RecalculateBounds();
    }

    void EmpezarPersecucion()
    {
        if (estado != Estado.Persecucion) Sonar(sonidoTeVio);
        estado = Estado.Persecucion;
        Sospecha = 1f;
        sinVerte = 0f;
        if (jugador != null) ultimaVez = jugador.position;
    }

    void Patrullar()
    {
        if (ruta.Count == 0) return;
        if (espera > 0f)
        {
            espera -= Time.deltaTime;
            transform.Rotate(0f, Mathf.Sin(Time.time * 1.3f) * 40f * Time.deltaTime, 0f); // mira a los lados
            return;
        }
        if (MoverHacia(ruta[indice], velocidad) || bloqueado)
        {
            indice = (indice + 1) % ruta.Count;
            espera = esperaEnPunto;
        }
    }

    bool PuedeVerte(out float dist)
    {
        dist = DistanciaAlJugador();
        if (jugador == null || ZonaSegura.JugadorEscondido) return false;
        // en los primeros niveles, mientras Valeria maneja el dron (o conversa) se queda agachada y no la ven
        if (suavidad < 0.7f && valeria != null && valeria.bloqueado) return false;

        // oído: si corres cerca, te escucha aunque esté de espaldas
        if (valeria != null && valeria.Corriendo && dist < distanciaOido * Dificultad * suavidad) { ultimaVez = jugador.position; return true; }

        if (dist > Alcance) return false;
        Vector3 ojos = transform.position + Vector3.up * 1.6f;
        Vector3 pecho = jugador.position + Vector3.up * 1.1f;
        Vector3 hacia = pecho - ojos;
        Vector3 plano = hacia; plano.y = 0f;
        if (Vector3.Angle(transform.forward, plano) > anguloVision * 0.5f) return false;

        // ¿hay una pared, una casa o un árbol en medio?
        if (Physics.Raycast(ojos, hacia.normalized, out RaycastHit h, hacia.magnitude + 0.5f, ~0, QueryTriggerInteraction.Ignore)
            && !h.collider.CompareTag("Player") && !h.collider.transform.IsChildOf(jugador))
            return false;

        ultimaVez = jugador.position;
        return true;
    }

    // ---------- lo que se ve: ? ! y linterna ----------

    void CrearIcono()
    {
        GameObject g = new GameObject("Icono_Alerta");
        g.transform.SetParent(transform, false);
        g.transform.localPosition = new Vector3(0f, 2.25f, 0f);
        icono = g.AddComponent<TextMesh>();
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        icono.font = f;
        g.GetComponent<MeshRenderer>().sharedMaterial = f.material;
        icono.fontSize = 96; icono.characterSize = 0.06f; icono.fontStyle = FontStyle.Bold;
        icono.anchor = TextAnchor.MiddleCenter; icono.alignment = TextAlignment.Center;
        icono.text = "";
    }

    void CrearLinterna()
    {
        GameObject g = new GameObject("Linterna");
        g.transform.SetParent(transform, false);
        g.transform.localPosition = new Vector3(0.25f, 1.35f, 0.3f);
        g.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
        luz = g.AddComponent<Light>();
        luz.type = UnityEngine.LightType.Spot;
        luz.range = distanciaVision;
        luz.spotAngle = anguloVision * 0.55f;
        luz.intensity = 6f;
        luz.color = new Color(1f, 0.93f, 0.7f);
        luz.shadows = LightShadows.None;
    }

    void ActualizarIcono()
    {
        if (icono != null)
        {
            if (estado == Estado.Persecucion) { icono.text = "!"; icono.color = new Color(1f, 0.25f, 0.2f); }
            else if (estado == Estado.Sospecha || estado == Estado.Buscando)
            {
                icono.text = "?";
                icono.color = Color.Lerp(new Color(1f, 0.95f, 0.4f), new Color(1f, 0.5f, 0.1f), Sospecha);
            }
            else icono.text = "";

            Camera c = Camera.main;
            if (c != null) icono.transform.rotation = Quaternion.LookRotation(icono.transform.position - c.transform.position);
            float latido = estado == Estado.Persecucion ? 1f + Mathf.Sin(Time.time * 12f) * 0.12f : 1f;
            icono.transform.localScale = Vector3.one * latido;
        }

        if (luz != null)
        {
            Color normal = new Color(1f, 0.93f, 0.7f);
            Color alerta = new Color(1f, 0.3f, 0.2f);
            luz.color = estado == Estado.Persecucion ? alerta : Color.Lerp(normal, new Color(1f, 0.7f, 0.3f), Sospecha);
        }
    }

    void Sonar(AudioClip c) { if (c != null && audioSrc != null) audioSrc.PlayOneShot(c); }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.6f);
        Vector3 o = transform.position + Vector3.up * 1.6f;
        float r = distanciaVision;
        Quaternion izq = Quaternion.Euler(0f, -anguloVision * 0.5f, 0f), der = Quaternion.Euler(0f, anguloVision * 0.5f, 0f);
        Gizmos.DrawLine(o, o + izq * transform.forward * r);
        Gizmos.DrawLine(o, o + der * transform.forward * r);
        Gizmos.DrawLine(o + izq * transform.forward * r, o + der * transform.forward * r);
        Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, distanciaOido);
    }
}
