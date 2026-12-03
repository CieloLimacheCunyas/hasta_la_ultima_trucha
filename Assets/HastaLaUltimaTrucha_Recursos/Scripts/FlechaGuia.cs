// Hasta la Última Trucha – Guía para no perderse:
// una flecha dorada en el suelo junto a Valeria y un faro de luz sobre el objetivo.
using UnityEngine;

public class FlechaGuia : MonoBehaviour
{
    public Material materialFlecha;
    public Material materialFaro;
    public float alturaFaro = 30f;

    Transform flecha;
    LineRenderer faro;
    Transform valeria;
    DronChalwa dron;
    TextMesh distancia;

    void Start()
    {
        flecha = CrearFlecha().transform;
        GameObject f = new GameObject("Faro_Objetivo");
        faro = f.AddComponent<LineRenderer>();
        faro.positionCount = 2;
        faro.useWorldSpace = true;
        faro.material = materialFaro;
        faro.startColor = new Color(1f, 0.85f, 0.35f, 0.9f);
        faro.endColor = new Color(1f, 0.85f, 0.35f, 0f);
        faro.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        faro.receiveShadows = false;

        // cuántos metros faltan (y si hay que subir o bajar con el dron)
        GameObject d = new GameObject("Distancia_Objetivo");
        distancia = d.AddComponent<TextMesh>();
        Font fu = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        distancia.font = fu; d.GetComponent<MeshRenderer>().sharedMaterial = fu.material;
        distancia.fontSize = 64; distancia.characterSize = 0.02f; distancia.anchor = TextAnchor.LowerCenter;
        distancia.alignment = TextAlignment.Center; distancia.fontStyle = FontStyle.Bold;
        distancia.color = new Color(1f, 0.86f, 0.35f);
        dron = FindAnyObjectByType<DronChalwa>();
    }

    GameObject CrearFlecha()
    {
        GameObject g = new GameObject("Flecha_Guia");
        Mesh m = new Mesh { name = "flecha" };
        // flecha gruesa (con volumen) mirando a +Z: se ve desde cualquier ángulo
        Vector2[] contorno =
        {
            new Vector2(0f, 0.6f), new Vector2(-0.42f, 0.08f), new Vector2(-0.15f, 0.08f), new Vector2(-0.15f, -0.42f),
            new Vector2(0.15f, -0.42f), new Vector2(0.15f, 0.08f), new Vector2(0.42f, 0.08f),
        };
        int n = contorno.Length;
        const float grosor = 0.12f;
        var v = new System.Collections.Generic.List<Vector3>();
        var tri = new System.Collections.Generic.List<int>();
        for (int i = 0; i < n; i++) v.Add(new Vector3(contorno[i].x, grosor * 0.5f, contorno[i].y));
        for (int i = 0; i < n; i++) v.Add(new Vector3(contorno[i].x, -grosor * 0.5f, contorno[i].y));
        // tapa de arriba y de abajo (punta + cuerpo)
        int[] tapa = { 0, 6, 1, 2, 5, 3, 3, 5, 4 };
        for (int i = 0; i < tapa.Length; i += 3)
        {
            tri.Add(tapa[i]); tri.Add(tapa[i + 1]); tri.Add(tapa[i + 2]);
            tri.Add(n + tapa[i]); tri.Add(n + tapa[i + 2]); tri.Add(n + tapa[i + 1]);
        }
        // costados
        for (int i = 0; i < n; i++)
        {
            int a = i, b = (i + 1) % n, c = n + i, d = n + (i + 1) % n;
            int k = v.Count;
            v.Add(v[a]); v.Add(v[b]); v.Add(v[c]); v.Add(v[d]);
            tri.Add(k); tri.Add(k + 1); tri.Add(k + 2);
            tri.Add(k + 1); tri.Add(k + 3); tri.Add(k + 2);
        }
        m.vertices = v.ToArray(); m.triangles = tri.ToArray(); m.RecalculateNormals(); m.RecalculateBounds();
        g.AddComponent<MeshFilter>().sharedMesh = m;
        MeshRenderer r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = materialFlecha;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    void LateUpdate()
    {
        if (valeria == null && JugadorValeria.Instancia != null) valeria = JugadorValeria.Instancia.transform;
        Transform obj = Juego.I != null ? Juego.I.LugarObjetivo() : null;
        bool conDron = dron != null && dron.Controlado;
        Transform origen = conDron ? dron.transform : valeria;   // la flecha acompaña a quien manejas
        bool ver = obj != null && origen != null && (Interfaz.I == null || !Interfaz.I.Ocupada);
        if (distancia != null) distancia.gameObject.SetActive(false);

        if (flecha != null) flecha.gameObject.SetActive(ver);
        if (faro != null) faro.enabled = obj != null && Juego.I != null && Juego.I.Jugando;
        if (obj == null || origen == null) return;

        // faro
        float pulso = 0.9f + Mathf.Sin(Time.time * 3f) * 0.25f;
        faro.startWidth = 1.1f * pulso; faro.endWidth = 0.25f;
        faro.SetPosition(0, obj.position);
        faro.SetPosition(1, obj.position + Vector3.up * alturaFaro);

        if (!ver) return;
        Vector3 dir = obj.position - origen.position; dir.y = 0f;
        float dist = dir.magnitude;
        float alto = obj.position.y - origen.position.y;
        if (dist < 2.5f && (!conDron || Mathf.Abs(alto) < 2f)) { flecha.gameObject.SetActive(false); return; }
        if (dist < 0.01f) dir = origen.forward; else dir /= dist;
        float sube = Mathf.Sin(Time.time * 4f) * 0.05f;
        // flota a la altura de la cintura de Valeria: nunca se hunde en el agua
        float sube2 = Mathf.Sin(Time.time * 4f) * 0.08f;
        flecha.position = origen.position + dir * (conDron ? 1.6f : 1.7f) + Vector3.up * ((conDron ? -0.2f : 0.45f) + sube2);
        // si el objetivo está justo adelante, la flecha se corre a un lado para no quedar detrás de Valeria
        Camera cf = Camera.main;
        if (!conDron && cf != null) flecha.position += Vector3.ProjectOnPlane(cf.transform.right, Vector3.up).normalized * 0.95f * Mathf.Clamp01(Vector3.Dot(dir, cf.transform.forward) * 2f - 0.8f);
        // con el dron, la flecha también se inclina si hay que subir o bajar
        float inclina = conDron ? Mathf.Clamp(-Mathf.Atan2(alto, Mathf.Max(dist, 0.5f)) * Mathf.Rad2Deg, -70f, 70f) : -10f;
        flecha.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(inclina, 0f, 0f);

        if (distancia != null)
        {
            float total = conDron ? Mathf.Sqrt(dist * dist + alto * alto) : dist;
            string extra = !conDron ? "" : alto < -2f ? "\nBAJA con C" : alto > 2f ? "\nSUBE con Espacio" : "";
            distancia.text = Mathf.RoundToInt(total) + " m" + extra;
            distancia.transform.position = flecha.position + Vector3.up * 0.45f;
            Camera c = Camera.main;
            if (c != null) distancia.transform.rotation = Quaternion.LookRotation(distancia.transform.position - c.transform.position);
            distancia.gameObject.SetActive(total > 4f);
        }
        float s = Mathf.Lerp(0.75f, 1.05f, Mathf.InverseLerp(5f, 80f, dist));
        flecha.localScale = Vector3.one * (conDron ? s : s * 0.7f);
    }
}
