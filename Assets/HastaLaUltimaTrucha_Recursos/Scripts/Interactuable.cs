// Hasta la Última Trucha – Objeto con el que el jugador puede interactuar.
// Pista: se escanea o fotografía (libro de cuentas, bidones, tubería...).
// Ficha: coleccionable "Ficha del río" con un dato real del caso o del ODS.
// Dialogo: un personaje que habla con el jugador.
using UnityEngine;

public class Interactuable : MonoBehaviour
{
    public enum Tipo { Pista, Ficha, Dialogo }

    public Tipo tipo = Tipo.Pista;
    public string id = "";
    public string titulo = "";
    [TextArea(2, 6)] public string texto = "";
    [Tooltip("Solo para diálogos: nombre del personaje")]
    public string personaje = "";
    [Tooltip("Hace que el objeto flote y gire (fichas del río)")]
    public bool flotar = false;
    public bool usado = false;

    Vector3 posBase;

    void Start() { posBase = transform.position; }

    void Update()
    {
        if (!flotar || usado) return;
        transform.position = posBase + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.15f;
        transform.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
    }

    public void Usar()
    {
        usado = true;
        if (tipo == Tipo.Ficha) gameObject.SetActive(false);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = tipo == Tipo.Pista ? new Color(0.12f, 0.6f, 1f)
                     : tipo == Tipo.Ficha ? new Color(1f, 0.85f, 0.2f)
                     : new Color(0.4f, 1f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, 0.6f);
    }
}
