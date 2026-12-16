using System.Collections.Generic;
using BalloonParty.Game;
using BalloonParty.Game.Leaderboard;
using BalloonParty.Shared.GameState;
using BalloonParty.UI;
using BalloonParty.UI.ClothRibbon;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BalloonParty.Editor
{
    /// <summary>
    ///     Builds the launch screen's four drifting balloons, the scoreboard and the settings menu in the Launcher
    ///     scene, replacing any built before.
    ///     <para>
    ///         The big balloon is the Play button where the launch canvas has it. Its label comes off the button's
    ///         prefab, and a root stretched over the launch canvas, drawn over the button, holds its
    ///         <see cref="LaunchBalloonView" />, spring line, cloth ribbon with "play" on both faces, and the
    ///         <see cref="LaunchChoiceView" />. The button's press calls <see cref="LaunchChoiceView.Main" /> in
    ///         place of <c>LaunchPlayTrigger.Play</c> and hides that root along with the button.
    ///     </para>
    ///     <para>
    ///         Start over is a root of its own, drawn over the big balloon: a <see cref="LaunchBalloonView" />, the
    ///         line, the ribbon saying "start over", and a small white copy of the big balloon. The copy keeps the
    ///         big balloon's press actions (hide, title out, scene activation), with
    ///         <see cref="LaunchChoiceView.Main" /> swapped for <see cref="LaunchChoiceView.StartOver" />; its hide
    ///         hides the whole of Start over, and its scene activation is the big balloon's own. Starts inactive: it
    ///         shows only while a run is saved, when the big balloon's ribbon says "continue". It is built white,
    ///         Continue's colour, and the big balloon in Play's blue; while a run is saved the two trade colours
    ///         (<see cref="LaunchChoiceView" />), so each colour stays with its role.
    ///     </para>
    ///     <para>
    ///         Settings is another small copy with its own root, drawn last, its ribbon saying "settings", in the UI
    ///         theme's vermilion (<see cref="UiTheme" />), the colour of the menu's title plaque: the balloon with
    ///         cream glows, the ribbon written in white. Its press does one thing, <see cref="LaunchChoiceView.Settings" />, and the balloon springs back after it,
    ///         as it stays on the screen. It always shows. The menu it opens (<see cref="SettingsMenuView" />) is the
    ///         launch canvas's last child, over everything, built in the game-over screen's theme by
    ///         <see cref="SettingsMenuBuilder" />. It starts hidden.
    ///     </para>
    ///     <para>
    ///         Scoreboard is built as Settings is, its ribbon saying "scores", in the UI theme's plum. Its press does
    ///         <see cref="LaunchChoiceView.Scoreboard" />, which opens the scoreboard (<see cref="ScoreboardView" />,
    ///         built by <see cref="ScoreboardBuilder" /> just before the menu, so the menu stays the canvas's last
    ///         child). It always shows. Three more ribbons hang from its knot under its own, one below another, for
    ///         the week's best three players (<see cref="HangingRibbon" />): gold, silver and bronze, on glossy
    ///         coated paper (<c>LaunchMedalRibbon</c>), each with its cup before the name
    ///         (<see cref="CupIconSpriteAssetBuilder" />), hidden
    ///         until there are names.
    ///     </para>
    ///     <para>
    ///         The big balloon's ribbon can end in an ad mark (<see cref="ClothRibbonMark" />), in the plum of the
    ///         game-over screen's, hidden until Continue plays an ad.
    ///     </para>
    ///     Every ribbon is its balloon's banner: it takes a tap where it hangs and passes it on to its own balloon's
    ///     button (<see cref="TapRelay" />). The balloons share the screen stacked while they show: Scoreboard and
    ///     Settings side by side at the top (four stacked leave a 3:4 tablet no room), the big balloon under them and
    ///     Start over at the bottom. A balloon's line and ribbon are drawn after
    ///     the balloon, whose first child is its shadow: the shadow shifts with the light and must never darken the
    ///     ribbon hanging under it; a ribbon's own shadow is a graphic of its own just before its balloon, so it falls
    ///     under the balloon. The ribbons' material (<c>LaunchRibbon</c>) is the card reveal's ribbon with its
    ///     drop shadow fading by the cloud field as the balloons' shadows do, taking their smoke weight: made from
    ///     the card reveal's when missing, with the balloon shadow's strength, a soft edge and a floor that all but
    ///     hides it between the clouds, and given the shadow's smoke weight at each build. Each ribbon's shadow
    ///     reaches past the ribbon by half its height.
    ///     <see cref="Build" /> is the menu item's and automation's entry point.
    /// </summary>
    internal static class LaunchBalloonsBuilder
    {
        private const string ScenePath = "Assets/Scenes/Launcher.unity";
        private const string RibbonMaterialPath = "Assets/Materials/UI/LaunchRibbon.mat";
        private const string MedalMaterialPath = "Assets/Materials/UI/LaunchMedalRibbon.mat";
        private const string CardRibbonMaterialPath = "Assets/Materials/UI/CardRevealRibbon.mat";
        private const string BalloonShadowName = "BakedShadow";
        private const string CloudFadeKeyword = "_CLOUD_FADE_ON";
        private const string CoatedKeyword = "_COATED_ON";
        private const string FontPath = "Assets/Fonts/PatrickHand-Regular SDF.asset";
        private const string UndoName = "Build Launch Balloons";
        private const float StartOverScale = 0.306f;

        // A ribbon's shadow reaches past it by half its height, soft all the way in, as the balloon's blurred one
        // fades past the balloon.
        private const float RibbonShadowSpread = 1f;
        private const float RibbonShadowSoftness = 1f;

        // Between the clouds a ribbon's shadow all but goes: lower than the balloons' floor.
        private const float RibbonShadowFloor = 0.05f;

        // Stacked top to bottom while they share the screen; Scoreboard and Settings share the top row, left and right.
        private const int TopRank = 0;
        private const int MainRank = 1;
        private const int StartOverRank = 2;
        private const int ScoreboardColumn = 0;
        private const int SettingsColumn = 1;

        // The big balloon's ribbon is larger and its line shorter, and it drifts more slowly.
        private const float MainRibbonHeight = 18f;
        private const float MainLineLength = 20f;
        private const float MainSpeed = 10f;
        private const float MainAcceleration = 8f;

        // Settings and Scoreboard hang on a shorter line with a narrower ribbon than Start over: with a run saved three
        // rows share the screen, and a 3:4 tablet has little height to spare. Scoreboard is the largest of the small
        // balloons, carrying the top scores' ribbons too.
        private const float SettingsScale = 0.34f;
        private const float ScoreboardScale = 0.425f;
        private const float SettingsRibbonHeight = 12f;
        private const float SettingsLineLength = 10f;

        // The top scores' ribbons, under the Scoreboard balloon's own: thinner, their writing close to
        // their ends, as a name needs all the length the balloon's half of the screen gives; and fluttering less, so
        // the tail's folds stay off a name's last letters. Their lines lean as the ribbons stream, which takes up
        // part of the spacing: the gaps seen are narrower than it.
        private const string TopScoreName = "TopScore";
        private const float TopScoreHeight = 9f;
        private const float TopScoreSpacing = 4f;
        private const float TopScorePadding = 3f;
        private const float TopScoreWave = 300f;
        private const float TopScoreSmallest = 0.72f;

        private static readonly int CloudShadowFadeId = Shader.PropertyToID("_CloudShadowFade");
        private static readonly int CloudShadowFloorId = Shader.PropertyToID("_CloudShadowFloor");
        private static readonly int CoatedId = Shader.PropertyToID("_Coated");
        private static readonly int SmokeReceiveWeightId = Shader.PropertyToID("_SmokeReceiveWeight");
        private static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");
        private static readonly int ShadowSoftnessId = Shader.PropertyToID("_ShadowSoftness");

        // The balloon shadow art's core: a dark grey at three quarters opacity, so the cloud fade shows on a ribbon's
        // shadow as it does on the balloon's.
        private static readonly Color RibbonShadowColor = new(0.15f, 0.15f, 0.17f, 0.75f);
        private static readonly Ribbon MainRibbon = new("play", 14f);
        private static readonly Ribbon StartOverRibbon = new("start over", 9.5f);
        private static readonly Ribbon SettingsRibbon = new("settings", 9f);
        private static readonly Ribbon ScoreboardRibbon = new("scores", 9f);
        private static readonly Ribbon TopScoreRibbon = new(string.Empty, 7.5f);

        // A little above the middle of the room it drifts in: alone, the ribbon hangs about the middle of the screen.
        private static readonly Vector2 MainStart = new(0.5f, 0.57f);

        // The middle of the balloon's body, as its view has it.

        private static readonly Color White = new(0.97f, 0.97f, 0.98f, 1f);

        // The body art is a flat silhouette; the balloon's depth is all in its specular glows. A white body under
        // them would hide them, so it's a cool grey and the glows pure white: the scene light warms both alike, and
        // the glows stand out by being brighter and warmer, as Play's cream glows do on its blue.
        private static readonly Color BodyColor = new(0.7f, 0.74f, 0.84f, 1f);
        private static readonly Color RibbonColor = new(0.98f, 0.965f, 0.925f, 1f);
        private static readonly Color InkColor = new(0.2f, 0.2f, 0.2f, 1f);

        // The top scores' cloth and ink, first place first: gold, silver and bronze, deeper than their cups' faces so
        // the cups stand off them. The ink is dark on the two light metals and cream on bronze, to read by day and by
        // night, when the cloth darkens and the ink doesn't.
        private static readonly (Color Cloth, Color Ink)[] Metals =
        {
            (new Color(0.93f, 0.67f, 0.15f), new Color(0.14f, 0.06f, 0f)),
            (new Color(0.71f, 0.76f, 0.83f), new Color(0.07f, 0.09f, 0.14f)),
            (new Color(0.72f, 0.39f, 0.2f), new Color(1f, 0.96f, 0.9f)),
        };

        [MenuItem("Tools/BalloonParty/Launch/Build Balloons")]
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

        /// <summary>Builds the ad mark alone on the big balloon's ribbon, and leaves the rest as it is.</summary>
        [MenuItem("Tools/BalloonParty/Launch/Build Ad Mark")]
        internal static void BuildAdMark()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var button = scene.isLoaded ? FindMainButton(scene) : null;
            LaunchBalloonView main = null;
            if (button != null)
            {
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var view in root.GetComponentsInChildren<LaunchBalloonView>(true))
                    {
                        main = view.Balloon == button.transform ? view : main;
                    }
                }
            }

            if (main == null)
            {
                Debug.LogError("[LaunchBalloonsBuilder] Open the Launcher scene with its balloons built first.");
                return;
            }

            AddAdMark(main);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Builds the top scores' ribbons alone on the Scoreboard balloon, and leaves the rest as it is.</summary>
        [MenuItem("Tools/BalloonParty/Launch/Build Top Scores")]
        internal static void BuildTopScores()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var choice = scene.isLoaded ? Find<LaunchChoiceView>(scene) : null;
            var view = choice == null
                ? null
                : (LaunchBalloonView)new SerializedObject(choice).FindProperty("_scoreboard").objectReferenceValue;
            if (view == null)
            {
                Debug.LogError("[LaunchBalloonsBuilder] Open the Launcher scene with its balloons built first.");
                return;
            }

            AddTopScores(view);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // Each on a line as long as its ribbon's place under the balloon's own asks for. The first is drawn over the
        // second and that over the third, so the longer lines pass behind the ribbons they hang past.
        private static void AddTopScores(LaunchBalloonView view)
        {
            foreach (var built in view.Lower)
            {
                if (built == null)
                {
                    continue;
                }

                var shadow = new SerializedObject(built).FindProperty("_ribbonShadow").objectReferenceValue;
                if (shadow is Component component)
                {
                    Undo.DestroyObjectImmediate(component.gameObject);
                }

                Undo.DestroyObjectImmediate(built.gameObject);
            }

            var viewObject = new SerializedObject(view);
            var lower = viewObject.FindProperty("_lower");
            lower.arraySize = CupIconSpriteAssetBuilder.IconNames.Length;
            var button = view.Balloon.GetComponent<ScaleDownButton>();
            var under = SettingsLineLength + SettingsRibbonHeight * 0.5f;
            for (var i = 0; i < lower.arraySize; i++)
            {
                var root = NewRoot($"{TopScoreName}{i + 1}", view.transform, view.Balloon.GetSiblingIndex() + 1);
                var parts = AddParts(root, view.Balloon, TopScoreRibbon);
                Dress(parts.Ribbon, Metals[i].Cloth, Metals[i].Ink);
                parts.Ribbon.material = MedalMaterial(parts.Ribbon.material);
                MakeBanner(parts.Ribbon, button);

                var writing = new SerializedObject(parts.Writing);
                writing.FindProperty("_padding").floatValue = TopScorePadding;
                writing.FindProperty("_smallest").floatValue = TopScoreSmallest;
                writing.ApplyModifiedPropertiesWithoutUndo();

                var ribbon = root.AddComponent<HangingRibbon>();
                var fields = new SerializedObject(ribbon);
                parts.WireTo(fields);
                fields.FindProperty("_group").objectReferenceValue = root.AddComponent<CanvasGroup>();
                fields.FindProperty("_icon").stringValue = CupIconSpriteAssetBuilder.TagOf(i);
                fields.FindProperty("_cloth._height").floatValue = TopScoreHeight;
                fields.FindProperty("_cloth._waveForce").floatValue = TopScoreWave;
                fields.FindProperty("_cloth._lineLength").floatValue =
                    under + (i + 1) * (TopScoreSpacing + TopScoreHeight) - TopScoreHeight * 0.5f;
                fields.ApplyModifiedPropertiesWithoutUndo();
                lower.GetArrayElementAtIndex(i).objectReferenceValue = ribbon;
                root.SetActive(false);
            }

            viewObject.ApplyModifiedPropertiesWithoutUndo();
        }

        // Under the ribbon's two texts, so the mark's word is written over its pill.
        private static void AddAdMark(LaunchBalloonView view)
        {
            var writing = view.Writing;
            if (writing.Mark != null)
            {
                Undo.DestroyObjectImmediate(writing.Mark.gameObject);
            }

            var mark = NewChild("AdMark", writing.transform).AddComponent<ClothRibbonMark>();
            Undo.RegisterCreatedObjectUndo(mark.gameObject, UndoName);
            mark.transform.SetAsFirstSibling();
            mark.color = UiTheme.Plum.Lip;
            mark.raycastTarget = false;
            mark.gameObject.SetActive(false);
            var fields = new SerializedObject(writing);
            fields.FindProperty("_mark").objectReferenceValue = mark;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool TryBuild(Scene scene)
        {
            // Taking the label off the button's prefab can replace the button's objects in the scene, so it goes
            // first and everything is looked up after it.
            RemoveLabel(FindMainButton(scene));

            var play = Find<LaunchPlayTrigger>(scene);
            var scope = Find<LaunchLifetimeScope>(scene);
            if (play == null || scope == null)
            {
                Debug.LogError("[LaunchBalloonsBuilder] The Launcher scene has no LaunchPlayTrigger or LaunchLifetimeScope.");
                return false;
            }

            var kit = UiTheme.Kit.Load();
            if (kit == null)
            {
                Debug.LogError("[LaunchBalloonsBuilder] A sprite or font of the UI theme wasn't found; see UiTheme's " +
                    "paths.");
                return false;
            }

            var mainButton = FindMainButton(scene);
            if (mainButton == null)
            {
                Debug.LogError("[LaunchBalloonsBuilder] No button in the Launcher scene calls LaunchPlayTrigger.Play " +
                    "or LaunchChoiceView.Main.");
                return false;
            }

            RemoveBuilt(scene, mainButton, play);
            var source = mainButton.gameObject;
            var mainView = BuildMain(mainButton, out var choice);
            var startOverView = BuildStartOver(source, choice);
            var settingsView = BuildTop(source, "Settings", 3, SettingsScale, SettingsRibbon, UiTheme.Vermilion,
                choice.Settings);
            var scoreboardView = BuildTop(source, "Scoreboard", 4, ScoreboardScale, ScoreboardRibbon, UiTheme.Plum,
                choice.Scoreboard);
            Stack(scoreboardView, TopRank, ScoreboardColumn, settingsView, mainView, startOverView);
            Stack(settingsView, TopRank, SettingsColumn, scoreboardView, mainView, startOverView);
            Stack(mainView, MainRank, 0, scoreboardView, settingsView, startOverView);
            Stack(startOverView, StartOverRank, 0, scoreboardView, settingsView, mainView);
            var canvas = mainButton.GetComponentInParent<Canvas>(true).rootCanvas.transform;
            var scoreboard = ScoreboardBuilder.Build(canvas, kit);
            Undo.RegisterCreatedObjectUndo(scoreboard.gameObject, UndoName);
            var menu = SettingsMenuBuilder.Build(canvas, kit, false);
            Undo.RegisterCreatedObjectUndo(menu.gameObject, UndoName);

            var choiceObject = new SerializedObject(choice);
            choiceObject.FindProperty("_main").objectReferenceValue = mainView;
            choiceObject.FindProperty("_startOver").objectReferenceValue = startOverView;
            choiceObject.FindProperty("_settings").objectReferenceValue = settingsView;
            choiceObject.FindProperty("_scoreboard").objectReferenceValue = scoreboardView;
            choiceObject.ApplyModifiedPropertiesWithoutUndo();
            AddAdMark(mainView);
            AddTopScores(scoreboardView);

            var scopeObject = new SerializedObject(scope);
            scopeObject.FindProperty("_choiceView").objectReferenceValue = choice;
            scopeObject.FindProperty("_settingsView").objectReferenceValue = menu;
            scopeObject.FindProperty("_scoreboardView").objectReferenceValue = scoreboard;
            scopeObject.ApplyModifiedProperties();

            Debug.Log("[LaunchBalloonsBuilder] Built the launch balloons; tune each on its LaunchBalloonView.");
            return true;
        }

        private static LaunchBalloonView BuildMain(ScaleDownButton button, out LaunchChoiceView choice)
        {
            var source = button.transform;

            // Right after the button among its siblings: the line and ribbon are drawn over the balloon, and so
            // over its shadow.
            var root = NewRoot("MainRibbon", source.parent, source.GetSiblingIndex() + 1);
            var view = AddView(root, (RectTransform)source, MainRibbon);
            var viewObject = new SerializedObject(view);
            viewObject.FindProperty("_start").vector2Value = MainStart;
            viewObject.FindProperty("_wander._speed").floatValue = MainSpeed;
            viewObject.FindProperty("_wander._acceleration").floatValue = MainAcceleration;
            viewObject.FindProperty("_cloth._height").floatValue = MainRibbonHeight;
            viewObject.FindProperty("_cloth._lineLength").floatValue = MainLineLength;
            viewObject.ApplyModifiedPropertiesWithoutUndo();

            MakeBanner(RibbonOf(view), button);
            choice = root.AddComponent<LaunchChoiceView>();

            // The button hides itself on a press; its line and ribbon are not its children, so they are hidden too.
            if (button.OnScaleComplete is UnityEvent press)
            {
                UnityEventTools.AddVoidPersistentListener(press, choice.Main);
                UnityEventTools.AddBoolPersistentListener(press, root.SetActive, false);
                EditorUtility.SetDirty(button);
                PrefabUtility.RecordPrefabInstancePropertyModifications(button);
            }

            return view;
        }

        // A balloon's ribbon takes a tap wherever it hangs and presses the balloon. The raycaster tests a graphic's
        // rect before its shape, so the ribbon's rect is stretched over the screen and its shape decides.
        private static void MakeBanner(ClothRibbonGraphic ribbon, ScaleDownButton button)
        {
            ribbon.raycastTarget = true;
            var rect = ribbon.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var relay = ribbon.gameObject.AddComponent<TapRelay>();
            var relayObject = new SerializedObject(relay);
            relayObject.FindProperty("_button").objectReferenceValue = button;
            relayObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static LaunchBalloonView BuildStartOver(GameObject source, LaunchChoiceView choice)
        {
            var root = NewRoot("StartOver", source.transform.parent, source.transform.GetSiblingIndex() + 2);
            var balloon = CopyBalloon(source, root, StartOverScale);
            var view = AddView(root, (RectTransform)balloon.transform, StartOverRibbon);
            var button = balloon.GetComponent<ScaleDownButton>();
            RewirePress(button, choice, root, source.GetComponent<SceneTransition>());
            MakeBanner(RibbonOf(view), button);

            root.SetActive(false);
            return view;
        }

        // Settings or Scoreboard, a small balloon of the top row. Its press only opens a screen over this one, so the
        // copy keeps none of the big balloon's press actions, nor its scene activation and navigation: the screen
        // stays, and the balloon springs back to drift on. It is in a colour of the UI theme, with the cream glows a
        // coloured balloon has (Play's on its blue); the ribbon is a sash of that colour, written in white. Settings'
        // is the theme's vermilion, the colour of the menu's own title plaque.
        private static LaunchBalloonView BuildTop(GameObject source, string name, int afterMain, float scale,
            Ribbon ribbon, UiTheme.Palette palette, UnityAction pressed)
        {
            var root = NewRoot(name, source.transform.parent, source.transform.GetSiblingIndex() + afterMain);
            var balloon = CopyBalloon(source, root, scale);
            var view = AddView(root, (RectTransform)balloon.transform, ribbon);
            Paint(balloon, palette.Face, UiTheme.Cream);
            Dress(RibbonOf(view), palette.Face, Color.white);
            var viewObject = new SerializedObject(view);
            viewObject.FindProperty("_cloth._height").floatValue = SettingsRibbonHeight;
            viewObject.FindProperty("_cloth._lineLength").floatValue = SettingsLineLength;
            viewObject.ApplyModifiedPropertiesWithoutUndo();

            foreach (var copied in new Component[]
                     {
                         balloon.GetComponent<SceneTransition>(), balloon.GetComponent<NavigationTrigger>(),
                     })
            {
                if (copied != null)
                {
                    Object.DestroyImmediate(copied);
                }
            }

            var button = balloon.GetComponent<ScaleDownButton>();
            if (button.OnScaleComplete is UnityEvent press)
            {
                for (var i = press.GetPersistentEventCount() - 1; i >= 0; i--)
                {
                    UnityEventTools.RemovePersistentListener(press, i);
                }

                UnityEventTools.AddVoidPersistentListener(press, pressed);
            }

            var buttonObject = new SerializedObject(button);
            buttonObject.FindProperty("_springBack").boolValue = true;
            buttonObject.ApplyModifiedPropertiesWithoutUndo();
            MakeBanner(RibbonOf(view), button);
            return view;
        }

        // A small white copy of the big balloon, centred on its root.
        private static GameObject CopyBalloon(GameObject source, GameObject root, float scale)
        {
            var balloon = Object.Instantiate(source, root.transform);
            balloon.name = "Balloon";
            var balloonRect = (RectTransform)balloon.transform;
            balloonRect.anchorMin = balloonRect.anchorMax = new Vector2(0.5f, 0.5f);
            balloonRect.anchoredPosition = Vector2.zero;
            balloonRect.localScale = new Vector3(scale, scale, 1f);
            Paint(balloon, BodyColor, Color.white);
            return balloon;
        }

        // The launch ribbons' material, its drop shadow fading by the cloud field with the balloon's shadow's smoke
        // weight, so a ribbon's shadow lies on the clouds and the smoke as its balloon's does. Every launch balloon is a copy
        // of the same art with the same shadow material, so whichever balloon gives the values gives the same ones.
        private static Material RibbonMaterial(RectTransform balloon)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(RibbonMaterialPath);
            if (material == null)
            {
                var card = AssetDatabase.LoadAssetAtPath<Material>(CardRibbonMaterialPath);
                if (card == null)
                {
                    Debug.LogWarning($"Build Balloons: no {CardRibbonMaterialPath} to make the ribbons' material from");
                    return null;
                }

                material = new Material(card);
                material.SetColor(ShadowColorId, RibbonShadowColor);
                material.SetFloat(ShadowSoftnessId, RibbonShadowSoftness);
                material.SetFloat(CloudShadowFloorId, RibbonShadowFloor);
                AssetDatabase.CreateAsset(material, RibbonMaterialPath);
            }

            Material shadow = null;
            foreach (var image in balloon.GetComponentsInChildren<Image>(true))
            {
                if (image.name == BalloonShadowName)
                {
                    shadow = image.material;
                    break;
                }
            }

            material.SetFloat(CloudShadowFadeId, 1f);
            material.EnableKeyword(CloudFadeKeyword);
            if (shadow != null && shadow.HasProperty(SmokeReceiveWeightId))
            {
                material.SetFloat(SmokeReceiveWeightId, shadow.GetFloat(SmokeReceiveWeightId));
            }

            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        // The medal ribbons' material: the launch ribbons', glossy as coated paper. Made once, tuned on the asset.
        private static Material MedalMaterial(Material ribbon)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MedalMaterialPath);
            if (material == null)
            {
                material = new Material(ribbon);
                material.SetFloat(CoatedId, 1f);
                material.EnableKeyword(CoatedKeyword);
                AssetDatabase.CreateAsset(material, MedalMaterialPath);
            }

            return material;
        }

        // The view with its line and ribbon, on a root already made.
        private static LaunchBalloonView AddView(GameObject root, RectTransform balloon, Ribbon label)
        {
            var parts = AddParts(root, balloon, label);
            var view = root.AddComponent<LaunchBalloonView>();
            var viewObject = new SerializedObject(view);
            viewObject.FindProperty("_balloon").objectReferenceValue = balloon;
            parts.WireTo(viewObject);
            viewObject.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // A line, its ribbon and the writing on both of the ribbon's faces, on a root already made.
        private static Parts AddParts(GameObject root, RectTransform balloon, Ribbon label)
        {
            var line = NewChild("Line", root.transform).AddComponent<SpringLineGraphic>();
            line.color = White;
            line.raycastTarget = false;

            var material = RibbonMaterial(balloon);
            var ribbon = NewChild("Ribbon", root.transform).AddComponent<ClothRibbonGraphic>();
            ribbon.material = material;
            ribbon.color = RibbonColor;
            ribbon.raycastTarget = false;
            SetPart(ribbon, ClothRibbonPart.Ribbon);

            // The ribbon's shadow just before the balloon, so it falls under the balloon as the balloon's own does.
            // The balloon's parent is the root's or the root itself, both centred where the ribbon is.
            var shadow = NewChild("RibbonShadow", balloon.parent).AddComponent<ClothRibbonGraphic>();
            shadow.transform.SetSiblingIndex(balloon.GetSiblingIndex());
            Undo.RegisterCreatedObjectUndo(shadow.gameObject, UndoName);
            shadow.material = material;
            shadow.color = RibbonColor;
            shadow.raycastTarget = false;
            SetPart(shadow, ClothRibbonPart.Shadow);
            var shadowFields = new SerializedObject(shadow);
            shadowFields.FindProperty("_shadowSpread").floatValue = RibbonShadowSpread;
            shadowFields.ApplyModifiedPropertiesWithoutUndo();
            var writing = ribbon.gameObject.AddComponent<ClothRibbonWriting>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var writingObject = new SerializedObject(writing);
            writingObject.FindProperty("_front").objectReferenceValue = NewText("Front", ribbon.transform, font, label);
            writingObject.FindProperty("_back").objectReferenceValue = NewText("Back", ribbon.transform, font, label);
            writingObject.ApplyModifiedPropertiesWithoutUndo();
            return new Parts(line, ribbon, shadow, writing);
        }

        private static ClothRibbonGraphic RibbonOf(LaunchBalloonView view)
        {
            return (ClothRibbonGraphic)new SerializedObject(view).FindProperty("_ribbon").objectReferenceValue;
        }

        private static void SetPart(ClothRibbonGraphic graphic, ClothRibbonPart part)
        {
            var fields = new SerializedObject(graphic);
            fields.FindProperty("_part").enumValueIndex = (int)part;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Stack(LaunchBalloonView view, int rank, int column, params LaunchBalloonView[] others)
        {
            var viewObject = new SerializedObject(view);
            viewObject.FindProperty("_rank").intValue = rank;
            viewObject.FindProperty("_column").intValue = column;
            var othersProperty = viewObject.FindProperty("_others");
            othersProperty.arraySize = others.Length;
            for (var i = 0; i < others.Length; i++)
            {
                othersProperty.GetArrayElementAtIndex(i).objectReferenceValue = others[i];
            }

            viewObject.ApplyModifiedPropertiesWithoutUndo();
        }

        // Stretched over the launch canvas, so the balloon's room is the screen and its space the canvas's.
        private static GameObject NewRoot(string name, Transform parent, int siblingIndex)
        {
            var root = NewChild(name, parent);
            root.transform.SetSiblingIndex(siblingIndex);
            Undo.RegisterCreatedObjectUndo(root, UndoName);
            var rect = (RectTransform)root.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return root;
        }

        private static GameObject NewChild(string name, Transform parent)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.layer = parent.gameObject.layer;
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            return child;
        }

        private static TMP_Text NewText(string name, Transform parent, TMP_FontAsset font, Ribbon label)
        {
            var text = NewChild(name, parent).AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                text.font = font;
            }

            text.text = label.Text;
            text.fontSize = label.FontSize;
            text.color = InkColor;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            UiTheme.WrittenByCode(text);
            return text;
        }

        // What the button does is written on its ribbon. The label is the button prefab's own, so it comes off the
        // prefab; a button that is no prefab's loses it where it stands.
        private static void RemoveLabel(ScaleDownButton button)
        {
            if (button == null)
            {
                return;
            }

            var path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(button.gameObject);
            if (string.IsNullOrEmpty(path))
            {
                DestroyLabel(button.gameObject);
                return;
            }

            var contents = PrefabUtility.LoadPrefabContents(path);
            if (DestroyLabel(contents))
            {
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }

            PrefabUtility.UnloadPrefabContents(contents);
        }

        private static bool DestroyLabel(GameObject balloon)
        {
            var label = balloon.GetComponentInChildren<TMP_Text>(true);
            if (label == null)
            {
                return false;
            }

            Object.DestroyImmediate(label.gameObject);
            return true;
        }

        // The roots built before, and the big balloon's press actions on them (hiding its root, calling Main), which
        // would be left pointing at nothing, along with a call to LaunchPlayTrigger.Play from before the choice.
        private static void RemoveBuilt(Scene scene, ScaleDownButton mainButton, LaunchPlayTrigger play)
        {
            var built = new HashSet<GameObject>();
            foreach (var root in scene.GetRootGameObjects())
            {
                AddBuilt<LaunchBalloonView>(root, built);
                AddBuilt<LaunchChoiceView>(root, built);
                AddBuilt<SettingsMenuView>(root, built);
                AddBuilt<ScoreboardView>(root, built);
                AddRibbonShadows(root, built);
            }

            if (mainButton.OnScaleComplete is UnityEvent press)
            {
                for (var i = press.GetPersistentEventCount() - 1; i >= 0; i--)
                {
                    var target = press.GetPersistentTarget(i);
                    var onBuilt = target switch
                    {
                        GameObject hidden => built.Contains(hidden),
                        Component component => built.Contains(component.gameObject),
                        _ => false,
                    };
                    var hides = press.GetPersistentMethodName(i) == nameof(GameObject.SetActive);
                    if (onBuilt || (hides && target == null) || target == play)
                    {
                        UnityEventTools.RemovePersistentListener(press, i);
                    }
                }

                EditorUtility.SetDirty(mainButton);
                PrefabUtility.RecordPrefabInstancePropertyModifications(mainButton);
            }

            foreach (var root in built)
            {
                Undo.DestroyObjectImmediate(root);
            }
        }

        // The big balloon's ribbon shadow is the button's sibling, outside its view's root; the others go with theirs.
        private static void AddRibbonShadows(GameObject root, HashSet<GameObject> built)
        {
            foreach (var view in root.GetComponentsInChildren<LaunchBalloonView>(true))
            {
                var shadow = new SerializedObject(view).FindProperty("_ribbonShadow").objectReferenceValue;
                if (shadow is Component component && !component.transform.IsChildOf(view.transform))
                {
                    built.Add(component.gameObject);
                }
            }
        }

        private static void AddBuilt<T>(GameObject root, HashSet<GameObject> built) where T : Component
        {
            foreach (var view in root.GetComponentsInChildren<T>(true))
            {
                built.Add(view.gameObject);
            }
        }

        // The copy is white, shaded by its glows (Continue's colour, as Play's is the big balloon's blue), unless it is
        // painted again.
        private static void Paint(GameObject balloon, Color body, Color glow)
        {
            DestroyLabel(balloon);
            foreach (var image in balloon.GetComponentsInChildren<Image>(true))
            {
                if (image.name is "Icon" or BalloonShadowName)
                {
                    image.color = body;
                }
                else if (image.name.StartsWith("Specular"))
                {
                    image.color = glow;
                }
            }
        }

        // The ribbon's cloth and the writing on both its faces.
        private static void Dress(ClothRibbonGraphic ribbon, Color cloth, Color ink)
        {
            ribbon.color = cloth;
            foreach (var text in ribbon.GetComponentsInChildren<TMP_Text>(true))
            {
                text.color = ink;
            }
        }

        // The copy calls StartOver in place of the big balloon's Main, and the big balloon's hiding of its own
        // ribbon comes off. The copy's hide is retargeted to the whole of Start over, and its scene activation to
        // the big balloon's SceneTransition, the copied one removed: it would preload a second Game scene the moment
        // the balloon first shows.
        private static void RewirePress(
            ScaleDownButton button, LaunchChoiceView choice, GameObject root, SceneTransition mainTransition)
        {
            if (button.OnScaleComplete is not UnityEvent press)
            {
                return;
            }

            var copiedTransition = button.GetComponent<SceneTransition>();
            for (var i = press.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                var target = press.GetPersistentTarget(i);
                var hides = press.GetPersistentMethodName(i) == nameof(GameObject.SetActive);
                if (target == choice || (hides && target != button.gameObject))
                {
                    UnityEventTools.RemovePersistentListener(press, i);
                }
                else if (hides)
                {
                    UnityEventTools.RegisterBoolPersistentListener(press, i, root.SetActive, false);
                }
                else if (copiedTransition != null && target == copiedTransition && mainTransition != null)
                {
                    UnityEventTools.RegisterVoidPersistentListener(press, i, mainTransition.Load);
                }
            }

            UnityEventTools.AddVoidPersistentListener(press, choice.StartOver);
            if (copiedTransition != null && mainTransition != null)
            {
                Object.DestroyImmediate(copiedTransition);
            }

            EditorUtility.SetDirty(button);
        }

        // The big balloon: the button whose press leaves the launch screen, through the choice once it is built and
        // straight to the ascent before.
        private static ScaleDownButton FindMainButton(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var button in root.GetComponentsInChildren<ScaleDownButton>(true))
                {
                    var built = button.GetComponentInParent<LaunchBalloonView>(true) != null;
                    if (!built && LeavesTheScreen(button.OnScaleComplete))
                    {
                        return button;
                    }
                }
            }

            return null;
        }

        private static bool LeavesTheScreen(UnityEventBase press)
        {
            for (var i = 0; i < press.GetPersistentEventCount(); i++)
            {
                var target = press.GetPersistentTarget(i);
                var method = press.GetPersistentMethodName(i);
                if ((target is LaunchPlayTrigger && method == "Play")
                    || (target is LaunchChoiceView && method == nameof(LaunchChoiceView.Main)))
                {
                    return true;
                }
            }

            return false;
        }

        private static T Find<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<T>(true);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        // What hangs on one line from a knot; a balloon's view and a ribbon under its own hold them in fields of the
        // same names.
        private readonly struct Parts
        {
            internal readonly ClothRibbonGraphic Ribbon;
            internal readonly ClothRibbonWriting Writing;

            private readonly SpringLineGraphic _line;
            private readonly ClothRibbonGraphic _shadow;

            internal Parts(
                SpringLineGraphic line, ClothRibbonGraphic ribbon, ClothRibbonGraphic shadow, ClothRibbonWriting writing)
            {
                _line = line;
                Ribbon = ribbon;
                _shadow = shadow;
                Writing = writing;
            }

            internal void WireTo(SerializedObject holder)
            {
                holder.FindProperty("_line").objectReferenceValue = _line;
                holder.FindProperty("_ribbon").objectReferenceValue = Ribbon;
                holder.FindProperty("_ribbonShadow").objectReferenceValue = _shadow;
                holder.FindProperty("_writing").objectReferenceValue = Writing;
            }
        }

        private readonly struct Ribbon
        {
            internal readonly string Text;
            internal readonly float FontSize;

            internal Ribbon(string text, float fontSize)
            {
                Text = text;
                FontSize = fontSize;
            }
        }
    }
}
