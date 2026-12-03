// Hasta la Última Trucha – Siembra pasto 3D alrededor de Valeria mientras camina.
// Solo crece sobre las capas de pasto del terreno: nunca en caminos, agua ni casas.
using System.Collections.Generic;
using UnityEngine;

public class PastoVivo : MonoBehaviour
{
    const float Lado = 8f, Radio = 34f;
    const int MatasPorZona = 620, HojasPorMata = 5;

    Terrain terreno;
    MundoVivo mundo;
    Material mat;
    float[,,] capas;
    readonly List<int> capasPasto = new List<int>();
    readonly Dictionary<Vector2Int, GameObject> zonas = new Dictionary<Vector2Int, GameObject>();
    readonly List<Vector2Int> borrar = new List<Vector2Int>();
    static readonly int IdJugador = Shader.PropertyToID("_JugadorPasto");

    public void Iniciar(MundoVivo m, Terrain t)
    {
        yo = this; mundo = m; terreno = t;
        Shader s = Resources.Load<Shader>("Pasto");
        if (s == null || !s.isSupported) { enabled = false; return; }
        mat = new Material(s);
        mat.SetFloat("_Radio", Radio);
        TerrainData d = terreno.terrainData;
        TerrainLayer[] tl = d.terrainLayers;
        for (int i = 0; i < tl.Length; i++) if (tl[i] != null && tl[i].name.ToLower().Contains("pasto")) capasPasto.Add(i);
        capas = d.GetAlphamaps(0, 0, d.alphamapWidth, d.alphamapHeight);
    }

    static PastoVivo yo;

    /// ¿Hay pasto crecido aquí? (para esconderse agachada)
    public static bool HayPasto(Vector3 p)
    {
        if (yo == null || yo.capas == null || yo.terreno == null || PuebloNuevo.EnPlaza(p.x, p.z)) return false;
        Vector3 o = yo.terreno.transform.position, tam = yo.terreno.terrainData.size;
        return yo.CuantoPasto((p.x - o.x) / tam.x, (p.z - o.z) / tam.z) > 0.5f;
    }

    /// Para computadoras lentas: deja solo el pasto cercano.
    public void Aligerar()
    {
        foreach (var z in zonas) if (z.Value != null) { Destroy(z.Value.GetComponent<MeshFilter>().sharedMesh); Destroy(z.Value); }
        zonas.Clear();
        alcance = 16f;
        if (mat != null) mat.SetFloat("_Radio", alcance);
    }

    float alcance = Radio;

    void Update()
    {
        if (mat == null) return;
        Vector3 c = JugadorValeria.Instancia != null ? JugadorValeria.Instancia.transform.position
                  : Camera.main != null ? Camera.main.transform.position : transform.position;
        Shader.SetGlobalVector(IdJugador, c);

        int r = Mathf.CeilToInt(alcance / Lado);
        Vector2Int aqui = new Vector2Int(Mathf.FloorToInt(c.x / Lado), Mathf.FloorToInt(c.z / Lado));
        // pocas zonas por cuadro, las más cercanas primero: no se traba el juego
        int hechas = 0;
        for (int anillo = 0; anillo <= r && hechas < 2; anillo++)
            for (int x = -anillo; x <= anillo && hechas < 2; x++)
                for (int z = -anillo; z <= anillo && hechas < 2; z++)
                {
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) != anillo) continue;
                    Vector2Int k = aqui + new Vector2Int(x, z);
                    if (zonas.ContainsKey(k) || Distancia(k, c) > alcance) continue;
                    zonas[k] = Sembrar(k); hechas++;
                }

        borrar.Clear();
        foreach (var z in zonas) if (Distancia(z.Key, c) > alcance + Lado * 2f) borrar.Add(z.Key);
        foreach (Vector2Int k in borrar)
        {
            if (zonas[k] != null) { Destroy(zonas[k].GetComponent<MeshFilter>().sharedMesh); Destroy(zonas[k]); }
            zonas.Remove(k);
        }
    }

    static float Distancia(Vector2Int k, Vector3 c)
    {
        float dx = Mathf.Max(0f, Mathf.Abs((k.x + 0.5f) * Lado - c.x) - Lado * 0.5f);
        float dz = Mathf.Max(0f, Mathf.Abs((k.y + 0.5f) * Lado - c.z) - Lado * 0.5f);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    float CuantoPasto(float u, float v)
    {
        int x = Mathf.Clamp((int)(u * capas.GetLength(1)), 0, capas.GetLength(1) - 1);
        int y = Mathf.Clamp((int)(v * capas.GetLength(0)), 0, capas.GetLength(0) - 1);
        float s = 0f;
        foreach (int i in capasPasto) s += capas[y, x, i];
        return s;
    }

    GameObject Sembrar(Vector2Int k)
    {
        TerrainData d = terreno.terrainData;
        Vector3 o = terreno.transform.position, tam = d.size;
        var az = new System.Random(k.x * 73856093 ^ k.y * 19349663);
        float R(float a, float b) => a + (float)az.NextDouble() * (b - a);
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector4>(); var tri = new List<int>();
        for (int i = 0; i < MatasPorZona; i++)
        {
            float x = (k.x + R(0f, 1f)) * Lado, z = (k.y + R(0f, 1f)) * Lado;
            float tu = (x - o.x) / tam.x, tv = (z - o.z) / tam.z;
            if (tu < 0f || tv < 0f || tu > 1f || tv > 1f) continue;
            if (R(0.25f, 1f) > CuantoPasto(tu, tv) || d.GetSteepness(tu, tv) > 38f || mundo.HayAgua(x, z) || PuebloNuevo.EnPlaza(x, z)) continue;
            float y = terreno.SampleHeight(new Vector3(x, 0f, z)) + o.y;
            if (Physics.Raycast(new Vector3(x, y + 14f, z), Vector3.down, out RaycastHit h, 15f, ~0, QueryTriggerInteraction.Ignore)
                && !(h.collider is TerrainCollider) && !(h.collider is CharacterController)) continue;
            Vector3 normal = d.GetInterpolatedNormal(tu, tv);
            float azar = R(0f, 1f), alto = R(0.18f, 0.42f);
            for (int b = 0; b < HojasPorMata; b++)
            {
                float a = R(0f, 6.283f), w = R(0.018f, 0.034f);
                Vector3 p = new Vector3(x + R(-0.1f, 0.1f), y - 0.03f, z + R(-0.1f, 0.1f));
                Vector3 lado = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 caida = new Vector3(-lado.z, 0f, lado.x) * R(0.03f, 0.13f);
                int j = v.Count;
                v.Add(p - lado * w); v.Add(p + lado * w); v.Add(p + Vector3.up * alto * R(0.75f, 1.2f) + caida);
                for (int q = 0; q < 3; q++) { n.Add(normal); uv.Add(new Vector4(azar, q == 2 ? 1f : 0f, p.x, p.z)); }
                tri.Add(j); tri.Add(j + 2); tri.Add(j + 1);
            }
        }
        if (v.Count == 0) return null;
        Mesh m = new Mesh { name = "Pasto" };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateBounds(); m.UploadMeshData(true);
        GameObject g = new GameObject("Pasto");
        g.transform.SetParent(transform, false);
        g.transform.position = Vector3.zero;
        g.AddComponent<MeshFilter>().sharedMesh = m;
        MeshRenderer mr = g.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }
}
