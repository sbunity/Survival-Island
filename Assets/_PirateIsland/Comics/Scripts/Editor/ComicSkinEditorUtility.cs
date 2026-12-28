using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Watermelon
{
    public static class ComicSkinEditorUtility
    {
        public const string PipelineFolder = "Tools/ComicSkins";

        private const string GraphicsSuffix = " Graphics";

        public static string ProjectRoot => Path.GetDirectoryName(Application.dataPath).Replace('\\', '/');
        public static string WorkRoot => $"{ProjectRoot}/{PipelineFolder}/Work";
        public static string RefsRoot => $"{ProjectRoot}/{PipelineFolder}/Refs";

        public static PlayerSkinsDatabase LoadSkinsDatabase()
        {
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(PlayerSkinsDatabase));
            if (guids.Length == 0)
                return null;

            return AssetDatabase.LoadAssetAtPath<PlayerSkinsDatabase>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        public static PlayerSkinData FindSkin(PlayerSkinsDatabase database, string skinId)
        {
            if (database == null || database.Skins == null || string.IsNullOrEmpty(skinId))
                return null;

            foreach (PlayerSkinData skin in database.Skins)
            {
                if (skin != null && skin.ID == skinId)
                    return skin;
            }

            return null;
        }

        public static string GetSkinName(PlayerSkinData skin)
        {
            if (skin == null)
                return "Unknown";

            string name = skin.Prefab != null ? skin.Prefab.name : skin.ID;

            return name.EndsWith(GraphicsSuffix) ? name.Substring(0, name.Length - GraphicsSuffix.Length) : name;
        }

        public static string GetSkinName(PlayerSkinsDatabase database, string skinId)
        {
            PlayerSkinData skin = FindSkin(database, skinId);

            return skin != null ? GetSkinName(skin) : skinId;
        }

        public static List<GameObject> FindComicPrefabs()
        {
            List<GameObject> comics = new List<GameObject>();

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { ComicArtPostprocessor.ComicsFolder.TrimEnd('/') }))
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (prefab != null && prefab.TryGetComponent(out ComicPlayer _))
                    comics.Add(prefab);
            }

            comics.Sort((first, second) => string.CompareOrdinal(first.name, second.name));

            return comics;
        }

        public static Sprite GetArtSprite(ComicPanel panel)
        {
            RectTransform art = panel != null ? panel.ArtRectTransform : null;
            if (art == null || !art.TryGetComponent(out Image image))
                return null;

            return image.sprite;
        }

        public static ComicPanel FindPanel(GameObject comic, string panelName)
        {
            foreach (ComicPanel panel in comic.GetComponentsInChildren<ComicPanel>(true))
            {
                if (panel.name == panelName)
                    return panel;
            }

            return null;
        }

        public static string GetJobFolder(GameObject comic, string skinName)
        {
            return $"{WorkRoot}/{comic.name}/{skinName}";
        }

        public static string GetPatchFolder(Sprite panelSprite, string skinName)
        {
            string panelsFolder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(panelSprite)).Replace('\\', '/');
            string comicFolder = Path.GetDirectoryName(panelsFolder).Replace('\\', '/');

            return $"{comicFolder}/{ComicArtPostprocessor.SkinsFolderName}/{skinName}";
        }

        public static void EnsureAssetFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;

            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureAssetFolder(parent);

            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
