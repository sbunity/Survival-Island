using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Watermelon
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ComicPanel))]
    public sealed class ComicHeroSlot : MonoBehaviour
    {
        [SerializeField] List<ComicSkinPatch> patches = new List<ComicSkinPatch>();

        private readonly List<GameObject> overlays = new List<GameObject>();

        public IReadOnlyList<ComicSkinPatch> Patches => patches;

        public bool HasSkin(string skinId)
        {
            foreach (ComicSkinPatch patch in patches)
            {
                if (patch.SkinId == skinId && patch.IsValid)
                    return true;
            }

            return false;
        }

        public void ApplySkin(string skinId)
        {
            ClearSkin();

            if (string.IsNullOrEmpty(skinId))
                return;

            var art = GetComponent<ComicPanel>().ArtRectTransform;
            if (art == null)
                return;

            foreach (var patch in patches)
            {
                if (patch.SkinId == skinId && patch.IsValid)
                    overlays.Add(CreateOverlay(art, patch));
            }
        }

        public void ClearSkin()
        {
            foreach (var overlay in overlays)
            {
                if (overlay == null)
                    continue;

                if (Application.isPlaying)
                {
                    Destroy(overlay);
                }
                else
                {
                    DestroyImmediate(overlay);
                }
            }

            overlays.Clear();

            if (!Application.isPlaying)
                ClearPreviewOverlays();
        }

        private void ClearPreviewOverlays()
        {
            var art = GetComponent<ComicPanel>().ArtRectTransform;
            if (art == null)
                return;

            for (var i = art.childCount - 1; i >= 0; i--)
            {
                var child = art.GetChild(i).gameObject;
                if ((child.hideFlags & HideFlags.DontSave) == HideFlags.DontSave)
                    DestroyImmediate(child);
            }
        }

        private static GameObject CreateOverlay(RectTransform art, ComicSkinPatch patch)
        {
            var overlay = new GameObject(patch.Sprite.name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            overlay.layer = art.gameObject.layer;

            if (!Application.isPlaying)
                overlay.hideFlags = HideFlags.DontSave;

            var rectTransform = (RectTransform)overlay.transform;
            rectTransform.SetParent(art, false);
            rectTransform.anchorMin = patch.Area.min;
            rectTransform.anchorMax = patch.Area.max;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;

            var image = overlay.GetComponent<Image>();
            image.sprite = patch.Sprite;
            image.raycastTarget = false;

            if (art.TryGetComponent(out Image artImage))
                image.color = artImage.color;

            return overlay;
        }

        private void OnDestroy()
        {
            overlays.Clear();
        }
    }
}
