// Hasta la Última Trucha – Base para los personajes que caminan solos
// (guardias, aldeanos, Ocín, Kamil). Camina, gira suave, esquiva paredes
// y se pega al suelo (terreno o piso de las casas).
using UnityEngine;

public abstract class Caminante : MonoBehaviour
{
    [Header("Caminar")]
    public float velocidad = 1.3f;
    public float velocidadGiro = 360f;

    protected Transform jugador;
    protected JugadorValeria valeria;
    protected Vector3 casa;          // donde empezó
    protected bool bloqueado;        // chocó con algo en el último paso

    protected virtual void Start()
    {
        casa = transform.position;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { jugador = p.transform; valeria = p.GetComponent<JugadorValeria>(); }
    }

    protected float DistanciaAlJugador()
    {
        if (jugador == null) return Mathf.Infinity;
        Vector3 d = jugador.position - transform.position; d.y = 0f;
        return d.magnitude;
    }

    /// Camina hacia 'destino'. Devuelve true cuando ya llegó.
    protected bool MoverHacia(Vector3 destino, float vel, float llegada = 0.35f)
    {
        bloqueado = false;
        Vector3 d = destino - transform.position; d.y = 0f;
        if (d.magnitude <= llegada) return true;
        Vector3 dir = d.normalized;
        Mirar(dir);

        // solo avanza cuando ya mira más o menos hacia allá
        if (Vector3.Angle(transform.forward, dir) > 60f) return false;

        Vector3 pecho = transform.position + Vector3.up * 0.9f;
        if (Physics.SphereCast(pecho, 0.25f, transform.forward, out RaycastHit h, 0.55f, ~0, QueryTriggerInteraction.Ignore)
            && !h.collider.CompareTag("Player") && h.collider.GetComponent<Terrain>() == null)
        {
            bloqueado = true;
            return false;
        }

        float paso = Mathf.Min(vel * Time.deltaTime, d.magnitude);
        transform.position += transform.forward * paso;
        PegarAlSuelo();
        return false;
    }

    protected void Mirar(Vector3 dir)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        Quaternion objetivo = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, objetivo, velocidadGiro * Time.deltaTime);
    }

    protected void MirarAlJugador()
    {
        if (jugador != null) Mirar(jugador.position - transform.position);
    }

    protected void PegarAlSuelo()
    {
        Vector3 p = transform.position;
        if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out RaycastHit h, 4f, ~0, QueryTriggerInteraction.Ignore))
            p.y = h.point.y;
        else if (Terrain.activeTerrain != null)
            p.y = Terrain.activeTerrain.SampleHeight(p) + Terrain.activeTerrain.transform.position.y;
        transform.position = p;
    }

    /// Un punto al azar alrededor de 'centro', sobre el suelo.
    protected Vector3 PuntoCerca(Vector3 centro, float radio)
    {
        Vector2 r = Random.insideUnitCircle * radio;
        return centro + new Vector3(r.x, 0f, r.y);
    }
}
