using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Watermelon
{
    public static class ComicSkinPipeline
    {
        public const string JobFileName = "job.json";
        public const string PatchesFileName = "patches.json";

        [Serializable]
        private sealed class JobData
        {
            public string comic;
            public string prefab;
            public string skinId;
            public string skinName;
            public string baseSkinId;
            public string baseSkinName;
            public List<JobPanel> panels = new List<JobPanel>();
        }

        [Serializable]
        private sealed class JobPanel
        {
            public string panel;
            public string sprite;
            public int width;
            public int height;
        }

        [Serializable]
        private sealed class PatchesData
        {
            public string skinId;
            public List<PatchData> patches = new List<PatchData>();
        }

        [Serializable]
        private sealed class PatchData
        {
            public string panel;
            public string file;
            public int x;
            public int y;
            public int width;
            public int height;
            public int panelWidth;
            public int panelHeight;
        }

        public static string GetJobFile(GameObject comic, string skinName) => $"{ComicSkinEditorUtility.GetJobFolder(comic, skinName)}/{JobFileName}";

        public static string GetPatchesFile(GameObject comic, string skinName) => $"{ComicSkinEditorUtility.GetJobFolder(comic, skinName)}/{PatchesFileName}";

        public static string ExportJob(GameObject comic, string skinId)
        {
            PlayerSkinsDatabase database = ComicSkinEditorUtility.LoadSkinsDatabase();
            PlayerSkinData skin = ComicSkinEditorUtility.FindSkin(database, skinId);
            if (skin == null)
                throw new ArgumentException($"Skin '{skinId}' is missing in the skins database.");

            ComicSkinSet skinSet = comic.GetComponent<ComicSkinSet>();
            if (skinSet == null)
                throw new InvalidOperationException($"{comic.name} has no {nameof(ComicSkinSet)}.");

            string skinName = ComicSkinEditorUtility.GetSkinName(skin);

            JobData job = new JobData
            {
                comic = comic.name,
                prefab = AssetDatabase.GetAssetPath(comic),
                skinId = skinId,
                skinName = skinName,
                baseSkinId = skinSet.BaseSkin,
                baseSkinName = ComicSkinEditorUtility.GetSkinName(database, skinSet.BaseSkin)
            };

            foreach (ComicHeroSlot slot in skinSet.GetSlots())
            {
                Sprite art = ComicSkinEditorUtility.GetArtSprite(slot.GetComponent<ComicPanel>());
                if (art == null)
                    continue;

                job.panels.Add(new JobPanel
                {
                    panel = slot.name,
                    sprite = AssetDatabase.GetAssetPath(art),
                    width = Mathf.RoundToInt(art.rect.width),
                    height = Mathf.RoundToInt(art.rect.height)
                });
            }

            string folder = ComicSkinEditorUtility.GetJobFolder(comic, skinName);
            Directory.CreateDirectory(folder);
            File.WriteAllText($"{folder}/{JobFileName}", JsonUtility.ToJson(job, true));

            return folder;
        }

        public static int ImportPatches(GameObject comic, string skinId)
        {
            PlayerSkinsDatabase database = ComicSkinEditorUtility.LoadSkinsDatabase();
            string skinName = ComicSkinEditorUtility.GetSkinName(database, skinId);
            string jobFolder = ComicSkinEditorUtility.GetJobFolder(comic, skinName);
            string patchesFile = $"{jobFolder}/{PatchesFileName}";

            if (!File.Exists(patchesFile))
                throw new FileNotFoundException($"No {PatchesFileName} for {comic.name} / {skinName}. Run the composite step first.", patchesFile);

            PatchesData data = JsonUtility.FromJson<PatchesData>(File.ReadAllText(patchesFile));
            if (data.skinId != skinId)
                throw new InvalidOperationException($"{patchesFile} was made for another skin ({data.skinId}).");

            Dictionary<string, string> assetPaths = CopyPatchFiles(comic, data, skinName, jobFolder);
            string prefabPath = AssetDatabase.GetAssetPath(comic);

            using (PrefabUtility.EditPrefabContentsScope scope = new PrefabUtility.EditPrefabContentsScope(prefabPath))
            {
                foreach (IGrouping<string, PatchData> panelPatches in data.patches.GroupBy(patch => patch.panel))
                {
                    ComicPanel panel = ComicSkinEditorUtility.FindPanel(scope.prefabContentsRoot, panelPatches.Key);
                    if (panel == null)
                    {
                        Debug.LogError($"[Comics]: {comic.name} has no panel '{panelPatches.Key}'.");
                        continue;
                    }

                    ComicHeroSlot slot = panel.GetComponent<ComicHeroSlot>();
                    if (slot == null)
                        slot = panel.gameObject.AddComponent<ComicHeroSlot>();

                    SerializedObject serializedSlot = new SerializedObject(slot);
                    SerializedProperty patchesProperty = serializedSlot.FindProperty("patches");

                    RemoveSkinPatches(patchesProperty, skinId);

                    foreach (PatchData patch in panelPatches)
                    {
                        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPaths[patch.file]);
                        AppendPatch(patchesProperty, skinId, sprite, ToArea(patch));
                    }

                    serializedSlot.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            return data.patches.Count;
        }

        public static int ClearPatches(GameObject comic, string skinId)
        {
            string prefabPath = AssetDatabase.GetAssetPath(comic);
            HashSet<string> spritePaths = new HashSet<string>();
            int removed = 0;

            using (PrefabUtility.EditPrefabContentsScope scope = new PrefabUtility.EditPrefabContentsScope(prefabPath))
            {
                foreach (ComicHeroSlot slot in scope.prefabContentsRoot.GetComponentsInChildren<ComicHeroSlot>(true))
                {
                    foreach (ComicSkinPatch patch in slot.Patches)
                    {
                        if (patch.SkinId == skinId && patch.Sprite != null)
                            spritePaths.Add(AssetDatabase.GetAssetPath(patch.Sprite));
                    }

                    SerializedObject serializedSlot = new SerializedObject(slot);
                    removed += RemoveSkinPatches(serializedSlot.FindProperty("patches"), skinId);
                    serializedSlot.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            foreach (string spritePath in spritePaths)
                AssetDatabase.DeleteAsset(spritePath);

            return removed;
        }

        private static Dictionary<string, string> CopyPatchFiles(GameObject comic, PatchesData data, string skinName, string jobFolder)
        {
            Dictionary<string, string> assetPaths = new Dictionary<string, string>();

            foreach (PatchData patch in data.patches)
            {
                ComicPanel panel = ComicSkinEditorUtility.FindPanel(comic, patch.panel);
                Sprite art = ComicSkinEditorUtility.GetArtSprite(panel);
                if (art == null)
                    continue;

                string folder = ComicSkinEditorUtility.GetPatchFolder(art, skinName);
                ComicSkinEditorUtility.EnsureAssetFolder(folder);

                string assetPath = $"{folder}/{Path.GetFileName(patch.file)}";
                File.Copy($"{jobFolder}/{patch.file}", $"{ComicSkinEditorUtility.ProjectRoot}/{assetPath}", true);

                assetPaths[patch.file] = assetPath;
            }

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string assetPath in assetPaths.Values)
                    AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            return assetPaths;
        }

        private static Rect ToArea(PatchData patch)
        {
            float width = patch.panelWidth;
            float height = patch.panelHeight;

            return new Rect(patch.x / width, 1f - (patch.y + patch.height) / height, patch.width / width, patch.height / height);
        }

        private static int RemoveSkinPatches(SerializedProperty patchesProperty, string skinId)
        {
            int removed = 0;

            for (int i = patchesProperty.arraySize - 1; i >= 0; i--)
            {
                if (patchesProperty.GetArrayElementAtIndex(i).FindPropertyRelative("skinId").stringValue != skinId)
                    continue;

                patchesProperty.DeleteArrayElementAtIndex(i);
                removed++;
            }

            return removed;
        }

        private static void AppendPatch(SerializedProperty patchesProperty, string skinId, Sprite sprite, Rect area)
        {
            int index = patchesProperty.arraySize;
            patchesProperty.InsertArrayElementAtIndex(index);

            SerializedProperty element = patchesProperty.GetArrayElementAtIndex(index);
            element.FindPropertyRelative("skinId").stringValue = skinId;
            element.FindPropertyRelative("sprite").objectReferenceValue = sprite;
            element.FindPropertyRelative("area").rectValue = area;
        }
    }
}
