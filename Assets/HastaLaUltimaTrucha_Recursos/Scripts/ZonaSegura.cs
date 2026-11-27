// Hasta la Última Trucha – Zona donde el jugador queda escondido de los Encapuchados.
// Va dentro de las casas de los aliados y en los arbustos para esconderse.
// El jugador debe tener el Tag "Player".
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ZonaSegura : MonoBehaviour
{
    static int dentro;      // en cuántas zonas está Valeria ahora mismo
    public static bool JugadorEscondido => dentro > 0;

    bool tieneJugador;

    void Reset() { GetComponent<BoxCollider>().isTrigger = true; }

    void OnTriggerEnter(Collider otro)
    {
        if (!otro.CompareTag("Player") || tieneJugador) return;
        tieneJugador = true; dentro++;
    }

    void OnTriggerExit(Collider otro)
    {
        if (!otro.CompareTag("Player") || !tieneJugador) return;
        tieneJugador = false; dentro = Mathf.Max(0, dentro - 1);
    }

    // si la zona desaparece (cambio de nivel) con Valeria adentro, ya no está escondida
    void OnDisable()
    {
        if (!tieneJugador) return;
        tieneJugador = false; dentro = Mathf.Max(0, dentro - 1);
    }

    void OnDrawGizmos()
    {
        BoxCollider b = GetComponent<BoxCollider>();
        if (b == null) return;
        Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.2f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(b.center, b.size);
    }
}
