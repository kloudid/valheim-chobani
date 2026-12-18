using UnityEditor;
using UnityEngine;

// Apply import settings before Unity resolves FBX materials or creates texture assets.
internal sealed class BlenderImport : AssetPostprocessor
{
    const string Source = "Assets/AllTheGunz/Generated/Source/";

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Source)) return;
        var importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Source)) return;
        var texture = (TextureImporter)assetImporter;
        texture.filterMode = FilterMode.Point;
        texture.mipmapEnabled = false;
        texture.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
