using UnityEditor;
using UnityEngine;

namespace Why.EditorTools
{
    /// <summary>
    /// Import settings for the formulas of the laws (Resources/Data/laws/formulas-n.png, drawn by Tools/laws/plates.py: white letters of
    /// 64 pixels on nothing, 4096 x 4096): one channel, as only the letters' shape is in it and the colour comes from whoever shows it;
    /// sampled as .a; never made smaller, or the small signs are lost; mipmapped, as a formula hangs far off as often as it stands near.
    /// </summary>
    sealed class LawPlatesImport : AssetPostprocessor
    {
        const string Folder = "Assets/Resources/Data/laws/formulas-";

        /// <summary>Raised when the settings change, so plates imported before are imported again with them.</summary>
        public override uint GetVersion() => 1;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder, System.StringComparison.Ordinal)) return;
            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.SingleChannel;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.singleChannelComponent = TextureImporterSingleChannelComponent.Alpha;
            importer.SetTextureSettings(settings);
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.sRGBTexture = false;
            importer.mipmapEnabled = true;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
