using System.Reflection;
using BalloonParty.UI;
using BalloonParty.UI.GameOver;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BalloonParty.Tests.UI
{
    [TestFixture]
    public class PopupFloatTests
    {
        private const float Tolerance = 1e-3f;
        private const string GameCanvasPath = "Assets/Prefabs/Game/GameCanvas.prefab";
        private const string GameOverPath = "Assets/Prefabs/GameOver/UI/GameOver.prefab";

        private PopupFloatTuning _tuning;
        private GameObject _root;
        private CanvasGroup _group;
        private RectTransform _carrier;
        private RectTransform _panel;
        private PopupFloat _float;

        [SetUp]
        public void SetUp()
        {
            _tuning = ScriptableObject.CreateInstance<PopupFloatTuning>();
            _root = new GameObject("Popup", typeof(RectTransform), typeof(CanvasGroup));
            _group = _root.GetComponent<CanvasGroup>();
            _carrier = (RectTransform)new GameObject("Fit", typeof(RectTransform)).transform;
            _carrier.SetParent(_root.transform, false);
            _panel = (RectTransform)new GameObject("Panel", typeof(RectTransform)).transform;
            _panel.SetParent(_carrier, false);
            _float = _root.AddComponent<PopupFloat>();
            var fields = new SerializedObject(_float);
            fields.FindProperty("_group").objectReferenceValue = _group;
            fields.FindProperty("_carrier").objectReferenceValue = _carrier;
            fields.FindProperty("_panel").objectReferenceValue = _panel;
            fields.FindProperty("_tuning").objectReferenceValue = _tuning;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_tuning);
        }

        [Test]
        public void ComingIn_ItRisesFromBelow_Growing_GoesALittlePastItsPlace_AndSettlesOnIt()
        {
            _float.Enter();
            Assert.That(_carrier.anchoredPosition.y, Is.EqualTo(-_tuning.Drift).Within(Tolerance));
            Assert.That(_panel.localScale.x, Is.EqualTo(_tuning.StartScale).Within(Tolerance));

            var highest = float.MinValue;
            for (var i = 0; i < 20; i++)
            {
                _float.Advance(_tuning.InSeconds * 0.0499f);
                Assert.That(_carrier.localRotation, Is.EqualTo(Quaternion.identity), "upright");
                highest = Mathf.Max(highest, _carrier.anchoredPosition.y);
            }

            Assert.That(highest, Is.GreaterThan(0f).And.LessThan(_tuning.Drift * 0.2f));
            Assert.That(_carrier.anchoredPosition.y, Is.Zero.Within(0.1f), "no jump as it comes to rest");
        }

        [Test]
        public void Leaving_ItOnlyRises_FasterAndFaster_AsItFades()
        {
            _float.Enter();
            _float.Advance(_tuning.InSeconds);
            _float.Leave();

            var step = 0f;
            for (var i = 1; i < 10; i++)
            {
                var height = _carrier.anchoredPosition.y;
                var alpha = _group.alpha;
                _float.Advance(_tuning.OutSeconds * 0.1f);
                Assert.That(_carrier.anchoredPosition.y - height, Is.GreaterThan(step));
                Assert.That(_group.alpha, Is.LessThan(alpha));
                step = _carrier.anchoredPosition.y - height;
            }
        }

        [Test]
        public void Enter_EndsInItsPlace_TakingTaps()
        {
            _float.Enter();
            Assert.That(_group.alpha, Is.Zero);
            Assert.That(_carrier.anchoredPosition.y, Is.LessThan(0f));
            Assert.That(_group.blocksRaycasts, Is.True, "a tap meant for what is behind it must not go through");

            _float.Advance(_tuning.InSeconds);

            AssertInItsPlace(1f);
            Assert.That(_float.enabled, Is.False, "nothing runs while it is still");
        }

        [Test]
        public void Leave_TakesNoTaps_AndCallsBackOnlyOnceItHasGone()
        {
            var gone = 0;
            _float.Enter();
            _float.Advance(_tuning.InSeconds);
            _float.Leave(() => gone++);
            _float.Advance(_tuning.OutSeconds * 0.5f);

            Assert.That(_group.blocksRaycasts, Is.False);
            Assert.That(_carrier.anchoredPosition.y, Is.GreaterThan(0f));
            Assert.That(gone, Is.Zero);

            _float.Advance(_tuning.OutSeconds);
            _float.Advance(_tuning.OutSeconds);

            Assert.That(gone, Is.EqualTo(1));
            AssertInItsPlace(0f);
        }

        [Test]
        public void Close_HidesItsObject_OnlyOnceItHasGone_HoweverOftenItIsAsked()
        {
            _root.SetActive(false);
            _float.Close();
            Assert.That(_root.activeSelf, Is.False, "already closed");

            _float.Open();
            Assert.That(_root.activeSelf, Is.True);
            _float.Advance(_tuning.InSeconds);

            _float.Close();
            _float.Advance(_tuning.OutSeconds * 0.6f);
            _float.Close();
            Assert.That(_root.activeSelf, Is.True);
            _float.Advance(_tuning.OutSeconds * 0.6f);
            Assert.That(_root.activeSelf, Is.False, "asking again doesn't start it over");
        }

        [Test]
        public void LeaveWhileEntering_GoesFromWhereItIs()
        {
            _float.Enter();
            _float.Advance(_tuning.InSeconds * 0.15f);
            var height = _carrier.anchoredPosition.y;
            var alpha = _group.alpha;

            _float.Leave();

            Assert.That(_carrier.anchoredPosition.y, Is.EqualTo(height).Within(Tolerance));
            Assert.That(_group.alpha, Is.EqualTo(alpha).Within(Tolerance));
        }

        [Test]
        public void EnterWhileLeaving_ComesBack_AndIsNeverGone()
        {
            var gone = 0;
            _float.Enter();
            _float.Advance(_tuning.InSeconds);
            _float.Leave(() => gone++);
            _float.Advance(_tuning.OutSeconds * 0.5f);
            _float.Enter();
            _float.Advance(_tuning.InSeconds);

            Assert.That(gone, Is.Zero);
            Assert.That(_group.blocksRaycasts, Is.True);
            AssertInItsPlace(1f);
        }

        [Test]
        public void TheGamesSettingsMenu_AndTheGameOverScreen_Float()
        {
            var canvas = AssetDatabase.LoadAssetAtPath<GameObject>(GameCanvasPath);
            var menu = canvas.GetComponentInChildren<BalloonParty.Game.SettingsMenuView>(true);
            AssertFloats(menu);
            AssertLanguageListFloats(menu);
            AssertFloats(AssetDatabase.LoadAssetAtPath<GameObject>(GameOverPath).GetComponent<GameOverScreen>());
        }

        internal static void AssertLanguageListFloats(BalloonParty.Game.SettingsMenuView menu)
        {
            var list = new SerializedObject(menu).FindProperty("_languageList").objectReferenceValue as PopupFloat;
            Assert.That(list, Is.Not.Null);
            Assert.That(list.gameObject.activeSelf, Is.False, "closed until the language is pressed");
            var fields = new SerializedObject(list);
            foreach (var field in new[] { "_group", "_carrier", "_panel", "_tuning" })
            {
                Assert.That(fields.FindProperty(field).objectReferenceValue, Is.Not.Null, field);
            }
        }

        internal static void AssertFloats(Component popup)
        {
            var floats = popup.GetType().GetField("_float", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue(popup) as PopupFloat;
            Assert.That(floats, Is.Not.Null, popup.name);
            var fields = new SerializedObject(floats);
            Assert.That(fields.FindProperty("_group").objectReferenceValue,
                Is.SameAs(popup.GetComponent<CanvasGroup>()));
            var carrier = (RectTransform)fields.FindProperty("_carrier").objectReferenceValue;
            var panel = (RectTransform)fields.FindProperty("_panel").objectReferenceValue;
            Assert.That(carrier.GetComponent<CardFit>(), Is.Not.Null, popup.name);
            Assert.That(panel.parent, Is.SameAs(carrier), popup.name);
            Assert.That(fields.FindProperty("_tuning").objectReferenceValue, Is.Not.Null, popup.name);
        }

        private void AssertInItsPlace(float alpha)
        {
            Assert.That(_group.alpha, Is.EqualTo(alpha));
            Assert.That(_carrier.anchoredPosition, Is.EqualTo(Vector2.zero));
            Assert.That(_panel.localScale, Is.EqualTo(Vector3.one));
        }
    }
}
