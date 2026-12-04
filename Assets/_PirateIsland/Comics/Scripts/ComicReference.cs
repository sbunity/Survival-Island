using System;
using UnityEngine;

namespace Watermelon
{
    [Serializable]
    public struct ComicReference
    {
        public const string ResourcesFolder = "Comics";

        [SerializeField] string guid;
        [SerializeField] string resourcePath;

        public string Guid => guid;
        public string ResourcePath => resourcePath;
        public bool IsValid => !string.IsNullOrEmpty(resourcePath);

        public void LoadAsync(Action<ComicPlayer> onLoaded)
        {
            var path = resourcePath;
            var request = Resources.LoadAsync<GameObject>(path);

            request.completed += _ =>
            {
                var asset = request.asset as GameObject;
                var comic = asset != null ? asset.GetComponent<ComicPlayer>() : null;

                if (comic == null)
                    Debug.LogError($"[Comics]: Comic '{path}' was not found in Resources.");

                onLoaded?.Invoke(comic);
            };
        }
    }
}
