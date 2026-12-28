using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Watermelon
{
    public static class ComicBookRenderer
    {
        private const int UILayer = 5;
        private static readonly Vector3 Origin = new Vector3(0f, 5000f, 0f);
        private static readonly Color Background = new Color(0.16f, 0.16f, 0.16f, 1f);

        public static List<string> Render(GameObject comicPrefab, string skinId, string outputFolder)
        {
            List<string> files = new List<string>();

            ComicEditorRenderUtility.InTemporaryScene(scene =>
            {
                GameObject comic = Object.Instantiate(comicPrefab);
                RectTransform book = (RectTransform)comic.GetComponentInChildren<ComicPage>(true).transform.parent;
                Vector2 bookSize = book.rect.size;

                foreach (ComicHeroSlot slot in comic.GetComponentsInChildren<ComicHeroSlot>(true))
                    slot.ApplySkin(skinId);

                RectTransform canvas = CreateCanvas(bookSize);
                book.SetParent(canvas, false);
                book.anchorMin = book.anchorMax = book.pivot = new Vector2(0.5f, 0.5f);
                book.anchoredPosition3D = Vector3.zero;
                book.localScale = Vector3.one;
                comic.SetActive(false);

                ComicEditorRenderUtility.SetLayerRecursively(canvas.gameObject, UILayer);
                RevealEverything(book);

                Camera camera = CreateCamera(bookSize);
                canvas.GetComponent<Canvas>().worldCamera = camera;

                RenderTexture target = ComicEditorRenderUtility.CreateTarget(Mathf.RoundToInt(bookSize.x), Mathf.RoundToInt(bookSize.y));

                try
                {
                    ComicPage[] pages = book.GetComponentsInChildren<ComicPage>(true);

                    for (int i = 0; i < pages.Length; i++)
                    {
                        for (int j = 0; j < pages.Length; j++)
                            pages[j].gameObject.SetActive(i == j);

                        Canvas.ForceUpdateCanvases();
                        ComicEditorRenderUtility.Render(camera, target);

                        Texture2D texture = ComicEditorRenderUtility.ReadPixels(target);
                        string path = $"{outputFolder}/page_{i + 1}.png";
                        ComicEditorRenderUtility.SavePng(texture, path);
                        ComicEditorRenderUtility.Release(texture);

                        files.Add(path);
                    }
                }
                finally
                {
                    camera.targetTexture = null;
                    ComicEditorRenderUtility.Release(target);
                }
            });

            return files;
        }

        private static RectTransform CreateCanvas(Vector2 size)
        {
            GameObject canvasObject = new GameObject("Comic Render Canvas", typeof(RectTransform), typeof(Canvas));

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rectTransform = (RectTransform)canvasObject.transform;
            rectTransform.sizeDelta = size;
            rectTransform.position = Origin;

            return rectTransform;
        }

        private static Camera CreateCamera(Vector2 size)
        {
            Camera camera = new GameObject("Comic Render Camera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = size.y * 0.5f;
            camera.aspect = size.x / size.y;
            camera.transform.position = Origin + Vector3.back * 100f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 1000f;
            camera.cullingMask = 1 << UILayer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;

            return camera;
        }

        private static void RevealEverything(RectTransform book)
        {
            foreach (CanvasGroup group in book.GetComponentsInChildren<CanvasGroup>(true))
                group.alpha = 1f;

            foreach (ComicPanel panel in book.GetComponentsInChildren<ComicPanel>(true))
            {
                panel.transform.localScale = Vector3.one;

                if (panel.ArtRectTransform != null)
                    panel.ArtRectTransform.localScale = Vector3.one;
            }

            foreach (ComicBubble bubble in book.GetComponentsInChildren<ComicBubble>(true))
                bubble.transform.localScale = Vector3.one;

            foreach (TMP_Text text in book.GetComponentsInChildren<TMP_Text>(true))
            {
                text.maxVisibleCharacters = int.MaxValue;
                text.ForceMeshUpdate();
            }
        }
    }
}
