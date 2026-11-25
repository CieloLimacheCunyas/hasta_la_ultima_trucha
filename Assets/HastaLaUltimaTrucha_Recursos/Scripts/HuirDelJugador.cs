// Hasta la Última Trucha – Ocín, el encapuchado ladrón de muestras (nivel 3).
// Merodea por el pueblo; si te acercas, huye. Se cansa cada cierto tiempo:
// ¡corre (Shift) para alcanzarlo! Al atraparlo recuperas las muestras.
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
    TextMesh icono;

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
        listo = true;
    }

    public void Reiniciar()
    {
        Atrapado = false;
        corriendo = 0f; cansado = 0f;
        if (!listo) return;
        transform.position = casa;
        destino = casa;
        PegarAlSuelo();
    }

    void Update()
    {
        if (Atrapado) { MirarAlJugador(); return; }

        float d = DistanciaAlJugador();
        if (d < distanciaAtrapar)
        {
            Atrapado = true;
            icono.text = "";
            if (valeria != null) valeria.Mostrar(mensajeAtrapado, 4f);
            Juego.Evento("atrapar", "ocin");
            if (sonidoAtrapado != null) AudioSource.PlayClipAtPoint(sonidoAtrapado, transform.position);
            return;
        }

        if (cansado > 0f)
        {
            cansado -= Time.deltaTime;
            icono.text = "z z";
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
                // huye en dirección contraria a Valeria, con un poco de zigzag
                Vector3 lejos = transform.position - jugador.position; lejos.y = 0f;
                lejos = Quaternion.Euler(0f, Random.Range(-50f, 50f), 0f) * lejos.normalized;
                Vector3 hacia = transform.position + lejos * 9f;
                if ((hacia - casa).magnitude > radioMaximo) hacia = Vector3.Lerp(hacia, casa, 0.6f);
                destino = hacia;
                cambiarRumbo = Random.Range(1.2f, 2.2f);
            }
            if (corriendo > aguante) { cansado = descanso; corriendo = 0f; }
        }
        else
        {
            corriendo = Mathf.Max(0f, corriendo - Time.deltaTime);
            if (MoverHacia(destino, velocidad) || bloqueado) destino = PuntoCerca(casa, 6f);
        }
        Billboard();
    }

    void Billboard()
    {
        Camera c = Camera.main;
        if (c != null && icono != null) icono.transform.rotation = Quaternion.LookRotation(icono.transform.position - c.transform.position);
    }
}
