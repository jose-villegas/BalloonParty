using BalloonParty.Game;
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
    ///     Builds the launch screen's settings menu (<see cref="LaunchSettingsView" />) in the UI theme, from the
    ///     same pieces as the game-over screen (<see cref="UiTheme" />): the theme's dim over the screen, a card
    ///     with "Settings" on its plaque, the two volumes in a cream well (each its name over a slider) and Done as
    ///     the card's one green button. A slider is a groove in the well's edge colour filled in the theme's blue,
    ///     with a small green knob made as the buttons are. The dim and Done close the menu. It starts hidden.
    ///     <see cref="LaunchBalloonsBuilder" /> calls it as the launch canvas's last child, over everything.
    /// </summary>
    internal static class LaunchSettingsMenuBuilder
    {
        private const string RootName = "SettingsMenu";

        // Canvas units: a slider is tall enough for a thumb, its groove thin, its knob round.
        private const float SliderHeight = 24f;
        private const float GrooveHeight = 8f;
        private const float KnobRadius = 10f;
        private const float KnobLip = 2.5f;

        // Between a setting's name and its slider, and between one setting and the next.
        private const float SettingGap = 2f;

        internal static LaunchSettingsView Build(Transform canvas, Kit kit)
        {
            var root = Node(RootName, canvas);
            Stretch((RectTransform)root, 0f);
            var view = root.gameObject.AddComponent<LaunchSettingsView>();
            Backdrop(root, view);

            var panel = Card(root, kit);
            Plaque(panel, kit, "Settings");
            var well = Well(panel, kit, "Volumes");
            well.GetComponent<VerticalLayoutGroup>().spacing = SettingGap;
            var effects = Setting(well, kit, "Effects", "Sound effects", view.EffectsChanged);
            var music = Setting(well, kit, "Music", "Music", view.MusicChanged);
            Done(panel, kit, view);
            TintFaces(panel);

            var fields = new SerializedObject(view);
            fields.FindProperty("_effects").objectReferenceValue = effects;
            fields.FindProperty("_music").objectReferenceValue = music;
            fields.ApplyModifiedPropertiesWithoutUndo();

            root.gameObject.SetActive(false);
            return view;
        }

        // The theme's dim over the whole screen. It takes every tap beside the card, so no balloon can be pressed
        // under the menu, and closes it.
        private static void Backdrop(Transform root, LaunchSettingsView view)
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

        private static void Done(Transform panel, Kit kit, LaunchSettingsView view)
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
