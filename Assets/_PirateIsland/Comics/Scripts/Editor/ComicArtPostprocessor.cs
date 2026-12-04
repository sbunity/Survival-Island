using UnityEditor;
using UnityEngine;

namespace Watermelon
{
    public sealed class ComicArtPostprocessor : AssetPostprocessor
    {
        public const string ComicsFolder = "Assets/_PirateIsland/Comics/";
        public const string PanelsFolderName = "Panels";
        public const string SkinsFolderName = "Skins";

        private const int MaxTextureSize = 2048;

        public static bool IsComicArt(string assetPath)
        {
            if (!assetPath.StartsWith(ComicsFolder))
                return false;

            return assetPath.Contains($"/{PanelsFolderName}/") || assetPath.Contains($"/{SkinsFolderName}/");
        }

        private void OnPreprocessTexture()
        {
            if (!IsComicArt(assetPath))
                return;

            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.maxTextureSize = MaxTextureSize;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.format = TextureImporterFormat.ETC2_RGB4;
            android.maxTextureSize = MaxTextureSize;
            importer.SetPlatformTextureSettings(android);
        }
    }
}
