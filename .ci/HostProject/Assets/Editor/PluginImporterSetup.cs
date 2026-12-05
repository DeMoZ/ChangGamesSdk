using System.IO;
using UnityEditor;
using UnityEngine;

public static class PluginImporterSetup
{
    private const string WebGLPluginFolder = "Packages/com.kruchaang.games.sdk/Runtime/Plugins/WebGL";

    public static void SetWebGLOnly()
    {
        foreach (var guid in AssetDatabase.FindAssets(string.Empty, new[] { WebGLPluginFolder }))
        {
            var assetPath = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetExtension(assetPath) != ".jslib")
            {
                continue;
            }

            var importer = AssetImporter.GetAtPath(assetPath) as PluginImporter;
            if (importer == null)
            {
                Debug.LogError($"No PluginImporter for {assetPath}");
                continue;
            }

            importer.SetCompatibleWithAnyPlatform(false);
            importer.SetCompatibleWithEditor(false);
            importer.SetCompatibleWithPlatform(BuildTarget.WebGL, true);
            importer.SaveAndReimport();
            Debug.Log($"WebGL-only plugin: {assetPath} editor={importer.GetCompatibleWithEditor()} webgl={importer.GetCompatibleWithPlatform(BuildTarget.WebGL)} any={importer.GetCompatibleWithAnyPlatform()}");
        }

        AssetDatabase.SaveAssets();
    }
}
