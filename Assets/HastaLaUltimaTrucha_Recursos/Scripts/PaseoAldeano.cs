// Hasta la Última Trucha – Aldeanos y aliados: pasean cerca de su casa,
// se detienen a mirar el paisaje y, cuando Valeria se acerca, la miran y la esperan.
using UnityEngine;

public class PaseoAldeano : Caminante
{
    [Tooltip("Qué tanto se aleja de su lugar. 0 = se queda quieto (solo gira para mirarte).")]
    public float radio = 4f;
    public float esperaMin = 2f, esperaMax = 6f;
    [Tooltip("Si Valeria está más cerca que esto, se detiene y la mira.")]
    public float distanciaSaludo = 3.5f;

    Vector3 destino;
    float espera, conversando;
    Quaternion rotOriginal;

    protected override void Start()
    {
        base.Start();
        velocidad = Mathf.Min(velocidad, 1.1f);
        rotOriginal = transform.rotation;
        destino = casa;
        espera = Random.Range(0f, esperaMax);
    }

    /// Lo llama JugadorValeria al hablar con este personaje.
    public void Conversar(Transform quien) { conversando = 4f; }

    void Update()
    {
        if (conversando > 0f) conversando -= Time.deltaTime;

        if (conversando > 0f || DistanciaAlJugador() < distanciaSaludo)
        {
            MirarAlJugador();
            return;
        }

        if (radio <= 0.05f)
        {
            // se queda en su sitio y vuelve a su postura
            transform.rotation = Quaternion.RotateTowards(transform.rotation, rotOriginal, 90f * Time.deltaTime);
            return;
        }

        if (espera > 0f) { espera -= Time.deltaTime; return; }

        if (MoverHacia(destino, velocidad) || bloqueado)
        {
            destino = PuntoCerca(casa, radio);
            espera = Random.Range(esperaMin, esperaMax);
        }
    }
}
