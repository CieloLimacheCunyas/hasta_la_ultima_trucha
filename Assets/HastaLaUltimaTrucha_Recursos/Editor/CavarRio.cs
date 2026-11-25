// Hasta la Última Trucha – Cava el río en forma de S en tu terreno.
// Menú: Hasta la Última Trucha > Cavar el río
// No borra tus montañas: solo baja la tierra por donde pasa el río.
// Se puede deshacer con Ctrl + Z.
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CavarRio
{
    const float FondoMetros = 13f;   // fondo del río (el agua irá a 17 m)
    const float OrillaMetros = 20f;  // altura del valle

    static float SS(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }
    // misma curva que usa el generador del valle
    public static float RioU(float v) { return 0.5f + 0.13f * Mathf.Sin(v * Mathf.PI * 2.2f + 0.3f); }

    [MenuItem("Hasta la Última Trucha/Cavar el río")]
    public static void Cavar()
    {
        Terrain t = Object.FindFirstObjectByType<Terrain>();
        if (t == null)
        {
            EditorUtility.DisplayDialog("Cavar el río", "No hay ningún terreno en la escena.", "OK");
            return;
        }
        TerrainData td = t.terrainData;
        Undo.RegisterCompleteObjectUndo(td, "Cavar el río");

        int r = td.heightmapResolution;
        float[,] h = td.GetHeights(0, 0, r, r);
        float alto = td.size.y;
        float fondo = FondoMetros / alto;
        float orilla = OrillaMetros / alto;

        for (int iz = 0; iz < r; iz++)
        {
            float v = iz / (float)(r - 1);
            float centro = RioU(v);
            for (int ix = 0; ix < r; ix++)
            {
                float u = ix / (float)(r - 1);
                float d = Mathf.Abs(u - centro);
                float actual = h[iz, ix];
                // orillas: si hay montaña pegada al río, se abre un cañón suave
                float bordeOrilla = SS(0.08f, 0.045f, d);
                if (actual > orilla) actual = Mathf.Lerp(actual, orilla, bordeOrilla * 0.85f);
                // cauce del río
                float cauce = SS(0.045f, 0.012f, d);
                h[iz, ix] = Mathf.Lerp(actual, Mathf.Min(actual, fondo), cauce);
            }
        }
        td.SetHeights(0, 0, h);
        EditorUtility.SetDirty(td);
        EditorSceneManager.MarkSceneDirty(t.gameObject.scene);
        EditorUtility.DisplayDialog("Cavar el río",
            "¡Río cavado! Atraviesa el valle en forma de S, de abajo hacia arriba.\n\nSi no te gusta, pulsa Ctrl + Z.", "Genial");
    }
}
#endif
