using System.Collections.Generic;
using BalloonParty.Game;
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
    ///     Builds the launch screen's three drifting balloons and the settings menu in the Launcher scene, replacing
    ///     any built before.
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
    ///         shows only while a run is saved, when the big balloon's ribbon says "continue".
    ///     </para>
    ///     <para>
    ///         Settings is another small white copy with its own root, drawn last, its ribbon saying "settings". Its
    ///         press does one thing, <see cref="LaunchChoiceView.Settings" />, and the balloon springs back after it,
    ///         as it stays on the screen. It always shows. The menu it opens (<see cref="LaunchSettingsView" />) is the
    ///         launch canvas's last child, over everything: a backdrop that closes it, and a panel with a slider for
    ///         the sound effects, one for the music and a Done button. It starts hidden.
    ///     </para>
    ///     Every ribbon is its balloon's banner: it takes a tap where it hangs and passes it on to its own balloon's
    ///     button (<see cref="TapRelay" />). The balloons share the screen stacked while they show, Settings at the
    ///     top, the big balloon under it and Start over at the bottom. A balloon's line and ribbon are drawn after
    ///     the balloon, whose first child is its shadow: the shadow shifts with the light and must never darken the
    ///     ribbon hanging under it. <see cref="Build" /> is the menu item's and automation's entry point.
    /// </summary>
    internal static class LaunchBalloonsBuilder
    {
        private const string ScenePath = "Assets/Scenes/Launcher.unity";
        private const string RibbonMaterialPath = "Assets/Materials/UI/CardRevealRibbon.mat";
        private const string FontPath = "Assets/Fonts/PatrickHand-Regular SDF.asset";
        private const string UndoName = "Build Launch Balloons";
        private const string StandardSpritePath = "UI/Skin/UISprite.psd";
        private const string BackgroundSpritePath = "UI/Skin/Background.psd";
        private const string KnobSpritePath = "UI/Skin/Knob.psd";
        private const float StartOverScale = 0.36f;

        // Stacked top to bottom while they share the screen.
        private const int SettingsRank = 0;
        private const int MainRank = 1;
        private const int StartOverRank = 2;

        // The big balloon's ribbon is larger and its line shorter, and it drifts more slowly.
        private const float MainRibbonHeight = 18f;
        private const float MainLineLength = 20f;
        private const float MainSpeed = 10f;
        private const float MainAcceleration = 8f;

        // Settings is a little smaller than Start over, on a shorter line with a narrower ribbon: with a run saved
        // three balloons share the screen, and a 3:4 tablet has little height to spare.
        private const float SettingsScale = 0.34f;
        private const float SettingsRibbonHeight = 12f;
        private const float SettingsLineLength = 10f;

        // The menu's panel, in canvas units: the launch canvas is 225 wide at its reference, about 196 on the
        // tallest phones.
        private const float PanelWidth = 170f;
        private const float PanelHeight = 168f;
        private const float SliderWidth = 136f;
        private const float SliderHeight = 18f;

        private static readonly Ribbon MainRibbon = new("play", 14f);
        private static readonly Ribbon StartOverRibbon = new("start over", 9.5f);
        private static readonly Ribbon SettingsRibbon = new("settings", 9f);

        // A little above the middle of the room it drifts in: alone, the ribbon hangs about the middle of the screen.
        private static readonly Vector2 MainStart = new(0.5f, 0.57f);

        private static readonly Color White = new(0.97f, 0.97f, 0.98f, 1f);

        // The body art is a flat silhouette; the balloon's depth is all in its specular glows. A white body under
        // them would hide them, so it's a cool grey and the glows pure white: the scene light warms both alike, and
        // the glows stand out by being brighter and warmer, as Play's cream glows do on its blue.
        private static readonly Color BodyColor = new(0.7f, 0.74f, 0.84f, 1f);
        private static readonly Color RibbonColor = new(0.98f, 0.965f, 0.925f, 1f);
        private static readonly Color InkColor = new(0.2f, 0.2f, 0.2f, 1f);
        private static readonly Color BackdropColor = new(0f, 0f, 0f, 0.45f);
        private static readonly Color TrackColor = new(0.82f, 0.8f, 0.76f, 1f);
        private static readonly Color FillColor = new(0.36f, 0.6f, 0.9f, 1f);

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
            var settingsView = BuildSettings(source, choice);
            Stack(settingsView, SettingsRank, mainView, startOverView);
            Stack(mainView, MainRank, settingsView, startOverView);
            Stack(startOverView, StartOverRank, settingsView, mainView);
            var menu = BuildMenu(mainButton.GetComponentInParent<Canvas>(true).rootCanvas.transform);

            var choiceObject = new SerializedObject(choice);
            choiceObject.FindProperty("_main").objectReferenceValue = mainView;
            choiceObject.FindProperty("_startOver").objectReferenceValue = startOverView;
            choiceObject.ApplyModifiedPropertiesWithoutUndo();

            var scopeObject = new SerializedObject(scope);
            scopeObject.FindProperty("_choiceView").objectReferenceValue = choice;
            scopeObject.FindProperty("_settingsView").objectReferenceValue = menu;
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

            MakeBanner(view, button);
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
        private static void MakeBanner(LaunchBalloonView view, ScaleDownButton button)
        {
            var ribbon = (ClothRibbonGraphic)new SerializedObject(view).FindProperty("_ribbon").objectReferenceValue;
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
            MakeBanner(view, button);

            root.SetActive(false);
            return view;
        }

        // Its press only opens the menu, so the copy keeps none of the big balloon's press actions, nor its scene
        // activation and navigation: the screen stays, and the balloon springs back to drift on.
        private static LaunchBalloonView BuildSettings(GameObject source, LaunchChoiceView choice)
        {
            var root = NewRoot("Settings", source.transform.parent, source.transform.GetSiblingIndex() + 3);
            var balloon = CopyBalloon(source, root, SettingsScale);
            var view = AddView(root, (RectTransform)balloon.transform, SettingsRibbon);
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

                UnityEventTools.AddVoidPersistentListener(press, choice.Settings);
            }

            var buttonObject = new SerializedObject(button);
            buttonObject.FindProperty("_springBack").boolValue = true;
            buttonObject.ApplyModifiedPropertiesWithoutUndo();
            MakeBanner(view, button);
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
            Recolor(balloon);
            return balloon;
        }

        // Over everything on the launch canvas. The backdrop takes every tap beside the panel, so no balloon can be
        // pressed while the menu is open, and closes it.
        private static LaunchSettingsView BuildMenu(Transform canvas)
        {
            var root = NewRoot("SettingsMenu", canvas, canvas.childCount);
            var view = root.AddComponent<LaunchSettingsView>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var standard = AssetDatabase.GetBuiltinExtraResource<Sprite>(StandardSpritePath);

            var backdrop = NewChild("Backdrop", root.transform);
            Stretch((RectTransform)backdrop.transform);
            var backdropImage = backdrop.AddComponent<Image>();
            backdropImage.color = BackdropColor;
            AddClose(backdrop, backdropImage, view, Selectable.Transition.None);

            var panel = NewChild("Panel", root.transform);
            ((RectTransform)panel.transform).sizeDelta = new Vector2(PanelWidth, PanelHeight);
            var panelImage = panel.AddComponent<Image>();
            panelImage.sprite = standard;
            panelImage.type = Image.Type.Sliced;
            panelImage.color = RibbonColor;

            NewLabel("Title", panel.transform, font, "settings", 20f, 62f);
            NewLabel("EffectsLabel", panel.transform, font, "sound effects", 13f, 32f);
            var effects = NewSlider("Effects", panel.transform, 12f);
            NewLabel("MusicLabel", panel.transform, font, "music", 13f, -12f);
            var music = NewSlider("Music", panel.transform, -32f);
            UnityEventTools.AddPersistentListener(effects.onValueChanged, view.EffectsChanged);
            UnityEventTools.AddPersistentListener(music.onValueChanged, view.MusicChanged);

            var done = NewChild("Done", panel.transform);
            var doneRect = (RectTransform)done.transform;
            doneRect.sizeDelta = new Vector2(72f, 26f);
            doneRect.anchoredPosition = new Vector2(0f, -64f);
            var doneImage = done.AddComponent<Image>();
            doneImage.sprite = standard;
            doneImage.type = Image.Type.Sliced;
            doneImage.color = BodyColor;
            AddClose(done, doneImage, view, Selectable.Transition.ColorTint);
            NewLabel("Label", done.transform, font, "done", 15f, 0f);

            var viewObject = new SerializedObject(view);
            viewObject.FindProperty("_effects").objectReferenceValue = effects;
            viewObject.FindProperty("_music").objectReferenceValue = music;
            viewObject.ApplyModifiedPropertiesWithoutUndo();

            root.SetActive(false);
            return view;
        }

        private static void AddClose(
            GameObject target, Graphic graphic, LaunchSettingsView view, Selectable.Transition transition)
        {
            var button = target.AddComponent<Button>();
            button.targetGraphic = graphic;
            button.transition = transition;
            UnityEventTools.AddPersistentListener(button.onClick, view.Close);
        }

        private static void NewLabel(string name, Transform parent, TMP_FontAsset font, string line, float size, float y)
        {
            var text = NewText(name, parent, font, new Ribbon(line, size));
            var rect = text.rectTransform;
            rect.sizeDelta = new Vector2(PanelWidth, size * 1.4f);
            rect.anchoredPosition = new Vector2(0f, y);
        }

        // The UI's stock slider, from 0 to 1, a little taller than stock for a thumb.
        private static Slider NewSlider(string name, Transform parent, float y)
        {
            var resources = new DefaultControls.Resources
            {
                standard = AssetDatabase.GetBuiltinExtraResource<Sprite>(StandardSpritePath),
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>(BackgroundSpritePath),
                knob = AssetDatabase.GetBuiltinExtraResource<Sprite>(KnobSpritePath),
            };
            var slider = DefaultControls.CreateSlider(resources).GetComponent<Slider>();
            slider.name = name;
            var rect = (RectTransform)slider.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(SliderWidth, SliderHeight);
            rect.anchoredPosition = new Vector2(0f, y);
            foreach (var child in slider.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = parent.gameObject.layer;
            }

            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.transform.Find("Background").GetComponent<Image>().color = TrackColor;
            slider.fillRect.GetComponent<Image>().color = FillColor;
            return slider;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        // The view with its line, ribbon and the writing on both of the ribbon's faces, on a root already made.
        private static LaunchBalloonView AddView(GameObject root, RectTransform balloon, Ribbon label)
        {
            var line = NewChild("Line", root.transform).AddComponent<SpringLineGraphic>();
            line.color = White;
            line.raycastTarget = false;

            var ribbon = NewChild("Ribbon", root.transform).AddComponent<ClothRibbonGraphic>();
            ribbon.material = AssetDatabase.LoadAssetAtPath<Material>(RibbonMaterialPath);
            ribbon.color = RibbonColor;
            ribbon.raycastTarget = false;
            var writing = ribbon.gameObject.AddComponent<ClothRibbonWriting>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var writingObject = new SerializedObject(writing);
            writingObject.FindProperty("_front").objectReferenceValue = NewText("Front", ribbon.transform, font, label);
            writingObject.FindProperty("_back").objectReferenceValue = NewText("Back", ribbon.transform, font, label);
            writingObject.ApplyModifiedPropertiesWithoutUndo();

            var view = root.AddComponent<LaunchBalloonView>();
            var viewObject = new SerializedObject(view);
            viewObject.FindProperty("_balloon").objectReferenceValue = balloon;
            viewObject.FindProperty("_line").objectReferenceValue = line;
            viewObject.FindProperty("_ribbon").objectReferenceValue = ribbon;
            viewObject.FindProperty("_writing").objectReferenceValue = writing;
            viewObject.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static void Stack(LaunchBalloonView view, int rank, params LaunchBalloonView[] others)
        {
            var viewObject = new SerializedObject(view);
            viewObject.FindProperty("_rank").intValue = rank;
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
                AddBuilt<LaunchSettingsView>(root, built);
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

        private static void AddBuilt<T>(GameObject root, HashSet<GameObject> built) where T : Component
        {
            foreach (var view in root.GetComponentsInChildren<T>(true))
            {
                built.Add(view.gameObject);
            }
        }

        // The copy is white, shaded by its glows.
        private static void Recolor(GameObject balloon)
        {
            DestroyLabel(balloon);
            foreach (var image in balloon.GetComponentsInChildren<Image>(true))
            {
                if (image.name is "Icon" or "BakedShadow")
                {
                    image.color = BodyColor;
                }
                else if (image.name.StartsWith("Specular"))
                {
                    image.color = Color.white;
                }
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
