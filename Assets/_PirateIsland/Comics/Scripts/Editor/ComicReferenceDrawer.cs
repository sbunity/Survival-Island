using UnityEditor;
using UnityEngine;

namespace Watermelon
{
    [CustomPropertyDrawer(typeof(ComicReference))]
    public sealed class ComicReferenceDrawer : PropertyDrawer
    {
        private const string ResourcesMarker = "/Resources/";

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty guidProperty = property.FindPropertyRelative("guid");
            SerializedProperty pathProperty = property.FindPropertyRelative("resourcePath");

            EditorGUI.BeginProperty(position, label, property);

            ComicPlayer current = LoadComic(guidProperty.stringValue);
            SyncPath(current, pathProperty);

            EditorGUI.BeginChangeCheck();
            ComicPlayer selected = (ComicPlayer)EditorGUI.ObjectField(position, label, current, typeof(ComicPlayer), false);
            if (EditorGUI.EndChangeCheck())
                Assign(selected, guidProperty, pathProperty);

            EditorGUI.EndProperty();
        }

        public static bool TryGetResourcePath(Object comic, out string resourcePath)
        {
            resourcePath = null;

            if (comic == null)
                return false;

            string assetPath = AssetDatabase.GetAssetPath(comic);
            int markerIndex = assetPath.LastIndexOf(ResourcesMarker);
            if (markerIndex < 0)
                return false;

            string relativePath = assetPath.Substring(markerIndex + ResourcesMarker.Length);
            resourcePath = System.IO.Path.ChangeExtension(relativePath, null);

            return true;
        }

        public static ComicPlayer LoadComic(string guid)
        {
            if (string.IsNullOrEmpty(guid))
                return null;

            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(assetPath))
                return null;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);

            return prefab != null ? prefab.GetComponent<ComicPlayer>() : null;
        }

        private static void Assign(ComicPlayer comic, SerializedProperty guidProperty, SerializedProperty pathProperty)
        {
            if (comic == null)
            {
                guidProperty.stringValue = string.Empty;
                pathProperty.stringValue = string.Empty;

                return;
            }

            if (!TryGetResourcePath(comic, out string resourcePath))
            {
                Debug.LogError($"[Comics]: '{comic.name}' must be placed in a Resources folder to be loaded on demand.");

                return;
            }

            guidProperty.stringValue = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(comic));
            pathProperty.stringValue = resourcePath;
        }

        private static void SyncPath(ComicPlayer comic, SerializedProperty pathProperty)
        {
            if (comic == null || !TryGetResourcePath(comic, out string resourcePath))
                return;

            if (pathProperty.stringValue != resourcePath)
                pathProperty.stringValue = resourcePath;
        }
    }
}
