// Hasta la Última Trucha – Cámara en tercera persona.
// Sigue a Valeria (o al dron), se acomoda detrás cuando caminas,
// clic derecho + mouse para girar, rueda para acercar, y no atraviesa paredes.
using UnityEngine;

public class CamaraSeguir : MonoBehaviour
{
    public Transform objetivo;
    [Tooltip("Altura del punto que mira la cámara (cabeza).")]
    public float alturaMirada = 1.45f;
    public float distancia = 5.5f;
    public float distanciaMin = 2f, distanciaMax = 10f;
    public float sensibilidad = 3f;
    [Range(-20f, 80f)] public float inclinacion = 16f;
    public float suavizado = 10f;
    [Tooltip("Segundos sin mover el mouse para volver detrás del personaje.")]
    public float volverDetras = 1.2f;

    [Tooltip("Cuánto se corre la cámara hacia el hombro derecho de Valeria.")]
    public float hombro = 0.55f;

    float yaw, ultimoGiro, distActual, hombroActual, bajada;
    float recolocar;        // segundos en que la cámara vuelve sola detrás de Valeria
    bool estabaOcupada;

    void Start()
    {
        sensibilidad = Mathf.Lerp(1f, 6f, PlayerPrefs.GetFloat("sensibilidad", 0.5f));
        if (objetivo != null) yaw = objetivo.eulerAngles.y;
        distActual = distancia;
        inclinacion = 11f;
        Camera c = GetComponent<Camera>();
        if (c != null) c.fieldOfView = 55f;
    }

    public void CambiarObjetivo(Transform nuevo, float dist, float altura)
    {
        objetivo = nuevo;
        distancia = dist;
        alturaMirada = altura;
        if (nuevo != null) yaw = nuevo.eulerAngles.y;
    }

    void LateUpdate()
    {
        if (objetivo == null) return;
        float dt = Time.deltaTime;

        if (Entrada.Girando)
        {
            Vector2 m = Entrada.MovimientoMouse;
            yaw += m.x * sensibilidad;
            inclinacion = Mathf.Clamp(inclinacion - m.y * sensibilidad, -15f, 70f);
            ultimoGiro = Time.time;
        }
        else
        {
            // al cerrar una conversación (o una ventana), la cámara vuelve detrás de Valeria
            bool ocupada = Interfaz.I != null && Interfaz.I.Ocupada;
            if (estabaOcupada && !ocupada) recolocar = 1.2f;
            estabaOcupada = ocupada;

            JugadorValeria j = objetivo.GetComponent<JugadorValeria>();
            bool mueve = j == null || j.Avanzando;
            float diferencia = Mathf.Abs(Mathf.DeltaAngle(yaw, objetivo.eulerAngles.y));
            if (recolocar > 0f)
            {
                recolocar -= dt;
                yaw = Mathf.LerpAngle(yaw, objetivo.eulerAngles.y, dt * 5f);
            }
            else if (mueve && Time.time - ultimoGiro > volverDetras * 0.5f && diferencia < 150f)
            {
                // mientras camina, la cámara la sigue y mira hacia donde ella va
                // (si camina hacia la cámara, no da vueltas locas)
                yaw = Mathf.LerpAngle(yaw, objetivo.eulerAngles.y, dt * 3.2f);
            }
        }

        distancia = Mathf.Clamp(distancia - Entrada.Rueda * 0.8f, distanciaMin, distanciaMax);

        JugadorValeria jv = objetivo.GetComponent<JugadorValeria>();
        bajada = Mathf.Lerp(bajada, jv != null && jv.Agachada ? 0.45f : 0f, dt * 6f);
        Vector3 pivote = objetivo.position + Vector3.up * (alturaMirada - bajada);
        Quaternion rot = Quaternion.Euler(inclinacion, yaw, 0f);
        Vector3 atras = rot * Vector3.back;

        // vista sobre el hombro (solo con Valeria); si hay una pared al lado, se centra
        float h0 = objetivo.GetComponent<JugadorValeria>() != null ? hombro : 0f;
        Vector3 derecha = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
        if (h0 > 0f && Physics.Raycast(pivote, derecha, out RaycastHit pared, h0 + 0.3f, ~0, QueryTriggerInteraction.Ignore)
            && !pared.collider.transform.IsChildOf(objetivo))
            h0 = Mathf.Max(0f, pared.distance - 0.3f);
        hombroActual = Mathf.Lerp(hombroActual, h0, dt * 6f);
        pivote += derecha * hombroActual;

        // no atravesar paredes ni el terreno
        float d = distancia;
        if (Physics.SphereCast(pivote, 0.25f, atras, out RaycastHit h, distancia, ~0, QueryTriggerInteraction.Ignore)
            && !h.collider.transform.IsChildOf(objetivo))
            d = Mathf.Max(0.6f, h.distance - 0.1f);

        // acercarse rápido (para no quedar detrás de una pared), alejarse suave
        distActual = d < distActual ? d : Mathf.Lerp(distActual, d, dt * 3f);

        Vector3 pos = pivote + atras * distActual;
        transform.position = Vector3.Lerp(transform.position, pos, 1f - Mathf.Exp(-suavizado * dt));
        transform.rotation = Quaternion.LookRotation(pivote - transform.position);
    }
}
