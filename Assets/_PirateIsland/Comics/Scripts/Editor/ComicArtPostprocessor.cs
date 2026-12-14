using UnityEditor;
using UnityEngine;

namespace Watermelon
{
    public sealed class ComicArtPostprocessor : AssetPostprocessor
    {
        public const string ComicsFolder = "Assets/_PirateIsland/Comics/";
        public const string PanelsFolderName = "Panels";
        public const string SkinsFolderName = "Skins";

        public const TextureImporterFormat RegularFormat = TextureImporterFormat.ASTC_8x8;
        public const TextureImporterFormat DetailedFormat = TextureImporterFormat.ASTC_6x6;
        public const int PatchGrid = 24;

        private const string ReferencePlatform = "Android";
        private const int MaxTextureSize = 2048;
        private const int BestCompressionQuality = 100;

        private static readonly string[] MobilePlatforms = { "Android", "iPhone" };

        public static bool IsComicArt(string assetPath)
        {
            if (!assetPath.StartsWith(ComicsFolder))
                return false;

            return assetPath.Contains($"/{PanelsFolderName}/") || IsPatch(assetPath);
        }

        public static TextureImporterFormat GetFormat(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                return RegularFormat;

            TextureImporterFormat format = importer.GetPlatformTextureSettings(ReferencePlatform).format;

            return format == DetailedFormat ? DetailedFormat : RegularFormat;
        }

        private static bool IsPatch(string assetPath) => assetPath.Contains($"/{SkinsFolderName}/");

        private static string GetPanelPath(string assetPath)
        {
            if (!IsPatch(assetPath))
                return assetPath;

            int skinsFolderIndex = assetPath.IndexOf($"/{SkinsFolderName}/");
            string fileName = assetPath.Substring(assetPath.LastIndexOf('/') + 1);

            return $"{assetPath.Substring(0, skinsFolderIndex)}/{PanelsFolderName}/{fileName}";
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

            string panelPath = GetPanelPath(assetPath);
            if (panelPath != assetPath)
                context.DependsOnSourceAsset(panelPath);

            TextureImporterFormat format = GetFormat(panelPath);

            foreach (string platform in MobilePlatforms)
            {
                TextureImporterPlatformSettings platformSettings = importer.GetPlatformTextureSettings(platform);
                platformSettings.overridden = true;
                platformSettings.format = format;
                platformSettings.maxTextureSize = MaxTextureSize;
                platformSettings.compressionQuality = BestCompressionQuality;
                importer.SetPlatformTextureSettings(platformSettings);
            }
        }
    }
}
