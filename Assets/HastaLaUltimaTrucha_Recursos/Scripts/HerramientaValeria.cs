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
    readonly System.Collections.Generic.Dictionary<PuntoHerramienta, Bounds> estanques = new System.Collections.Generic.Dictionary<PuntoHerramienta, Bounds>();

    /// Rectángulo del estanque (visto desde arriba).
    Bounds Estanque(PuntoHerramienta p)
    {
        if (estanques.TryGetValue(p, out Bounds b)) return b;
        Renderer ren = p.GetComponent<Renderer>();
        Collider col = p.GetComponent<Collider>();
        b = ren != null ? ren.bounds : (col != null ? col.bounds : new Bounds(p.transform.position, Vector3.one * 6f));
        b.Expand(new Vector3(1.5f, 0f, 1.5f));
        estanques[p] = b;
        return b;
    }

    bool Encima(Vector3 desde, PuntoHerramienta p)
    {
        Bounds b = Estanque(p);
        return desde.x > b.min.x && desde.x < b.max.x && desde.z > b.min.z && desde.z < b.max.z;
    }

    float Distancia(Vector3 desde, PuntoHerramienta p)
    {
        Vector3 d = p.transform.position - desde;
        if (p.tipo == PuntoHerramienta.Tipo.Escanear) d.y = 0f;   // la altura no cuenta
        return d.magnitude;
    }

    static string EventoDe(PuntoHerramienta.Tipo t)
    {
        switch (t)
        {
            case PuntoHerramienta.Tipo.Escanear: return "escanear";
            case PuntoHerramienta.Tipo.Muestra: return "muestra";
            case PuntoHerramienta.Tipo.Foto:
            case PuntoHerramienta.Tipo.FotoDron: return "foto";
            default: return "";
        }
    }

    /// ¿Toca usar la herramienta aquí ahora? (respeta el orden de los objetivos)
    static bool EsSuTurno(PuntoHerramienta p)
    {
        string ev = EventoDe(p.tipo);
        if (ev == "") return true;
        Objetivo a = Juego.I.Actual;
        return a != null && a.tipo == ev;
    }

    void Start()
    {
        puntos = Juego.EnValle<PuntoHerramienta>();
        dron = (Juego.EnValle<DronChalwa>().Length > 0 ? Juego.EnValle<DronChalwa>()[0] : null);
    }

    // para sanar el río solo cuenta el paso que sigue (así nunca te ofrece el paso equivocado)
    bool Usable(PuntoHerramienta p) => p != null && p.enabled && !p.Hecho && p.tipo != PuntoHerramienta.Tipo.RecargaTraje
        && (p.tipo != PuntoHerramienta.Tipo.Sanar || p.numero == Juego.I.SiguienteSanacion);

    void Update()
    {
        Interfaz ui = Interfaz.I;
        if (Juego.I == null || !Juego.I.Jugando || ui == null || ui.Ocupada) { progreso = 0f; escaneando = false; return; }

        // se vuelve a revisar cada 2 segundos: el Juego puede agregar puntos nuevos (como el estanque 4)
        if (puntos.Length == 0 || Time.frameCount % 120 == 0) puntos = Juego.EnValle<PuntoHerramienta>();
        bool conDron = dron != null && dron.Controlado;
        Vector3 desde = conDron ? dron.transform.position : transform.position;

        PuntoHerramienta mejor = null;
        float dMin = Mathf.Infinity;
        foreach (PuntoHerramienta p in puntos)
        {
            if (!Usable(p) || !EsSuTurno(p)) continue;
            float d = Distancia(desde, p);
            if (p.tipo == PuntoHerramienta.Tipo.Escanear)
            {
                // los estanques se escanean desde el aire, con Chalwa, uno por uno
                if (!conDron || !Encima(desde, p)) continue;
            }
            else
            {
                if ((p.tipo == PuntoHerramienta.Tipo.FotoDron) != conDron) continue;
                if (d >= p.radio) continue;
            }
            if (d < dMin) { dMin = d; mejor = p; }
        }

        if (mejor != actual) { progreso = 0f; actual = mejor; escaneando = false; }
        if (actual == null) { Pistas(ui, desde, conDron); return; }

        bool esEscaner = actual.tipo == PuntoHerramienta.Tipo.Escanear;
        if (esEscaner && Entrada.Herramienta) escaneando = true;
        ui.Ayuda(esEscaner ? (escaneando ? "Chalwa está escaneando el agua..." : "[F]  escanear el " + actual.accion.Replace("escanear el ", ""))
                           : "[F] mantén presionada para " + actual.accion);
        if (Entrada.Herramienta || escaneando)
        {
            float dur = esEscaner ? 1.2f : actual.duracion;
            progreso += Time.deltaTime / Mathf.Max(0.1f, dur);
            ui.Progreso(progreso, esEscaner ? "escaneando" : actual.accion);
            if (progreso >= 1f) { escaneando = false; Usar(actual); progreso = 0f; }
        }
        else progreso = Mathf.Max(0f, progreso - Time.deltaTime * 2f);
    }

    /// Mensajes claros cuando todavía no se puede usar la herramienta.
    void Pistas(Interfaz ui, Vector3 desde, bool conDron)
    {
        foreach (PuntoHerramienta p in puntos)
        {
            if (!Usable(p)) continue;
            float d = Distancia(desde, p);
            if (d > 30f) continue;
            if (!EsSuTurno(p))
            {
                Objetivo a = Juego.I.Actual;
                if (a != null && d < 14f) { ui.Ayuda("Primero: " + a.texto); return; }
                continue;
            }
            if (p.tipo == PuntoHerramienta.Tipo.Escanear)
            {
                if (!conDron) { ui.Ayuda("Pulsa [C] para volar con Chalwa y escanear desde el aire"); return; }
                ui.Ayuda("Vuela con Chalwa ENCIMA del estanque con luz dorada (" + Mathf.CeilToInt(d) + " m)");
                return;
            }
            if ((p.tipo == PuntoHerramienta.Tipo.FotoDron) != conDron) continue;
            if (d < p.radio + 12f) { ui.Ayuda("Acércate más a la luz dorada para " + p.accion); return; }
        }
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
                if (p.id.StartsWith("soltar_"))
                {
                    // nivel 17: las truchitas vuelven al río
                    if (MundoVivo.I != null) MundoVivo.I.SoltarTruchas(p.transform.position);
                    j.Logro("truchas_libres");
                }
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
