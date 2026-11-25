// Hasta la Última Trucha – Animación por código para los personajes de Eliana.
// Ponlo en el objeto raíz del personaje (el que arrastras a la escena).
// Mueve piernas y brazos cuando el personaje camina, respira cuando está quieto,
// gira las hélices del dron, mueve las patas de Kamil y la cola de la trucha.
// No necesita Animator ni esqueleto: usa las piezas Cuerpo, Pierna_D, Pierna_I,
// Brazo_D, Brazo_I, Pata_*, Helice_* y Cola que traen los .glb.
using UnityEngine;

public class AnimacionSimple : MonoBehaviour
{
    public enum Tipo { Automatico, Persona, Perro, Dron, Pez }

    [Tooltip("Automático detecta solo si es persona, perro, dron o trucha.")]
    public Tipo tipo = Tipo.Automatico;

    [Header("Caminar")]
    [Tooltip("Cuánto se abren piernas y brazos (grados).")]
    [Range(5f, 60f)] public float angulo = 32f;
    [Tooltip("Pasos por cada metro recorrido.")]
    public float pasosPorMetro = 1.5f;
    [Tooltip("Velocidad mínima (m/s) para empezar a caminar.")]
    public float velocidadMinima = 0.2f;
    [Tooltip("Para probar o para guardias que patrullan: camina aunque no se mueva.")]
    public bool siempreCaminando = false;
    [Tooltip("Velocidad de los pasos cuando 'siempre caminando' está activo.")]
    public float pasosPorSegundo = 1.8f;

    [Header("Quieto")]
    public bool respirar = true;

    [Header("Dron y trucha")]
    public float velocidadHelices = 1400f;
    public float velocidadCola = 9f;
    [Range(5f, 45f)] public float anguloCola = 25f;

    Transform cuerpo, piernaD, piernaI, brazoD, brazoI, cola;
    Transform pataA1, pataA2, pataB1, pataB2;
    Transform[] helices = new Transform[4];
    Quaternion rPD, rPI, rBD, rBI, rA1, rA2, rB1, rB2, rCola, rCuerpo;
    Vector3 escalaCuerpo, ultimaPos;
    float fase, mezcla;

    void Awake()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            switch (t.name)
            {
                case "Cuerpo":   cuerpo = t; break;
                case "Pierna_D": piernaD = t; break;
                case "Pierna_I": piernaI = t; break;
                case "Brazo_D":  brazoD = t; break;
                case "Brazo_I":  brazoI = t; break;
                case "Pata_A1":  pataA1 = t; break;
                case "Pata_A2":  pataA2 = t; break;
                case "Pata_B1":  pataB1 = t; break;
                case "Pata_B2":  pataB2 = t; break;
                case "Cola":     cola = t; break;
                case "Helice_1": helices[0] = t; break;
                case "Helice_2": helices[1] = t; break;
                case "Helice_3": helices[2] = t; break;
                case "Helice_4": helices[3] = t; break;
            }
        }

        if (tipo == Tipo.Automatico)
        {
            if (helices[0] != null) tipo = Tipo.Dron;
            else if (cola != null) tipo = Tipo.Pez;
            else if (pataA1 != null) tipo = Tipo.Perro;
            else tipo = Tipo.Persona;
        }

        if (piernaD) rPD = piernaD.localRotation;
        if (piernaI) rPI = piernaI.localRotation;
        if (brazoD) rBD = brazoD.localRotation;
        if (brazoI) rBI = brazoI.localRotation;
        if (pataA1) rA1 = pataA1.localRotation;
        if (pataA2) rA2 = pataA2.localRotation;
        if (pataB1) rB1 = pataB1.localRotation;
        if (pataB2) rB2 = pataB2.localRotation;
        if (cola) rCola = cola.localRotation;
        if (cuerpo) { rCuerpo = cuerpo.localRotation; escalaCuerpo = cuerpo.localScale; }

        ultimaPos = transform.position;

        if (tipo == Tipo.Persona && piernaD == null)
            Debug.LogWarning($"AnimacionSimple: '{name}' no tiene piezas Pierna_D / Brazo_D. " +
                             "Usa los .glb de la carpeta Personajes.", this);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // ¿Cuánto se movió en el suelo desde el último cuadro?
        Vector3 mov = transform.position - ultimaPos;
        mov.y = 0f;
        float distancia = mov.magnitude;
        ultimaPos = transform.position;
        bool caminando = siempreCaminando || distancia / dt > velocidadMinima;

        if (siempreCaminando) fase += pasosPorSegundo * Mathf.PI * dt;
        else fase += distancia * pasosPorMetro * Mathf.PI;

        mezcla = Mathf.MoveTowards(mezcla, caminando ? 1f : 0f, dt * 5f);
        float paso = Mathf.Sin(fase) * angulo * mezcla;

        switch (tipo)
        {
            case Tipo.Persona: AnimarPersona(paso); break;
            case Tipo.Perro:   AnimarPerro(paso); break;
            case Tipo.Dron:    AnimarDron(dt); break;
            case Tipo.Pez:     AnimarPez(); break;
        }
    }

    void AnimarPersona(float paso)
    {
        if (piernaD) piernaD.localRotation = rPD * Quaternion.Euler(paso, 0f, 0f);
        if (piernaI) piernaI.localRotation = rPI * Quaternion.Euler(-paso, 0f, 0f);
        if (brazoD) brazoD.localRotation = rBD * Quaternion.Euler(-paso * 0.8f, 0f, 0f);
        if (brazoI) brazoI.localRotation = rBI * Quaternion.Euler(paso * 0.8f, 0f, 0f);

        if (cuerpo)
        {
            // al caminar se balancea un poquito; quieto, respira
            float balanceo = Mathf.Sin(fase) * 3f * mezcla;
            cuerpo.localRotation = rCuerpo * Quaternion.Euler(0f, balanceo, 0f);
            float aire = respirar ? 1f + Mathf.Sin(Time.time * 2.2f) * 0.012f * (1f - mezcla) : 1f;
            cuerpo.localScale = new Vector3(escalaCuerpo.x, escalaCuerpo.y * aire, escalaCuerpo.z);
        }
    }

    void AnimarPerro(float paso)
    {
        // patas en diagonal, como un trote
        if (pataA1) pataA1.localRotation = rA1 * Quaternion.Euler(paso, 0f, 0f);
        if (pataA2) pataA2.localRotation = rA2 * Quaternion.Euler(paso, 0f, 0f);
        if (pataB1) pataB1.localRotation = rB1 * Quaternion.Euler(-paso, 0f, 0f);
        if (pataB2) pataB2.localRotation = rB2 * Quaternion.Euler(-paso, 0f, 0f);
        if (cuerpo && respirar)
        {
            float aire = 1f + Mathf.Sin(Time.time * 4f) * 0.015f * (1f - mezcla); // jadeo
            cuerpo.localScale = new Vector3(escalaCuerpo.x, escalaCuerpo.y * aire, escalaCuerpo.z);
        }
    }

    void AnimarDron(float dt)
    {
        for (int i = 0; i < helices.Length; i++)
            if (helices[i]) helices[i].Rotate(0f, (i % 2 == 0 ? 1f : -1f) * velocidadHelices * dt, 0f, Space.Self);
    }

    void AnimarPez()
    {
        if (cola) cola.localRotation = rCola * Quaternion.Euler(0f, Mathf.Sin(Time.time * velocidadCola) * anguloCola, 0f);
    }
}
