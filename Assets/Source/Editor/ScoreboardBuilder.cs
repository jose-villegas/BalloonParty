using System.Collections.Generic;
using System.IO;
using BalloonParty.Game.Leaderboard;
using BalloonParty.Localization;
using Shared.Leaderboards;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using static BalloonParty.Editor.UiTheme;

namespace BalloonParty.Editor
{
    /// <summary>
    ///     Builds the scoreboard screen (<see cref="ScoreboardView" />) in the UI theme, from the settings menu's
    ///     pieces: the theme's dim over the screen, a card with "Scoreboard" on its plaque, one cream well holding a row
    ///     of two board tabs (World, chosen to start with, and the player's country, its flag beside its code, hidden
    ///     until the view shows it) and three time tabs (Today, This week, All time; All time chosen to start with)
    ///     over the board, and Done as the card's one green button. The board is a fixed height, so the card doesn't change size with what it shows:
    ///     a list of <see cref="Scoreboard.RowCount" /> rows (rank, name, and the level reached with its time, the
    ///     player's own on a pale band) with, under a line, the player's own row from below the list; or in the list's
    ///     place one line, with a green Sign in button under it. The dim and Done close it. It starts hidden. Every
    ///     fixed label gets its string-table key; the rows and the line are written by code.
    ///     <see cref="LaunchBalloonsBuilder" /> calls it for the launch screen, before the settings menu, so the menu
    ///     stays the launch canvas's last child.
    /// </summary>
    internal static class ScoreboardBuilder
    {
        private const string RootName = "Scoreboard";
        private const string FlagsFolder = "Assets/Sprites/UI/Flags";

        // The country tab's flag, 4:3, and the gap between it and the code beside it.
        private const float FlagHeight = 13f;
        private const float FlagGap = 3f;
        private const float CountryTextPadding = 3f;

        // Canvas units: a row is a line of small type, the board as tall as its rows and the pinned one.
        private const float RowHeight = 17f;
        private const float RowTextSize = 10f;
        private const float RowTextMinSize = 7f;
        private const float RowPadding = 4f;
        private const float RowGap = 3f;
        private const float RankWidth = 18f;
        private const float ReachedWidth = 76f;
        private const float DividerHeight = 1.5f;
        private const float DividerGap = 2f;
        private const float BoardHeight = (Scoreboard.RowCount + 1) * RowHeight + DividerHeight + DividerGap * 2f;
        private const float BandAlpha = 0.14f;
        private const float WellGap = 4f;

        // The line in the list's place, and the button under it.
        private const float StateTextHeight = 48f;
        private const float StateGap = 6f;
        private const float SignInWidth = 110f;
        private const float SignInLip = 2.5f;
        private const float SignInTextSize = 12f;

        internal static ScoreboardView Build(Transform canvas, Kit kit)
        {
            var root = Node(RootName, canvas);
            Stretch((RectTransform)root, 0f);
            var view = root.gameObject.AddComponent<ScoreboardView>();
            Backdrop(root, view);

            var panel = Card(root, kit);
            Plaque(panel, kit, "Scoreboard", LocalizationKeys.Scoreboard.Title);
            var well = Well(panel, kit, "Board");
            well.GetComponent<VerticalLayoutGroup>().spacing = WellGap;
            var boards = Boards(well, kit, view, out var countryTab, out var flag, out var codes);
            var tabs = Tabs(well, kit, view);

            var board = Node("Rows", well);
            Size(board.gameObject, -1f, BoardHeight);
            board.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var list = List(board, kit, out var rows, out var pinned, out var pinnedRow);
            var state = State(board, kit, view, out var stateText, out var signIn);

            SettingsMenuBuilder.Done(panel, kit, view.Close);
            TintFaces(panel);

            var fields = new SerializedObject(view);
            fields.FindProperty("_float").objectReferenceValue = Floats(root.gameObject);
            var tabsField = fields.FindProperty("_tabChosen");
            tabsField.arraySize = tabs.Length;
            for (var i = 0; i < tabs.Length; i++)
            {
                tabsField.GetArrayElementAtIndex(i).objectReferenceValue = tabs[i];
            }

            SetArray(fields.FindProperty("_boardChosen"), boards);
            fields.FindProperty("_countryTab").objectReferenceValue = countryTab;
            fields.FindProperty("_countryFlag").objectReferenceValue = flag;
            SetArray(fields.FindProperty("_countryCodes"), codes);
            SetArray(fields.FindProperty("_flags"), Flags());
            fields.FindProperty("_list").objectReferenceValue = list;
            var rowsField = fields.FindProperty("_rows");
            rowsField.arraySize = rows.Length;
            for (var i = 0; i < rows.Length; i++)
            {
                rowsField.GetArrayElementAtIndex(i).objectReferenceValue = rows[i];
            }

            fields.FindProperty("_pinned").objectReferenceValue = pinned;
            fields.FindProperty("_pinnedRow").objectReferenceValue = pinnedRow;
            fields.FindProperty("_state").objectReferenceValue = state;
            fields.FindProperty("_stateText").objectReferenceValue = stateText;
            fields.FindProperty("_signIn").objectReferenceValue = signIn;
            fields.ApplyModifiedPropertiesWithoutUndo();

            root.gameObject.SetActive(false);
            return view;
        }

        // The theme's dim over the whole screen. It takes every tap beside the card, so no balloon can be pressed
        // under the screen, and closes it.
        private static void Backdrop(Transform root, ScoreboardView view)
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

        // World, then the player's country, each pressing ChooseBoard with its own, in the order of LeaderboardRegion.
        // Returns each one's chosen look; World's is shown to start with. The country's tab starts hidden, World
        // taking the whole row, and its flag lies over both its looks, left of the middle, its code right of it.
        private static GameObject[] Boards(Transform well, Kit kit, ScoreboardView view, out GameObject countryTab,
            out Image flag, out TMP_Text[] codes)
        {
            var row = SettingsMenuBuilder.ChoiceRow(SettingsMenuBuilder.ChoiceColumn(well, "Boards"), "BoardRow");
            var world = SettingsMenuBuilder.Tab(row, kit, "World", "World");
            UnityEventTools.AddIntPersistentListener(world.Button.onClick, view.ChooseBoard, (int)LeaderboardRegion.World);
            Localize(world.Label, LocalizationKeys.Scoreboard.World);
            Localize(world.ChosenLabel, LocalizationKeys.Scoreboard.World);
            world.Chosen.SetActive(true);

            var country = SettingsMenuBuilder.Tab(row, kit, "Country", "BR");
            UnityEventTools.AddIntPersistentListener(country.Button.onClick, view.ChooseBoard,
                (int)LeaderboardRegion.Country);
            codes = new[] { country.Label, country.ChosenLabel };
            foreach (var code in codes)
            {
                Verbatim(code);
                code.alignment = TextAlignmentOptions.MidlineLeft;
                var rect = (RectTransform)code.transform;
                rect.anchorMin = new Vector2(0.5f, 0f);
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(FlagGap * 0.5f, CountryTextPadding);
                rect.offsetMax = new Vector2(-CountryTextPadding, -CountryTextPadding);
            }

            var flagNode = (RectTransform)Node("Flag", country.Button.transform);
            flagNode.anchorMin = flagNode.anchorMax = new Vector2(0.5f, 0.5f);
            flagNode.pivot = new Vector2(1f, 0.5f);
            flagNode.sizeDelta = new Vector2(FlagHeight * 4f / 3f, FlagHeight);
            flagNode.anchoredPosition = new Vector2(-FlagGap * 0.5f, 0f);
            flag = flagNode.gameObject.AddComponent<Image>();
            flag.raycastTarget = false;
            flag.preserveAspect = true;

            countryTab = country.Button.gameObject;
            countryTab.SetActive(false);
            return new[] { world.Chosen, country.Chosen };
        }

        // Every flag the flags tool made (Tools/art/make_flags.py), each named by its country's code.
        private static Sprite[] Flags()
        {
            var flags = new List<Sprite>();
            foreach (var file in Directory.GetFiles(FlagsFolder, "*.png"))
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(file.Replace('\\', '/'));
                if (sprite != null)
                {
                    flags.Add(sprite);
                }
            }

            return flags.ToArray();
        }

        private static void SetArray(SerializedProperty field, IReadOnlyList<Object> values)
        {
            field.arraySize = values.Count;
            for (var i = 0; i < values.Count; i++)
            {
                field.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        // A tab for each span, in the order of LeaderboardSpan, each pressing ChooseTab with its own. Returns each
        // one's chosen look, in that order; All time's is shown to start with.
        private static GameObject[] Tabs(Transform well, Kit kit, ScoreboardView view)
        {
            var row = SettingsMenuBuilder.ChoiceRow(SettingsMenuBuilder.ChoiceColumn(well, "Spans"), "SpanRow");
            var spans = new[]
            {
                (LeaderboardSpan.Today, "Today", LocalizationKeys.Scoreboard.Today),
                (LeaderboardSpan.Week, "This week", LocalizationKeys.Scoreboard.Week),
                (LeaderboardSpan.AllTime, "All time", LocalizationKeys.Scoreboard.AllTime),
            };
            var chosen = new GameObject[spans.Length];
            foreach (var (span, text, key) in spans)
            {
                var tab = SettingsMenuBuilder.Tab(row, kit, span.ToString(), text);
                UnityEventTools.AddIntPersistentListener(tab.Button.onClick, view.ChooseTab, (int)span);
                Localize(tab.Label, key);
                Localize(tab.ChosenLabel, key);
                tab.Chosen.SetActive(span == LeaderboardSpan.AllTime);
                chosen[(int)span] = tab.Chosen;
            }

            return chosen;
        }

        // The rows, top first, then the pinned row under its line. Stretched over the board, laid out from its top.
        private static GameObject List(Transform board, Kit kit, out ScoreboardRowView[] rows, out GameObject pinned,
            out ScoreboardRowView pinnedRow)
        {
            var list = Node("List", board);
            Stretch((RectTransform)list, 0f);
            var column = list.gameObject.AddComponent<VerticalLayoutGroup>();
            Column(column, TextAnchor.UpperCenter);
            column.childForceExpandWidth = true;

            rows = new ScoreboardRowView[Scoreboard.RowCount];
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = Row(list, kit, $"Row{i + 1}", (i + 1).ToString(), "Name", "Level 30 in 15:00");
            }

            var pinnedNode = Node("Pinned", list);
            var pinnedColumn = pinnedNode.gameObject.AddComponent<VerticalLayoutGroup>();
            pinnedColumn.spacing = DividerGap;
            pinnedColumn.padding = new RectOffset(0, 0, (int)DividerGap, 0);
            Column(pinnedColumn, TextAnchor.UpperCenter);
            pinnedColumn.childForceExpandWidth = true;
            var divider = Node("Divider", pinnedNode);
            Size(divider.gameObject, -1f, DividerHeight);
            Rounded(divider.gameObject.AddComponent<Image>(), kit.Flat, WellEdge, CornerFor(DividerHeight * 0.5f));
            divider.GetComponent<Image>().raycastTarget = false;
            pinnedRow = Row(pinnedNode, kit, "Player", "23", "You", "Level 6 in 12:34");
            pinned = pinnedNode.gameObject;
            pinned.SetActive(false);
            return list.gameObject;
        }

        // Rank, name and the level reached with its time, across the well, over a pale band shown on the player's own.
        private static ScoreboardRowView Row(Transform parent, Kit kit, string name, string rank, string player,
            string reached)
        {
            var node = Node(name, parent);
            Size(node.gameObject, -1f, RowHeight);
            var layout = node.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset((int)RowPadding, (int)RowPadding, 0, 0);
            layout.spacing = RowGap;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            var mine = Node("Mine", node);
            mine.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Stretch((RectTransform)mine, 0f);
            var band = mine.gameObject.AddComponent<Image>();
            Rounded(band, kit.Flat, new Color(Blue.r, Blue.g, Blue.b, BandAlpha), CornerFor(RowHeight * 0.5f));
            band.raycastTarget = false;
            mine.gameObject.SetActive(false);

            var rankLabel = RowText(node, kit, "Rank", rank, Graphite, TextAlignmentOptions.Right, RankWidth);
            Verbatim(rankLabel);
            var nameLabel = RowText(node, kit, "Name", player, Graphite, TextAlignmentOptions.Left, -1f);
            nameLabel.overflowMode = TextOverflowModes.Ellipsis;
            nameLabel.GetComponent<LayoutElement>().flexibleWidth = 1f;
            WrittenByCode(nameLabel);
            var reachedLabel = RowText(node, kit, "Reached", reached, Blue, TextAlignmentOptions.Right, ReachedWidth);
            WrittenByCode(reachedLabel);

            var view = node.gameObject.AddComponent<ScoreboardRowView>();
            var fields = new SerializedObject(view);
            fields.FindProperty("_rank").objectReferenceValue = rankLabel;
            fields.FindProperty("_name").objectReferenceValue = nameLabel;
            fields.FindProperty("_reached").objectReferenceValue = reachedLabel;
            fields.FindProperty("_mine").objectReferenceValue = mine.gameObject;
            fields.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // A row's text, shrinking to fit its width rather than spilling into the next.
        private static TMP_Text RowText(Transform row, Kit kit, string name, string text, Color color,
            TextAlignmentOptions alignment, float width)
        {
            var label = Label(row, name, text, kit.TitleFont, kit.Plain, RowTextSize, color);
            label.alignment = alignment;
            label.enableAutoSizing = true;
            label.fontSizeMin = RowTextMinSize;
            label.fontSizeMax = RowTextSize;
            Size(label.gameObject, width, RowHeight);
            return label;
        }

        // In the list's place: a line, wrapping, and the Sign in button under it, hidden but where signing in would
        // show the board. Stretched over the board, centred in it.
        private static GameObject State(Transform board, Kit kit, ScoreboardView view, out TMP_Text text,
            out GameObject signIn)
        {
            var state = Node("State", board);
            Stretch((RectTransform)state, 0f);
            var column = state.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = StateGap;
            Column(column, TextAnchor.MiddleCenter);
            column.childForceExpandWidth = false;

            text = Label(state, "Text", "Loading...", kit.TitleFont, kit.Plain, WellTextSize, Blue);
            text.textWrappingMode = TextWrappingModes.Normal;
            Size(text.gameObject, -1f, StateTextHeight);
            text.GetComponent<LayoutElement>().flexibleWidth = 1f;
            WrittenByCode(text);

            var node = Node("SignIn", state);
            Size(node.gameObject, SignInWidth, MinTouchHeight);

            // The button's own image only takes the taps; the layers draw it.
            var taps = node.gameObject.AddComponent<Image>();
            taps.color = Color.clear;
            var button = node.gameObject.AddComponent<Button>();
            PressSound(node.gameObject);
            button.targetGraphic = Layers(node, kit, Green, ButtonCorner, SignInLip);
            var label = Label(node, "Text", "Sign in", kit.TitleFont, kit.ButtonGreen, SignInTextSize, Color.white);
            Stretch((RectTransform)label.transform, 2f);
            label.enableAutoSizing = true;
            label.fontSizeMin = RowTextMinSize;
            label.fontSizeMax = SignInTextSize;
            Localize(label, LocalizationKeys.Scoreboard.SignIn);
            UnityEventTools.AddPersistentListener(button.onClick, view.SignIn);
            signIn = node.gameObject;
            signIn.SetActive(false);
            return state.gameObject;
        }
    }
}
