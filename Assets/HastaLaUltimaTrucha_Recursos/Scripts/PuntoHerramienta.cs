// Hasta la Última Trucha – Lugar donde Valeria usa su herramienta [F]:
// escanear estanques, tomar muestras, fotografiar pruebas, sanar el río
// o recargar el traje. El Juego lo activa solo en su nivel.
using UnityEngine;

public class PuntoHerramienta : MonoBehaviour
{
    public enum Tipo { Escanear, Muestra, Foto, FotoDron, Sanar, RecargaTraje }

    public Tipo tipo = Tipo.Escanear;
    public string id = "";
    [Tooltip("Nivel en el que funciona este punto.")]
    public int nivel = 2;
    [Tooltip("Texto que aparece: [F] ...")]
    public string accion = "escanear";
    public float radio = 3f;
    [Tooltip("Segundos que hay que mantener F.")]
    public float duracion = 1.2f;
    [Tooltip("Para escanear: número de pregunta. Para sanar: orden (1, 2, 3, 4).")]
    public int numero = 0;
    [Tooltip("Objeto que aparece cuando se completa (por ejemplo la barrera o la totora).")]
    public GameObject alCompletar;
    [Tooltip("Objeto brillante que marca el lugar; se oculta al completar.")]
    public GameObject marcador;

    public bool Hecho { get; private set; }

    void Start()
    {
        // En los estanques la luz dorada flota alta y grande, para verla desde lejos.
        if (tipo == Tipo.Escanear && marcador != null)
        {
            marcador.transform.position = transform.position + Vector3.up * 3.2f;
            marcador.transform.localScale = Vector3.one * 1.8f;
            // que el dron pueda pasar a través de la luz
            foreach (Collider c in marcador.GetComponentsInChildren<Collider>()) c.enabled = false;
        }
    }

    public void Reiniciar()
    {
        Hecho = false;
        if (alCompletar != null) alCompletar.SetActive(false);
        if (marcador != null) marcador.SetActive(enabled);
    }

    public void Completar()
    {
        Hecho = true;
        if (alCompletar != null) alCompletar.SetActive(true);
        if (marcador != null) marcador.SetActive(false);
    }

    public void Activar(bool si)
    {
        enabled = si;
        if (marcador != null) marcador.SetActive(si && !Hecho);
    }

    void Update()
    {
        // el marcador gira y flota para llamar la atención
        if (marcador != null && marcador.activeSelf)
        {
            marcador.transform.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = tipo == Tipo.RecargaTraje ? new Color(0.3f, 0.7f, 1f, 0.5f) : new Color(1f, 0.8f, 0.2f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, radio);
    }
}
