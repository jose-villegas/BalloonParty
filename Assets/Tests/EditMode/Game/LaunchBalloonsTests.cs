using System.Collections.Generic;
using BalloonParty.Game;
using BalloonParty.Game.Leaderboard;
using BalloonParty.Localization;
using BalloonParty.Shared.GameState;
using BalloonParty.Shared.Quality;
using BalloonParty.Tests.UI;
using BalloonParty.UI;
using BalloonParty.UI.ClothRibbon;
using BalloonParty.UI.GameOver;
using NUnit.Framework;
using Shared.Leaderboards;
using Shared.Localization;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BalloonParty.Tests.Game
{
    /// <summary>
    ///     The launch screen's balloons, settings menu and scoreboard, as the Launcher scene ships them. With a run
    ///     saved all four balloons show: Scoreboard and Settings side by side at the top, the big one saying
    ///     "continue" and the small one "start over", and no balloon nor its ribbon may ever cover another's ribbon.
    ///     The two at the top each keep to their half of the width. The rows share the screen stacked, so the
    ///     measure is the room between the lowest point of everything of one and the highest of everything of the
    ///     one below, its shadow included where it is drawn over the one above: that shifts with the light. Each
    ///     press, and each banner's tap, must reach what its balloon stands for
    ///     (<see cref="LaunchChoiceControllerTests" /> and <see cref="LaunchSettingsControllerTests" /> have what
    ///     each does).
    ///     <para>
    ///         Kept quick on purpose: the rooms are read as numbers, and the one simulation is a few seconds long.
    ///         The fixtures that run after this one read the Editor's frame time, and a test that holds a frame for
    ///         seconds fails them.
    ///     </para>
    /// </summary>
    [TestFixture]
    public class LaunchBalloonsTests
    {
        private const string ScenePath = "Assets/Scenes/Launcher.unity";
        private const string GameOverPath = "Assets/Prefabs/GameOver/UI/GameOver.prefab";
        private const string GameCanvasPath = "Assets/Prefabs/Game/GameCanvas.prefab";
        private const string LocalizationPath = "Assets/Configuration/LocalizationSettings.asset";
        private const float Frame = 1f / 60f;

        // The room that must be left between two balloons wherever each is in its room, in canvas units. The scene
        // asks for 16; what a swinging ribbon dips below its hang at rest comes out of that.
        private const float LeastRoom = 12f;

        // How far below its hang at rest a swinging ribbon may reach. Measured over ten minutes it is under 1.
        private const float MostDip = 2f;

        private Scene _scene;
        private LaunchLifetimeScope _scope;
        private LaunchChoiceView _choice;
        private CanvasScaler _scaler;
        private CanvasLeastHeight _leastHeight;
        private SettingsMenuView _menu;
        private ScoreboardView _board;
        private LaunchBalloonView _main;
        private LaunchBalloonView _startOver;
        private LaunchBalloonView _settings;
        private LaunchBalloonView _scoreboard;
        private bool _startOverShipsHidden;

        [OneTimeSetUp]
        public void OpenTheLauncher()
        {
            // Loading the scene outside Play mode, the in-game debug console's input field (a package's) throws in
            // its constructor and logs it: nothing of the balloons', and it would fail the fixture.
            LogAssert.ignoreFailingMessages = true;
            try
            {
                _scene = EditorSceneManager.OpenPreviewScene(ScenePath);
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
            }

            foreach (var root in _scene.GetRootGameObjects())
            {
                _scope ??= root.GetComponentInChildren<LaunchLifetimeScope>(true);
                _menu ??= root.GetComponentInChildren<SettingsMenuView>(true);
                _board ??= root.GetComponentInChildren<ScoreboardView>(true);
                _choice ??= root.GetComponentInChildren<LaunchChoiceView>(true);
            }

            Assert.That(_choice, Is.Not.Null, "the Launcher scene has the LaunchChoiceView");
            _scaler = _choice.GetComponentInParent<CanvasScaler>(true);
            _leastHeight = _choice.GetComponentInParent<CanvasLeastHeight>(true);
            Assert.That(_scaler, Is.Not.Null, "it stands on a scaled canvas");
            Assert.That(_leastHeight, Is.Not.Null, "which keeps its height on a squarer screen");
            foreach (var root in _scene.GetRootGameObjects())
            {
                foreach (var view in root.GetComponentsInChildren<LaunchBalloonView>(true))
                {
                    var press = ButtonOf(view).OnScaleComplete;
                    if (Calls(press, _choice, nameof(LaunchChoiceView.Main)))
                    {
                        _main = view;
                    }
                    else if (Calls(press, _choice, nameof(LaunchChoiceView.StartOver)))
                    {
                        _startOver = view;
                    }
                    else if (Calls(press, _choice, nameof(LaunchChoiceView.Settings)))
                    {
                        _settings = view;
                    }
                    else if (Calls(press, _choice, nameof(LaunchChoiceView.Scoreboard)))
                    {
                        _scoreboard = view;
                    }
                }
            }

            Assert.That(_main, Is.Not.Null, "the Launcher scene has a balloon pressing Main");
            Assert.That(_startOver, Is.Not.Null, "the Launcher scene has a balloon pressing Start over");
            Assert.That(_settings, Is.Not.Null, "the Launcher scene has a balloon pressing Settings");
            Assert.That(_scoreboard, Is.Not.Null, "the Launcher scene has a balloon pressing Scoreboard");
            Assert.That(_menu, Is.Not.Null, "the Launcher scene has the settings menu");
            Assert.That(_board, Is.Not.Null, "the Launcher scene has the scoreboard");
            Assert.That(_scope, Is.Not.Null, "the Launcher scene has its LaunchLifetimeScope");

            // Start over ships hidden until a run is saved; the case that matters is all three showing, as a save
            // shows them, with the big ribbon's longer "continue".
            _startOverShipsHidden = !_startOver.gameObject.activeSelf;
            ((ILaunchChoiceView)_choice).Offer(true);
        }

        [OneTimeTearDown]
        public void CloseTheLauncher()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
        }

        [Test]
        public void TheBigBalloonsPress_GoesToTheChoice_AsMainAlone()
        {
            var press = ButtonOf(_main).OnScaleComplete;

            Assert.That(Calls(press, _choice, nameof(LaunchChoiceView.StartOver)), Is.False);
            Assert.That(Calls(press, _choice, nameof(LaunchChoiceView.Settings)), Is.False);
            Assert.That(CallsA<LaunchPlayTrigger>(press), Is.False, "the ascent waits for the choice");
        }

        // The colours go with the roles: with no save the big balloon is Play, in the GameStarter balloon's blue, and
        // with one it is Continue, in the white Continue had; the small Start over, a new run, takes Play's blue.
        [Test]
        public void WithASave_TheBigAndSmallBalloonsTradeColours()
        {
            var choice = (ILaunchChoiceView)_choice;
            try
            {
                choice.Offer(false);
                var play = ColoursOf(_main);
                var white = ColoursOf(_startOver);
                Assert.That(white, Is.Not.EqualTo(play), "Play and Continue are told apart by colour");

                choice.Offer(true);
                Assert.That(ColoursOf(_main), Is.EqualTo(white), "Continue keeps its colour on the big balloon");
                Assert.That(ColoursOf(_startOver), Is.EqualTo(play), "a new run keeps Play's on the small one");
                choice.Offer(true);
                Assert.That(ColoursOf(_main), Is.EqualTo(white), "offered again, the colours stay traded");

                choice.Offer(false);
                Assert.That(ColoursOf(_main), Is.EqualTo(play), "with no save the big balloon is Play's again");
            }
            finally
            {
                choice.Offer(true);
            }
        }

        // The tap goes through the mark to the balloon, and the two balloons still trade colours without it.
        [Test]
        public void TheAdMark_EndsTheBigBalloonsRibbonAlone_OnlyWhileContinueNeedsAnAd()
        {
            var choice = (ILaunchChoiceView)_choice;
            var area = CanvasOn(9f / 16f);
            var mark = _main.Writing.Mark;

            Assert.That(mark, Is.Not.Null);
            Assert.That(mark.raycastTarget, Is.False, "the ribbon takes the tap");
            Assert.That(mark.transform.GetSiblingIndex(), Is.EqualTo(0), "under the line, whose last word is on it");
            Assert.That(mark.gameObject.activeSelf, Is.False, "ships hidden");
            foreach (var other in new[] { _startOver, _settings, _scoreboard })
            {
                Assert.That(other.Writing.Mark, Is.Null, other.name);
            }

            try
            {
                choice.Write("continue", null, "start over", "settings", "scores");
                var plain = _main.NewDrift(area, 1).Cloth.Length;
                choice.Write("continue", "AD", "start over", "settings", "scores");

                Assert.That(mark.gameObject.activeSelf, Is.True);
                Assert.That(_main.NewDrift(area, 1).Cloth.Length, Is.GreaterThan(plain + mark.Lead + mark.Trail),
                    "the ribbon grows by the mark and its word");
            }
            finally
            {
                choice.Write("continue", null, "start over", "settings", "scores");
            }

            Assert.That(mark.gameObject.activeSelf, Is.False, "gone with the ad");
        }

        // The longest "continue" of any language, with its ad mark, drifting on the narrowest phone.
        [Test]
        public void OnATallPhone_TheMarkedRibbon_StaysOnTheScreen_InEveryLanguage()
        {
            var area = CanvasOn(9f / 21f);
            var languages = LanguageSet.Load(AssetDatabase.LoadAssetAtPath<LocalizationSettings>(LocalizationPath));
            using var localizer = new Localizer(languages);
            var longest = 0f;
            BalloonDrift drift = null;
            var line = string.Empty;
            try
            {
                foreach (var language in languages.All)
                {
                    localizer.Use(language);
                    var text = localizer.Get(LocalizationKeys.Launch.Continue);
                    _main.Write(text, localizer.Get(LocalizationKeys.GameOver.Ad));
                    var candidate = _main.NewDrift(area, 11);
                    if (candidate.Cloth.Length > longest)
                    {
                        (longest, drift, line) = (candidate.Cloth.Length, candidate, text);
                    }
                }

                for (var f = 0; f < 60 * 4; f++)
                {
                    drift.Step(Frame, _main.KnotFromCentre);
                    Across(drift.Cloth, out var left, out var right);
                    if (left < area.xMin || right > area.xMax)
                    {
                        Assert.Fail($"{f * Frame:0.0} s: \"{line}\" ({longest:0} long) spans {left:0.0} to " +
                            $"{right:0.0} on a screen {area.xMin:0.0} to {area.xMax:0.0}");
                    }
                }
            }
            finally
            {
                _main.Write("continue");
            }
        }

        [Test]
        public void AnAdTurnedDown_LeavesTheBigBalloonWhereItWas_AndItCanBePressedAgain()
        {
            var button = ButtonOf(_main);
            var scale = _main.Balloon.localScale;
            var asked = 0;
            button.AskFirst = () =>
            {
                asked++;
                return Cysharp.Threading.Tasks.UniTask.FromResult(false);
            };
            try
            {
                button.Play();
                button.Play();
            }
            finally
            {
                button.AskFirst = null;
            }

            Assert.That(asked, Is.EqualTo(2));
            Assert.That(_main.Balloon.localScale, Is.EqualTo(scale));
        }

        // Settings has a colour of its own, the UI theme's: that of the menu it opens, on the menu's title plaque.
        [Test]
        public void Settings_IsInTheUiThemesColour()
        {
            var plaque = _menu.transform.Find("Fit/Panel/Plaque/Face").GetComponent<Image>().color;
            var body = IconOf(_settings);
            var ribbon = Reference<Graphic>(_settings, "_ribbon").color;

            Assert.That(body, Is.EqualTo(plaque), "the balloon is the menu's plaque colour");
            Assert.That(ribbon, Is.EqualTo(plaque), "and so is its ribbon");
            Assert.That(body, Is.Not.EqualTo(IconOf(_main)), "not Continue's");
            Assert.That(body, Is.Not.EqualTo(IconOf(_startOver)), "not Play's");
        }

        [Test]
        public void StartOversPress_GoesToTheChoice_AsStartOverAlone()
        {
            var press = ButtonOf(_startOver).OnScaleComplete;

            Assert.That(Calls(press, _choice, nameof(LaunchChoiceView.Main)), Is.False, "never Continue");
            Assert.That(Calls(press, _choice, nameof(LaunchChoiceView.Settings)), Is.False);
            Assert.That(CallsA<LaunchPlayTrigger>(press), Is.False, "the ascent waits for the choice");
        }

        [Test]
        public void TheSettingsBalloonsPress_OpensTheMenuAlone_AndTheBalloonStays()
        {
            var button = ButtonOf(_settings);
            var press = button.OnScaleComplete;

            Assert.That(press.GetPersistentEventCount(), Is.EqualTo(1), "Settings and nothing else");
            Assert.That(new SerializedObject(button).FindProperty("_springBack").boolValue, Is.True,
                "it springs back after the press, as it stays on the screen");
            Assert.That(button.GetComponent<SceneTransition>(), Is.Null, "it loads no scene");
            Assert.That(_settings.gameObject.activeSelf, Is.True, "it shows with or without a save");
        }

        [Test]
        public void TheScoreboardBalloonsPress_OpensTheScoreboardAlone_AndTheBalloonStays()
        {
            var button = ButtonOf(_scoreboard);
            var press = button.OnScaleComplete;

            Assert.That(press.GetPersistentEventCount(), Is.EqualTo(1), "Scoreboard and nothing else");
            Assert.That(new SerializedObject(button).FindProperty("_springBack").boolValue, Is.True,
                "it springs back after the press, as it stays on the screen");
            Assert.That(button.GetComponent<SceneTransition>(), Is.Null, "it loads no scene");
            Assert.That(_scoreboard.gameObject.activeSelf, Is.True, "it shows with or without a save");
        }

        // Its own colour, so the two small balloons at the top are told apart at a glance.
        [Test]
        public void Scoreboard_IsInAColourOfItsOwn()
        {
            var body = IconOf(_scoreboard);

            Assert.That(Reference<Graphic>(_scoreboard, "_ribbon").color, Is.EqualTo(body), "its ribbon is its colour");
            Assert.That(body, Is.Not.EqualTo(IconOf(_settings)), "not Settings'");
            Assert.That(body, Is.Not.EqualTo(IconOf(_main)), "not Continue's");
            Assert.That(body, Is.Not.EqualTo(IconOf(_startOver)), "not Play's");
        }

        [Test]
        public void EachBanner_IsItsBalloonsRibbon_AndPressesItsOwnBalloon()
        {
            foreach (var view in new[] { _main, _startOver, _settings, _scoreboard })
            {
                var banner = Reference<ClothRibbonGraphic>(view, "_ribbon");
                var relay = banner.GetComponent<TapRelay>();

                Assert.That(banner.raycastTarget, Is.True, $"{view.name}'s ribbon takes a tap");
                Assert.That(relay, Is.Not.Null, $"{view.name}'s ribbon passes a tap on");
                Assert.That(relay.Button, Is.SameAs(ButtonOf(view)), $"to {view.name}'s own balloon");
            }
        }

        [Test]
        public void TheBanner_TakesATapOnTheRibbon_AndNotBesideIt()
        {
            var drift = _main.NewDrift(CanvasOn(9f / 16f), 3);
            for (var f = 0; f < 60; f++)
            {
                drift.Step(Frame, _main.KnotFromCentre);
            }

            var middle = (Vector2)drift.Cloth.Surface(0.5f, 0f);
            Assert.That(ClothRibbonGraphic.Covers(drift.Cloth, middle, 4f), Is.True, "the middle of the ribbon");
            Assert.That(ClothRibbonGraphic.Covers(drift.Cloth, middle + new Vector2(0f, 40f), 4f), Is.False,
                "well above it");
            Assert.That(ClothRibbonGraphic.Covers(drift.Cloth, drift.Centre, 4f), Is.False, "on the balloon");
        }

        [Test]
        public void TheChoice_HasItsBalloons_AndTheScopeHandsItAndTheMenuToTheControllers()
        {
            Assert.That(Reference<LaunchBalloonView>(_choice, "_main"), Is.SameAs(_main));
            Assert.That(Reference<LaunchBalloonView>(_choice, "_startOver"), Is.SameAs(_startOver));
            Assert.That(Reference<LaunchChoiceView>(_scope, "_choiceView"), Is.SameAs(_choice));
            Assert.That(Reference<LaunchBalloonView>(_choice, "_scoreboard"), Is.SameAs(_scoreboard));
            Assert.That(Reference<SettingsMenuView>(_scope, "_settingsView"), Is.SameAs(_menu));
            Assert.That(Reference<ScoreboardView>(_scope, "_scoreboardView"), Is.SameAs(_board));
            Assert.That(_startOverShipsHidden, Is.True, "Start over shows only once a save is found");
        }

        [Test]
        public void TheMenu_ShipsHidden_OverEverything_WithItsSlidersAndWaysOutWired()
        {
            Assert.That(_menu.gameObject.activeSelf, Is.False, "closed until Settings is pressed");
            Assert.That(_menu.transform.GetSiblingIndex(), Is.EqualTo(_menu.transform.parent.childCount - 1),
                "the launch canvas's last child, drawn over the balloons");
            PopupFloatTests.AssertFloats(_menu);
            PopupFloatTests.AssertLanguageListFloats(_menu);

            var effects = Reference<Slider>(_menu, "_effects");
            var music = Reference<Slider>(_menu, "_music");
            Assert.That(effects, Is.Not.Null);
            Assert.That(music, Is.Not.Null);
            Assert.That(Calls(effects.onValueChanged, _menu, nameof(SettingsMenuView.EffectsChanged)), Is.True);
            Assert.That(Calls(music.onValueChanged, _menu, nameof(SettingsMenuView.MusicChanged)), Is.True);
            Assert.That((effects.minValue, effects.maxValue), Is.EqualTo((0f, 1f)), "a volume runs from 0 to 1");
            Assert.That((music.minValue, music.maxValue), Is.EqualTo((0f, 1f)), "a volume runs from 0 to 1");

            var closes = 0;
            foreach (var button in _menu.GetComponentsInChildren<Button>(true))
            {
                if (Calls(button.onClick, _menu, nameof(SettingsMenuView.Close)))
                {
                    closes++;
                }
            }

            Assert.That(closes, Is.EqualTo(2), "Done and a tap beside the panel close it");
        }

        [Test]
        public void TheScoreboard_ShipsHidden_UnderTheMenu_WithItsTabsAndWaysOutWired()
        {
            Assert.That(_board.gameObject.activeSelf, Is.False, "closed until Scoreboard is pressed");
            PopupFloatTests.AssertFloats(_board);
            Assert.That(_board.transform.parent, Is.SameAs(_menu.transform.parent), "on the launch canvas");
            Assert.That(_board.transform.GetSiblingIndex(), Is.LessThan(_menu.transform.GetSiblingIndex()),
                "drawn over the balloons, under the menu");

            var spans = (LeaderboardSpan[])System.Enum.GetValues(typeof(LeaderboardSpan));
            var chosen = new SerializedObject(_board).FindProperty("_tabChosen");
            Assert.That(chosen.arraySize, Is.EqualTo(spans.Length), "a chosen look for each tab");
            foreach (var span in spans)
            {
                var button = FindButton(_board.transform, span.ToString());
                Assert.That(button, Is.Not.Null, $"a tab for {span}");
                var calls = new SerializedObject(button).FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
                Assert.That(calls.arraySize, Is.EqualTo(1), $"{span} presses one thing");
                var call = calls.GetArrayElementAtIndex(0);
                Assert.That(call.FindPropertyRelative("m_Target").objectReferenceValue, Is.SameAs(_board));
                Assert.That(call.FindPropertyRelative("m_MethodName").stringValue,
                    Is.EqualTo(nameof(ScoreboardView.ChooseTab)));
                Assert.That(call.FindPropertyRelative("m_Arguments.m_IntArgument").intValue, Is.EqualTo((int)span),
                    $"{span}'s number");

                var look = chosen.GetArrayElementAtIndex((int)span).objectReferenceValue as GameObject;
                Assert.That(look, Is.Not.Null, $"{span}'s chosen look");
                Assert.That(look.transform.parent, Is.SameAs(button.transform), $"{span}'s look is on its own tab");
            }

            Assert.That(new SerializedObject(_board).FindProperty("_rows").arraySize, Is.EqualTo(Scoreboard.RowCount),
                "a row for each the page shows");
            Assert.That(Reference<Object>(_board, "_pinnedRow"), Is.Not.Null, "the player's own row under the list");

            var closes = 0;
            var signIns = 0;
            foreach (var button in _board.GetComponentsInChildren<Button>(true))
            {
                closes += Calls(button.onClick, _board, nameof(ScoreboardView.Close)) ? 1 : 0;
                signIns += Calls(button.onClick, _board, nameof(ScoreboardView.SignIn)) ? 1 : 0;
            }

            Assert.That(closes, Is.EqualTo(2), "Done and a tap beside the card close it");
            Assert.That(signIns, Is.EqualTo(1), "and the one sign-in button signs in");
        }

        // Each graphics button presses ChooseQuality with its own choice as the number the view casts back, and the
        // view's list of chosen looks runs in the choices' order: a reordered enum would otherwise light the wrong one.
        [Test]
        public void TheGraphicsButtons_EachPressTheirOwnChoice_AndTheirChosenLooksRunInTheChoicesOrder()
        {
            var choices = (GraphicsQualityChoice[])System.Enum.GetValues(typeof(GraphicsQualityChoice));
            var chosen = new SerializedObject(_menu).FindProperty("_qualityChosen");
            Assert.That(chosen.arraySize, Is.EqualTo(choices.Length), "a chosen look for each choice");
            Assert.That(Reference<Object>(_menu, "_qualityCaption"), Is.Not.Null, "the caption");

            foreach (var choice in choices)
            {
                var button = FindButton(_menu.transform, choice.ToString());
                Assert.That(button, Is.Not.Null, $"a button for {choice}");
                var calls = new SerializedObject(button).FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
                Assert.That(calls.arraySize, Is.EqualTo(1), $"{choice} presses one thing");
                var call = calls.GetArrayElementAtIndex(0);
                Assert.That(call.FindPropertyRelative("m_Target").objectReferenceValue, Is.SameAs(_menu));
                Assert.That(call.FindPropertyRelative("m_MethodName").stringValue,
                    Is.EqualTo(nameof(SettingsMenuView.ChooseQuality)));
                Assert.That(call.FindPropertyRelative("m_Arguments.m_IntArgument").intValue, Is.EqualTo((int)choice),
                    $"{choice}'s number");

                var look = chosen.GetArrayElementAtIndex((int)choice).objectReferenceValue as GameObject;
                Assert.That(look, Is.Not.Null, $"{choice}'s chosen look");
                Assert.That(look.transform.parent, Is.SameAs(button.transform), $"{choice}'s look is on its own button");
            }
        }

        private static Button FindButton(Transform root, string name)
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.name == name)
                {
                    return button;
                }
            }

            return null;
        }

        // The menu is made of the game-over screen's pieces: the same card, its title on the same plaque in the same
        // type, the same green for the one button, and the time-of-day light on its faces.
        [Test]
        public void TheMenu_IsInTheGameOverScreensTheme()
        {
            var gameOver = AssetDatabase.LoadAssetAtPath<GameObject>(GameOverPath);
            Assert.That(gameOver, Is.Not.Null, GameOverPath);
            var gameOverCard = gameOver.transform.Find("Fit/Panel");
            var card = _menu.transform.Find("Fit/Panel");
            Assert.That(card, Is.Not.Null, "the menu has a card");

            foreach (var layer in new[] { "Body", "Smear", "Shadow" })
            {
                var image = card.Find(layer).GetComponent<Image>();
                var theirs = gameOverCard.Find(layer).GetComponent<Image>();
                Assert.That(image.sprite, Is.SameAs(theirs.sprite), $"the card's {layer}");
                Assert.That(image.color, Is.EqualTo(theirs.color), $"the card's {layer}");
            }

            // The test assembly has no TextMesh Pro reference, so the titles are read through their serialized fields.
            var title = new SerializedObject(card.Find("Plaque/Title").GetComponent<Graphic>());
            var theirTitle = new SerializedObject(gameOverCard.Find("Plaque/Title").GetComponent<Graphic>());
            Assert.That(title.FindProperty("m_text").stringValue, Is.EqualTo("Settings"));
            Assert.That(title.FindProperty("m_sharedMaterial").objectReferenceValue,
                Is.SameAs(theirTitle.FindProperty("m_sharedMaterial").objectReferenceValue), "the title's type");
            Assert.That(card.Find("Plaque/Face").GetComponent<Image>().color,
                Is.EqualTo(gameOverCard.Find("Plaque/Face").GetComponent<Image>().color), "the plaque's colour");

            var done = card.Find("Done");
            var retry = Reference<Button>(gameOver.GetComponent<GameOverScreen>(), "_retryButton").transform;
            Assert.That(done.Find("Face").GetComponent<Image>().color,
                Is.EqualTo(retry.Find("Face").GetComponent<Image>().color), "Done is green as Retry is");
            Assert.That(card.GetComponent<TimeOfDayTint>(), Is.Not.Null, "the faces take the time-of-day light");
        }

        // The well's column doesn't stretch its children, so a slider that asks for no width is laid out zero wide:
        // no groove, its knob alone in the middle. A copy of the card is laid out, as the hidden menu can't be.
        [Test]
        public void TheMenusSliders_SpanTheWell()
        {
            var card = Object.Instantiate(_menu.transform.Find("Fit/Panel").gameObject);
            try
            {
                var rect = (RectTransform)card.transform;
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
                var well = (RectTransform)card.transform.Find("Volumes");
                var inside = well.rect.width - well.GetComponent<VerticalLayoutGroup>().padding.horizontal;
                Assert.That(inside, Is.GreaterThan(rect.rect.width * 0.5f), "the well spans the card");
                foreach (var slider in card.GetComponentsInChildren<Slider>())
                {
                    Assert.That(((RectTransform)slider.transform).rect.width, Is.EqualTo(inside).Within(0.5f),
                        $"{slider.name} spans the well");
                }
            }
            finally
            {
                Object.DestroyImmediate(card);
            }
        }

        // A card taller than a short screen is shrunk to fit it, its title plaque and shadow included: on a 16:9
        // phone (the shortest canvas, 225 by 400) and on the 9:20 one's area below its camera cutout.
        [TestCase(225f, 400f)]
        [TestCase(208f, 432f)]
        public void OnAShortScreen_EachCard_FitsOnIt(float width, float height)
        {
            var gameCanvas = AssetDatabase.LoadAssetAtPath<GameObject>(GameCanvasPath);
            var gameOver = AssetDatabase.LoadAssetAtPath<GameObject>(GameOverPath);
            AssertFits(_menu.transform.Find("Fit"), "the launch screen's settings", width, height);
            AssertFits(_board.transform.Find("Fit"), "the scoreboard", width, height);
            AssertFits(gameCanvas.transform.Find("SettingsMenu/Fit"), "the game's settings", width, height);
            AssertFits(gameOver.transform.Find("Fit"), "the game-over screen", width, height);
        }

        // Width over height, portrait: tall phones, a 9:16 phone, a 10:16 tablet and a 3:4 tablet.
        [TestCase(9f / 21f)]
        [TestCase(9f / 20f)]
        [TestCase(9f / 16f)]
        [TestCase(10f / 16f)]
        [TestCase(3f / 4f)]
        [TestCase(1f)]
        [TestCase(16f / 10f)]
        public void OnEveryScreen_EachBalloonsRoomKeepsAllOfItAboveAllOfTheOneBelow(float aspect)
        {
            var area = CanvasOn(aspect);
            var settings = _settings.Reach;
            var play = _main.Reach;
            var other = _startOver.Reach;
            var settingsRoom = _settings.RoomOn(area);
            var playRoom = _main.RoomOn(area);
            var otherRoom = _startOver.RoomOn(area);

            // Each upper balloon at the bottom of its room, the one below at the top of its own: as near as two come.
            Assert.That(settingsRoom.yMin - settings.Down - (playRoom.yMax + play.Up),
                Is.GreaterThanOrEqualTo(LeastRoom + MostDip),
                "between the bottom of Settings' ribbon and the top of the big balloon");

            // Settings is drawn over the big balloon, so its shadow is what could reach down onto it.
            Assert.That(settingsRoom.yMin - settings.Shadow - (playRoom.yMax + play.Up),
                Is.GreaterThanOrEqualTo(LeastRoom), "between Settings' shadow and the top of the big balloon");

            Assert.That(playRoom.yMin - play.Down - (otherRoom.yMax + Mathf.Max(other.Up, other.Shadow)),
                Is.GreaterThanOrEqualTo(LeastRoom + MostDip),
                "between the bottom of the big ribbon and the top of Start over's balloon and shadow");

            // The big balloon's shadow is drawn under all of Start over's, but must miss its line and ribbon all
            // the same: the draw order is the scene's to change.
            var otherLineTop = otherRoom.yMax + _startOver.KnotFromCentre.y;
            Assert.That(playRoom.yMin - play.Shadow - otherLineTop, Is.GreaterThanOrEqualTo(LeastRoom),
                "between the big balloon's shadow and where Start over's line is tied on");

            Assert.That(settingsRoom.height, Is.GreaterThan(0f), "Settings has travel up and down");
            Assert.That(playRoom.height, Is.GreaterThan(0f), "the big balloon has travel up and down");
            Assert.That(otherRoom.height, Is.GreaterThan(0f), "Start over has travel up and down");
            Assert.That(settingsRoom.yMax + settings.Up, Is.LessThanOrEqualTo(area.yMax), "Settings stays on the screen");
            Assert.That(otherRoom.yMin - other.Down, Is.GreaterThanOrEqualTo(area.yMin), "Start over's ribbon stays on it");

            // Scoreboard shares Settings' row, so it is as far above the big balloon.
            var scoreboardRoom = _scoreboard.RoomOn(area);
            Assert.That(scoreboardRoom.yMin, Is.EqualTo(settingsRoom.yMin).Within(0.01f), "the top row's floor");
            Assert.That(scoreboardRoom.yMax, Is.EqualTo(settingsRoom.yMax).Within(0.01f), "and its ceiling");

            // On a tablet the top scores hang beside the big balloon, not over it: the ribbon saying "scores" does.
            var lowest = aspect < 0.6f ? _scoreboard.ReachOn(area) : _scoreboard.Reach;
            Assert.That(scoreboardRoom.yMin - lowest.Down - (playRoom.yMax + play.Up),
                Is.GreaterThanOrEqualTo(LeastRoom + MostDip), "between Scoreboard's lowest ribbon and the big balloon");
        }

        // Under "scores", first place at the top, each in its own cup's metal and part of the Scoreboard balloon.
        [Test]
        public void TheTopScores_HangInOrder_EachWithItsCup_AndPressTheScoreboardsBalloon()
        {
            Assert.That(_scoreboard.Lower.Count, Is.EqualTo(LaunchTopScoresController.Places));
            var cups = new[] { "Gold", "Silver", "Bronze" };
            var above = 0f;
            for (var i = 0; i < cups.Length; i++)
            {
                var ribbon = _scoreboard.Lower[i];
                var icon = new SerializedObject(ribbon).FindProperty("_icon").stringValue;
                Assert.That(icon, Does.Contain($"\"{cups[i]}\""), $"place {i + 1}");
                Assert.That(ribbon.gameObject.activeSelf, Is.False, "ships hidden: it has nobody's name yet");
                var banner = Reference<ClothRibbonGraphic>(ribbon, "_ribbon");
                Assert.That(banner.raycastTarget, Is.True, "it takes a tap");
                Assert.That(banner.GetComponent<TapRelay>().Button, Is.SameAs(ButtonOf(_scoreboard)), "for the balloon");
                Assert.That(banner.material.IsKeywordEnabled("_COATED_ON"), Is.True, "on glossy paper");
                Assert.That(ribbon.Hang, Is.GreaterThan(above), "below the one above");
                above = ribbon.Hang;
            }
        }

        // Names as long as a service allows, on every shape of phone: each ribbon still fits beside its balloon, off
        // the screen's edge and out of Settings' half, and no lower than the room kept for it.
        [TestCase(9f / 21f)]
        [TestCase(9f / 20f)]
        [TestCase(9f / 16f)]
        public void OnAPhone_TheTopScores_StayInTheirHalf_AndInTheRoomKeptForThem(float aspect)
        {
            var area = CanvasOn(aspect);
            var column = _scoreboard.ColumnOn(area);
            var reach = _scoreboard.ReachOn(area);
            try
            {
                _scoreboard.WriteLower(new[] { "WWWWWWWWWWWWWWWWWWWWWWWWWWWWWW", "VelvetBadger4217", "Al" });
                var drift = _scoreboard.NewDrift(area, 11);
                var cloths = _scoreboard.HangLower(drift, area, false);
                Assert.That(cloths, Has.Count.EqualTo(3));
                Assert.That(cloths[2].Length, Is.LessThan(cloths[1].Length), "a short name has a short ribbon");
                for (var f = 0; f < 60 * 4; f++)
                {
                    drift.Step(Frame, _scoreboard.KnotFromCentre);
                    for (var i = 0; i < cloths.Count; i++)
                    {
                        Across(cloths[i], out var left, out var right);
                        Extent(cloths[i], out var bottom, out _);
                        if (left < column.xMin || right > column.xMax)
                        {
                            Assert.Fail($"{f * Frame:0.0} s: place {i + 1} spans {left:0.0} to {right:0.0}, out of " +
                                $"{column.xMin:0.0} to {column.xMax:0.0}");
                        }

                        if (drift.Centre.y - bottom > reach.Down + MostDip)
                        {
                            Assert.Fail($"{f * Frame:0.0} s: place {i + 1} hangs {drift.Centre.y - bottom:0.0} down, " +
                                $"past the {reach.Down:0.0} kept");
                        }
                    }
                }
            }
            finally
            {
                HideTopScores();
            }
        }

        // The lines lean as the ribbons stream, which brings them closer than they hang at rest: still apart.
        [Test]
        public void Drifting_TheTopScores_KeepAGapBetweenTheirRibbons()
        {
            var area = CanvasOn(9f / 20f);
            try
            {
                _scoreboard.WriteLower(new[] { "VelvetBadger4217", "NoorPlays", "Al" });
                var drift = _scoreboard.NewDrift(area, 11);
                var cloths = _scoreboard.HangLower(drift, area, false);
                var gaps = new float[cloths.Count];
                const int frames = 60 * 6;
                for (var f = 0; f < frames; f++)
                {
                    drift.Step(Frame, _scoreboard.KnotFromCentre);
                    Extent(drift.Cloth, out var above, out _);
                    for (var i = 0; i < cloths.Count; i++)
                    {
                        Extent(cloths[i], out var bottom, out _);
                        var height = new SerializedObject(_scoreboard.Lower[i]).FindProperty("_cloth._height");
                        gaps[i] += (above - bottom - height.floatValue) / frames;
                        above = bottom;
                    }
                }

                for (var i = 0; i < gaps.Length; i++)
                {
                    Assert.That(gaps[i], Is.GreaterThan(1.5f), $"over place {i + 1}, on average");
                }
            }
            finally
            {
                HideTopScores();
            }
        }

        // A name is written as it is, whatever is in it, and one too long for its ribbon ends in dots.
        [Test]
        public void AName_IsNeverReadAsATag_AndALongOneIsCutShort()
        {
            var area = CanvasOn(9f / 20f);
            try
            {
                _scoreboard.WriteLower(new[] { "<b>X", "WWWWWWWWWWWWWWWWWWWWWWWWWWWWWW" });
                _scoreboard.HangLower(_scoreboard.NewDrift(area, 5), area, false);

                Assert.That(WrittenOn(_scoreboard.Lower[0]), Does.EndWith("<b>X"));
                Assert.That(WrittenOn(_scoreboard.Lower[1]), Does.EndWith("W..."));
                Assert.That(_scoreboard.Lower[2].gameObject.activeSelf, Is.False, "no third place, no ribbon");
            }
            finally
            {
                HideTopScores();
            }
        }

        // With a run saved a tablet is too short to stack the big balloon under them: they show all the same, and it
        // drifts beside them, wherever each has gone.
        [TestCase(10f / 16f)]
        [TestCase(2f / 3f)]
        [TestCase(3f / 4f)]
        [TestCase(1f)]
        [TestCase(16f / 10f)]
        public void OnATablet_WithARunSaved_TheTopScoresHangBesideTheBigBalloon(float aspect)
        {
            var area = CanvasOn(aspect);
            Assert.That(_main.RoomOn(area).width, Is.GreaterThan(20f), "the big balloon still drifts sideways");
            try
            {
                var longest = new string('W', 30);
                _scoreboard.WriteLower(new[] { longest, longest, longest });
                for (var seed = 1; seed <= 4; seed++)
                {
                    var drift = _scoreboard.NewDrift(area, seed);
                    var big = _main.NewDrift(area, seed + 50);
                    var cloths = _scoreboard.HangLower(drift, area, false);
                    Assert.That(cloths, Has.Count.EqualTo(LaunchTopScoresController.Places));
                    for (var f = 0; f < 60 * 8; f++)
                    {
                        drift.Step(Frame, _scoreboard.KnotFromCentre);
                        big.Step(Frame, _main.KnotFromCentre);
                        Extent(big.Cloth, out _, out var bigRibbonTop);
                        for (var i = 0; i < cloths.Count; i++)
                        {
                            var apart = Nearest(cloths[i], big.Centre) - _main.Reach.Radius;
                            Extent(cloths[i], out var bottom, out _);
                            if (apart < 2f || bottom < bigRibbonTop)
                            {
                                Assert.Fail($"seed {seed}, {f * Frame:0.0} s: place {i + 1} is {apart:0.0} from the big " +
                                    $"balloon, {bottom - bigRibbonTop:0.0} over its line");
                            }
                        }
                    }
                }
            }
            finally
            {
                HideTopScores();
            }
        }

        // Side by side, each top balloon keeps its body and shadow to its half: neither can darken the other's ribbon.
        [TestCase(9f / 21f)]
        [TestCase(9f / 16f)]
        [TestCase(3f / 4f)]
        [TestCase(1f)]
        [TestCase(16f / 10f)]
        public void OnEveryScreen_TheTopBalloonsEachKeepToTheirHalf(float aspect)
        {
            var area = CanvasOn(aspect);
            var left = _scoreboard.ColumnOn(area);
            var right = _settings.ColumnOn(area);

            Assert.That(left.xMax, Is.LessThanOrEqualTo(right.xMin + 0.01f), "Scoreboard on the left, Settings right");
            Assert.That(left.width, Is.EqualTo(area.width / 2f).Within(0.01f), "each has half the width");
            foreach (var (view, column) in new[] { (_scoreboard, left), (_settings, right) })
            {
                var room = view.RoomOn(area);
                var reach = Mathf.Max(view.Reach.Radius, view.Reach.Shadow);
                Assert.That(room.width, Is.GreaterThan(0f), $"{view.name} has travel sideways");
                Assert.That(room.xMin - view.Reach.Radius, Is.GreaterThanOrEqualTo(column.xMin), $"{view.name}'s body");
                Assert.That(room.xMax + view.Reach.Radius, Is.LessThanOrEqualTo(column.xMax), $"{view.name}'s body");
                var spare = left == column ? column.xMax - (room.xMax + reach) : room.xMin - reach - column.xMin;
                Assert.That(spare, Is.GreaterThanOrEqualTo(0f), $"{view.name}'s shadow stays off its neighbour's half");
            }
        }

        // Each top ribbon streams within its own half, on the narrowest phone, wherever its balloon drifts.
        [Test]
        public void OnATallPhone_TheTopRibbonsStayInTheirHalves()
        {
            var area = CanvasOn(9f / 21f);
            foreach (var view in new[] { _scoreboard, _settings })
            {
                var column = view.ColumnOn(area);
                var drift = view.NewDrift(area, 11);
                for (var f = 0; f < 60 * 4; f++)
                {
                    drift.Step(Frame, view.KnotFromCentre);
                    Across(drift.Cloth, out var leftmost, out var rightmost);
                    if (leftmost < column.xMin || rightmost > column.xMax)
                    {
                        Assert.Fail($"{f * Frame:0.0} s: {view.name}'s ribbon spans {leftmost:0.0} to " +
                            $"{rightmost:0.0}, out of its half {column.xMin:0.0} to {column.xMax:0.0}");
                    }
                }
            }
        }

        // On a phone each balloon has height to drift in with all three rows up and the top scores hanging: most on
        // the tallest phones, a little on 9:16. Tablets have next to none, where they drift sideways.
        [TestCase(9f / 21f, 15f)]
        [TestCase(9f / 20f, 15f)]
        [TestCase(9f / 16f, 5f)]
        public void OnAPhone_EveryBalloonDriftsUpAndDown(float aspect, float least)
        {
            var area = CanvasOn(aspect);

            foreach (var view in new[] { _scoreboard, _settings, _main, _startOver })
            {
                Assert.That(view.RoomOn(area).height, Is.GreaterThan(least), view.name);
            }
        }

        // With no run saved Start over hides, and the two left share the screen between them.
        [Test]
        public void WithNoSave_SettingsAndTheBigBalloonShareTheScreen()
        {
            var area = CanvasOn(3f / 4f);
            try
            {
                ((ILaunchChoiceView)_choice).Offer(false);
                var settingsRoom = _settings.RoomOn(area);
                var playRoom = _main.RoomOn(area);

                Assert.That(settingsRoom.yMin - _settings.Reach.Down - (playRoom.yMax + _main.Reach.Up),
                    Is.GreaterThanOrEqualTo(LeastRoom + MostDip));
                Assert.That(playRoom.height, Is.GreaterThan(20f), "the big balloon has more room than with three");
            }
            finally
            {
                ((ILaunchChoiceView)_choice).Offer(true);
            }
        }

        // The rooms count on a ribbon hanging no lower as it swings than at rest, and on nothing of a balloon's
        // rising over its body. A few seconds of the three drifting shows a change to the cloth that breaks either.
        [Test]
        public void Drifting_ARibbonHangsNoLowerThanItsRoomAllowsFor_AndTheBalloonsStayApart()
        {
            var area = CanvasOn(9f / 16f);
            var views = new[] { _settings, _main, _startOver };
            var drifts = new BalloonDrift[views.Length];
            for (var i = 0; i < views.Length; i++)
            {
                drifts[i] = views[i].NewDrift(area, 3 + 50 * i);
                Assert.That(drifts[i].Cloth.Length, Is.GreaterThan(20f), $"{views[i].name}'s writing was laid out");
            }

            var playStart = drifts[1].Centre;
            var playFurthest = 0f;
            for (var f = 0; f < 60 * 6; f++)
            {
                var bottoms = new float[views.Length];
                for (var i = 0; i < views.Length; i++)
                {
                    drifts[i].Step(Frame, views[i].KnotFromCentre);
                    Extent(drifts[i].Cloth, out bottoms[i], out var top);
                    var reach = views[i].Reach;
                    var dip = drifts[i].Centre.y - bottoms[i] - reach.Down;
                    if (dip > MostDip)
                    {
                        Assert.Fail($"{f * Frame:0.0} s: {views[i].name}'s ribbon hangs {dip:0.0} lower than allowed for");
                    }

                    if (top > drifts[i].Centre.y + reach.Radius)
                    {
                        Assert.Fail($"{f * Frame:0.0} s: {views[i].name}'s line or ribbon is over its balloon's top");
                    }
                }

                for (var i = 1; i < views.Length; i++)
                {
                    var room = bottoms[i - 1] - (drifts[i].Centre.y + views[i].Reach.Radius);
                    if (room < LeastRoom)
                    {
                        Assert.Fail($"{f * Frame:0.0} s: {room:0.0} between {views[i - 1].name}'s ribbon and " +
                            $"{views[i].name}'s balloon");
                    }
                }

                playFurthest = Mathf.Max(playFurthest, Vector2.Distance(drifts[1].Centre, playStart));
            }

            Assert.That(playFurthest, Is.GreaterThan(10f), "the big balloon drifted");
        }

        [Test]
        public void SharingAScreen_EachRoom_LeavesTheGapToTheNextBalloon_AndTheTravelIsSplitEvenly()
        {
            var top = new BalloonReach(18f, 19.5f, 40f, 40f);
            var middle = new BalloonReach(53f, 54.5f, 91.5f, 110f);
            var bottom = new BalloonReach(19f, 20.5f, 60f, 20f);
            var stack = new[] { top, middle, bottom };
            var drawnOverAbove = new[] { false, false, false };

            foreach (var height in new[] { 380f, 400f, 447f, 458f })
            {
                var area = new Rect(-110f, -height / 2f, 220f, height);
                var rooms = new Rect[3];
                for (var i = 0; i < 3; i++)
                {
                    rooms[i] = BalloonReach.RoomInStack(stack, drawnOverAbove, i, area, 4f, 16f);
                }

                for (var i = 1; i < 3; i++)
                {
                    Assert.That(rooms[i - 1].yMin - stack[i - 1].Down - (rooms[i].yMax + stack[i].Up),
                        Is.EqualTo(16f).Within(0.01f), $"height {height}: balloon {i - 1} at its lowest over {i}");
                    Assert.That(rooms[i].height, Is.EqualTo(rooms[0].height).Within(0.01f), "the travel is even");
                }

                Assert.That(rooms[0].yMax + top.Up, Is.EqualTo(area.yMax - 4f).Within(0.01f), "the top edge's room");
                Assert.That(rooms[2].yMin - bottom.Down, Is.EqualTo(area.yMin + 4f).Within(0.01f), "the bottom's");
                Assert.That(rooms[0].height, Is.GreaterThan(0f), $"height {height}: there is travel");
                Assert.That(rooms[1].xMin, Is.EqualTo(area.xMin + 57f).Within(0.01f), "the whole width, less the body");
            }
        }

        [Test]
        public void SharingAScreen_ABalloonDrawnOverTheOneAbove_KeepsItsShadowTheGapUnderIt()
        {
            var upper = new BalloonReach(53f, 54.5f, 91.5f, 110f);
            var lower = new BalloonReach(19f, 20.5f, 60f, 40f);
            var stack = new[] { upper, lower };
            var area = new Rect(-110f, -200f, 220f, 400f);

            var above = BalloonReach.RoomInStack(stack, new[] { false, true }, 0, area, 4f, 16f);
            var below = BalloonReach.RoomInStack(stack, new[] { false, true }, 1, area, 4f, 16f);
            var belowUnder = BalloonReach.RoomInStack(stack, new[] { false, false }, 1, area, 4f, 16f);

            Assert.That(above.yMin - upper.Down - (below.yMax + lower.Shadow), Is.EqualTo(16f).Within(0.01f));
            Assert.That(below.height, Is.EqualTo(above.height).Within(0.01f), "the travel is still split evenly");
            Assert.That(belowUnder.height, Is.GreaterThan(below.height), "drawn under, its shadow takes no room");
        }

        // A round body comes nearer to what ends higher beside it.
        [Test]
        public void BesideSomethingHanging_ABodyKeepsClearOfIt_ComingNearerTheHigherItEnds()
        {
            var body = new BalloonReach(46f, 47f, 90f, 60f);
            Assert.That(body.Aside(-5f, 4f), Is.EqualTo(50f), "it hangs past the centre");
            Assert.That(body.Aside(0f, 4f), Is.EqualTo(50f));
            Assert.That(body.Aside(30f, 4f), Is.EqualTo(40f).Within(0.001f));
            Assert.That(body.Aside(80f, 4f), Is.EqualTo(0f), "it ends above the body");
        }

        [Test]
        public void AloneOnTheScreen_ABalloonHasItsWholeHeight()
        {
            var reach = new BalloonReach(53f, 54.5f, 91.5f, 110f);
            var area = new Rect(-110f, -200f, 220f, 400f);

            var room = reach.RoomAlone(area, 4f);

            Assert.That(room.yMax, Is.EqualTo(200f - 4f - 54.5f).Within(0.01f));
            Assert.That(room.yMin, Is.EqualTo(-200f + 4f + 91.5f).Within(0.01f));
        }

        [Test]
        public void SideBySide_ARowReachesAsFarAsItsFurthest_AndEachKeepsToItsShare()
        {
            var small = new BalloonReach(18f, 19.5f, 40f, 40f);
            var tall = new BalloonReach(16f, 17.5f, 52f, 35f);
            var row = BalloonReach.Widest(new[] { small, tall });
            Assert.That((row.Radius, row.Up, row.Down, row.Shadow), Is.EqualTo((18f, 19.5f, 52f, 40f)));

            var area = new Rect(-100f, -200f, 200f, 400f);
            var left = BalloonReach.Column(area, 0, 2);
            var right = BalloonReach.Column(area, 1, 2);
            Assert.That((left.xMin, left.xMax, right.xMin, right.xMax), Is.EqualTo((-100f, 0f, 0f, 100f)));
            Assert.That(left.height, Is.EqualTo(area.height));

            var height = new Rect(-50f, 10f, 100f, 30f);
            var leftRoom = small.AcrossColumn(height, left, area, 4f);
            var rightRoom = small.AcrossColumn(height, right, area, 4f);
            Assert.That(leftRoom.xMin, Is.EqualTo(-100f + 18f + 4f).Within(0.01f), "the body off the screen's edge");
            Assert.That(leftRoom.xMax, Is.EqualTo(0f - 40f - 4f).Within(0.01f), "the shadow off the neighbour");
            Assert.That(rightRoom.xMin, Is.EqualTo(0f + 40f + 4f).Within(0.01f), "the shadow off the neighbour");
            Assert.That(rightRoom.xMax, Is.EqualTo(100f - 18f - 4f).Within(0.01f), "the body off the screen's edge");
            Assert.That((leftRoom.yMin, leftRoom.yMax), Is.EqualTo((10f, 40f)), "the row's height is kept");

            var whole = small.AcrossColumn(height, area, area, 4f);
            Assert.That((whole.xMin, whole.xMax), Is.EqualTo((-78f, 78f)), "alone in a row, the whole width");
        }

        [Test]
        public void OnAScreenTooShortForTheStack_NoRoomHasTravel_AndItOverflowsBothEdgesAlike()
        {
            var upper = new BalloonReach(53f, 54.5f, 91.5f, 110f);
            var lower = new BalloonReach(19f, 20.5f, 60f, 20f);
            var stack = new[] { upper, lower };
            var drawnOverAbove = new[] { false, false };
            var area = new Rect(-200f, -100f, 400f, 200f);

            var above = BalloonReach.RoomInStack(stack, drawnOverAbove, 0, area, 4f, 16f);
            var below = BalloonReach.RoomInStack(stack, drawnOverAbove, 1, area, 4f, 16f);

            Assert.That(above.height, Is.EqualTo(0f));
            Assert.That(below.height, Is.EqualTo(0f));
            Assert.That(above.yMax + upper.Up - (area.yMax - 4f),
                Is.EqualTo(area.yMin + 4f - (below.yMin - lower.Down)).Within(0.01f), "over the top as the bottom");
        }

        // The launch canvas scales its 225 x 400 reference by width and height alike, so its area is the same on
        // every screen and only its shape follows the screen's, down to the least height it keeps on a squarer one.
        private Rect CanvasOn(float aspect)
        {
            var screen = new Vector2(1920f * aspect, 1920f);
            var match = CanvasLeastHeight.MatchFor(
                screen, _scaler.referenceResolution, _scaler.matchWidthOrHeight, _leastHeight.LeastHeight);
            var size = CameraFittedCanvas.CanvasSize(screen, _scaler.referenceResolution, match);
            return new Rect(-size / 2f, size);
        }

        private void HideTopScores()
        {
            _scoreboard.WriteLower(new string[0]);
            foreach (var ribbon in _scoreboard.Lower)
            {
                ribbon.Show(false, false);
            }
        }

        // What a ribbon's front says, its icon left out.
        private static string WrittenOn(HangingRibbon ribbon)
        {
            return ribbon.transform.Find("Ribbon/Front").GetComponent<TMP_Text>().GetParsedText();
        }

        private static ScaleDownButton ButtonOf(LaunchBalloonView view)
        {
            var button = Reference<RectTransform>(view, "_balloon").GetComponent<ScaleDownButton>();
            Assert.That(button, Is.Not.Null, $"{view.name}'s balloon is a button");
            return button;
        }

        // The balloon's body, wherever it sits in the balloon's art.
        private static Color IconOf(LaunchBalloonView view)
        {
            foreach (var image in view.Balloon.GetComponentsInChildren<Image>(true))
            {
                if (image.name == "Icon")
                {
                    return image.color;
                }
            }

            Assert.Fail($"{view.name}'s balloon has no Icon");
            return default;
        }

        private static Color[] ColoursOf(LaunchBalloonView view)
        {
            var graphics = view.Balloon.GetComponentsInChildren<Graphic>(true);
            var colours = new Color[graphics.Length];
            for (var i = 0; i < graphics.Length; i++)
            {
                colours[i] = graphics[i].color;
            }

            return colours;
        }

        private static T Reference<T>(Object owner, string field) where T : Object
        {
            return (T)new SerializedObject(owner).FindProperty(field).objectReferenceValue;
        }

        private static bool Calls(UnityEventBase press, Object target, string method)
        {
            for (var i = 0; i < press.GetPersistentEventCount(); i++)
            {
                if (press.GetPersistentTarget(i) == target && press.GetPersistentMethodName(i) == method)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool CallsA<T>(UnityEventBase press) where T : Object
        {
            for (var i = 0; i < press.GetPersistentEventCount(); i++)
            {
                if (press.GetPersistentTarget(i) is T)
                {
                    return true;
                }
            }

            return false;
        }

        private static void Across(RibbonCloth cloth, out float left, out float right)
        {
            left = float.PositiveInfinity;
            right = float.NegativeInfinity;
            for (var column = 0; column < cloth.Columns; column++)
            {
                for (var row = 0; row < 3; row++)
                {
                    var x = cloth.ClothPoint(column, row).x;
                    left = Mathf.Min(left, x);
                    right = Mathf.Max(right, x);
                }
            }
        }

        private static float Nearest(RibbonCloth cloth, Vector2 point)
        {
            var nearest = float.PositiveInfinity;
            for (var column = 0; column < cloth.Columns; column++)
            {
                for (var row = 0; row < 3; row++)
                {
                    nearest = Mathf.Min(nearest, Vector2.Distance(cloth.ClothPoint(column, row), point));
                }
            }

            return nearest;
        }

        private static void Extent(RibbonCloth cloth, out float bottom, out float top)
        {
            bottom = float.PositiveInfinity;
            top = float.NegativeInfinity;
            for (var i = 0; i < cloth.LinePoints; i++)
            {
                var y = cloth.LinePoint(i).y;
                bottom = Mathf.Min(bottom, y);
                top = Mathf.Max(top, y);
            }

            for (var column = 0; column < cloth.Columns; column++)
            {
                for (var row = 0; row < 3; row++)
                {
                    var y = cloth.ClothPoint(column, row).y;
                    bottom = Mathf.Min(bottom, y);
                    top = Mathf.Max(top, y);
                }
            }
        }

        // A copy of the card's fit, laid out on a screen of that size and fitted, keeps all of the card on it.
        private static void AssertFits(Transform source, string card, float width, float height)
        {
            Assert.That(source, Is.Not.Null, $"{card} has a fit");
            var screen = new GameObject("Screen", typeof(RectTransform));
            try
            {
                var area = (RectTransform)screen.transform;
                area.sizeDelta = new Vector2(width, height);
                var fit = Object.Instantiate(source.gameObject, area, false).GetComponent<CardFit>();
                var panel = (RectTransform)fit.transform.Find("Panel");
                LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
                fit.Fit();

                var parts = new List<RectTransform> { panel };
                foreach (Transform child in panel)
                {
                    if (child.gameObject.activeSelf)
                    {
                        parts.Add((RectTransform)child);
                    }
                }

                var corners = new Vector3[4];
                foreach (var part in parts)
                {
                    part.GetWorldCorners(corners);
                    foreach (var corner in corners)
                    {
                        var onScreen = area.InverseTransformPoint(corner);
                        Assert.That(Mathf.Abs(onScreen.x), Is.LessThanOrEqualTo(width * 0.5f + 0.01f),
                            $"{card}'s {part.name} on a {width} by {height} screen");
                        Assert.That(Mathf.Abs(onScreen.y), Is.LessThanOrEqualTo(height * 0.5f + 0.01f),
                            $"{card}'s {part.name} on a {width} by {height} screen");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(screen);
            }
        }
    }
}
