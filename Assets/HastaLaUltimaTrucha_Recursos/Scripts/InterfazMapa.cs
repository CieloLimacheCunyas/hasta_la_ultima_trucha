// Hasta la Última Trucha – Mapa del valle [M] y expediente de pruebas [Tab].
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public partial class Interfaz
{
    RenderTexture fotoMapa;
    string ventanaTecla = "";

    /// Se llama en cada cuadro: abre o cierra el mapa y el expediente con su tecla.
    void TeclasDeVentanas(Juego j)
    {
        if (j == null || j.EnMenu) return;
        if (modal == null) ventanaTecla = "";
        string pide = Entrada.Mapa ? "mapa" : Entrada.Expediente ? "expediente" : "";
        if (pide == "") return;
        if (modal != null)
        {
            if (ventanaTecla == "") return;         // hay otra ventana (una pregunta, la pausa...)
            bool misma = ventanaTecla == pide;
            CerrarYJugar(); ventanaTecla = "";
            if (misma) return;
        }
        if (dialogoAbierto || !j.Jugando) return;
        if (pide == "mapa") Mapa(j); else Expediente();
        ventanaTecla = pide;
        modalEsPausa = true;                        // Esc también la cierra
    }

    // ---------- mapa ----------
    void Mapa(Juego j)
    {
        Terrain t = Terrain.activeTerrain;
        if (t == null) return;
        if (fotoMapa == null) TomarFotoDelValle(t, j);
        RectTransform v = NuevoModal("Mapa", new Vector2(1000, 1010));
        Titulo(v, "MAPA DEL VALLE", -14, UIFabrica.Oro, 38);
        RectTransform r = UIFabrica.Rect("Foto", v);
        UIFabrica.Poner(r, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -82), new Vector2(860, 860));
        RawImage foto = r.gameObject.AddComponent<RawImage>();
        foto.texture = fotoMapa; foto.raycastTarget = false;

        Vector3 o = t.transform.position, tam = t.terrainData.size;
        System.Func<Vector3, Vector2> Donde = p => new Vector2(((p.x - o.x) / tam.x - 0.5f) * 860f, ((p.z - o.z) / tam.z - 0.5f) * 860f);
        Lugar(r, Donde(new Vector3(96f, 0f, 64f)), "Pariahuanca");
        Lugar(r, Donde(new Vector3(160f, 0f, 152f)), "Piscigranja");
        Lugar(r, Donde(new Vector3(300f, 0f, 274f)), "Campamento minero");

        Transform obj = j.LugarObjetivo();
        if (obj != null)
        {
            Image e = UIFabrica.Icono("Objetivo", r, UIFabrica.Estrella, UIFabrica.Oro);
            UIFabrica.Poner(e.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Donde(obj.position), new Vector2(46, 46));
            UIFabrica.Sombrear(e, 3f, 0.7f);
        }
        JugadorValeria jv = JugadorValeria.Instancia;
        if (jv != null)
        {
            Image borde = UIFabrica.Icono("Valeria", r, UIFabrica.Circulo, Color.white);
            UIFabrica.Poner(borde.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Donde(jv.transform.position), new Vector2(34, 34));
            Image yo = UIFabrica.Icono("Punto", borde.transform, UIFabrica.Circulo, new Color(0.95f, 0.5f, 0.15f));
            UIFabrica.Llenar(yo.rectTransform, 5f);
        }
        Text ayuda = UIFabrica.Texto("Ayuda", v, "Punto naranja: Valeria     Estrella: tu objetivo     [M] cerrar", 22, Color.white, TextAnchor.MiddleCenter, true);
        UIFabrica.Poner(ayuda.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(940, 34));
    }

    static void Lugar(RectTransform padre, Vector2 p, string nombre)
    {
        Image f = UIFabrica.Panel("Lugar", padre, new Color(0.03f, 0.09f, 0.15f, 0.82f));
        UIFabrica.Poner(f.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), p + Vector2.up * 24f, new Vector2(26 + nombre.Length * 12, 34));
        Text t = UIFabrica.Texto("Texto", f.transform, nombre, 20, Color.white, TextAnchor.MiddleCenter, true);
        UIFabrica.Llenar(t.rectTransform);
    }

    /// Una foto del valle desde arriba, siempre con luz de día aunque el nivel sea de noche.
    void TomarFotoDelValle(Terrain t, Juego j)
    {
        Vector3 o = t.transform.position, tam = t.terrainData.size;
        fotoMapa = new RenderTexture(1024, 1024, 24) { name = "Mapa" };
        GameObject g = new GameObject("Camara_Mapa");
        Camera c = g.AddComponent<Camera>();
        c.enabled = false;
        c.orthographic = true; c.orthographicSize = tam.z * 0.5f; c.aspect = 1f;
        c.nearClipPlane = 1f; c.farClipPlane = 500f;
        c.transform.SetPositionAndRotation(o + new Vector3(tam.x * 0.5f, 350f, tam.z * 0.5f), Quaternion.Euler(90f, 0f, 0f));
        c.targetTexture = fotoMapa;
        c.GetUniversalAdditionalCameraData().renderPostProcessing = false;

        bool niebla = RenderSettings.fog; AmbientMode modo = RenderSettings.ambientMode;
        Color a1 = RenderSettings.ambientSkyColor, a2 = RenderSettings.ambientEquatorColor, a3 = RenderSettings.ambientGroundColor;
        Light s = j.sol;
        float fuerza = s != null ? s.intensity : 0f; Color tono = s != null ? s.color : Color.white; Quaternion giro = s != null ? s.transform.rotation : Quaternion.identity;
        RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.88f); RenderSettings.ambientEquatorColor = new Color(0.58f, 0.6f, 0.55f); RenderSettings.ambientGroundColor = new Color(0.34f, 0.3f, 0.2f);
        if (s != null) { s.intensity = 1.5f; s.color = new Color(1f, 0.93f, 0.8f); s.transform.rotation = Quaternion.Euler(60f, -30f, 0f); }
        c.Render();
        RenderSettings.fog = niebla; RenderSettings.ambientMode = modo;
        RenderSettings.ambientSkyColor = a1; RenderSettings.ambientEquatorColor = a2; RenderSettings.ambientGroundColor = a3;
        if (s != null) { s.intensity = fuerza; s.color = tono; s.transform.rotation = giro; }
        c.targetTexture = null;
        Destroy(g);
    }

    // ---------- resultados del final (biomasa, agua, cultivos, pruebas y confianza) ----------
    void Resultados(RectTransform v, int tipo, int fichas, float y)
    {
        float f = tipo == 0 ? 1f : tipo == 1 ? 0.6f : 0.15f;
        int suma = 0, total = 0;
        foreach (var p in ListaPruebas()) { total += p.puntos; if (p.tiene) suma += p.puntos; }
        int confianza = Mathf.RoundToInt(Mathf.Clamp(PlayerPrefs.GetInt("confianza", 60) * (0.7f + 0.3f * f), 0f, 100f));
        string[,] d =
        {
            { Mathf.RoundToInt(260f * f + 3.25f * fichas * f) + " kg", "Biomasa de truchas recuperada" },
            { Mathf.RoundToInt(100f * f) + " %", "Tramos con agua apta" },
            { (42.5f * f).ToString("0.0") + " ha", "Cultivos protegidos" },
            { suma + " / " + total, "Puntos de prueba" },
            { confianza + " %", "Confianza del pueblo" },
        };
        Color c = tipo == 0 ? UIFabrica.Turquesa : tipo == 1 ? UIFabrica.Oro : UIFabrica.Rojo;
        for (int i = 0; i < 5; i++)
        {
            Image caja = UIFabrica.Panel("Dato" + i, v, new Color(0.09f, 0.2f, 0.3f));
            UIFabrica.Poner(caja.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((i - 2) * 258, y), new Vector2(244, 132));
            Text n = UIFabrica.Texto("Numero", caja.transform, d[i, 0], 38, c, TextAnchor.MiddleCenter, true);
            UIFabrica.Poner(n.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(236, 50));
            Text q = UIFabrica.Texto("Que", caja.transform, d[i, 1], 20, Color.white, TextAnchor.UpperCenter);
            UIFabrica.Poner(q.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -68), new Vector2(222, 56));
        }
        Image aviso = UIFabrica.Panel("Derrame", v, new Color(0.95f, 0.55f, 0.16f));
        UIFabrica.Poner(aviso.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y - 148), new Vector2(1276, 62));
        Text t = UIFabrica.Texto("Texto", aviso.transform, "¿Qué hacer ante un derrame?  No toques el agua y avisa a la OEFA, la ANA o tu municipalidad.", 25, new Color(0.12f, 0.08f, 0.03f), TextAnchor.MiddleCenter, true);
        UIFabrica.Llenar(t.rectTransform, 6f);
    }

    // ---------- expediente ----------
    static bool Paso(int nivel) => PlayerPrefs.GetInt("estrellas_" + nivel, 0) > 0;
    static bool Prueba(string id) => PlayerPrefs.GetInt("prueba_" + id, 0) == 1;

    /// nombre, dónde se consigue, puntos, ¿la tiene?
    static (string nombre, string donde, int puntos, bool tiene)[] ListaPruebas() => new (string nombre, string donde, int puntos, bool tiene)[]
        {
            ("Testimonio de Mama Rosa", "Nivel 1: lo que vio esa noche", 2, Paso(1)),
            ("Análisis de los estanques", "Nivel 2: escaneo con Chalwa", 3, Paso(2)),
            ("Muestras del río", "Nivel 4: agua con cianuro", 3, Paso(4)),
            ("Foto de la tubería oculta", "Nivel 5: bajo el agua", 3, Prueba("pista_tuberia")),
            ("Fotos de los bidones", "Nivel 8: campamento minero", 3, Prueba("pista_bidones")),
            ("Libro de cuentas", "Nivel 8: oficina de la mina", 4, Prueba("pista_libro_cuentas")),
            ("Muestras con testigos", "Nivel 11: frente al pueblo", 4, Prueba("muestras_testigos")),
            ("Fotos aéreas de la mina", "Nivel 13: con Chalwa", 3, Prueba("fotos_dron")),
            ("Documentos secretos", "Nivel 16: planos de la presa", 5, Prueba("libro_secreto")),
        };

    void Expediente()
    {
        var lista = ListaPruebas();
        int suma = 0, total = 0;
        foreach (var p in lista) { total += p.puntos; if (p.tiene) suma += p.puntos; }

        RectTransform v = NuevoModal("Expediente", new Vector2(1500, 900), true);
        Color tinta = new Color(0.35f, 0.2f, 0.1f);
        Titulo(v, "EXPEDIENTE DE PRUEBAS", -42, new Color(0.45f, 0.28f, 0.15f), 44);
        Parrafo(v, "Caso: derrame de cianuro en el río Yuracyacu   •   Puntos de prueba: <b>" + suma + " / " + total + "</b>", -108, 40, tinta, 25);
        for (int i = 0; i < lista.Length; i++)
        {
            var p = lista[i];
            int col = i % 3, fila = i / 3;
            Image c = UIFabrica.Panel("Prueba" + i, v, p.tiene ? new Color(1f, 0.93f, 0.75f) : new Color(0.88f, 0.84f, 0.76f));
            UIFabrica.Poner(c.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((col - 1) * 460, -172 - fila * 178), new Vector2(444, 164));
            Image ic = UIFabrica.Icono("Icono", c.transform, p.tiene && iconoExpediente != null ? iconoExpediente : UIFabrica.Circulo, p.tiene ? Color.white : new Color(0.6f, 0.58f, 0.54f, 0.5f));
            UIFabrica.Poner(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(72, 72));
            Text a = UIFabrica.Texto("Nombre", c.transform, p.tiene ? p.nombre : "Por descubrir", 25, tinta, TextAnchor.UpperLeft, true);
            UIFabrica.Poner(a.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(106, -20), new Vector2(325, 64));
            Text b = UIFabrica.Texto("Donde", c.transform, p.donde + "\n" + (p.tiene ? "+" + p.puntos + " puntos" : p.puntos + " puntos"), 20, new Color(0.3f, 0.24f, 0.18f));
            UIFabrica.Poner(b.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(106, -86), new Vector2(325, 66));
        }
        BotonEn(v, "Cerrar  [Tab]", true, new Vector2(0, 88), new Vector2(340, 84), CerrarYJugar);
    }
}
