using BalloonParty.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace BalloonParty.Editor
{
    /// <summary>
    ///     Builds the studio's logo into the Launcher scene, replacing any built before: a canvas over everything,
    ///     filled with the logo's background colour so it hides the launch screen and takes its taps, and the video
    ///     on it as large as the screen holds it whole (<see cref="StudioIntroView" />). <see cref="Build" /> is the
    ///     menu item's and automation's entry point.
    /// </summary>
    internal static class StudioIntroBuilder
    {
        private const string ScenePath = "Assets/Scenes/Launcher.unity";
        private const string ClipPath = "Assets/Art/StudioLogo/StudioLogo.mp4";
        private const string RootName = "StudioIntro";
        private const string UndoName = "Build Studio Intro";

        // Over the launch canvas and the settings menu on it.
        private const int SortingOrder = 5000;

        // logo.html's page colour, which the video's edges are.
        private static readonly Color Background = new(0.969f, 0.953f, 0.918f, 1f);

        [MenuItem("Tools/BalloonParty/Launch/Build Studio Intro")]
        internal static void Build()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var openedHere = !scene.isLoaded;
            if (openedHere)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            }

            if (TryBuild(scene))
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            if (openedHere)
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static bool TryBuild(Scene scene)
        {
            var clip = AssetDatabase.LoadAssetAtPath<VideoClip>(ClipPath);
            var scope = FindScope(scene);
            if (clip == null || scope == null)
            {
                Debug.LogError($"[StudioIntroBuilder] Needs the video at {ClipPath} and the Launcher scene's " +
                    "LaunchLifetimeScope.");
                return false;
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == RootName)
                {
                    Undo.DestroyObjectImmediate(root);
                }
            }

            var intro = new GameObject(RootName) { layer = LayerMask.NameToLayer("UI") };
            Undo.RegisterCreatedObjectUndo(intro, UndoName);
            SceneManager.MoveGameObjectToScene(intro, scene);

            var canvas = intro.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            intro.AddComponent<GraphicRaycaster>();

            var backdrop = Stretched("Backdrop", intro.transform).AddComponent<Image>();
            backdrop.color = Background;

            var screenObject = Stretched("Screen", intro.transform);
            var screen = screenObject.AddComponent<RawImage>();
            screen.raycastTarget = false;
            screen.enabled = false;
            var fitter = screenObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = (float)clip.width / clip.height;

            var sound = intro.AddComponent<AudioSource>();
            sound.playOnAwake = false;

            var player = intro.AddComponent<VideoPlayer>();
            player.clip = clip;
            player.playOnAwake = false;
            player.isLooping = false;
            player.waitForFirstFrame = true;
            player.skipOnDrop = true;
            player.renderMode = VideoRenderMode.APIOnly;
            player.audioOutputMode = VideoAudioOutputMode.AudioSource;
            player.controlledAudioTrackCount = 1;
            player.EnableAudioTrack(0, true);
            player.SetTargetAudioSource(0, sound);

            var view = intro.AddComponent<StudioIntroView>();
            var viewFields = new SerializedObject(view);
            viewFields.FindProperty("_player").objectReferenceValue = player;
            viewFields.FindProperty("_sound").objectReferenceValue = sound;
            viewFields.FindProperty("_screen").objectReferenceValue = screen;
            viewFields.ApplyModifiedPropertiesWithoutUndo();

            var scopeFields = new SerializedObject(scope);
            scopeFields.FindProperty("_introView").objectReferenceValue = view;
            scopeFields.ApplyModifiedProperties();
            return true;
        }

        private static GameObject Stretched(string name, Transform parent)
        {
            var child = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return child;
        }

        private static LaunchLifetimeScope FindScope(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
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
