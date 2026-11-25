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
    }

    GameObject CrearFlecha()
    {
        GameObject g = new GameObject("Flecha_Guia");
        Mesh m = new Mesh { name = "flecha" };
        // flecha plana mirando a +Z
        Vector3[] v =
        {
            new Vector3(0f, 0f, 0.55f), new Vector3(-0.38f, 0f, 0.05f), new Vector3(0.38f, 0f, 0.05f),
            new Vector3(-0.14f, 0f, 0.05f), new Vector3(0.14f, 0f, 0.05f),
            new Vector3(-0.14f, 0f, -0.4f), new Vector3(0.14f, 0f, -0.4f),
        };
        int[] tri = { 0, 2, 1, 3, 4, 6, 3, 6, 5 };
        m.vertices = v; m.triangles = tri; m.RecalculateNormals(); m.RecalculateBounds();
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
        bool ver = obj != null && valeria != null && (Interfaz.I == null || !Interfaz.I.Ocupada);

        if (flecha != null) flecha.gameObject.SetActive(ver);
        if (faro != null) faro.enabled = obj != null && Juego.I != null && Juego.I.Jugando;
        if (obj == null || valeria == null) return;

        // faro
        float pulso = 0.9f + Mathf.Sin(Time.time * 3f) * 0.25f;
        faro.startWidth = 1.1f * pulso; faro.endWidth = 0.25f;
        faro.SetPosition(0, obj.position);
        faro.SetPosition(1, obj.position + Vector3.up * alturaFaro);

        if (!ver) return;
        Vector3 dir = obj.position - valeria.position; dir.y = 0f;
        float dist = dir.magnitude;
        if (dist < 2.5f) { flecha.gameObject.SetActive(false); return; }
        dir /= dist;
        float sube = Mathf.Sin(Time.time * 4f) * 0.05f;
        flecha.position = valeria.position + dir * 1.4f + Vector3.up * (0.25f + sube);
        flecha.rotation = Quaternion.LookRotation(dir);
        float s = Mathf.Lerp(0.8f, 1.3f, Mathf.InverseLerp(5f, 80f, dist));
        flecha.localScale = Vector3.one * s;
    }
}
