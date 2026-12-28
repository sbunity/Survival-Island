using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    [DisallowMultipleComponent]
    public sealed class ComicSkinSet : MonoBehaviour
    {
        [SerializeField, SkinPicker(typeof(PlayerSkinsDatabase))] string baseSkin;
        [SerializeField, SkinPicker(typeof(PlayerSkinsDatabase))] List<string> allowedSkins = new List<string>();

        public string BaseSkin => baseSkin;
        public IReadOnlyList<string> AllowedSkins => allowedSkins;

        public ComicHeroSlot[] GetSlots() => GetComponentsInChildren<ComicHeroSlot>(true);

        public bool IsAllowed(string skinId) => !string.IsNullOrEmpty(skinId) && allowedSkins.Contains(skinId);

        public bool IsCovered(string skinId)
        {
            foreach (var slot in GetSlots())
            {
                if (!slot.HasSkin(skinId))
                    return false;
            }

            return true;
        }

        public string Resolve(string requestedSkin)
        {
            if (string.IsNullOrEmpty(requestedSkin) || requestedSkin == baseSkin)
                return baseSkin;

            if (!IsAllowed(requestedSkin) || !IsCovered(requestedSkin))
                return baseSkin;

            return requestedSkin;
        }

        public string Apply(string requestedSkin)
        {
            string skin = Resolve(requestedSkin);

            foreach (var slot in GetSlots())
                slot.ApplySkin(skin);

            return skin;
        }
    }
}
