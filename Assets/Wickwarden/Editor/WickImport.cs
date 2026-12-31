using System.IO;
using UnityEditor;
using UnityEngine;

public class WickImport : AssetPostprocessor
{
    const string Root = "Assets/Wickwarden/Resources/", Art = "Assets/Wickwarden/Art/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root) && !assetPath.StartsWith(Art) || assetPath.EndsWith("icon.png")) return;
        var i = (TextureImporter)assetImporter;
        string file = Path.GetFileNameWithoutExtension(assetPath);
        bool ui = assetPath.StartsWith(Root + "UI/"), flat = ui || assetPath.StartsWith(Root + "Icons/");
        i.textureType = flat ? TextureImporterType.Sprite : TextureImporterType.Default;
        i.npotScale = TextureImporterNPOTScale.None;
        i.alphaSource = TextureImporterAlphaSource.FromInput;
        i.alphaIsTransparency = flat;
        i.mipmapEnabled = !ui;
        bool ground = assetPath.Contains("/Tex/");
        i.filterMode = ground ? FilterMode.Trilinear : FilterMode.Bilinear;
        if (!flat) i.anisoLevel = ground ? 8 : 4;
        i.wrapMode = ground ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        i.textureCompression = ui ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
        if (!flat) return;
        i.spriteImportMode = SpriteImportMode.Single;
        i.spritePixelsPerUnit = 100f;
        i.spriteBorder = ui ? Border(file) : Vector4.zero;
        var s = new TextureImporterSettings();
        i.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        i.SetTextureSettings(s);
    }

    static Vector4 Border(string f)
    {
        if (f.StartsWith("btn") || f.StartsWith("card") || f.StartsWith("tab")) return Vector4.one * 24f;
        if (f.StartsWith("fill_")) return Vector4.one * 6f;
        return f switch { "panel" => Vector4.one * 52f, "strip" => Vector4.one * 18f, "trough" => Vector4.one * 10f, "knob" => Vector4.one * 16f, _ => Vector4.zero };
    }

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Art)) return;
        var i = (ModelImporter)assetImporter;
        bool bones = !assetPath.StartsWith(Art + "Env/");
        i.bakeAxisConversion = true;
        i.materialImportMode = ModelImporterMaterialImportMode.None;
        i.importAnimation = i.importBlendShapes = i.importCameras = i.importLights = false;
        i.importNormals = ModelImporterNormals.Import;
        i.importTangents = ModelImporterTangents.None;
        i.animationType = bones ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        i.optimizeGameObjects = false;
        i.isReadable = !bones;
    }

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(Root)) return;
        var i = (AudioImporter)assetImporter;
        var s = i.defaultSampleSettings;
        s.loadType = assetPath.Contains("/Music/") ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        i.defaultSampleSettings = s;
    }
}
