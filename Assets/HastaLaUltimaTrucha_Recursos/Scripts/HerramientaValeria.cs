// Hasta la Última Trucha – La herramienta de Valeria [F] (mantener presionada).
// Según el lugar: escáner (nivel 2), tomar muestras (4), cámara del dron (5),
// cámara de fotos (8) y construir la sanación del río (10).
using UnityEngine;

public class HerramientaValeria : MonoBehaviour
{
    PuntoHerramienta[] puntos = new PuntoHerramienta[0];
    DronChalwa dron;
    float progreso;
    PuntoHerramienta actual;
    bool escaneando;   // en el escáner basta con tocar F una vez
    readonly System.Collections.Generic.Dictionary<PuntoHerramienta, float> radios = new System.Collections.Generic.Dictionary<PuntoHerramienta, float>();

    // Los estanques son grandes: se puede escanear desde cualquier borde.
    float Radio(PuntoHerramienta p)
    {
        if (p.tipo != PuntoHerramienta.Tipo.Escanear) return p.radio;
        if (radios.TryGetValue(p, out float r)) return r;
        r = Mathf.Max(p.radio, 12f);
        Renderer ren = p.GetComponent<Renderer>();
        Collider col = p.GetComponent<Collider>();
        Bounds b = ren != null ? ren.bounds : (col != null ? col.bounds : new Bounds(p.transform.position, Vector3.zero));
        r = Mathf.Max(r, Mathf.Max(b.extents.x, b.extents.z) + 7f);
        radios[p] = r;
        return r;
    }

    // El escáner funciona con Valeria o con Chalwa; la foto del dron solo con Chalwa;
    // lo demás solo con Valeria.
    static bool SirveAhora(PuntoHerramienta p, bool conDron)
    {
        if (p.tipo == PuntoHerramienta.Tipo.Escanear) return true;
        return (p.tipo == PuntoHerramienta.Tipo.FotoDron) == conDron;
    }

    float Distancia(Vector3 desde, PuntoHerramienta p)
    {
        Vector3 d = p.transform.position - desde;
        if (p.tipo == PuntoHerramienta.Tipo.Escanear) d.y = 0f;   // la altura no cuenta
        return d.magnitude;
    }

    void Start()
    {
        puntos = Juego.EnValle<PuntoHerramienta>();
        dron = (Juego.EnValle<DronChalwa>().Length > 0 ? Juego.EnValle<DronChalwa>()[0] : null);
    }

    void Update()
    {
        Interfaz ui = Interfaz.I;
        if (Juego.I == null || !Juego.I.Jugando || ui == null || ui.Ocupada) { progreso = 0f; return; }

        if (puntos.Length == 0) puntos = Juego.EnValle<PuntoHerramienta>();
        bool conDron = dron != null && dron.Controlado;
        Vector3 desde = conDron ? dron.transform.position : transform.position;

        PuntoHerramienta mejor = null;
        float dMin = Mathf.Infinity;
        foreach (PuntoHerramienta p in puntos)
        {
            if (p == null || !p.enabled || p.Hecho || p.tipo == PuntoHerramienta.Tipo.RecargaTraje) continue;
            if (!SirveAhora(p, conDron)) continue;
            float d = Distancia(desde, p);
            if (d < Radio(p) && d < dMin) { dMin = d; mejor = p; }
        }

        if (mejor != actual) { progreso = 0f; actual = mejor; escaneando = false; }
        if (actual == null)
        {
            // pista: está cerca pero no lo suficiente
            foreach (PuntoHerramienta p in puntos)
            {
                if (p == null || !p.enabled || p.Hecho || p.tipo == PuntoHerramienta.Tipo.RecargaTraje) continue;
                if (!SirveAhora(p, conDron)) continue;
                float d = Distancia(desde, p);
                if (d < Radio(p) + 12f)
                {
                    ui.Ayuda(p.tipo == PuntoHerramienta.Tipo.Escanear
                        ? "Camina hacia el estanque de la luz dorada (" + Mathf.CeilToInt(d - Radio(p)) + " m)"
                        : "Acércate más a la luz dorada para " + p.accion);
                    break;
                }
            }
            return;
        }

        bool esEscaner = actual.tipo == PuntoHerramienta.Tipo.Escanear;
        if (esEscaner && Entrada.Herramienta) escaneando = true;
        ui.Ayuda(esEscaner ? (escaneando ? "Escaneando el agua..." : "[F] pulsa para " + actual.accion)
                           : "[F] mantén presionada para " + actual.accion);
        if (Entrada.Herramienta || escaneando)
        {
            float dur = esEscaner ? Mathf.Min(actual.duracion, 0.8f) : actual.duracion;
            progreso += Time.deltaTime / Mathf.Max(0.1f, dur);
            ui.Progreso(progreso, actual.accion);
            if (progreso >= 1f) { escaneando = false; Usar(actual); progreso = 0f; }
        }
        else progreso = Mathf.Max(0f, progreso - Time.deltaTime * 2f);
    }

    void Usar(PuntoHerramienta p)
    {
        Juego j = Juego.I;
        Interfaz ui = Interfaz.I;
        switch (p.tipo)
        {
            case PuntoHerramienta.Tipo.Escanear:
                j.Sonar(j.sfxEscaner);
                Pregunta q = DatosJuego.PreguntasEscaner[Mathf.Clamp(p.numero, 0, DatosJuego.PreguntasEscaner.Length - 1)];
                // Aunque falles la pregunta, el estanque queda escaneado (aprendes la respuesta y sigues).
                ui.Pregunta(q, correcto =>
                {
                    j.Sonar(j.sfxCianuro, 0.7f);
                    p.Completar();
                    Juego.Evento("escanear", p.id);
                    if (!correcto) ui.Aviso("¡Ahora ya lo sabes! Estanque escaneado.", UIFabrica.Oro);
                });
                break;

            case PuntoHerramienta.Tipo.Muestra:
                j.Sonar(j.sfxMuestra);
                p.Completar();
                Juego.Evento("muestra", p.id);
                break;

            case PuntoHerramienta.Tipo.Foto:
            case PuntoHerramienta.Tipo.FotoDron:
                j.Sonar(j.sfxFoto);
                ui.Flash();
                p.Completar();
                PlayerPrefs.SetInt("prueba_" + p.id, 1);
                if (p.id == "tuberia_dron") PlayerPrefs.SetInt("prueba_pista_tuberia", 1);
                Juego.Evento("foto", p.id);
                break;

            case PuntoHerramienta.Tipo.Sanar:
                j.Sanar(p);
                break;
        }
    }
}
