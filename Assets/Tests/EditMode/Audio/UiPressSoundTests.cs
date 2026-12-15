using System.Collections.Generic;
using BalloonParty.Audio;
using BalloonParty.Audio.View;
using BalloonParty.UI;
using BalloonParty.UI.LevelUp;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BalloonParty.Tests.Audio
{
    /// <summary>Every button the player can press sounds as it is pressed: each ships with its emitter.</summary>
    [TestFixture]
    public class UiPressSoundTests
    {
        [TestCase("Assets/Prefabs/Game/GameCanvas.prefab")]
        [TestCase("Assets/Prefabs/Score/UI/Progress.prefab")]
        [TestCase("Assets/Prefabs/GameOver/UI/GameOver.prefab")]
        public void EveryButtonOfAPrefab_HasItsPressSound(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path);

            AssertSounds(new[] { prefab });
        }

        [Test]
        public void EveryButtonOfTheLaunchScreen_HasItsPressSound()
        {
            // The scene's debug console logs an exception as it loads in the Editor; it has nothing to do with the buttons.
            LogAssert.ignoreFailingMessages = true;
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Launcher.unity");
            LogAssert.ignoreFailingMessages = false;
            try
            {
                AssertSounds(scene.GetRootGameObjects());
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void AssertSounds(IEnumerable<GameObject> roots)
        {
            var found = 0;
            foreach (var root in roots)
            {
                foreach (var button in Pressables(root))
                {
                    // The level-up's dismissal plays its confirm, whichever way it is dismissed.
                    if (button.GetComponentInParent<LevelUpPopUp>(true) != null)
                    {
                        continue;
                    }

                    found++;
                    var path = AnimationUtility.CalculateTransformPath(button.transform, root.transform);
                    Assert.That(button.TryGetComponent<UiSfxEmitter>(out var emitter), Is.True, $"{path} is silent");
                    Assert.That(new SerializedObject(emitter).FindProperty("_soundId").intValue,
                        Is.EqualTo((int)GameSoundId.UiConfirm), path);
                }
            }

            Assert.That(found, Is.GreaterThan(0), "no buttons found");
        }

        private static IEnumerable<Component> Pressables(GameObject root)
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                yield return button;
            }

            foreach (var button in root.GetComponentsInChildren<ScaleDownButton>(true))
            {
                yield return button;
            }
        }
    }
}
