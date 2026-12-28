using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Watermelon
{
    public static class ComicSkinValidator
    {
        private const float PixelTolerance = 1.5f;
        private const float AspectTolerance = 0.0005f;

        [MenuItem("Tools/Comics/Validate Comics")]
        private static void ValidateFromMenu()
        {
            List<ComicIssue> issues = ValidateAll();

            foreach (ComicIssue issue in issues)
                issue.Log();

            Debug.Log($"[Comics]: Validation finished with {issues.FindAll(issue => issue.IsError).Count} error(s) and {issues.FindAll(issue => !issue.IsError).Count} warning(s).");
        }

        public static List<ComicIssue> ValidateAll()
        {
            List<ComicIssue> issues = new List<ComicIssue>();
            PlayerSkinsDatabase database = ComicSkinEditorUtility.LoadSkinsDatabase();

            foreach (GameObject comic in ComicSkinEditorUtility.FindComicPrefabs())
                ValidateComic(comic, database, issues);

            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            {
                Scene scene = EditorSceneManager.GetSceneAt(i);
                if (scene.isLoaded)
                    ValidateTriggers(scene, issues);
            }

            return issues;
        }

        public static void ValidateComic(GameObject comic, PlayerSkinsDatabase database, List<ComicIssue> issues)
        {
            ValidateArtAspect(comic, issues);

            ComicHeroSlot[] slots = comic.GetComponentsInChildren<ComicHeroSlot>(true);

            if (!comic.TryGetComponent(out ComicSkinSet skinSet))
            {
                if (slots.Length > 0)
                    issues.Add(Error($"{comic.name}: has hero panels but no {nameof(ComicSkinSet)}.", comic));

                return;
            }

            if (ComicSkinEditorUtility.FindSkin(database, skinSet.BaseSkin) == null)
                issues.Add(Error($"{comic.name}: base skin is not set or missing in the skins database.", comic));

            HashSet<string> allowed = new HashSet<string>();

            foreach (string skinId in skinSet.AllowedSkins)
            {
                string skinName = ComicSkinEditorUtility.GetSkinName(database, skinId);

                if (ComicSkinEditorUtility.FindSkin(database, skinId) == null)
                {
                    issues.Add(Error($"{comic.name}: allowed skin '{skinId}' is missing in the skins database.", comic));
                    continue;
                }

                if (skinId == skinSet.BaseSkin)
                    issues.Add(Warning($"{comic.name}: base skin {skinName} is also listed as allowed.", comic));

                if (!allowed.Add(skinId))
                    issues.Add(Warning($"{comic.name}: skin {skinName} is listed twice.", comic));

                if (slots.Length == 0)
                    issues.Add(Warning($"{comic.name}: allows {skinName}, but no panel is marked as showing the hero.", comic));

                foreach (ComicHeroSlot slot in slots)
                {
                    if (!slot.HasSkin(skinId))
                        issues.Add(Error($"{comic.name}/{slot.name}: no patch for {skinName}, the comic falls back to the base skin.", slot));
                }
            }

            foreach (ComicHeroSlot slot in slots)
                ValidateSlot(comic, skinSet, slot, database, issues);
        }

        public static void ValidateTriggers(Scene scene, List<ComicIssue> issues)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (ComicTrigger trigger in root.GetComponentsInChildren<ComicTrigger>(true))
                    ValidateTrigger(trigger, issues);
            }
        }

        private static void ValidateTrigger(ComicTrigger trigger, List<ComicIssue> issues)
        {
            ComicReference reference = trigger.Comic;

            if (!reference.IsValid)
            {
                issues.Add(Error($"{trigger.name}: comic is not assigned.", trigger));
                return;
            }

            GameObject loaded = Resources.Load<GameObject>(reference.ResourcePath);
            if (loaded == null || !loaded.TryGetComponent(out ComicPlayer _))
            {
                issues.Add(Error($"{trigger.name}: comic '{reference.ResourcePath}' is not found in Resources.", trigger));
                return;
            }

            string loadedGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(loaded));
            if (!string.IsNullOrEmpty(reference.Guid) && loadedGuid != reference.Guid)
                issues.Add(Error($"{trigger.name}: comic path '{reference.ResourcePath}' points to another prefab than the one assigned.", trigger));
        }

        private static void ValidateSlot(GameObject comic, ComicSkinSet skinSet, ComicHeroSlot slot, PlayerSkinsDatabase database, List<ComicIssue> issues)
        {
            ComicPanel panel = slot.GetComponent<ComicPanel>();
            Sprite art = ComicSkinEditorUtility.GetArtSprite(panel);
            string slotName = $"{comic.name}/{slot.name}";

            if (art == null)
            {
                issues.Add(Error($"{slotName}: panel has no art sprite.", slot));
                return;
            }

            foreach (ComicSkinPatch patch in slot.Patches)
            {
                string skinName = ComicSkinEditorUtility.GetSkinName(database, patch.SkinId);

                if (!patch.IsValid)
                {
                    issues.Add(Error($"{slotName}: patch for {skinName} has no sprite or an empty area.", slot));
                    continue;
                }

                if (patch.SkinId == skinSet.BaseSkin)
                    issues.Add(Warning($"{slotName}: has a patch for the base skin {skinName}, it is never shown.", slot));
                else if (!skinSet.IsAllowed(patch.SkinId))
                    issues.Add(Warning($"{slotName}: has a patch for {skinName}, which is not allowed in this comic. It only adds weight to the build.", slot));

                Rect area = patch.Area;
                if (area.xMin < 0f || area.yMin < 0f || area.xMax > 1f || area.yMax > 1f)
                    issues.Add(Error($"{slotName}: patch for {skinName} lies outside the panel art.", slot));

                Vector2 expectedSize = new Vector2(area.width * art.rect.width, area.height * art.rect.height);
                Vector2 actualSize = patch.Sprite.rect.size;
                if (Mathf.Abs(expectedSize.x - actualSize.x) > PixelTolerance || Mathf.Abs(expectedSize.y - actualSize.y) > PixelTolerance)
                    issues.Add(Warning($"{slotName}: patch for {skinName} is {actualSize.x}x{actualSize.y} px, but its area covers {expectedSize.x:0}x{expectedSize.y:0} px of the art, so it will be stretched.", slot));

                if (!IsOnPatchGrid(area, art))
                    issues.Add(Warning($"{slotName}: patch for {skinName} is not aligned to the {ComicArtPostprocessor.PatchGrid} px grid, so its border will be visible after compression. Run the composite step again.", slot));

                if (ComicArtPostprocessor.GetFormat(AssetDatabase.GetAssetPath(patch.Sprite)) != ComicArtPostprocessor.GetFormat(AssetDatabase.GetAssetPath(art)))
                    issues.Add(Warning($"{slotName}: patch for {skinName} is compressed differently from its panel. Reimport the patch.", slot));
            }
        }

        private static bool IsOnPatchGrid(Rect area, Sprite art)
        {
            return IsOnPatchGrid(area.xMin, art.rect.width) && IsOnPatchGrid(area.xMax, art.rect.width)
                && IsOnPatchGrid(area.yMin, art.rect.height) && IsOnPatchGrid(area.yMax, art.rect.height);
        }

        private static bool IsOnPatchGrid(float edge, float artSize)
        {
            int pixel = Mathf.RoundToInt(edge * artSize);

            return pixel % ComicArtPostprocessor.PatchGrid == 0 || pixel == Mathf.RoundToInt(artSize);
        }

        private static void ValidateArtAspect(GameObject comic, List<ComicIssue> issues)
        {
            foreach (AspectRatioFitter fitter in comic.GetComponentsInChildren<AspectRatioFitter>(true))
            {
                if (!fitter.TryGetComponent(out Image image) || image.sprite == null)
                    continue;

                float aspect = image.sprite.rect.width / image.sprite.rect.height;
                if (Mathf.Abs(fitter.aspectRatio - aspect) > AspectTolerance)
                    issues.Add(Warning($"{comic.name}/{fitter.transform.parent.parent.name}: art aspect {fitter.aspectRatio:0.0000} differs from the sprite {aspect:0.0000}.", fitter));
            }
        }

        private static ComicIssue Error(string message, Object context) => new ComicIssue(ComicIssueSeverity.Error, message, context);

        private static ComicIssue Warning(string message, Object context) => new ComicIssue(ComicIssueSeverity.Warning, message, context);
    }
}
