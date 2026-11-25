// Hasta la Última Trucha – Zona donde el jugador queda escondido de los Encapuchados.
// Va dentro de las casas de los aliados. El jugador debe tener el Tag "Player".
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ZonaSegura : MonoBehaviour
{
    public static bool JugadorEscondido { get; private set; }

    void Reset() { GetComponent<BoxCollider>().isTrigger = true; }

    void OnTriggerEnter(Collider otro) { if (otro.CompareTag("Player")) JugadorEscondido = true; }
    void OnTriggerExit(Collider otro) { if (otro.CompareTag("Player")) JugadorEscondido = false; }

    void OnDrawGizmos()
    {
        BoxCollider b = GetComponent<BoxCollider>();
        if (b == null) return;
        Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.2f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(b.center, b.size);
    }
}
