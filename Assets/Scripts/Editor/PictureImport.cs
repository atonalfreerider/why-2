using UnityEditor;
using UnityEngine;

namespace Why.EditorTools
{
    /// <summary>
    /// Import settings for the narration's pictures (Resources/Data/pictures, shown by UI.TourPictures; Tools/images/pictures.py
    /// cuts every one to 16:9, 960 x 540): mipmapped and trilinear, as a card draws it at a third of its size, and squeezed to
    /// the nearest power of two (1024 x 512), since Unity block-compresses a texture with mipmaps at no other size: at
    /// 960 x 540 each stayed raw, 2.6 MB instead of 0.7, together three quarters of the player. The card knows the true shape
    /// (UI.TourPictures.FrameAspect), the texture's own size says nothing about it. Clamped at its edges (a cropped image samples
    /// up to them); high-quality compression, as these are photographs looked at up close; not readable from scripts.
    /// The small pictures of the views (Resources/UI/views, shown by UI.HudViews, 512 x 288) are drawn at about their own size
    /// and need no mipmaps.
    /// </summary>
    sealed class PictureImport : AssetPostprocessor
    {
        const string Folder = "Assets/Resources/Data/pictures/", Views = "Assets/Resources/UI/views/";

        /// <summary>Raised when the settings change, so pictures imported before are imported again with them.</summary>
        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            bool view = assetPath.StartsWith(Views, System.StringComparison.Ordinal);
            if (!view && !assetPath.StartsWith(Folder, System.StringComparison.Ordinal)) return;
            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.npotScale = view ? TextureImporterNPOTScale.None : TextureImporterNPOTScale.ToNearest;
            importer.mipmapEnabled = !view;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.GetSourceTextureWidthAndHeight(out int w, out int h);
            if (!view && 9 * w != 16 * h) context.LogImportWarning($"{assetPath} is {w} x {h}, not 16:9: its card draws it stretched");
        }
    }
}
