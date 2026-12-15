using System;
using System.Collections.Generic;
using BalloonParty.Game;
using BalloonParty.Localization;
using BalloonParty.Shared.Quality;
using BalloonParty.UI;
using Shared.Localization;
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
    ///     in a second well (its name over Auto, with Low, Medium and High in a row under it), the language in a
    ///     third (its name over the chosen language, in its own words, as a chosen tab) and Done as the card's one
    ///     green button. Pressing the language opens a list over the menu: a cream box, as a well is, of tabs for
    ///     Auto and every language, five rows tall, that scrolls and settles a row across its middle; the view makes
    ///     the rows from one hidden template. A slider is a groove in the well's edge colour filled in the theme's blue, with a small
    ///     green knob made as the buttons are; a choice's button is a pale blue tab, the chosen one green and made as
    ///     the buttons are. The dim and Done close the menu. With the run's actions, a row over Done holds Restart
    ///     level, in the plaque's vermilion, and Quit, in the theme's red for the heavy choice. It starts hidden, and
    ///     so does the language list.
    ///     Every button sounds as it is pressed (<see cref="UiTheme.PressSound" />), the dims too.
    ///     Every fixed label gets its string-table key (<see cref="UiTheme.Localize" />).
    ///     <see cref="LaunchBalloonsBuilder" /> calls it for the launch screen, as the launch canvas's last child,
    ///     and <see cref="GameSettingsBuilder" /> for the game's, with the run's actions. Its tabs and Done are
    ///     <see cref="ScoreboardBuilder" />'s too.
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

        // The language list: a well's width, five rows tall, its rows inset from its edge. The content's ends are
        // half a gap from its first and last rows, so the list rests on them with no empty space above or below.
        private const float ListWidth = PanelWidth - 28f;
        private const int ListRows = 5;
        private const float ListInset = 6f;
        private const float ListSidePad = 4f;
        private const float ListFade = 8f;
        private const float ListViewportHeight = ListRows * ChoiceHeight + (ListRows - 1) * ChoiceGap;
        private const float ListEndPad = ChoiceGap * 0.5f;

        internal static SettingsMenuView Build(Transform canvas, Kit kit, bool withRunActions)
        {
            var root = Node(RootName, canvas);
            Stretch((RectTransform)root, 0f);
            var view = root.gameObject.AddComponent<SettingsMenuView>();
            Backdrop(root, view);

            var panel = Card(root, kit);
            Plaque(panel, kit, "Settings", LocalizationKeys.Settings.Title);
            var well = Well(panel, kit, "Volumes");
            well.GetComponent<VerticalLayoutGroup>().spacing = SettingGap;
            var effects = Setting(well, kit, "Effects", "Sound effects", LocalizationKeys.Settings.Effects,
                view.EffectsChanged);
            var music = Setting(well, kit, "Music", "Music", LocalizationKeys.Settings.Music, view.MusicChanged);
            var vibration = Setting(well, kit, "Vibration", "Vibration", LocalizationKeys.Settings.Vibration,
                view.VibrationChanged);
            var graphics = ChoiceWell(panel, kit, "Graphics", "Quality", QualityChoices(), view.ChooseQuality);
            var languageLabels = LanguageWell(panel, kit, view);
            var languageList = LanguageList(root, kit, view);
            if (withRunActions)
            {
                RunActions(panel, kit, view);
            }

            Done(panel, kit, view.Close);
            TintFaces(panel);

            var fields = new SerializedObject(view);
            fields.FindProperty("_float").objectReferenceValue = Floats(root.gameObject);
            fields.FindProperty("_effects").objectReferenceValue = effects;
            fields.FindProperty("_music").objectReferenceValue = music;
            fields.FindProperty("_vibration").objectReferenceValue = vibration;
            var vibrationParts = fields.FindProperty("_vibrationParts");
            vibrationParts.arraySize = 2;
            vibrationParts.GetArrayElementAtIndex(0).objectReferenceValue = well.Find("VibrationLabel").gameObject;
            vibrationParts.GetArrayElementAtIndex(1).objectReferenceValue = vibration.gameObject;
            fields.FindProperty("_qualityCaption").objectReferenceValue = graphics.Caption;
            SetChosen(fields.FindProperty("_qualityChosen"), graphics.Chosen);
            var labelsField = fields.FindProperty("_languageLabels");
            labelsField.arraySize = languageLabels.Length;
            for (var i = 0; i < languageLabels.Length; i++)
            {
                labelsField.GetArrayElementAtIndex(i).objectReferenceValue = languageLabels[i];
            }

            fields.FindProperty("_languageList").objectReferenceValue = languageList.List;
            fields.FindProperty("_languageCarousel").objectReferenceValue = languageList.Carousel;
            fields.FindProperty("_languageOption").objectReferenceValue = languageList.Option;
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
            PressSound(dim.gameObject);
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            UnityEventTools.AddPersistentListener(button.onClick, view.Close);
        }

        // A setting's name in the well's blue, over its slider.
        private static Slider Setting(Transform well, Kit kit, string name, string title, string key,
            UnityAction<float> changed)
        {
            Localize(Label(well, name + "Label", title, kit.TitleFont, kit.Plain, WellTextSize, Blue), key);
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

        // Auto, then the three qualities, each with its name's key.
        private static Choice[] QualityChoices()
        {
            var qualities = (GraphicsQuality[])Enum.GetValues(typeof(GraphicsQuality));
            var choices = new Choice[qualities.Length + 1];
            choices[0] = new Choice("Auto", "Auto", LocalizationKeys.Settings.Auto);
            foreach (var quality in qualities)
            {
                choices[(int)quality + 1] = new Choice(quality.ToString(), quality.ToString(),
                    LocalizationKeys.Settings.Quality(quality));
            }

            return choices;
        }

        // A well with its name over a button for each choice. The view writes what Auto gives the device into the
        // name from the tables, which may not fit the well at full size.
        private static ChoiceWellParts ChoiceWell(Transform panel, Kit kit, string name, string rowName,
            IReadOnlyList<Choice> choices, UnityAction<int> choose)
        {
            var well = Well(panel, kit, name);
            well.GetComponent<VerticalLayoutGroup>().spacing = SettingGap + ChoiceGap;
            var caption = Label(well, name + "Label", name, kit.TitleFont, kit.Plain, WellTextSize, Blue);
            caption.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            caption.enableAutoSizing = true;
            caption.fontSizeMin = ChoiceTextMinSize;
            caption.fontSizeMax = WellTextSize;
            WrittenByCode(caption);
            return new ChoiceWellParts(caption, ChoiceRows(well, kit, rowName, choices, choose));
        }

        // A button for each choice: Auto across the well, the rest in a row under it (four in one row leave
        // "Medium" too narrow to read). Returns each one's chosen look, in the choices' order, which the view shows
        // on the chosen one; Auto's is shown to start with.
        private static GameObject[] ChoiceRows(Transform well, Kit kit, string rowName, IReadOnlyList<Choice> choices,
            UnityAction<int> choose)
        {
            var rows = ChoiceColumn(well, rowName);
            var autoRow = ChoiceRow(rows, "AutoRow");
            var choiceRow = ChoiceRow(rows, rowName + "Row");
            var chosen = new GameObject[choices.Count];
            for (var i = 0; i < choices.Count; i++)
            {
                chosen[i] = ChoiceButton(i == 0 ? autoRow : choiceRow, kit, choices[i], i, choose);
            }

            return chosen;
        }

        internal static Transform ChoiceColumn(Transform well, string rowName)
        {
            var rows = Node(rowName + "Buttons", well);
            rows.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var column = rows.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = ChoiceGap;
            Column(column, TextAnchor.MiddleCenter);
            column.childForceExpandWidth = true;
            return rows;
        }

        internal static Transform ChoiceRow(Transform rows, string name)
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
        private static GameObject ChoiceButton(Transform row, Kit kit, Choice choice, int index,
            UnityAction<int> choose)
        {
            var parts = Tab(row, kit, choice.Name, choice.Text);
            UnityEventTools.AddIntPersistentListener(parts.Button.onClick, choose, index);
            Localize(parts.Label, choice.Key);
            Localize(parts.ChosenLabel, choice.Key);
            parts.Chosen.SetActive(index == 0);
            return parts.Chosen;
        }

        // The language's name as the chosen tab under the well's name; pressing it opens the list. Returns the name's
        // labels, which the view writes.
        private static TMP_Text[] LanguageWell(Transform panel, Kit kit, SettingsMenuView view)
        {
            var well = Well(panel, kit, "Language");
            well.GetComponent<VerticalLayoutGroup>().spacing = SettingGap + ChoiceGap;
            var caption = Label(well, "LanguageLabel", "Language", kit.TitleFont, kit.Plain, WellTextSize, Blue);
            Localize(caption, LocalizationKeys.Settings.Language);

            var row = ChoiceRow(ChoiceColumn(well, "Language"), "LanguagePicker");
            var current = Tab(row, kit, "Current", "Auto: English");
            UnityEventTools.AddPersistentListener(current.Button.onClick, view.OpenLanguages);
            WrittenByCode(current.Label);
            WrittenByCode(current.ChosenLabel);
            current.Chosen.SetActive(true);
            return new[] { current.Label, current.ChosenLabel };
        }

        // Over the whole menu: the theme's dim, which closes the list, under a cream box in the screen's middle whose
        // viewport scrolls a column of tabs, one per choice, settling a row across its middle. The column holds one
        // hidden tab, the template the view copies.
        private static LanguageListParts LanguageList(Transform root, Kit kit, SettingsMenuView view)
        {
            var list = Node("LanguageList", root);
            Stretch((RectTransform)list, 0f);
            var dim = Node("Backdrop", list);
            Stretch((RectTransform)dim, 0f);
            var dimImage = dim.gameObject.AddComponent<Image>();
            dimImage.color = Dim;
            var dimButton = dim.gameObject.AddComponent<Button>();
            PressSound(dim.gameObject);
            dimButton.targetGraphic = dimImage;
            dimButton.transition = Selectable.Transition.None;
            UnityEventTools.AddPersistentListener(dimButton.onClick, view.CloseLanguages);

            var box = (RectTransform)Node("Box", list);
            box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f);
            box.pivot = new Vector2(0.5f, 0.5f);
            box.anchoredPosition = Vector2.zero;
            box.sizeDelta = new Vector2(ListWidth, ListViewportHeight + ListInset * 2f);
            Layer(box, "Face", kit.Flat, Cream, WellCorner, 0f, default, 1.5f);
            Layer(box, "Edge", kit.Flat, WellEdge, WellCorner, 0f);

            var viewport = (RectTransform)Node("Viewport", box);
            Stretch(viewport, ListInset);

            // Clear, it only takes the drags between rows.
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, (int)ListFade);

            var content = (RectTransform)Node("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var column = content.gameObject.AddComponent<VerticalLayoutGroup>();
            var sidePad = (int)ListSidePad;
            var endPad = Mathf.RoundToInt(ListEndPad);
            column.padding = new RectOffset(sidePad, sidePad, endPad, endPad);
            column.spacing = ChoiceGap;
            Column(column, TextAnchor.UpperCenter);
            column.childForceExpandWidth = true;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var tab = Tab(content, kit, "Option", "English");
            Size(tab.Button.gameObject, -1f, ChoiceHeight);
            WrittenByCode(tab.Label);
            WrittenByCode(tab.ChosenLabel);
            var option = tab.Button.gameObject.AddComponent<LanguageOptionView>();
            var optionFields = new SerializedObject(option);
            optionFields.FindProperty("_button").objectReferenceValue = tab.Button;
            optionFields.FindProperty("_label").objectReferenceValue = tab.Label;
            optionFields.FindProperty("_chosen").objectReferenceValue = tab.Chosen;
            optionFields.FindProperty("_chosenLabel").objectReferenceValue = tab.ChosenLabel;
            optionFields.ApplyModifiedPropertiesWithoutUndo();
            tab.Button.gameObject.SetActive(false);

            var scroll = box.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            var carousel = box.gameObject.AddComponent<CarouselSnap>();
            var carouselFields = new SerializedObject(carousel);
            carouselFields.FindProperty("scroll").objectReferenceValue = scroll;
            carouselFields.ApplyModifiedPropertiesWithoutUndo();

            list.gameObject.SetActive(false);
            return new LanguageListParts(Floats(list.gameObject, box, box), carousel, option);
        }

        // A pale tab with its text in the well's blue, and its chosen look over it, hidden: the green of the buttons
        // with the text in white.
        internal static TabParts Tab(Transform row, Kit kit, string name, string text)
        {
            var node = Node(name, row);
            node.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var tab = node.gameObject.AddComponent<Image>();
            Rounded(tab, kit.Flat, new Color(Blue.r, Blue.g, Blue.b, ChoiceTabAlpha), CornerFor(ChoiceCorner));
            var button = node.gameObject.AddComponent<Button>();
            PressSound(node.gameObject);
            button.targetGraphic = tab;
            var label = ChoiceText(node, kit, text, kit.Plain, Blue);

            var chosen = Node("Chosen", node);
            Stretch((RectTransform)chosen, 0f);
            Layers(chosen, kit, Green, CornerFor(ChoiceCorner), ChoiceLip);
            foreach (var image in chosen.GetComponentsInChildren<Image>(true))
            {
                image.raycastTarget = false;
            }

            var chosenLabel = ChoiceText(chosen, kit, text, kit.ButtonGreen, Color.white);
            chosen.gameObject.SetActive(false);
            return new TabParts(button, label, chosen.gameObject, chosenLabel);
        }

        private static void SetChosen(SerializedProperty field, IReadOnlyList<GameObject> chosen)
        {
            field.arraySize = chosen.Count;
            for (var i = 0; i < chosen.Count; i++)
            {
                field.GetArrayElementAtIndex(i).objectReferenceValue = chosen[i];
            }
        }

        private static TMP_Text ChoiceText(Transform parent, Kit kit, string text, Material material, Color color)
        {
            var label = Label(parent, "Text", text, kit.TitleFont, material, ChoiceTextSize, color);
            ChoiceLabel(label);
            return label;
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
            Action(row, kit, "RestartLevel", "Restart", LocalizationKeys.Settings.Restart, Vermilion, kit.Title,
                view.RestartLevel);
            Action(row, kit, "Quit", "Quit", LocalizationKeys.Settings.Quit, Danger, kit.ButtonRed, view.Quit);
        }

        private static void Action(Transform row, Kit kit, string name, string text, string key, Palette palette,
            Material labelMaterial, UnityAction pressed)
        {
            var node = Node(name, row);
            node.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // The button's own image only takes the taps; the layers draw it.
            var taps = node.gameObject.AddComponent<Image>();
            taps.color = Color.clear;
            var button = node.gameObject.AddComponent<Button>();
            PressSound(node.gameObject);
            button.targetGraphic = Layers(node, kit, palette, ButtonCorner, ActionLip);
            var label = Label(node, "Text", text, kit.TitleFont, labelMaterial, ActionTextSize, Color.white);
            ChoiceLabel(label);
            label.fontSizeMax = ActionTextSize;
            Localize(label, key);
            UnityEventTools.AddPersistentListener(button.onClick, pressed);
        }

        // The card's one green button, which closes it.
        internal static void Done(Transform panel, Kit kit, UnityAction close)
        {
            var node = Node("Done", panel);

            // The button's own image only takes the taps; the layers draw it.
            var taps = node.gameObject.AddComponent<Image>();
            taps.color = Color.clear;
            var button = node.gameObject.AddComponent<Button>();
            PressSound(node.gameObject);
            button.targetGraphic = PrimaryButton(node, kit);
            var label = Node("Text", node).gameObject.AddComponent<TextMeshProUGUI>();
            StylePrimaryLabel(label, "Done", kit);
            Localize(label, LocalizationKeys.Settings.Done);
            Stretch((RectTransform)label.transform, 0f);
            UnityEventTools.AddPersistentListener(button.onClick, close);
        }

        // A choice's button: its object's name, its authored (English) text and its string-table key.
        private readonly struct Choice
        {
            internal readonly string Name;
            internal readonly string Text;
            internal readonly string Key;

            internal Choice(string name, string text, string key)
            {
                Name = name;
                Text = text;
                Key = key;
            }
        }

        // A tab's pieces: its button and label, and its chosen look with that look's label.
        internal readonly struct TabParts
        {
            internal readonly Button Button;
            internal readonly TMP_Text Label;
            internal readonly GameObject Chosen;
            internal readonly TMP_Text ChosenLabel;

            internal TabParts(Button button, TMP_Text label, GameObject chosen, TMP_Text chosenLabel)
            {
                Button = button;
                Label = label;
                Chosen = chosen;
                ChosenLabel = chosenLabel;
            }
        }

        // What the language list gives the view: the list to show, its carousel and its template row.
        private readonly struct LanguageListParts
        {
            internal readonly PopupFloat List;
            internal readonly CarouselSnap Carousel;
            internal readonly LanguageOptionView Option;

            internal LanguageListParts(PopupFloat list, CarouselSnap carousel, LanguageOptionView option)
            {
                List = list;
                Carousel = carousel;
                Option = option;
            }
        }

        // What a choice well gives the view: its name, which the view writes Auto's pick into, and each choice's
        // chosen look.
        private readonly struct ChoiceWellParts
        {
            internal readonly TMP_Text Caption;
            internal readonly GameObject[] Chosen;

            internal ChoiceWellParts(TMP_Text caption, GameObject[] chosen)
            {
                Caption = caption;
                Chosen = chosen;
            }
        }
    }
}
