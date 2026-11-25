// Hasta la Última Trucha – Pinta el terreno automáticamente.
// Menú: Hasta la Última Trucha > Pintar el terreno
// Pasto en el valle, ichu en laderas, roca en cumbres y pendientes,
// orilla contaminada en el río verde, arena en el río limpio,
// tierra en el pueblo, el campamento y los caminos.
// Necesita haber usado antes "Configurar recursos". Se puede repetir.
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PintarTerreno
{
    const string Mat = "Assets/HastaLaUltimaTrucha_Recursos/Materiales";
    const float CorteLimpio = 0.72f; // desde aquí (hacia arriba del mapa) el río está limpio
    static readonly Vector2 Pueblo = new Vector2(0.24f, 0.16f);
    static readonly Vector2 Piscigranja = new Vector2(0.40f, 0.38f);
    static readonly Vector2 Campamento = new Vector2(0.74f, 0.70f);
    static readonly Vector2 Audiencia = new Vector2(0.17f, 0.24f);

    static float SS(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }
    static float RioU(float v) { return 0.5f + 0.13f * Mathf.Sin(v * Mathf.PI * 2.2f + 0.3f); }

    [MenuItem("Hasta la Última Trucha/Pintar el terreno")]
    public static void Pintar()
    {
        Terrain t = Object.FindFirstObjectByType<Terrain>();
        if (t == null) { EditorUtility.DisplayDialog("Pintar el terreno", "No hay ningún terreno en la escena.", "OK"); return; }

        string[] nombres = { "pasto", "pasto_seco_ichu", "roca", "tierra", "orilla_contaminada", "orilla_arena" };
        List<TerrainLayer> capas = new List<TerrainLayer>();
        List<int> tipo = new List<int>();
        for (int i = 0; i < nombres.Length; i++)
        {
            TerrainLayer c = AssetDatabase.LoadAssetAtPath<TerrainLayer>(Mat + "/capa_" + nombres[i] + ".terrainlayer");
            if (c != null) { capas.Add(c); tipo.Add(i); }
        }
        if (capas.Count == 0)
        {
            EditorUtility.DisplayDialog("Pintar el terreno", "No encontré las capas. Primero usa:\nHasta la Última Trucha > Configurar recursos", "OK");
            return;
        }

        TerrainData td = t.terrainData;
        Undo.RegisterCompleteObjectUndo(td, "Pintar el terreno");
        td.terrainLayers = capas.ToArray();
        if (td.alphamapResolution < 512) td.alphamapResolution = 512;

        int ar = td.alphamapResolution;
        float[,,] mapa = new float[ar, ar, capas.Count];
        float[] w = new float[nombres.Length];

        try
        {
            for (int iz = 0; iz < ar; iz++)
            {
                if (iz % 32 == 0) EditorUtility.DisplayProgressBar("Pintar el terreno", "Pintando el valle...", iz / (float)ar);
                float v = iz / (float)(ar - 1);
                for (int ix = 0; ix < ar; ix++)
                {
                    float u = ix / (float)(ar - 1);
                    float altura = td.GetInterpolatedHeight(u, v);
                    float pendiente = td.GetSteepness(u, v);
                    float ruido = Mathf.PerlinNoise(u * 30f, v * 30f);
                    float ruido2 = Mathf.PerlinNoise(u * 7f + 50f, v * 7f + 20f);
                    float dRio = Mathf.Abs(u - RioU(v));
                    Vector2 p = new Vector2(u, v);

                    w[0] = 1f;                                                            // pasto
                    w[1] = SS(30f, 46f, altura + ruido * 8f) + SS(16f, 28f, pendiente) * 0.6f; // ichu
                    w[2] = SS(28f, 42f, pendiente) * 1.4f + SS(72f, 92f, altura + ruido2 * 10f) * 1.5f; // roca
                    float camino = SS(0.012f, 0.004f, DistanciaCamino(p));
                    float zonas = Mathf.Max(SS(0.09f, 0.05f, Vector2.Distance(p, Pueblo)),
                                            SS(0.07f, 0.04f, Vector2.Distance(p, Campamento)));
                    w[3] = Mathf.Max(camino * 1.5f, zonas * (0.6f + 0.5f * ruido));     // tierra
                    float orilla = SS(0.075f, 0.04f, dRio) * 1.8f;
                    w[4] = v < CorteLimpio ? orilla : 0f;                                 // orilla contaminada
                    w[5] = v >= CorteLimpio ? orilla : 0f;                                // orilla arena

                    float suma = 0f;
                    for (int k = 0; k < tipo.Count; k++) suma += w[tipo[k]];
                    for (int k = 0; k < tipo.Count; k++) mapa[iz, ix, k] = w[tipo[k]] / Mathf.Max(0.0001f, suma);
                }
            }
            td.SetAlphamaps(0, 0, mapa);
        }
        finally { EditorUtility.ClearProgressBar(); }

        EditorUtility.SetDirty(td);
        EditorSceneManager.MarkSceneDirty(t.gameObject.scene);
        EditorUtility.DisplayDialog("Pintar el terreno",
            "¡Terreno pintado!\n\n• Verde: valle\n• Amarillo: laderas (ichu)\n• Gris: cumbres\n• Marrón: pueblo, campamento y caminos\n• Orillas verdosas: río contaminado", "Genial");
    }

    // camino de tierra: pueblo -> local comunal, pueblo -> piscigranja -> bosque -> campamento
    static float DistanciaCamino(Vector2 p)
    {
        Vector2[] pts = { Audiencia, Pueblo, Piscigranja, new Vector2(0.36f, 0.55f), new Vector2(0.58f, 0.64f), Campamento };
        float d = 99f;
        for (int i = 0; i < pts.Length - 1; i++)
        {
            Vector2 a = pts[i], b = pts[i + 1], ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            d = Mathf.Min(d, Vector2.Distance(p, a + ab * t));
        }
        return d;
    }
}
#endif
