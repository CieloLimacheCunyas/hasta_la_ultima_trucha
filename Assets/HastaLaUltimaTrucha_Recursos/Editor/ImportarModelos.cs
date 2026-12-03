// Hasta la Última Trucha – Importa solo los personajes de Resources/Modelos:
// con esqueleto, sin cámaras ni luces, y texturas de 1024 para la web.
using UnityEditor;
using UnityEngine;

public class ImportarModelos : AssetPostprocessor
{
    public override uint GetVersion() => 3;

    bool EsModelo => assetPath.Contains("/Resources/Modelos/");

    void OnPreprocessModel()
    {
        if (!EsModelo) return;
        ModelImporter m = (ModelImporter)assetImporter;
        m.animationType = ModelImporterAnimationType.Legacy;
        m.importAnimation = false;   // las animaciones las hace ModeloAnimado
        m.isReadable = assetPath.Contains("/Rio/");   // se juntan al dar Play
        m.importCameras = false; m.importLights = false;
        m.materialImportMode = ModelImporterMaterialImportMode.None;
    }

    void OnPreprocessTexture()
    {
        if (EsModelo) ((TextureImporter)assetImporter).maxTextureSize = 1024;
    }
}
