// Hasta la Última Trucha – Traje de protección (nivel 4: El río enfermo).
// Dentro de la niebla de cianuro el traje se gasta. Se recarga en las estaciones azules.
// Si llega a 0, Valeria pierde una vida.
using UnityEngine;

public class TrajeProteccion : MonoBehaviour
{
    public float radioNiebla = 11f;
    [Tooltip("Cuánto se gasta por segundo dentro de la niebla (de 0 a 1).")]
    public float gasto = 0.11f;
    public float recarga = 0.6f;
    public AudioClip sonidoPocoTiempo;
    public AudioClip sonidoRecarga;

    public bool Activo { get; private set; }
    public float Nivel { get; private set; } = 1f;     // 0..1
    public bool EnNiebla { get; private set; }
    public bool Recargando { get; private set; }

    Transform[] nieblas = new Transform[0];
    PuntoHerramienta[] estaciones = new PuntoHerramienta[0];
    AudioSource audioSrc;
    float avisoPoco;

    void Start()
    {
        GameObject n = GameObject.Find("Niebla_Cianuro");
        if (n != null)
        {
            var lista = new System.Collections.Generic.List<Transform>();
            foreach (Transform t in n.transform) lista.Add(t);
            nieblas = lista.ToArray();
        }
        var es = new System.Collections.Generic.List<PuntoHerramienta>();
        foreach (PuntoHerramienta p in Juego.EnValle<PuntoHerramienta>())
            if (p.tipo == PuntoHerramienta.Tipo.RecargaTraje) es.Add(p);
        estaciones = es.ToArray();
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
    }

    public void Reiniciar(bool activo)
    {
        Activo = activo;
        Nivel = 1f;
    }

    public void Recargar() { Nivel = 1f; }

    void Update()
    {
        EnNiebla = false; Recargando = false;
        if (!Activo || Juego.I == null || !Juego.I.Jugando) return;

        Vector3 p = transform.position;
        foreach (Transform t in nieblas)
        {
            if (t == null || !t.gameObject.activeInHierarchy) continue;
            Vector3 d = t.position - p; d.y = 0f;
            if (d.magnitude < radioNiebla) { EnNiebla = true; break; }
        }
        foreach (PuntoHerramienta e in estaciones)
        {
            if (e == null || !e.enabled) continue;
            if (Vector3.Distance(e.transform.position, p) < e.radio) { Recargando = true; break; }
        }

        if (Recargando)
        {
            if (Nivel < 0.99f && sonidoRecarga != null && !audioSrc.isPlaying) audioSrc.PlayOneShot(sonidoRecarga, 0.5f);
            Nivel = Mathf.Min(1f, Nivel + recarga * Time.deltaTime);
        }
        else if (EnNiebla)
        {
            Nivel -= gasto * Juego.Dificultad * Time.deltaTime;
            avisoPoco -= Time.deltaTime;
            if (Nivel < 0.3f && avisoPoco <= 0f && sonidoPocoTiempo != null) { audioSrc.PlayOneShot(sonidoPocoTiempo, 0.7f); avisoPoco = 2.5f; }
            if (Nivel <= 0f)
            {
                Nivel = 1f;
                Juego.I.PerderVida("La niebla de cianuro atravesó tu traje.");
            }
        }
    }
}
