// Hasta la Última Trucha – Marca dónde empieza y dónde termina cada nivel en el valle.
// En la vista Scene se ve una esfera (inicio), un círculo (meta) y el nombre del nivel.
using UnityEngine;

public class MarcadorNivel : MonoBehaviour
{
    public enum Momento { Dia, Atardecer, Noche }

    public int numero = 1;
    public string nombre = "";
    public string capitulo = "";
    [TextArea(2, 5)] public string objetivo = "";
    public Momento momento = Momento.Dia;
    public Transform inicio;
    public Transform meta;

    void OnDrawGizmos()
    {
        Color c = momento == Momento.Dia ? new Color(1f, 0.85f, 0.2f)
                : momento == Momento.Atardecer ? new Color(1f, 0.5f, 0.3f)
                : new Color(0.5f, 0.6f, 1f);
        Gizmos.color = c;
        if (inicio != null) Gizmos.DrawSphere(inicio.position + Vector3.up, 1.2f);
        if (meta != null) Gizmos.DrawWireSphere(meta.position + Vector3.up, 2.5f);
        if (inicio != null && meta != null) Gizmos.DrawLine(inicio.position + Vector3.up, meta.position + Vector3.up);
#if UNITY_EDITOR
        if (inicio != null) UnityEditor.Handles.Label(inicio.position + Vector3.up * 4f, "Nivel " + numero + ": " + nombre);
#endif
    }
}
