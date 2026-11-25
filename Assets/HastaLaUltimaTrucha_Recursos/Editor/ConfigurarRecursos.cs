// Hasta la Última Trucha – Configurador automático de recursos
// Menú: Hasta la Última Trucha > Configurar recursos
// Ajusta texturas, cielos, íconos, partículas y audio, y crea materiales y capas de terreno.
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class ConfigurarRecursos
{
    const string Raiz = "Assets/HastaLaUltimaTrucha_Recursos";
    const string Mat = Raiz + "/Materiales";

    [MenuItem("Hasta la Última Trucha/Configurar recursos")]
    public static void Configurar()
    {
        if (!AssetDatabase.IsValidFolder(Raiz))
        {
            EditorUtility.DisplayDialog("Hasta la Última Trucha",
                "No encontré la carpeta " + Raiz + ".\nArrastra la carpeta HastaLaUltimaTrucha_Recursos completa dentro de Assets.", "OK");
            return;
        }
        if (!AssetDatabase.IsValidFolder(Mat)) AssetDatabase.CreateFolder(Raiz, "Materiales");

        ConfigurarTexturas();
        ConfigurarCielos();
        ConfigurarUI();
        ConfigurarParticulas();
        ConfigurarAudio();
        CrearMaterialesAgua();
        CrearCapasTerreno();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Hasta la Última Trucha",
            "¡Listo! Recursos configurados.\n\n• Materiales en HastaLaUltimaTrucha_Recursos/Materiales\n• Capas de terreno listas para pintar\n• El cielo de día ya está puesto en la escena", "Genial");
    }

    // ---------- utilidades ----------
    static string[] Archivos(string carpeta, string filtro)
    {
        string full = Path.Combine(Application.dataPath, carpeta.Substring("Assets/".Length));
        if (!Directory.Exists(full)) return new string[0];
        string[] f = Directory.GetFiles(full, filtro);
        for (int i = 0; i < f.Length; i++)
            f[i] = "Assets" + f[i].Substring(Application.dataPath.Length).Replace('\\', '/');
        return f;
    }

    static void Transparente(Material m, bool aditivo = false)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", aditivo ? 2f : 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", aditivo ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
    }

    static Material GuardarMaterial(Material m, string nombre)
    {
        string ruta = Mat + "/" + nombre + ".mat";
        Material existente = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (existente != null) { existente.shader = m.shader; existente.CopyPropertiesFromMaterial(m); EditorUtility.SetDirty(existente); return existente; }
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    // ---------- texturas del mundo ----------
    static void ConfigurarTexturas()
    {
        foreach (string ruta in Archivos(Raiz + "/Texturas", "*.png"))
        {
            TextureImporter ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (ti == null) continue;
            ti.textureType = ruta.Contains("normal") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.maxTextureSize = 1024;
            ti.mipmapEnabled = true;
            ti.SaveAndReimport();
        }
    }

    // ---------- cielos ----------
    static void ConfigurarCielos()
    {
        Shader sh = Shader.Find("Skybox/Panoramic");
        Material dia = null;
        foreach (string ruta in Archivos(Raiz + "/Cielos", "*.png"))
        {
            TextureImporter ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Default;
            ti.textureShape = TextureImporterShape.Texture2D;
            ti.wrapModeU = TextureWrapMode.Repeat;
            ti.wrapModeV = TextureWrapMode.Clamp;
            ti.mipmapEnabled = false;
            ti.maxTextureSize = 2048;
            ti.SaveAndReimport();
            if (sh == null) continue;
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
            Material m = new Material(sh);
            m.SetTexture("_MainTex", tex);
            m.SetFloat("_Mapping", 1f);   // latitud-longitud
            m.SetFloat("_ImageType", 0f); // 360°
            m.SetFloat("_Exposure", 1.1f);
            string nombre = "mat_" + Path.GetFileNameWithoutExtension(ruta);
            Material g = GuardarMaterial(m, nombre);
            if (nombre.Contains("dia")) dia = g;
        }
        if (dia != null)
        {
            RenderSettings.skybox = dia;
            DynamicGI.UpdateEnvironment();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
    }

    // ---------- interfaz ----------
    static void ConfigurarUI()
    {
        string[] carpetas = { Raiz + "/UI/Iconos", Raiz + "/UI/Paneles", Raiz + "/UI" };
        foreach (string c in carpetas)
            foreach (string ruta in Archivos(c, "*.png"))
            {
                TextureImporter ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
                if (ti == null) continue;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                if (ruta.Contains("/Paneles/"))
                {
                    // bordes para estirar sin deformar (9-slice): izquierda, abajo, derecha, arriba
                    ti.spriteBorder = ruta.Contains("barra") ? new Vector4(20, 18, 20, 18)
                                    : ruta.Contains("boton") ? new Vector4(44, 44, 44, 44)
                                    : new Vector4(48, 48, 48, 48);
                }
                ti.SaveAndReimport();
            }
    }

    // ---------- partículas ----------
    static void ConfigurarParticulas()
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        foreach (string ruta in Archivos(Raiz + "/Particulas", "*.png"))
        {
            TextureImporter ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
            if (sh == null) continue;
            string n = Path.GetFileNameWithoutExtension(ruta);
            Material m = new Material(sh);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ruta));
            bool aditivo = n.Contains("brillo") || n.Contains("luciernaga");
            Transparente(m, aditivo);
            Color c = Color.white;
            if (n.Contains("niebla")) c = new Color(0.49f, 1f, 0.31f, 0.55f);       // verde cianuro
            if (n.Contains("luciernaga")) c = new Color(1f, 0.93f, 0.45f, 1f);
            if (n.Contains("burbuja")) c = new Color(0.79f, 0.98f, 0.96f, 0.9f);
            if (n.Contains("hoja")) c = new Color(0.45f, 0.75f, 0.35f, 1f);
            if (n.Contains("gota")) c = new Color(0.25f, 0.72f, 0.69f, 0.9f);
            m.SetColor("_BaseColor", c);
            GuardarMaterial(m, "mat_" + n);
        }
    }

    // ---------- audio ----------
    static void ConfigurarAudio()
    {
        foreach (string ruta in Archivos(Raiz + "/Audio/Musica", "*.ogg"))
        {
            AudioImporter ai = AssetImporter.GetAtPath(ruta) as AudioImporter;
            if (ai == null) continue;
            AudioImporterSampleSettings s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
            ai.defaultSampleSettings = s;
            ai.loadInBackground = true;
            ai.SaveAndReimport();
        }
        foreach (string ruta in Archivos(Raiz + "/Audio/Efectos", "*.wav"))
        {
            AudioImporter ai = AssetImporter.GetAtPath(ruta) as AudioImporter;
            if (ai == null) continue;
            AudioImporterSampleSettings s = ai.defaultSampleSettings;
            bool largo = ruta.Contains("_loop");
            s.loadType = largo ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            ai.defaultSampleSettings = s;
            ai.SaveAndReimport();
        }
    }

    // ---------- agua ----------
    static void CrearMaterialesAgua()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) return;
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(Raiz + "/Texturas/tex_agua_normal.png");
        CrearAgua(lit, "mat_agua_toxica", Raiz + "/Texturas/tex_agua_patron.png", new Color(0.70f, 0.78f, 0.22f, 0.88f), normal);
        CrearAgua(lit, "mat_agua_limpia", Raiz + "/Texturas/tex_agua_patron.png", new Color(0.27f, 0.80f, 0.76f, 0.75f), normal);
    }

    static void CrearAgua(Shader lit, string nombre, string texRuta, Color color, Texture2D normal)
    {
        Material m = new Material(lit);
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texRuta));
        m.SetTextureScale("_BaseMap", new Vector2(6, 6));
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", 0.92f);
        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            m.SetTextureScale("_BumpMap", new Vector2(6, 6));
            m.SetFloat("_BumpScale", 0.6f);
            m.EnableKeyword("_NORMALMAP");
        }
        Transparente(m);
        GuardarMaterial(m, nombre);
    }

    // ---------- terreno ----------
    static void CrearCapasTerreno()
    {
        string[] nombres = { "tex_pasto", "tex_pasto_seco_ichu", "tex_tierra", "tex_roca", "tex_orilla_arena", "tex_orilla_contaminada" };
        foreach (string n in nombres)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Raiz + "/Texturas/" + n + ".png");
            if (tex == null) continue;
            string ruta = Mat + "/capa_" + n.Replace("tex_", "") + ".terrainlayer";
            TerrainLayer capa = AssetDatabase.LoadAssetAtPath<TerrainLayer>(ruta);
            bool nueva = capa == null;
            if (nueva) capa = new TerrainLayer();
            capa.diffuseTexture = tex;
            capa.tileSize = n.Contains("roca") ? new Vector2(20, 20) : new Vector2(14, 14);
            capa.smoothness = 0.05f;
            if (nueva) AssetDatabase.CreateAsset(capa, ruta); else EditorUtility.SetDirty(capa);
        }
    }
}
#endif
