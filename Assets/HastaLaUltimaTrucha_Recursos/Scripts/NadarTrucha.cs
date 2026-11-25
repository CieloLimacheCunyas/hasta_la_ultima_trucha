// Hasta la Última Trucha – Las truchas que sobrevivieron nadan en la parte limpia del río.
// Van y vienen contra la corriente, suben y bajan un poco, y huyen si Valeria entra al agua cerca.
using UnityEngine;

public class NadarTrucha : MonoBehaviour
{
    public float recorrido = 5f;
    public float velocidad = 0.35f;
    public float vaiven = 0.6f;
    public float distanciaSusto = 3f;

    Vector3 inicio, eje, lado;
    float fase, susto;
    Transform jugador;

    void Start()
    {
        inicio = transform.position;
        eje = transform.forward; eje.y = 0f; eje.Normalize();
        lado = Vector3.Cross(Vector3.up, eje);
        fase = Random.Range(0f, 100f);
        velocidad *= Random.Range(0.8f, 1.25f);
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) jugador = p.transform;
    }

    void Update()
    {
        if (jugador != null && Vector3.Distance(jugador.position, transform.position) < distanciaSusto) susto = 1.5f;
        if (susto > 0f) susto -= Time.deltaTime;
        float rapido = susto > 0f ? 4f : 1f;

        fase += Time.deltaTime * velocidad * rapido;
        Vector3 pos = PosicionEn(fase);
        Vector3 siguiente = PosicionEn(fase + 0.05f);
        transform.position = pos;
        Vector3 dir = siguiente - pos;
        if (dir.sqrMagnitude > 0.000001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 6f);
    }

    Vector3 PosicionEn(float f)
    {
        return inicio
             + eje * Mathf.Sin(f) * recorrido
             + lado * Mathf.Sin(f * 2.3f) * vaiven
             + Vector3.up * Mathf.Sin(f * 1.7f) * 0.15f;
    }
}
