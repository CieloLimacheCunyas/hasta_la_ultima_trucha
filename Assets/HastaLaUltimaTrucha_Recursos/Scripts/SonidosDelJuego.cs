// Hasta la Última Trucha – Música, efectos y ambiente sonoro.
// Carga los sonidos de Resources/Sonidos y los pone en los espacios de sonido que los
// demás scripts ya tenían preparados (Juego, Valeria, Chalwa, vigías, interfaz...).
// No modifica ningún otro script. Además agrega el ambiente: río, viento con aves y grillos.
// Tecla N: apaga o prende la música.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class SonidosDelJuego : MonoBehaviour
{
    public static SonidosDelJuego I { get; private set; }

    const string MUS = "Sonidos/Musica/", EFE = "Sonidos/Efectos/", AMB = "Sonidos/Ambiente/";

    AudioSource ambienteDia, ambienteNoche, ambienteRio;
    bool musicaApagada;
    float revisar;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Montar()
    {
        if (I != null) return;
        GameObject go = new GameObject("SonidosDelJuego");
        I = go.AddComponent<SonidosDelJuego>();
        I.Llenar();            // corre antes del Start de los demás scripts
        I.CrearAmbiente();
    }

    static AudioClip Cargar(string ruta) { return Resources.Load<AudioClip>(ruta); }
    // Respeta un sonido que alguien ya haya puesto a mano en el Inspector.
    static AudioClip Si(AudioClip actual, string ruta) { return actual != null ? actual : Cargar(ruta); }
    static AudioClip[] Varios(AudioClip[] actual, string ruta, int cuantos)
    {
        if (actual != null && actual.Length > 0 && actual[0] != null) return actual;
        AudioClip[] r = new AudioClip[cuantos];
        for (int i = 0; i < cuantos; i++) r[i] = Cargar(ruta + (i + 1));
        return r;
    }

    // ---------------- llenar los espacios de sonido ----------------
    void Llenar()
    {
        Juego j = Juego.I != null ? Juego.I : FindAnyObjectByType<Juego>();
        if (j != null)
        {
            j.musMenu = Si(j.musMenu, MUS + "MusicaMenu");
            j.musExploracion = Si(j.musExploracion, MUS + "MusicaExploracion");
            j.musTriste = Si(j.musTriste, MUS + "MusicaTriste");
            j.musTension = Si(j.musTension, MUS + "MusicaTension");
            j.musFinal = Si(j.musFinal, MUS + "MusicaFinal");
            j.sfxCorrecto = Si(j.sfxCorrecto, EFE + "Correcto");
            j.sfxIncorrecto = Si(j.sfxIncorrecto, EFE + "Incorrecto");
            j.sfxNivelCompletado = Si(j.sfxNivelCompletado, EFE + "NivelCompletado");
            j.sfxPerder = Si(j.sfxPerder, EFE + "Perder");
            j.sfxRioSanado = Si(j.sfxRioSanado, EFE + "RioSanado");
            j.sfxAlarma = Si(j.sfxAlarma, EFE + "Alarma");
            j.sfxFicha = Si(j.sfxFicha, EFE + "Ficha");
            j.sfxEscaner = Si(j.sfxEscaner, EFE + "Escaner");
            j.sfxCianuro = Si(j.sfxCianuro, EFE + "Cianuro");
            j.sfxFoto = Si(j.sfxFoto, EFE + "Foto");
            j.sfxMuestra = Si(j.sfxMuestra, EFE + "Muestra");
            j.sfxDano = Si(j.sfxDano, EFE + "Dano");
        }
        Interfaz ui = Interfaz.I != null ? Interfaz.I : FindAnyObjectByType<Interfaz>();
        if (ui != null)
        {
            ui.sonidoClic = Si(ui.sonidoClic, EFE + "Clic");
            ui.sonidoHover = Si(ui.sonidoHover, EFE + "Hover");
        }
        LlenarPersonajes();
    }

    // Personajes y objetos que pueden aparecer después (vigías, dron, Ocín, traje).
    void LlenarPersonajes()
    {
        foreach (JugadorValeria v in FindObjectsByType<JugadorValeria>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            v.pasosTierra = Varios(v.pasosTierra, EFE + "PasoTierra", 4);
            v.pasosAgua = Varios(v.pasosAgua, EFE + "PasoAgua", 3);
            v.sonidoAtrapada = Si(v.sonidoAtrapada, EFE + "Atrapada");
            v.sonidoRecoger = Si(v.sonidoRecoger, EFE + "Recoger");
            v.sonidoHablar = Si(v.sonidoHablar, EFE + "Hablar");
        }
        foreach (DronChalwa d in FindObjectsByType<DronChalwa>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            d.sonidoMotor = Si(d.sonidoMotor, EFE + "MotorDron");
        foreach (GuardiaVigia g in FindObjectsByType<GuardiaVigia>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            g.sonidoSospecha = Si(g.sonidoSospecha, EFE + "Sospecha");
            g.sonidoTeVio = Si(g.sonidoTeVio, EFE + "TeVio");
        }
        foreach (HuirDelJugador h in FindObjectsByType<HuirDelJugador>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            h.sonidoAtrapado = Si(h.sonidoAtrapado, EFE + "OcinAtrapado");
        foreach (TrajeProteccion t in FindObjectsByType<TrajeProteccion>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            t.sonidoPocoTiempo = Si(t.sonidoPocoTiempo, EFE + "TrajePocoTiempo");
            t.sonidoRecarga = Si(t.sonidoRecarga, EFE + "TrajeRecarga");
        }
    }

    // ---------------- ambiente ----------------
    AudioSource Fuente(string clip, bool en3D)
    {
        AudioSource a = gameObject.AddComponent<AudioSource>();
        a.clip = Cargar(AMB + clip); a.loop = true; a.playOnAwake = false; a.volume = 0f;
        if (en3D)
        {
            a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 4f; a.maxDistance = 40f;
        }
        if (a.clip != null) a.Play();
        return a;
    }

    void CrearAmbiente()
    {
        ambienteDia = Fuente("AmbienteDia", false);
        ambienteNoche = Fuente("AmbienteNoche", false);
        GameObject rio = new GameObject("SonidoDelRio");
        rio.transform.SetParent(transform);
        ambienteRio = rio.AddComponent<AudioSource>();
        ambienteRio.clip = Cargar(AMB + "AmbienteRio"); ambienteRio.loop = true; ambienteRio.playOnAwake = false;
        ambienteRio.spatialBlend = 1f; ambienteRio.rolloffMode = AudioRolloffMode.Linear;
        ambienteRio.minDistance = 4f; ambienteRio.maxDistance = 38f; ambienteRio.volume = 0f;
        if (ambienteRio.clip != null) ambienteRio.Play();
    }

    void Update()
    {
        // cada 3 segundos revisa si aparecieron vigías u objetos nuevos sin sonido
        revisar -= Time.unscaledDeltaTime;
        if (revisar <= 0f) { revisar = 3f; LlenarPersonajes(); }

        bool jugando = Juego.I != null && Juego.I.Jugando;
        bool menu = Juego.I == null || Juego.I.EnMenu;
        // de noche el juego baja la luz ambiente (día 1, atardecer 0.85, noche 0.5)
        float noche = Mathf.InverseLerp(0.9f, 0.55f, RenderSettings.ambientIntensity);
        float base_ = jugando ? 1f : (menu ? 0.5f : 0.3f);
        Suave(ambienteDia, (1f - noche) * 0.35f * base_);
        Suave(ambienteNoche, noche * 0.4f * base_);

        // el río suena desde el punto de agua más cercano a la cámara
        Transform oido = Camera.main != null ? Camera.main.transform : null;
        if (oido != null && MundoVivo.I != null && MundoVivo.I.PuntoDeAgua(oido.position, 60f, out Vector3 p))
        {
            ambienteRio.transform.position = Vector3.Lerp(ambienteRio.transform.position, p, Time.unscaledDeltaTime * 3f);
            Suave(ambienteRio, 0.55f * (jugando ? 1f : 0.4f));
        }
        else Suave(ambienteRio, 0f);

        if (TeclaMusica())
        {
            musicaApagada = !musicaApagada;
            if (Interfaz.I != null) Interfaz.I.Aviso(musicaApagada ? "Música apagada (N para prenderla)" : "Música prendida", new Color(0.37f, 0.84f, 0.8f));
        }
        if (Juego.I != null)
            foreach (AudioSource a in Juego.I.GetComponents<AudioSource>())
                if (a.clip != null && a.clip.name.StartsWith("Musica")) a.mute = musicaApagada;
    }

    static void Suave(AudioSource a, float objetivo)
    {
        if (a == null) return;
        a.volume = Mathf.MoveTowards(a.volume, objetivo, Time.unscaledDeltaTime * 0.4f);
    }

    static bool TeclaMusica()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.N);
#endif
    }
}
