// Hasta la Última Trucha – Kamil, el perro: sigue a Valeria a todas partes.
// Si ella se queda quieta, él olfatea alrededor. Si se queda muy atrás, la alcanza corriendo.
using UnityEngine;

public class SeguirJugador : Caminante
{
    public float distanciaCompania = 2.2f;
    public float velocidadTrote = 4.6f;
    public float velocidadCarrera = 8.6f;
    [Tooltip("Si queda más lejos que esto, aparece junto a Valeria.")]
    public float distanciaTeletransporte = 35f;

    Vector3 olfatear;
    float esperaOlfato;

    protected override void Start()
    {
        base.Start();
        velocidadGiro = 540f;
        olfatear = transform.position;
    }

    void Update()
    {
        if (jugador == null) return;
        float d = DistanciaAlJugador();

        if (d > distanciaTeletransporte)
        {
            transform.position = jugador.position - jugador.forward * 1.5f + jugador.right * 0.8f;
            PegarAlSuelo();
            return;
        }

        if (d > distanciaCompania)
        {
            // se pone un poco al costado de Valeria, no justo detrás
            Vector3 meta = jugador.position + jugador.right * 1.1f - jugador.forward * 0.6f;
            float vel = d > 6f ? velocidadCarrera : velocidadTrote;
            if (MoverHacia(meta, vel, 0.5f) == false && bloqueado)
                MoverHacia(jugador.position, vel, 0.5f);
            olfatear = transform.position;
            return;
        }

        // Valeria está cerca y quieta: olfatea alrededor
        if (esperaOlfato > 0f) { esperaOlfato -= Time.deltaTime; return; }
        if (MoverHacia(olfatear, velocidad, 0.3f) || bloqueado)
        {
            olfatear = PuntoCerca(jugador.position, 1.8f);
            esperaOlfato = Random.Range(1f, 3f);
        }
    }
}
