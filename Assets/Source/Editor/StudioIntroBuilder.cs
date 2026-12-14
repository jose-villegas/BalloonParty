using BalloonParty.Game;
using Shared.IntroVideo.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

namespace BalloonParty.Editor
{
    /// <summary>
    ///     Builds the studio's logo into the Launcher scene through the package's <see cref="IntroVideoBuilder" />,
    ///     replacing any built before, and points the scene's <see cref="LaunchLifetimeScope" /> at it.
    ///     <see cref="Build" /> is the menu item's and automation's entry point.
    /// </summary>
    internal static class StudioIntroBuilder
    {
        private const string ScenePath = "Assets/Scenes/Launcher.unity";
        private const string ClipPath = "Assets/Art/StudioLogo/StudioLogo.mp4";

        // Over the launch canvas and the settings menu on it; black is logo.html's page colour, the video's edges.
        private static readonly IntroVideoLayout Layout = new()
        {
            Name = "StudioIntro",
            SortingOrder = 5000,
            Background = Color.black,
            Aspect = 9f / 16f,
        };

        [MenuItem("Tools/BalloonParty/Launch/Build Studio Intro")]
        internal static void Build()
        {
            var clip = AssetDatabase.LoadAssetAtPath<VideoClip>(ClipPath);
            IntroVideoBuilder.BuildInto<StudioIntroView>(ScenePath, clip, Layout, Wire);
        }

        private static void Wire(StudioIntroView view)
        {
            var scope = FindScope(view);
            if (scope == null)
            {
                Debug.LogError("[StudioIntroBuilder] The Launcher scene has no LaunchLifetimeScope to play the logo.");
                return;
            }

            var scopeFields = new SerializedObject(scope);
            scopeFields.FindProperty("_introView").objectReferenceValue = view;
            scopeFields.ApplyModifiedProperties();
        }

        private static LaunchLifetimeScope FindScope(StudioIntroView view)
        {
            foreach (var root in view.gameObject.scene.GetRootGameObjects())
            {
                var scope = root.GetComponentInChildren<LaunchLifetimeScope>(true);
                if (scope != null)
                {
                    return scope;
                }
            }

            return null;
        }
    }
}
