using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Watermelon
{
    public sealed class ComicSkinsWindow : EditorWindow
    {
        private const float PanelColumnWidth = 190f;
        private const float HeroColumnWidth = 44f;
        private const float SkinColumnWidth = 104f;

        private static readonly Color CoveredColor = new Color(0.45f, 0.85f, 0.45f);
        private static readonly Color MissingColor = new Color(1f, 0.45f, 0.4f);
        private static readonly Color IdleColor = new Color(0.6f, 0.6f, 0.6f);

        private readonly List<GameObject> comics = new List<GameObject>();
        private readonly HashSet<string> expandedComics = new HashSet<string>();

        private PlayerSkinsDatabase database;
        private List<ComicIssue> issues = new List<ComicIssue>();
        private Vector2 scrollPosition;
        private bool showIssues = true;

        [MenuItem("Tools/Comics/Comic Skins")]
        public static void Open()
        {
            GetWindow<ComicSkinsWindow>().Show();
        }

        private void OnEnable()
        {
            titleContent = new GUIContent("Comic Skins");
            minSize = new Vector2(560f, 320f);
            Refresh();
        }

        private void OnFocus()
        {
            Refresh();
        }

        private void Refresh()
        {
            database = ComicSkinEditorUtility.LoadSkinsDatabase();

            comics.Clear();
            comics.AddRange(ComicSkinEditorUtility.FindComicPrefabs());

            issues = ComicSkinValidator.ValidateAll();

            Repaint();
        }

        private void OnGUI()
        {
            DrawToolbar();

            if (database == null)
            {
                EditorGUILayout.HelpBox($"{nameof(PlayerSkinsDatabase)} asset was not found.", MessageType.Error);
                return;
            }

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            DrawSkins();

            foreach (GameObject comic in comics)
            {
                if (comic != null)
                    DrawComic(comic);
            }

            DrawIssues();

            EditorGUILayout.EndScrollView();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(70f)))
                Refresh();

            int errors = issues.FindAll(issue => issue.IsError).Count;
            int warnings = issues.Count - errors;
            GUILayout.Label($"Errors: {errors}   Warnings: {warnings}", EditorStyles.miniLabel);

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Pipeline Folder", EditorStyles.toolbarButton, GUILayout.Width(100f)))
                RevealFolder($"{ComicSkinEditorUtility.ProjectRoot}/{ComicSkinEditorUtility.PipelineFolder}");

            EditorGUILayout.EndHorizontal();
        }

        private void DrawSkins()
        {
            EditorGUILayout.LabelField("Player Skins", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            foreach (PlayerSkinData skin in database.Skins)
            {
                if (skin == null)
                    continue;

                string skinName = ComicSkinEditorUtility.GetSkinName(skin);
                string folder = ComicSkinReferenceRenderer.GetFolder(skinName);
                bool hasTurnaround = File.Exists($"{folder}/{ComicSkinReferenceRenderer.TurnaroundFileName}");
                bool hasDescription = File.Exists($"{folder}/{ComicSkinReferenceRenderer.DescriptionFileName}");

                EditorGUILayout.BeginHorizontal();

                EditorGUILayout.LabelField(skinName, GUILayout.Width(PanelColumnWidth));
                DrawStatus(hasTurnaround ? "renders" : "no renders", hasTurnaround ? CoveredColor : MissingColor, 80f);
                DrawStatus(hasDescription ? "description" : "no description", hasDescription ? CoveredColor : MissingColor, 100f);

                GUILayout.FlexibleSpace();

                if (GUILayout.Button("Render Reference", GUILayout.Width(120f)))
                    RunSafely("Render reference", () => RevealFolder(ComicSkinReferenceRenderer.Render(skin)));

                if (GUILayout.Button("Open", GUILayout.Width(50f)))
                    RevealFolder(folder);

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        private void DrawComic(GameObject comic)
        {
            string prefabPath = AssetDatabase.GetAssetPath(comic);
            ComicSkinSet skinSet = comic.GetComponent<ComicSkinSet>();

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();

            bool expanded = expandedComics.Contains(prefabPath);
            bool newExpanded = EditorGUILayout.Foldout(expanded, comic.name, true, EditorStyles.foldoutHeader);
            if (newExpanded != expanded)
            {
                if (newExpanded)
                {
                    expandedComics.Add(prefabPath);
                }
                else
                {
                    expandedComics.Remove(prefabPath);
                }
            }

            GUILayout.FlexibleSpace();
            DrawComicSummary(skinSet);

            if (GUILayout.Button("Select", GUILayout.Width(55f)))
            {
                Selection.activeObject = comic;
                EditorGUIUtility.PingObject(comic);
            }

            EditorGUILayout.EndHorizontal();

            if (newExpanded)
            {
                if (skinSet == null)
                {
                    DrawDisabledComic(comic);
                }
                else
                {
                    DrawSkinSet(comic, skinSet);
                }
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawComicSummary(ComicSkinSet skinSet)
        {
            if (skinSet == null)
            {
                DrawStatus("painted hero only", IdleColor, 120f);
                return;
            }

            foreach (string skinId in skinSet.AllowedSkins)
            {
                bool covered = skinSet.IsCovered(skinId);
                DrawStatus(ComicSkinEditorUtility.GetSkinName(database, skinId), covered ? CoveredColor : MissingColor, 80f);
            }
        }

        private void DrawDisabledComic(GameObject comic)
        {
            EditorGUILayout.HelpBox("The hero in this comic is always the painted one. Enable hero skins to swap him for the selected player skin.", MessageType.None);

            if (GUILayout.Button("Enable Hero Skins", GUILayout.Width(160f)))
            {
                EditPrefab(comic, root =>
                {
                    ComicSkinSet created = root.AddComponent<ComicSkinSet>();
                    SerializedObject serializedSet = new SerializedObject(created);
                    serializedSet.FindProperty("baseSkin").stringValue = database.Skins.Length > 0 ? database.Skins[0].ID : string.Empty;
                    serializedSet.ApplyModifiedPropertiesWithoutUndo();
                });
            }
        }

        private void DrawSkinSet(GameObject comic, ComicSkinSet skinSet)
        {
            DrawBaseSkin(comic, skinSet);

            List<PlayerSkinData> variants = new List<PlayerSkinData>();
            foreach (PlayerSkinData skin in database.Skins)
            {
                if (skin != null && skin.ID != skinSet.BaseSkin)
                    variants.Add(skin);
            }

            ComicPanel[] panels = comic.GetComponentsInChildren<ComicPanel>(true);
            ComicHeroSlot[] slots = skinSet.GetSlots();

            EditorGUILayout.Space(4f);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Panel", EditorStyles.miniBoldLabel, GUILayout.Width(PanelColumnWidth));
            EditorGUILayout.LabelField("Hero", EditorStyles.miniBoldLabel, GUILayout.Width(HeroColumnWidth));

            foreach (PlayerSkinData skin in variants)
                DrawAllowedToggle(comic, skinSet, skin);

            EditorGUILayout.EndHorizontal();

            foreach (ComicPanel panel in panels)
                DrawPanelRow(comic, skinSet, panel, variants);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"{slots.Length} of {panels.Length} panels show the hero", EditorStyles.miniLabel, GUILayout.Width(PanelColumnWidth + HeroColumnWidth));

            foreach (PlayerSkinData skin in variants)
            {
                int covered = 0;
                foreach (ComicHeroSlot slot in slots)
                {
                    if (slot.HasSkin(skin.ID))
                        covered++;
                }

                bool isAllowed = skinSet.IsAllowed(skin.ID);
                Color color = covered == slots.Length && slots.Length > 0 ? CoveredColor : isAllowed ? MissingColor : IdleColor;
                DrawStatus($"{covered}/{slots.Length}", color, SkinColumnWidth);
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(PanelColumnWidth + HeroColumnWidth + 4f);

            foreach (PlayerSkinData skin in variants)
            {
                if (EditorGUILayout.DropdownButton(new GUIContent("Actions"), FocusType.Passive, GUILayout.Width(SkinColumnWidth - 4f)))
                    ShowSkinActions(comic, skin);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawBaseSkin(GameObject comic, ComicSkinSet skinSet)
        {
            string[] names = new string[database.Skins.Length];
            int selected = -1;

            for (int i = 0; i < database.Skins.Length; i++)
            {
                names[i] = ComicSkinEditorUtility.GetSkinName(database.Skins[i]);

                if (database.Skins[i].ID == skinSet.BaseSkin)
                    selected = i;
            }

            int newSelected = EditorGUILayout.Popup(new GUIContent("Painted Skin", "The skin the hero wears in the panel art. Shown whenever the selected player skin is not allowed here."), selected, names);
            if (newSelected != selected && newSelected >= 0)
                SetStringField(comic, "baseSkin", database.Skins[newSelected].ID);
        }

        private void DrawAllowedToggle(GameObject comic, ComicSkinSet skinSet, PlayerSkinData skin)
        {
            bool isAllowed = skinSet.IsAllowed(skin.ID);
            bool newAllowed = GUILayout.Toggle(isAllowed, new GUIContent(ComicSkinEditorUtility.GetSkinName(skin), "Allow this skin in the comic"), GUILayout.Width(SkinColumnWidth));

            if (newAllowed != isAllowed)
                SetAllowed(comic, skin.ID, newAllowed);
        }

        private void DrawPanelRow(GameObject comic, ComicSkinSet skinSet, ComicPanel panel, List<PlayerSkinData> variants)
        {
            ComicHeroSlot slot = panel.GetComponent<ComicHeroSlot>();
            Sprite art = ComicSkinEditorUtility.GetArtSprite(panel);

            EditorGUILayout.BeginHorizontal();

            GUIContent label = new GUIContent(panel.name, art != null ? AssetDatabase.GetAssetPath(art) : "No art");
            if (GUILayout.Button(label, EditorStyles.label, GUILayout.Width(PanelColumnWidth)) && art != null)
                EditorGUIUtility.PingObject(art);

            bool hasHero = slot != null;
            bool newHasHero = EditorGUILayout.Toggle(hasHero, GUILayout.Width(HeroColumnWidth));
            if (newHasHero != hasHero)
                SetHero(comic, panel.name, newHasHero);

            foreach (PlayerSkinData skin in variants)
            {
                if (slot == null)
                {
                    DrawStatus(string.Empty, IdleColor, SkinColumnWidth);
                    continue;
                }

                bool hasPatch = slot.HasSkin(skin.ID);
                bool isAllowed = skinSet.IsAllowed(skin.ID);

                if (hasPatch)
                {
                    DrawStatus(isAllowed ? "patch" : "unused patch", isAllowed ? CoveredColor : IdleColor, SkinColumnWidth);
                }
                else
                {
                    DrawStatus(isAllowed ? "missing" : "-", isAllowed ? MissingColor : IdleColor, SkinColumnWidth);
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        private void ShowSkinActions(GameObject comic, PlayerSkinData skin)
        {
            string skinName = ComicSkinEditorUtility.GetSkinName(skin);
            string jobFolder = ComicSkinEditorUtility.GetJobFolder(comic, skinName);
            bool hasPatches = File.Exists(ComicSkinPipeline.GetPatchesFile(comic, skinName));

            GenericMenu menu = new GenericMenu();

            menu.AddItem(new GUIContent("Export Job"), false, () => RunSafely("Export job", () => RevealFolder(ComicSkinPipeline.ExportJob(comic, skin.ID))));

            if (hasPatches)
            {
                menu.AddItem(new GUIContent("Import Patches"), false, () => RunSafely("Import patches", () => Debug.Log($"[Comics]: {comic.name}: imported {ComicSkinPipeline.ImportPatches(comic, skin.ID)} patch(es) for {skinName}.")));
            }
            else
            {
                menu.AddDisabledItem(new GUIContent("Import Patches"));
            }

            menu.AddSeparator(string.Empty);
            menu.AddItem(new GUIContent("Render Book Preview"), false, () => RunSafely("Render preview", () => RenderPreview(comic, skin.ID, $"{jobFolder}/preview")));
            menu.AddItem(new GUIContent("Preview in Prefab Mode"), false, () => PreviewInPrefabMode(comic, skin.ID));
            menu.AddItem(new GUIContent("Open Job Folder"), false, () => RevealFolder(jobFolder));
            menu.AddSeparator(string.Empty);
            menu.AddItem(new GUIContent("Remove Patches"), false, () => RemovePatches(comic, skin));

            menu.ShowAsContext();
        }

        private void DrawIssues()
        {
            if (issues.Count == 0)
                return;

            EditorGUILayout.Space();
            showIssues = EditorGUILayout.Foldout(showIssues, $"Issues ({issues.Count})", true, EditorStyles.foldoutHeader);
            if (!showIssues)
                return;

            foreach (ComicIssue issue in issues)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.HelpBox(issue.Message, issue.IsError ? MessageType.Error : MessageType.Warning);

                if (issue.Context != null && GUILayout.Button("Ping", GUILayout.Width(40f), GUILayout.Height(38f)))
                    EditorGUIUtility.PingObject(issue.Context);

                EditorGUILayout.EndHorizontal();
            }
        }

        private void RenderPreview(GameObject comic, string skinId, string folder)
        {
            List<string> pages = ComicBookRenderer.Render(comic, skinId, folder);

            if (pages.Count > 0)
                EditorUtility.RevealInFinder(pages[0]);
        }

        private void PreviewInPrefabMode(GameObject comic, string skinId)
        {
            AssetDatabase.OpenAsset(comic);

            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage == null || stage.assetPath != AssetDatabase.GetAssetPath(comic))
                return;

            foreach (ComicHeroSlot slot in stage.prefabContentsRoot.GetComponentsInChildren<ComicHeroSlot>(true))
                slot.ApplySkin(skinId);
        }

        private void RemovePatches(GameObject comic, PlayerSkinData skin)
        {
            string skinName = ComicSkinEditorUtility.GetSkinName(skin);
            if (!EditorUtility.DisplayDialog("Remove Patches", $"Remove all {skinName} patches from {comic.name} and delete their sprites?", "Remove", "Cancel"))
                return;

            RunSafely("Remove patches", () => Debug.Log($"[Comics]: {comic.name}: removed {ComicSkinPipeline.ClearPatches(comic, skin.ID)} patch(es) for {skinName}."));
        }

        private void SetAllowed(GameObject comic, string skinId, bool isAllowed)
        {
            EditPrefab(comic, root =>
            {
                SerializedObject serializedSet = new SerializedObject(root.GetComponent<ComicSkinSet>());
                SerializedProperty allowedSkins = serializedSet.FindProperty("allowedSkins");

                for (int i = allowedSkins.arraySize - 1; i >= 0; i--)
                {
                    if (allowedSkins.GetArrayElementAtIndex(i).stringValue == skinId)
                        allowedSkins.DeleteArrayElementAtIndex(i);
                }

                if (isAllowed)
                {
                    allowedSkins.InsertArrayElementAtIndex(allowedSkins.arraySize);
                    allowedSkins.GetArrayElementAtIndex(allowedSkins.arraySize - 1).stringValue = skinId;
                }

                serializedSet.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        private void SetHero(GameObject comic, string panelName, bool hasHero)
        {
            ComicPanel assetPanel = ComicSkinEditorUtility.FindPanel(comic, panelName);
            ComicHeroSlot assetSlot = assetPanel != null ? assetPanel.GetComponent<ComicHeroSlot>() : null;

            if (!hasHero && assetSlot != null && assetSlot.Patches.Count > 0)
            {
                if (!EditorUtility.DisplayDialog("Remove Hero Panel", $"{panelName} has {assetSlot.Patches.Count} skin patch(es). Remove them and delete their sprites?", "Remove", "Cancel"))
                    return;
            }

            List<string> orphanSprites = new List<string>();

            EditPrefab(comic, root =>
            {
                ComicPanel panel = ComicSkinEditorUtility.FindPanel(root, panelName);
                if (panel == null)
                    return;

                ComicHeroSlot slot = panel.GetComponent<ComicHeroSlot>();

                if (hasHero && slot == null)
                {
                    panel.gameObject.AddComponent<ComicHeroSlot>();
                }
                else if (!hasHero && slot != null)
                {
                    foreach (ComicSkinPatch patch in slot.Patches)
                    {
                        if (patch.Sprite != null)
                            orphanSprites.Add(AssetDatabase.GetAssetPath(patch.Sprite));
                    }

                    DestroyImmediate(slot);
                }
            });

            foreach (string spritePath in orphanSprites)
                AssetDatabase.DeleteAsset(spritePath);
        }

        private void SetStringField(GameObject comic, string fieldName, string value)
        {
            EditPrefab(comic, root =>
            {
                SerializedObject serializedSet = new SerializedObject(root.GetComponent<ComicSkinSet>());
                serializedSet.FindProperty(fieldName).stringValue = value;
                serializedSet.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        private void EditPrefab(GameObject comic, Action<GameObject> edit)
        {
            RunSafely("Edit comic", () =>
            {
                using (PrefabUtility.EditPrefabContentsScope scope = new PrefabUtility.EditPrefabContentsScope(AssetDatabase.GetAssetPath(comic)))
                {
                    edit(scope.prefabContentsRoot);
                }
            });
        }

        private void RunSafely(string title, Action action)
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog(title, exception.Message, "OK");
            }
            finally
            {
                Refresh();
            }
        }

        private static void DrawStatus(string text, Color color, float width)
        {
            Color previous = GUI.contentColor;
            GUI.contentColor = color;
            GUILayout.Label(text, EditorStyles.miniLabel, GUILayout.Width(width));
            GUI.contentColor = previous;
        }

        private static void RevealFolder(string folder)
        {
            Directory.CreateDirectory(folder);
            EditorUtility.RevealInFinder(folder);
        }
    }
}
