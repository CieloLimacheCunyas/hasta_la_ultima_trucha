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
            if ((p.tipo == PuntoHerramienta.Tipo.FotoDron) != conDron) continue;
            float d = Vector3.Distance(desde, p.transform.position);
            if (d < p.radio && d < dMin) { dMin = d; mejor = p; }
        }

        if (mejor != actual) { progreso = 0f; actual = mejor; }
        if (actual == null)
        {
            // pista: está cerca pero no lo suficiente
            foreach (PuntoHerramienta p in puntos)
            {
                if (p == null || !p.enabled || p.Hecho || p.tipo == PuntoHerramienta.Tipo.RecargaTraje) continue;
                if ((p.tipo == PuntoHerramienta.Tipo.FotoDron) != conDron) continue;
                float d = Vector3.Distance(desde, p.transform.position);
                if (d < p.radio + 10f) { ui.Ayuda("Acércate más a la luz dorada para " + p.accion); break; }
            }
            return;
        }

        ui.Ayuda("[F] mantén presionada para " + actual.accion);
        if (Entrada.Herramienta)
        {
            progreso += Time.deltaTime / Mathf.Max(0.1f, actual.duracion);
            ui.Progreso(progreso, actual.accion);
            if (progreso >= 1f) { Usar(actual); progreso = 0f; }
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
                ui.Pregunta(q, correcto =>
                {
                    if (correcto)
                    {
                        j.Sonar(j.sfxCianuro, 0.7f);
                        p.Completar();
                        Juego.Evento("escanear", p.id);
                    }
                    else j.Equivocacion("Respuesta equivocada. Vuelve a escanear el estanque.");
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
