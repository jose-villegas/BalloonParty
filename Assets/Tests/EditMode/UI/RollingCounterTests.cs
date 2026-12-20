using BalloonParty.Shared.Animation;
using BalloonParty.UI;
using NUnit.Framework;
using Shared.Odometer;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace BalloonParty.Tests.UI
{
    public class RollingCounterTests
    {
        [TestCase("Score/UI/Counter", 0.075f, 10.7f)]
        [TestCase("Shield/UI/ShieldsCounter", 0.25f, 6.2f)]
        [TestCase("Heart/HeartsCounter", 0.25f, 4.2f, 6.2f)]
        public void PrefabRetainsCounterSettings(string path, float duration, params float[] widths)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{path}.prefab");
            var counters = asset.GetComponentsInChildren<RollingCounter>(true);
            var actual = new float[counters.Length];
            for (var i = 0; i < counters.Length; i++)
            {
                Assert.IsInstanceOf<RollingTextAnimator>(counters[i]);
                using var settings = new SerializedObject(counters[i]);
                Assert.AreEqual(duration, settings.FindProperty("_rollDuration").floatValue);
                Assert.AreEqual(0.2f, settings.FindProperty("_rollHeight").floatValue);
                actual[i] = settings.FindProperty("_monospaceWidth").floatValue;
            }
            CollectionAssert.AreEquivalent(widths, actual);
        }

        [Test]
        public void PlaceholderClearsThePendingTarget()
        {
            var host = new GameObject("Counter", typeof(RectTransform), typeof(TextMeshProUGUI));
            try
            {
                var display = host.AddComponent<RollingCounterDisplay>();
                var label = host.GetComponent<TMP_Text>();
                display.Display(10);
                display.Display(25);
                display.ShowPlaceholder();
                Assert.AreEqual("--", label.text);
                display.Display(25);
                Assert.AreEqual("25", label.text);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
