using BalloonParty.Game;
using Shared.IntroVideo.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BalloonParty.Editor
{
    /// <summary>
    ///     Builds the studio's logo into the Launcher scene through the package's <see cref="IntroVideoBuilder" />,
    ///     replacing any built before, and points the scene's <see cref="LaunchLifetimeScope" /> at it. The scene holds
    ///     no clip: the studio package bakes the video and adds it to each player build.
    ///     <see cref="Build" /> is the menu item's and automation's entry point.
    /// </summary>
    internal static class StudioIntroBuilder
    {
        private const string ScenePath = "Assets/Scenes/Launcher.unity";

        // Over the launch canvas and the settings menu on it; black is logo.html's page colour, the video's edges.
        private static readonly IntroVideoLayout Layout = new()
        {
            Name = "StudioIntro",
            SortingOrder = 5000,
            Background = Color.black,
            Aspect = 16f / 9f,
        };

        [MenuItem("Tools/BalloonParty/Launch/Build Studio Intro")]
        internal static void Build()
        {
            // BuildInto needs a clip, so the scene is opened and saved here.
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var openedHere = !scene.isLoaded;
            if (openedHere)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            }

            try
            {
                Wire(IntroVideoBuilder.Build<StudioIntroView>(scene, null, Layout));
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (openedHere)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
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
