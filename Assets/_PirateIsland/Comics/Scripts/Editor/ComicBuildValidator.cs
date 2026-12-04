using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Watermelon
{
    public sealed class ComicBuildValidator : IPreprocessBuildWithReport, IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            List<ComicIssue> issues = new List<ComicIssue>();
            PlayerSkinsDatabase database = ComicSkinEditorUtility.LoadSkinsDatabase();

            foreach (GameObject comic in ComicSkinEditorUtility.FindComicPrefabs())
                ComicSkinValidator.ValidateComic(comic, database, issues);

            foreach (ComicIssue issue in issues)
                issue.Log();
        }

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null)
                return;

            List<ComicIssue> issues = new List<ComicIssue>();
            ComicSkinValidator.ValidateTriggers(scene, issues);

            foreach (ComicIssue issue in issues)
            {
                if (issue.IsError)
                    throw new BuildFailedException($"[Comics]: {scene.name}: {issue.Message}");
            }
        }
    }
}
