using System;
using UnityEngine;

namespace Watermelon
{
    [Serializable]
    public sealed class ComicSkinPatch
    {
        [SerializeField, SkinPicker(typeof(PlayerSkinsDatabase))] string skinId;
        [SerializeField] Sprite sprite;
        [SerializeField] Rect area;

        public string SkinId => skinId;
        public Sprite Sprite => sprite;
        public Rect Area => area;

        public bool IsValid => sprite != null && area.width > 0f && area.height > 0f;
    }
}
