using System;
using BalloonParty.Game;
using BalloonParty.Shared.Quality;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static BalloonParty.Editor.UiTheme;

namespace BalloonParty.Editor
{
    /// <summary>
    ///     Builds a settings menu (<see cref="SettingsMenuView" />) in the UI theme, from the
    ///     same pieces as the game-over screen (<see cref="UiTheme" />): the theme's dim over the screen, a card
    ///     with "Settings" on its plaque, the two volumes in a cream well (each its name over a slider), the graphics
    ///     in a second well (its name over Auto, with Low, Medium and High in a row under it) and Done as the card's
    ///     one green button. A slider is a groove in the well's edge colour filled in the theme's blue, with a small
    ///     green knob made as the buttons are; a graphics button is a pale blue tab, the chosen one green and made as
    ///     the buttons are. The dim and Done close the menu. With the run's actions, a row over Done holds Restart
    ///     level, in the plaque's vermilion, and Quit, in the theme's red for the heavy choice. It starts hidden.
    ///     <see cref="LaunchBalloonsBuilder" /> calls it for the launch screen, as the launch canvas's last child,
    ///     and <see cref="GameSettingsBuilder" /> for the game's, with the run's actions.
    /// </summary>
    internal static class SettingsMenuBuilder
    {
        private const string RootName = "SettingsMenu";

        // Canvas units: a slider is tall enough for a thumb, its groove thin, its knob round.
        private const float SliderHeight = 24f;
        private const float GrooveHeight = 8f;
        private const float KnobRadius = 10f;
        private const float KnobLip = 2.5f;

        // Between a setting's name and its slider, and between one setting and the next.
        private const float SettingGap = 2f;

        // A graphics button: as tall as a thumb needs, its label shrinking to fit the row's quarter of the well.
        private const float ChoiceHeight = 27f;
        private const float ChoiceGap = 4f;
        private const float ChoiceCorner = 5f;
        private const float ChoiceLip = 2f;
        private const float ChoiceTextSize = 11f;
        private const float ChoiceTextMinSize = 7f;
        private const float ChoicePadding = 2f;
        private const float ChoiceTabAlpha = 0.14f;

        // The run's actions: two to a row, each the game-over screen's secondary button.
        private const float ActionGap = 6f;
        private const float ActionLip = 2.5f;
        private const float ActionTextSize = 10f;

        internal static SettingsMenuView Build(Transform canvas, Kit kit, bool withRunActions)
        {
            var root = Node(RootName, canvas);
            Stretch((RectTransform)root, 0f);
            var view = root.gameObject.AddComponent<SettingsMenuView>();
            Backdrop(root, view);

            var panel = Card(root, kit);
            Plaque(panel, kit, "Settings");
            var well = Well(panel, kit, "Volumes");
            well.GetComponent<VerticalLayoutGroup>().spacing = SettingGap;
            var effects = Setting(well, kit, "Effects", "Sound effects", view.EffectsChanged);
            var music = Setting(well, kit, "Music", "Music", view.MusicChanged);
            var graphics = Well(panel, kit, "Graphics");
            graphics.GetComponent<VerticalLayoutGroup>().spacing = SettingGap + ChoiceGap;
            var caption = Label(graphics, "GraphicsLabel", "Graphics", kit.TitleFont, kit.Plain, WellTextSize, Blue);

            // The view writes what Auto gives the device into it, which may not fit the well at full size.
            caption.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            caption.enableAutoSizing = true;
            caption.fontSizeMin = ChoiceTextMinSize;
            caption.fontSizeMax = WellTextSize;
            var chosen = QualityRow(graphics, kit, view);
            if (withRunActions)
            {
                RunActions(panel, kit, view);
            }

            Done(panel, kit, view);
            TintFaces(panel);

            var fields = new SerializedObject(view);
            fields.FindProperty("_effects").objectReferenceValue = effects;
            fields.FindProperty("_music").objectReferenceValue = music;
            fields.FindProperty("_qualityCaption").objectReferenceValue = caption;
            var chosenField = fields.FindProperty("_qualityChosen");
            chosenField.arraySize = chosen.Length;
            for (var i = 0; i < chosen.Length; i++)
            {
                chosenField.GetArrayElementAtIndex(i).objectReferenceValue = chosen[i];
            }
            fields.ApplyModifiedPropertiesWithoutUndo();

            root.gameObject.SetActive(false);
            return view;
        }

        // The theme's dim over the whole screen. It takes every tap beside the card, so no balloon can be pressed
        // under the menu, and closes it.
        private static void Backdrop(Transform root, SettingsMenuView view)
        {
            var dim = Node("Backdrop", root);
            Stretch((RectTransform)dim, 0f);
            var image = dim.gameObject.AddComponent<Image>();
            image.color = Dim;
            var button = dim.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            UnityEventTools.AddPersistentListener(button.onClick, view.Close);
        }

        // A setting's name in the well's blue, over its slider.
        private static Slider Setting(Transform well, Kit kit, string name, string title, UnityAction<float> changed)
        {
            Label(well, name + "Label", title, kit.TitleFont, kit.Plain, WellTextSize, Blue);
            var slider = NewSlider(well, kit, name);
            UnityEventTools.AddPersistentListener(slider.onValueChanged, changed);
            return slider;
        }

        // From 0 to 1, full to start with. The fill and the knob run inset by the knob's radius, so the knob's
        // centre is the value and it never hangs past the groove's ends.
        private static Slider NewSlider(Transform parent, Kit kit, string name)
        {
            var node = Node(name, parent);
            Size(node.gameObject, -1f, SliderHeight);

            // The well's column doesn't stretch its children, and a slider wants no width of its own: without
            // this it would be laid out zero wide, its knob alone in the middle.
            node.GetComponent<LayoutElement>().flexibleWidth = 1f;

            // The slider's own image only takes the drags; the layers draw it.
            var taps = node.gameObject.AddComponent<Image>();
            taps.color = Color.clear;
            var slider = node.gameObject.AddComponent<Slider>();

            var groove = Band(node, "Groove", 0f, GrooveHeight * 0.5f);
            Rounded(groove.gameObject.AddComponent<Image>(), kit.Flat, WellEdge, CornerFor(GrooveHeight * 0.5f));
            groove.GetComponent<Image>().raycastTarget = false;

            var fillArea = Band(node, "Fill Area", KnobRadius, GrooveHeight * 0.5f);
            var fill = (RectTransform)Node("Fill", fillArea);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = new Vector2(-KnobRadius, 0f);
            fill.offsetMax = new Vector2(KnobRadius, 0f);
            var fillImage = fill.gameObject.AddComponent<Image>();
            Rounded(fillImage, kit.Flat, Blue, CornerFor(GrooveHeight * 0.5f));
            fillImage.raycastTarget = false;

            var knobArea = Band(node, "Handle Slide Area", KnobRadius, KnobRadius);
            var knob = (RectTransform)Node("Handle", knobArea);
            knob.anchorMin = Vector2.zero;
            knob.anchorMax = Vector2.up;
            knob.sizeDelta = new Vector2(KnobRadius * 2f, 0f);

            slider.fillRect = fill;
            slider.handleRect = knob;
            slider.targetGraphic = Layers(knob, kit, Green, CornerFor(KnobRadius), KnobLip);
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        // A button for each graphics choice: Auto across the well, the three qualities in a row under it (four in
        // one row leave "Medium" too narrow to read). Returns each one's chosen look, in the choices' order, which
        // the view shows on the chosen one; Auto's is shown to start with.
        private static GameObject[] QualityRow(Transform well, Kit kit, SettingsMenuView view)
        {
            var rows = Node("QualityButtons", well);
            rows.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var column = rows.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = ChoiceGap;
            Column(column, TextAnchor.MiddleCenter);
            column.childForceExpandWidth = true;

            var autoRow = ChoiceRow(rows, "AutoRow");
            var qualityRow = ChoiceRow(rows, "QualityRow");
            var choices = (GraphicsQualityChoice[])Enum.GetValues(typeof(GraphicsQualityChoice));
            var chosen = new GameObject[choices.Length];
            foreach (var choice in choices)
            {
                var row = choice == GraphicsQualityChoice.Auto ? autoRow : qualityRow;
                chosen[(int)choice] = QualityButton(row, kit, view, choice);
            }

            return chosen;
        }

        private static Transform ChoiceRow(Transform rows, string name)
        {
            var row = Node(name, rows);
            Size(row.gameObject, -1f, ChoiceHeight);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = ChoiceGap;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return row;
        }

        // A pale tab with its name in the well's blue; chosen, the green of the buttons over it with its name in white.
        private static GameObject QualityButton(Transform row, Kit kit, SettingsMenuView view,
            GraphicsQualityChoice choice)
        {
            var node = Node(choice.ToString(), row);
            node.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var tab = node.gameObject.AddComponent<Image>();
            Rounded(tab, kit.Flat, new Color(Blue.r, Blue.g, Blue.b, ChoiceTabAlpha), CornerFor(ChoiceCorner));
            var button = node.gameObject.AddComponent<Button>();
            button.targetGraphic = tab;
            UnityEventTools.AddIntPersistentListener(button.onClick, view.ChooseQuality, (int)choice);
            ChoiceLabel(Label(node, "Text", choice.ToString(), kit.TitleFont, kit.Plain, ChoiceTextSize, Blue));

            var chosen = Node("Chosen", node);
            Stretch((RectTransform)chosen, 0f);
            Layers(chosen, kit, Green, CornerFor(ChoiceCorner), ChoiceLip);
            foreach (var image in chosen.GetComponentsInChildren<Image>(true))
            {
                image.raycastTarget = false;
            }

            ChoiceLabel(Label(chosen, "Text", choice.ToString(), kit.TitleFont, kit.ButtonGreen, ChoiceTextSize,
                Color.white));
            chosen.gameObject.SetActive(choice == GraphicsQualityChoice.Auto);
            return chosen.gameObject;
        }

        // Over the whole button, shrinking a long name ("Medium") to fit a narrow one rather than spilling out.
        private static void ChoiceLabel(TMP_Text label)
        {
            Stretch((RectTransform)label.transform, ChoicePadding);
            label.enableAutoSizing = true;
            label.fontSizeMin = ChoiceTextMinSize;
            label.fontSizeMax = ChoiceTextSize;
        }

        // A band across the slider's middle, inset from its ends, half this tall.
        private static RectTransform Band(Transform slider, string name, float inset, float halfHeight)
        {
            var band = (RectTransform)Node(name, slider);
            band.anchorMin = new Vector2(0f, 0.5f);
            band.anchorMax = new Vector2(1f, 0.5f);
            band.pivot = new Vector2(0.5f, 0.5f);
            band.offsetMin = new Vector2(inset, -halfHeight);
            band.offsetMax = new Vector2(-inset, halfHeight);
            return band;
        }

        private static void RunActions(Transform panel, Kit kit, SettingsMenuView view)
        {
            var row = Node("RunActions", panel);
            Size(row.gameObject, -1f, MinTouchHeight);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = ActionGap;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            Action(row, kit, "RestartLevel", "Restart level", Vermilion, kit.Title, view.RestartLevel);
            Action(row, kit, "Quit", "Quit", Danger, kit.ButtonRed, view.Quit);
        }

        private static void Action(Transform row, Kit kit, string name, string text, Palette palette,
            Material labelMaterial, UnityAction pressed)
        {
            var node = Node(name, row);
            node.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // The button's own image only takes the taps; the layers draw it.
            var taps = node.gameObject.AddComponent<Image>();
            taps.color = Color.clear;
            var button = node.gameObject.AddComponent<Button>();
            button.targetGraphic = Layers(node, kit, palette, ButtonCorner, ActionLip);
            var label = Label(node, "Text", text, kit.TitleFont, labelMaterial, ActionTextSize, Color.white);
            ChoiceLabel(label);
            label.fontSizeMax = ActionTextSize;
            UnityEventTools.AddPersistentListener(button.onClick, pressed);
        }

        private static void Done(Transform panel, Kit kit, SettingsMenuView view)
        {
            var node = Node("Done", panel);

            // The button's own image only takes the taps; the layers draw it.
            var taps = node.gameObject.AddComponent<Image>();
            taps.color = Color.clear;
            var button = node.gameObject.AddComponent<Button>();
            button.targetGraphic = PrimaryButton(node, kit);
            var label = Node("Text", node).gameObject.AddComponent<TextMeshProUGUI>();
            StylePrimaryLabel(label, "Done", kit);
            Stretch((RectTransform)label.transform, 0f);
            UnityEventTools.AddPersistentListener(button.onClick, view.Close);
        }
    }
}
