// Hasta la Última Trucha – Ocín, el encapuchado ladrón de muestras (nivel 3).
// Merodea por el pueblo; si te acercas, huye. Se cansa cada cierto tiempo:
// ¡corre (Shift) para alcanzarlo! Al atraparlo recuperas las muestras.
// Deja huellas verdes brillantes, se burla de Valeria y solo huye por lugares
// por donde ella también puede correr (nada de subir cerros empinados).
using UnityEngine;

public class HuirDelJugador : Caminante
{
    public float distanciaAlarma = 11f;
    public float velocidadHuida = 6.2f;
    [Tooltip("Segundos que corre antes de cansarse.")]
    public float aguante = 6f;
    public float descanso = 2.5f;
    public float distanciaAtrapar = 1.3f;
    [Tooltip("No se aleja más que esto de donde empieza.")]
    public float radioMaximo = 45f;
    public string mensajeAtrapado = "¡Atrapaste a Ocín! Recuperaste las muestras de agua.";
    public AudioClip sonidoAtrapado;

    public bool Atrapado { get; private set; }

    float corriendo, cansado, cambiarRumbo;
    bool listo;
    Vector3 destino;
    TextMesh icono, dicho;
    float tDicho, proximoDicho = 2f;
    Vector3 ultimaHuella;
    bool pieDerecho;
    readonly System.Collections.Generic.List<Transform> huellas = new System.Collections.Generic.List<Transform>();
    readonly System.Collections.Generic.List<float> vidaHuellas = new System.Collections.Generic.List<float>();
    Material matHuella;
    Mesh mallaHuella;

    static readonly string[] Burlas =
    {
        "¡No me atraparás, doctora!", "¡Jajaja! ¡Muy lenta!", "¡Estas muestras son mías!", "¡Por aquí no, por allá!",
    };

    protected override void Start()
    {
        base.Start();
        destino = PuntoCerca(casa, 4f);
        GameObject g = new GameObject("Icono_Cansado");
        g.transform.SetParent(transform, false);
        g.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        icono = g.AddComponent<TextMesh>();
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        icono.font = f; g.GetComponent<MeshRenderer>().sharedMaterial = f.material;
        icono.fontSize = 80; icono.characterSize = 0.05f; icono.anchor = TextAnchor.MiddleCenter;
        icono.color = new Color(0.6f, 0.85f, 1f);

        // lo que dice (burlas)
        GameObject d = new GameObject("Dicho");
        d.transform.SetParent(transform, false);
        d.transform.localPosition = new Vector3(0f, 2.7f, 0f);
        dicho = d.AddComponent<TextMesh>();
        dicho.font = f; d.GetComponent<MeshRenderer>().sharedMaterial = f.material;
        dicho.fontSize = 70; dicho.characterSize = 0.035f; dicho.anchor = TextAnchor.MiddleCenter; dicho.fontStyle = FontStyle.Bold;
        dicho.color = new Color(1f, 0.9f, 0.5f);

        // más justo: corre un poco menos, se cansa antes y se le atrapa más fácil
        velocidadHuida = Mathf.Min(velocidadHuida, 5.4f);
        aguante = Mathf.Min(aguante, 4.5f);
        descanso = Mathf.Max(descanso, 3.5f);
        distanciaAtrapar = Mathf.Max(distanciaAtrapar, 2f);
        radioMaximo = Mathf.Min(radioMaximo, 32f);
        ultimaHuella = transform.position;
        listo = true;
    }

    public void Reiniciar()
    {
        Atrapado = false;
        if (dicho != null) dicho.text = "";
        for (int i = 0; i < huellas.Count; i++) if (huellas[i] != null) Destroy(huellas[i].gameObject);
        huellas.Clear(); vidaHuellas.Clear();
        corriendo = 0f; cansado = 0f;
        if (!listo) return;
        transform.position = casa;
        destino = casa;
        PegarAlSuelo();
    }

    void Update()
    {
        ActualizarHuellas();
        ActualizarDicho();
        if (Atrapado) { MirarAlJugador(); return; }
        Indicaciones();

        float d = DistanciaAlJugador();
        if (d < distanciaAtrapar)
        {
            Atrapado = true;
            icono.text = "";
            if (Juego.I != null && Juego.I.Nivel == 12) Decir("¡Toma tu disco duro!\nEl abogado Juvall me mandó...", 6f);
            else Decir("¡Ya, ya! Me pagaron para robarlas...\n¡Pregunta en la mina!", 6f);
            if (valeria != null) valeria.Mostrar(mensajeAtrapado, 4f);
            Juego.Evento("atrapar", "ocin");
            if (sonidoAtrapado != null) AudioSource.PlayClipAtPoint(sonidoAtrapado, transform.position);
            return;
        }

        if (cansado > 0f)
        {
            cansado -= Time.deltaTime;
            icono.text = "";
            if (tDicho <= 0f || dicho.text != "¡Uf, uf... me canso!") Decir("¡Uf, uf... me canso!", cansado);
            MoverHacia(destino, velocidad * 0.5f);
            Billboard();
            return;
        }
        icono.text = "";

        if (d < distanciaAlarma)
        {
            corriendo += Time.deltaTime;
            cambiarRumbo -= Time.deltaTime;
            bool llego = MoverHacia(destino, velocidadHuida, 0.8f);
            if (cambiarRumbo <= 0f || bloqueado || llego)
            {
                destino = BuscarHuida();
                cambiarRumbo = Random.Range(1.2f, 2.2f);
            }
            if (corriendo > aguante) { cansado = descanso; corriendo = 0f; }
            proximoDicho -= Time.deltaTime;
            if (proximoDicho <= 0f) { Decir(Burlas[Random.Range(0, Burlas.Length)], 2.2f); proximoDicho = Random.Range(4f, 7f); }
        }
        else
        {
            corriendo = Mathf.Max(0f, corriendo - Time.deltaTime);
            if (MoverHacia(destino, velocidad) || bloqueado) destino = PuntoCerca(casa, 6f);
        }
        Billboard();
    }

    /// Huye lejos de Valeria, pero solo por terreno plano y sin salir del pueblo.
    Vector3 BuscarHuida()
    {
        Vector3 lejos = transform.position - jugador.position; lejos.y = 0f;
        if (lejos.sqrMagnitude < 0.01f) lejos = transform.forward;
        lejos.Normalize();
        Terrain t = Terrain.activeTerrain;
        float[] angulos = { Random.Range(-40f, 40f), 60f, -60f, 100f, -100f, 140f, -140f };
        foreach (float ang in angulos)
        {
            Vector3 dir = Quaternion.Euler(0f, ang, 0f) * lejos;
            Vector3 hacia = transform.position + dir * 9f;
            if ((hacia - casa).magnitude > radioMaximo) continue;
            if (t != null)
            {
                Vector3 tp = t.transform.position, tam = t.terrainData.size;
                float nx = (hacia.x - tp.x) / tam.x, nz = (hacia.z - tp.z) / tam.z;
                if (nx < 0.02f || nz < 0.02f || nx > 0.98f || nz > 0.98f) continue;
                if (t.terrainData.GetSteepness(nx, nz) > 18f) continue;                      // cerro empinado: no
                float h = t.SampleHeight(hacia) + tp.y;
                if (Mathf.Abs(h - casa.y) > 4f) continue;                                     // ni muy arriba ni muy abajo
                hacia.y = h;
            }
            return hacia;
        }
        return Vector3.Lerp(transform.position, casa, 0.7f);   // acorralado: vuelve hacia el pueblo
    }

    void Decir(string texto, float segundos)
    {
        if (dicho == null) return;
        dicho.text = texto; tDicho = segundos;
    }

    void ActualizarDicho()
    {
        if (dicho == null) return;
        tDicho -= Time.deltaTime;
        if (tDicho <= 0f && dicho.text != "") dicho.text = "";
        Camera c = Camera.main;
        if (c != null) dicho.transform.rotation = Quaternion.LookRotation(dicho.transform.position - c.transform.position);
    }

    /// Mensajes en pantalla para saber qué hacer en todo momento.
    void Indicaciones()
    {
        if (Juego.I == null || !Juego.I.Jugando || (Juego.I.Nivel != 3 && Juego.I.Nivel != 12) || Interfaz.I == null || valeria == null) return;
        float d = DistanciaAlJugador();
        if (cansado > 0f) Interfaz.I.Ayuda("¡Ocín está cansado! ¡Corre con [Shift] y atrápalo!");
        else if (d < distanciaAlarma) Interfaz.I.Ayuda("¡Te vio! Mantén [Shift] para correr detrás de él");
        else Interfaz.I.Ayuda("Ocín está a " + Mathf.RoundToInt(d) + " m. Sigue la flecha y sus huellas verdes");
    }

    /// Huellas verdes brillantes que se van apagando: así se le puede seguir.
    void ActualizarHuellas()
    {
        for (int i = huellas.Count - 1; i >= 0; i--)
        {
            vidaHuellas[i] -= Time.deltaTime;
            if (huellas[i] == null || vidaHuellas[i] <= 0f)
            {
                if (huellas[i] != null) Destroy(huellas[i].gameObject);
                huellas.RemoveAt(i); vidaHuellas.RemoveAt(i); continue;
            }
            float k = Mathf.Clamp01(vidaHuellas[i] / 3f);
            huellas[i].localScale = new Vector3(0.16f, 0.02f, 0.3f) * Mathf.Lerp(0.3f, 1f, k);
        }
        bool activo = Juego.I != null && Juego.I.Jugando && (Juego.I.Nivel == 3 || Juego.I.Nivel == 12) && !Atrapado;
        if (!activo) return;
        Vector3 p = transform.position;
        if ((p - ultimaHuella).sqrMagnitude < 0.8f * 0.8f) return;
        Vector3 dir = p - ultimaHuella; dir.y = 0f;
        ultimaHuella = p;
        if (dir.sqrMagnitude < 0.0001f) return;
        if (matHuella == null)
        {
            if (MundoVivo.I != null) matHuella = MundoVivo.I.Mat(new Color(0.5f, 1f, 0.3f), 0f, true);
            mallaHuella = Formas.Caja();
        }
        if (matHuella == null) return;
        pieDerecho = !pieDerecho;
        GameObject h = new GameObject("Huella");
        h.AddComponent<MeshFilter>().sharedMesh = mallaHuella;
        MeshRenderer r = h.AddComponent<MeshRenderer>();
        r.sharedMaterial = matHuella;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Quaternion giro = Quaternion.LookRotation(dir.normalized);
        h.transform.position = p + giro * new Vector3(pieDerecho ? 0.13f : -0.13f, 0.04f, 0f);
        h.transform.rotation = giro;
        h.transform.localScale = new Vector3(0.16f, 0.02f, 0.3f);
        huellas.Add(h.transform); vidaHuellas.Add(12f);
    }

    void Billboard()
    {
        Camera c = Camera.main;
        if (c != null && icono != null) icono.transform.rotation = Quaternion.LookRotation(icono.transform.position - c.transform.position);
    }
}
