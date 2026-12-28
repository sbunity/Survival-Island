using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Watermelon
{
    public static class ComicSkinReferenceRenderer
    {
        public const string TurnaroundFileName = "turnaround.png";
        public const string CloseUpFileName = "closeup.png";
        public const string DescriptionFileName = "description.md";

        private const int ModelLayer = 31;
        private const int ViewWidth = 512;
        private const int ViewHeight = 768;
        private const int CloseUpSize = 640;
        private const float IdleSampleTime = 0.5f;

        private static readonly Vector3 Origin = new Vector3(0f, 5000f, 0f);
        private static readonly Color Background = new Color(0.86f, 0.86f, 0.84f, 1f);
        private static readonly float[] TurnaroundAngles = { 180f, 225f, 270f, 0f };
        private static readonly float[] CloseUpAngles = { 180f, 215f };

        public static string GetFolder(string skinName) => $"{ComicSkinEditorUtility.RefsRoot}/{skinName}";

        public static string Render(PlayerSkinData skin)
        {
            string folder = GetFolder(ComicSkinEditorUtility.GetSkinName(skin));
            List<Material> materials = new List<Material>();

            ComicEditorRenderUtility.InTemporaryScene(scene =>
            {
                GameObject model = Object.Instantiate(skin.Prefab, Origin, Quaternion.identity);
                ComicEditorRenderUtility.SetLayerRecursively(model, ModelLayer);
                HideEffects(model);
                ReplaceMaterials(model, materials);

                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.55f, 1f);
                CreateLight(new Vector3(35f, 150f, 0f), 1.1f);
                CreateLight(new Vector3(20f, -30f, 0f), 0.45f);

                Animator animator = model.GetComponentInChildren<Animator>();
                AnimationClip idle = FindIdleClip(animator);

                AnimationMode.StartAnimationMode();

                try
                {
                    SamplePose(animator, idle);

                    Bounds bounds = CalculateBounds(model);
                    Camera camera = CreateCamera();

                    RenderSheet(camera, model, bounds.center, bounds.size.y * 0.56f, ViewWidth, ViewHeight, TurnaroundAngles, animator, idle, $"{folder}/{TurnaroundFileName}");

                    Vector3 chest = new Vector3(bounds.center.x, bounds.max.y - bounds.size.y * 0.28f, bounds.center.z);
                    RenderSheet(camera, model, chest, bounds.size.y * 0.3f, CloseUpSize, CloseUpSize, CloseUpAngles, animator, idle, $"{folder}/{CloseUpFileName}");
                }
                finally
                {
                    AnimationMode.StopAnimationMode();
                }
            });

            foreach (Material material in materials)
                ComicEditorRenderUtility.Release(material);

            return folder;
        }

        private static void RenderSheet(Camera camera, GameObject model, Vector3 focus, float orthographicSize, int width, int height, float[] angles, Animator animator, AnimationClip idle, string path)
        {
            RenderTexture target = ComicEditorRenderUtility.CreateTarget(width, height);
            Texture2D sheet = new Texture2D(width * angles.Length, height, TextureFormat.RGBA32, false);

            camera.orthographicSize = orthographicSize;
            camera.aspect = (float)width / height;
            camera.transform.position = focus + Vector3.back * 10f;
            camera.transform.rotation = Quaternion.identity;

            try
            {
                for (int i = 0; i < angles.Length; i++)
                {
                    model.transform.rotation = Quaternion.Euler(0f, angles[i], 0f);
                    SamplePose(animator, idle);

                    ComicEditorRenderUtility.Render(camera, target);

                    Texture2D view = ComicEditorRenderUtility.ReadPixels(target);
                    sheet.SetPixels(i * width, 0, width, height, view.GetPixels());
                    ComicEditorRenderUtility.Release(view);
                }

                sheet.Apply();
                ComicEditorRenderUtility.SavePng(sheet, path);
            }
            finally
            {
                camera.targetTexture = null;
                ComicEditorRenderUtility.Release(target);
                ComicEditorRenderUtility.Release(sheet);
            }
        }

        private static void SamplePose(Animator animator, AnimationClip idle)
        {
            if (animator == null || idle == null)
                return;

            AnimationMode.BeginSampling();
            AnimationMode.SampleAnimationClip(animator.gameObject, idle, IdleSampleTime);
            AnimationMode.EndSampling();
        }

        private static AnimationClip FindIdleClip(Animator animator)
        {
            if (animator == null || animator.runtimeAnimatorController == null)
                return null;

            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip != null && clip.name.ToLowerInvariant().Contains("idle"))
                    return clip;
            }

            return null;
        }

        private static void ReplaceMaterials(GameObject model, List<Material> created)
        {
            UnityEngine.Shader lit = UnityEngine.Shader.Find("Universal Render Pipeline/Lit");

            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is ParticleSystemRenderer)
                    continue;

                if (renderer is SkinnedMeshRenderer skinned)
                {
                    skinned.updateWhenOffscreen = true;
                    skinned.forceMatrixRecalculationPerRender = true;
                }

                Material[] materials = renderer.sharedMaterials;

                for (int i = 0; i < materials.Length; i++)
                {
                    Material source = materials[i];
                    Material copy = new Material(lit);

                    if (source != null && source.HasProperty("_MainTex"))
                        copy.SetTexture("_BaseMap", source.GetTexture("_MainTex"));

                    if (source != null && source.HasProperty("_Color"))
                        copy.SetColor("_BaseColor", source.GetColor("_Color"));

                    copy.SetFloat("_Smoothness", 0.15f);

                    materials[i] = copy;
                    created.Add(copy);
                }

                renderer.sharedMaterials = materials;
            }
        }

        private static Bounds CalculateBounds(GameObject model)
        {
            Bounds bounds = new Bounds(model.transform.position, Vector3.zero);
            bool hasBounds = false;

            foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!renderer.enabled)
                    continue;

                if (hasBounds)
                {
                    bounds.Encapsulate(renderer.bounds);
                }
                else
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
            }

            return bounds;
        }

        private static void HideEffects(GameObject model)
        {
            foreach (ParticleSystemRenderer renderer in model.GetComponentsInChildren<ParticleSystemRenderer>(true))
                renderer.enabled = false;
        }

        private static void CreateLight(Vector3 euler, float intensity)
        {
            Light light = new GameObject("Reference Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            light.cullingMask = 1 << ModelLayer;
            light.transform.rotation = Quaternion.Euler(euler);
        }

        private static Camera CreateCamera()
        {
            Camera camera = new GameObject("Reference Camera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 50f;
            camera.cullingMask = 1 << ModelLayer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;
            camera.useOcclusionCulling = false;

            return camera;
        }
    }
}
