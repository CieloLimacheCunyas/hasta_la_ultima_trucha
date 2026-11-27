// Hasta la Última Trucha – Chalwa, el dron del Ing. Remy.
// Flota junto a su dueño. Acércate y presiona C para manejarlo:
// WASD mover · Espacio subir · Ctrl o Q bajar · Shift rápido · C volver a Valeria.
// Puede sumergirse en el río (nivel 5: Bajo el agua).
using UnityEngine;

public class DronChalwa : MonoBehaviour
{
    public Transform dueno;
    public Vector3 desfase = new Vector3(1.6f, 1.8f, 0f);
    public float velocidad = 6f;
    public float velocidadRapida = 11f;
    public float distanciaParaManejar = 4f;
    [Tooltip("Qué tan lejos de Valeria puede ir (la señal se pierde).")]
    public float alcanceSenal = 80f;
    public AudioClip sonidoMotor;

    public bool Controlado { get; private set; }

    JugadorValeria valeria;
    CamaraSeguir camara;
    AudioSource motor;
    Vector3 vel;
    float inclX, inclZ, yaw;

    void Start()
    {
        valeria = JugadorValeria.Instancia != null ? JugadorValeria.Instancia : FindAnyObjectByType<JugadorValeria>();
        if (Camera.main != null) camara = Camera.main.GetComponent<CamaraSeguir>();
        motor = gameObject.AddComponent<AudioSource>();
        motor.clip = sonidoMotor; motor.loop = true; motor.spatialBlend = 1f;
        motor.maxDistance = 25f; motor.volume = 0.35f;
        if (sonidoMotor != null) motor.Play();
        yaw = transform.eulerAngles.y;
    }

    void Update()
    {
        bool cerca = valeria != null && Vector3.Distance(valeria.transform.position, transform.position) < distanciaParaManejar;
        bool libre = Juego.I == null || Juego.I.Jugando;
        bool hayVentana = Interfaz.I != null && (Interfaz.I.Ocupada);
        if (libre && !hayVentana && Entrada.CambiarDron && (Controlado || cerca)) Cambiar();
        if (libre && !hayVentana && !Controlado && cerca && Interfaz.I != null) Interfaz.I.Ayuda("[C]  manejar a Chalwa, el dron");

        if (Controlado) Manejar();
        else Flotar();

        // se inclina hacia donde va, como un dron de verdad
        Vector3 local = Quaternion.Euler(0f, -yaw, 0f) * vel;
        inclX = Mathf.Lerp(inclX, Mathf.Clamp(local.z * 2.5f, -20f, 20f), Time.deltaTime * 4f);
        inclZ = Mathf.Lerp(inclZ, Mathf.Clamp(-local.x * 2.5f, -20f, 20f), Time.deltaTime * 4f);
        transform.rotation = Quaternion.Euler(inclX, yaw, inclZ);

        if (motor != null) motor.pitch = 1f + Mathf.Clamp01(vel.magnitude / velocidadRapida) * 0.5f;
    }

    /// El Juego lo devuelve a Valeria al empezar cada nivel.
    public void SoltarControl()
    {
        if (!Controlado) return;
        Cambiar();
    }

    void Cambiar()
    {
        Controlado = !Controlado;
        if (Controlado) Juego.Evento("dron", "on");
        if (valeria != null) valeria.bloqueado = Controlado;
        if (camara != null)
        {
            if (Controlado) camara.CambiarObjetivo(transform, 3.5f, 0.3f);
            else if (valeria != null) camara.CambiarObjetivo(valeria.transform, 5.5f, 1.45f);
        }
        if (valeria != null) valeria.Mostrar(Controlado ? "Manejas a Chalwa. [C] volver con Valeria" : "Vuelves a ser Valeria", 2.5f);
    }

    void Manejar()
    {
        Vector2 inp = Entrada.Mover();
        Transform cam = Camera.main != null ? Camera.main.transform : transform;
        Vector3 adelante = cam.forward; adelante.y = 0f; adelante.Normalize();
        Vector3 derecha = cam.right; derecha.y = 0f; derecha.Normalize();
        float v = Entrada.Correr ? velocidadRapida : velocidad;
        float subir = (Entrada.Subir ? 1f : 0f) - (Entrada.Bajar ? 1f : 0f);
        Vector3 deseada = (adelante * inp.y + derecha * inp.x) * v + Vector3.up * subir * v * 0.6f;
        vel = Vector3.Lerp(vel, deseada, Time.deltaTime * 3f);

        Vector3 p = transform.position + vel * Time.deltaTime;
        // no atravesar el suelo
        Terrain t = Terrain.activeTerrain;
        if (t != null)
        {
            float suelo = t.SampleHeight(p) + t.transform.position.y + 0.3f;
            if (p.y < suelo) { p.y = suelo; vel.y = Mathf.Max(0f, vel.y); }
        }
        p = SinAtravesar(transform.position, p);
        // si se aleja mucho, pierde la señal y lo devuelve
        if (valeria != null && (p - valeria.transform.position).magnitude > alcanceSenal)
        {
            p = transform.position;
            valeria.Mostrar("¡Chalwa pierde la señal! No te alejes tanto.", 2f);
        }
        transform.position = p;

        Vector3 plano = new Vector3(vel.x, 0f, vel.z);
        if (plano.sqrMagnitude > 0.2f)
            yaw = Mathf.LerpAngle(yaw, Quaternion.LookRotation(plano).eulerAngles.y, Time.deltaTime * 5f);
    }

    /// Choca con paredes, muros de los estanques, casas y árboles: se desliza por ellos en vez de atravesarlos.
    Vector3 SinAtravesar(Vector3 desde, Vector3 hasta)
    {
        const float radio = 0.45f;
        Vector3 mov = hasta - desde;
        float largo = mov.magnitude;
        if (largo < 0.0001f) return hasta;
        Vector3 dir = mov / largo;
        if (Choque(desde, radio, dir, largo + 0.05f, out RaycastHit h))
        {
            Vector3 hastaPared = desde + dir * Mathf.Max(0f, h.distance - 0.05f);
            Vector3 resto = Vector3.ProjectOnPlane(mov - (hastaPared - desde), h.normal);   // se desliza
            if (h.normal.y > 0.5f) vel.y = Mathf.Max(0f, vel.y);
            else vel = Vector3.ProjectOnPlane(vel, h.normal);
            if (resto.sqrMagnitude > 0.000001f && !Choque(hastaPared, radio, resto.normalized, resto.magnitude + 0.05f, out _))
                return hastaPared + resto;
            return hastaPared;
        }
        return hasta;
    }

    bool Choque(Vector3 desde, float radio, Vector3 dir, float dist, out RaycastHit mejor)
    {
        mejor = default(RaycastHit);
        bool hay = false;
        RaycastHit[] hits = Physics.SphereCastAll(desde, radio, dir, dist, ~0, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit h in hits)
        {
            if (h.collider == null || h.distance <= 0f) continue;
            Transform t = h.collider.transform;
            if (t.IsChildOf(transform)) continue;
            if (valeria != null && t.IsChildOf(valeria.transform)) continue;
            if (dueno != null && t.IsChildOf(dueno)) continue;
            if (!hay || h.distance < mejor.distance) { mejor = h; hay = true; }
        }
        return hay;
    }

    void Flotar()
    {
        Vector3 baseP = dueno != null
            ? dueno.position + dueno.right * desfase.x + Vector3.up * desfase.y + dueno.forward * desfase.z
            : transform.position;
        baseP.y += Mathf.Sin(Time.time * 2f) * 0.12f;           // sube y baja suave
        // si se quedó atorado detrás de una pared, reaparece junto a su dueño
        if ((baseP - transform.position).sqrMagnitude > 144f) transform.position = baseP;
        Vector3 nueva = SinAtravesar(transform.position, Vector3.Lerp(transform.position, baseP, Time.deltaTime * 2f));
        vel = (nueva - transform.position) / Mathf.Max(Time.deltaTime, 0.0001f);
        transform.position = nueva;
        if (dueno != null) yaw = Mathf.LerpAngle(yaw, dueno.eulerAngles.y, Time.deltaTime * 2f);
    }
}
