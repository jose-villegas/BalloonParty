using System.Collections.Generic;
using BalloonParty.Localization;
using BalloonParty.UI;
using BalloonParty.UI.CardReveal;
using BalloonParty.UI.GameOver;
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
    ///     Rebuilds the game-over screen in the UI theme (<see cref="UiTheme" />, "glossy balloon": layered buttons
    ///     and panels that carry the balloons' specular, see <c>UI/GameOver/README.md</c>). It makes a card sized to
    ///     its content with the title on a plaque across its top edge, the result in a cream well, the two
    ///     ways to retry side by side in a box headed "Retry" (the free one in green, the one with a bonus in plum, each
    ///     with what it costs pinned across its top edge: hearts or the ad mark), and under them Start Over, a red button smaller than they are (it throws the
    ///     run away), beside Quit, in vermilion, back to the launch screen. The Retry and bonus retry buttons are
    ///     kept and moved in, so their clicks and sounds survive. The prefab is a variant of <c>Popup.prefab</c>,
    ///     whose own Restart button can't move, so the builder replaces it with a copy of its components and the
    ///     same click, and makes Quit the same way; it removes the rest of the old panel. Running it again rebuilds the screen the same way. Edges are
    ///     soft (outlines are glows), the speculars run along each shape's rim toward the time-of-day light
    ///     (<see cref="TimeOfDaySpecular"/>) and the faces take a little of its tint.
    /// </summary>
    internal static class GameOverLayoutBuilder
    {
        private const string MenuPath = "Tools/BalloonParty/Game Over/Rebuild Layout";
        private const string DialogTitle = "Game-over layout";
        private const string PrefabPath = "Assets/Prefabs/GameOver/UI/GameOver.prefab";
        private const string HostPrefabPath = "Assets/Prefabs/Game/GameCanvas.prefab";
        private const string LooseBonusName = "BonusRetry";
        private const float LeaveGap = 6f;
        private const float LeaveTextSize = 10f;
        private const float RetryTitleSize = 15f;

        [MenuItem(MenuPath)]
        private static void BuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog(DialogTitle,
                    $"Rebuild the panel of {PrefabPath}? Hand edits to it are lost; the buttons' clicks are kept.",
                    "Rebuild", "Cancel"))
            {
                return;
            }

            var error = Build();
            if (error != null)
            {
                EditorUtility.DisplayDialog(DialogTitle, error, "OK");
            }
        }

        /// <summary>Rebuilds and saves the prefab; returns an error to show, or null on success.</summary>
        internal static string Build()
        {
            var kit = Kit.Load();
            if (kit == null)
            {
                return "A sprite or font the layout uses wasn't found; see GameOverLayoutBuilder's paths.";
            }

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var error = Rebuild(root, kit);
                if (error != null)
                {
                    return error;
                }

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            ClearHostOverrides();
            AssetDatabase.SaveAssets();
            Debug.Log($"[{DialogTitle}] Rebuilt the panel of {PrefabPath}.");
            return null;
        }

        // The canvas holding the screen keeps overrides of its children's rects (layout writes them); left in
        // place, they pin kept labels where the old layout had them.
        private static void ClearHostOverrides()
        {
            var host = PrefabUtility.LoadPrefabContents(HostPrefabPath);
            try
            {
                foreach (var screen in host.GetComponentsInChildren<GameOverScreen>(true))
                {
                    var instance = PrefabUtility.GetNearestPrefabInstanceRoot(screen.gameObject);
                    if (instance == null)
                    {
                        continue;
                    }

                    foreach (var change in PrefabUtility.GetObjectOverrides(instance))
                    {
                        if (change.instanceObject is RectTransform rect && rect != instance.transform)
                        {
                            change.Revert(InteractionMode.AutomatedAction);
                        }
                    }

                    PrefabUtility.RemoveUnusedOverrides(new[] { instance }, InteractionMode.AutomatedAction);
                }

                PrefabUtility.SaveAsPrefabAsset(host, HostPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(host);
            }
        }

        private static string Rebuild(GameObject root, Kit kit)
        {
            var screen = root.GetComponent<GameOverScreen>();
            if (screen == null)
            {
                return $"{PrefabPath} has no GameOverScreen on its root.";
            }

            var fields = new SerializedObject(screen);
            var retry = fields.FindProperty("_retryButton").objectReferenceValue as Button;
            var bonus = fields.FindProperty("_bonusRetryButton").objectReferenceValue as Button;
            var restart = FindRestart(root);
            if (retry == null || bonus == null || restart == null)
            {
                return "The Retry, bonus retry or Restart button wasn't found; the layout keeps their clicks.";
            }

            // The base popup's own button can't be moved by the variant; a copy can.
            if (PrefabUtility.IsPartOfPrefabInstance(restart.gameObject))
            {
                restart = CopyButton(restart, root.transform, "Restart", screen.OnRestartPressed);
            }

            // Lift the kept buttons out before the old panel goes.
            foreach (var kept in new[] { retry, bonus, restart })
            {
                kept.transform.SetParent(root.transform, false);
            }

            DestroyChild(root.transform, PanelName);
            DestroyChild(root.transform, FitName);
            DestroyChild(root.transform, LooseBonusName, bonus.transform);
            Backdrop(root.transform);

            var panel = Card(root.transform, kit);
            Plaque(panel, kit, "Game Over", LocalizationKeys.GameOver.Title);
            var well = Well(panel, kit, "Result");
            var level = Label(well, "Level", "Level {level}", kit.TitleFont, kit.Number, 25f, Color.white);
            var score = Label(well, "Score", "{count:N0} points", kit.TitleFont, kit.Plain, WellTextSize, Blue);
            var best = Label(well, "Best", "best: level {level}, {points:N0} points", kit.HandFont, null, WellTextSize,
                Graphite);
            WrittenByCode(level);
            WrittenByCode(score);
            WrittenByCode(best);
            var retries = RetryBox(panel, kit);
            var retryLabel = StyleRetry(retry, retries, kit);
            StyleBonus(bonus, retries, kit);
            var leave = LeaveRow(panel);
            StyleRestart(restart, leave, kit);
            StyleQuit(CopyButton(restart, leave, "Quit", screen.OnQuitPressed), kit);
            TintFaces(panel);

            fields.FindProperty("_finalLevelLabel").objectReferenceValue = level;
            fields.FindProperty("_finalScoreLabel").objectReferenceValue = score;
            fields.FindProperty("_bestLabel").objectReferenceValue = best;
            fields.FindProperty("_retryLabel").objectReferenceValue = retryLabel;
            var retryAd = AdPin(retry.transform, kit, Green);
            retryAd.SetActive(false);
            fields.FindProperty("_retryPinFill").objectReferenceValue = RetryPins(retry.transform, kit);
            fields.FindProperty("_retryAdBadge").objectReferenceValue = retryAd;
            fields.FindProperty("_panel").objectReferenceValue = panel;
            fields.FindProperty("_primaryButton").objectReferenceValue = retry.transform;
            fields.ApplyModifiedPropertiesWithoutUndo();
            return null;
        }

        private static Button FindRestart(GameObject root)
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                for (var i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                {
                    if (button.onClick.GetPersistentMethodName(i) == nameof(GameOverScreen.OnRestartPressed))
                    {
                        return button;
                    }
                }
            }

            return null;
        }

        // A new button carrying the source's other components (its sound emitter among them), wired to the
        // same click.
        private static Button CopyButton(Button source, Transform parent, string name, UnityAction click)
        {
            var node = Node(name, parent);
            var image = node.gameObject.AddComponent<Image>();
            var button = node.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            foreach (var component in source.GetComponents<Component>())
            {
                if (component is RectTransform || component is CanvasRenderer || component is Image
                    || component is Button)
                {
                    continue;
                }

                if (UnityEditorInternal.ComponentUtility.CopyComponent(component))
                {
                    UnityEditorInternal.ComponentUtility.PasteComponentAsNew(node.gameObject);
                }
            }

            UnityEventTools.AddPersistentListener(button.onClick, click);
            Node("Text", node).gameObject.AddComponent<TextMeshProUGUI>();
            return button;
        }

        private static void DestroyChild(Transform parent, string name, Transform keep = null)
        {
            var child = parent.Find(name);
            if (child != null && child != keep)
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }

        // The board recedes under a dark dim instead of the base popup's orange wash; the rays are for
        // rewards, not for a loss.
        private static void Backdrop(Transform root)
        {
            var glow = root.Find("Glow");
            if (glow != null && glow.TryGetComponent<Image>(out var dim))
            {
                dim.sprite = null;
                dim.color = Dim;
                var rect = (RectTransform)glow;
                rect.localScale = Vector3.one;
                rect.localRotation = Quaternion.identity;
                Stretch(rect, -40f);
            }

            var rays = root.Find("Rays");
            if (rays != null)
            {
                rays.gameObject.SetActive(false);
            }
        }

        // The box both retries stand in, headed "Retry", so they read as two ways to do one thing. Returns the row
        // they share, with room over it for what is pinned across their top edges.
        private static Transform RetryBox(Transform panel, Kit kit)
        {
            var box = Well(panel, kit, "Retries");
            var title = Label(box, "Title", "Retry", kit.TitleFont, kit.Number, RetryTitleSize, Color.white);
            Localize(title, LocalizationKeys.GameOver.Retry);
            var row = Node("Row", box);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 10, 4);
            layout.spacing = LeaveGap;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            row.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            return row;
        }

        private static void FitRetryLabel(TMP_Text label)
        {
            label.enableAutoSizing = true;
            label.fontSizeMin = 7f;
            label.fontSizeMax = PrimaryLabelSize;
            label.margin = new Vector4(5f, 3f, 5f, 0f);
        }

        private static TMP_Text StyleRetry(Button retry, Transform row, Kit kit)
        {
            var label = KeepOnlyLabel(retry);
            retry.transform.SetParent(row, false);
            retry.targetGraphic = PrimaryButton(retry.transform, kit);
            label.transform.SetAsLastSibling();
            retry.GetComponent<LayoutElement>().flexibleWidth = 1f;
            StylePrimaryLabel(label, "Free", kit);
            WrittenByCode(label);
            FitRetryLabel(label);
            return label;
        }

        // A row of hearts pinned across the middle of Retry's top edge, one per free retry: the HUD's
        // heart in a cream rim with a soft drop. The builder makes the first; the screen copies it as needed.
        // Returns its fill, which the screen recolours.
        private static Image RetryPins(Transform retry, Kit kit)
        {
            const float width = 17f;
            const float height = 14.5f;
            var row = Node("Pins", retry);
            row.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var rowRect = (RectTransform)row;
            rowRect.anchorMin = rowRect.anchorMax = new Vector2(0.5f, 1f);
            rowRect.pivot = new Vector2(0.5f, 0.5f);
            rowRect.anchoredPosition = Vector2.zero;
            rowRect.sizeDelta = new Vector2(width * 5f, height);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 1f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var pin = Node("Pin", row);
            ((RectTransform)pin).sizeDelta = new Vector2(width, height);
            pin.localRotation = Quaternion.Euler(0f, 0f, 8f);
            HeartLayer(pin, "Shadow", kit, ShadowColor, 0f, new Vector2(0f, -1.5f));
            HeartLayer(pin, "Rim", kit, Cream, 0f, Vector2.zero);
            return HeartLayer(pin, "Fill", kit, Hex(0xFF4500), 2.2f, Vector2.zero);
        }

        private static Image HeartLayer(Transform pin, string name, Kit kit, Color color, float inset, Vector2 shift)
        {
            var image = Node(name, pin).gameObject.AddComponent<Image>();
            image.sprite = kit.Heart;
            image.color = color;
            image.raycastTarget = false;
            var rect = (RectTransform)image.transform;
            Stretch(rect, inset);
            rect.offsetMin += shift;
            rect.offsetMax += shift;
            return image;
        }

        // The ad mark pinned across the middle of a button's top edge, where the free retry has its hearts, with a
        // soft edge in the button's own dark so it stands off the cream box.
        private static GameObject AdPin(Transform button, Kit kit, Palette palette)
        {
            const float corner = 10f;
            var pin = Node("AdPin", button);
            pin.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var pill = (RectTransform)AdPill(pin, kit, palette.Lip);
            pill.anchoredPosition = Vector2.zero;
            var rect = (RectTransform)pin;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = pill.sizeDelta;
            Layer(pin, "Edge", kit.Glow, palette.Outline, corner, GlowInset(corner, 0.9f));
            return pin.gameObject;
        }

        // The other retry: as large as the free one, in the plum of what an ad gives.
        private static void StyleBonus(Button bonus, Transform row, Kit kit)
        {
            var label = KeepOnlyLabel(bonus);
            bonus.transform.SetParent(row, false);
            bonus.transform.SetAsLastSibling();
            Size(bonus.gameObject, -1f, PrimaryButtonHeight);
            bonus.GetComponent<LayoutElement>().flexibleWidth = 1f;
            bonus.targetGraphic = Layers(bonus.transform, kit, Plum, ButtonCorner, 3f);
            label.transform.SetAsLastSibling();
            StyleLabel(label, "Bonus", kit.TitleFont, kit.ButtonPlum, PrimaryLabelSize, Color.white);
            Localize(label, LocalizationKeys.GameOver.Bonus);
            FitRetryLabel(label);
            AdPin(bonus.transform, kit, Plum);
        }

        // The ways off the card, under the retries: Start over and Quit, sharing the row's width.
        private static Transform LeaveRow(Transform panel)
        {
            var row = Node("Leave", panel);
            Size(row.gameObject, -1f, MinTouchHeight);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = LeaveGap;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return row;
        }

        private static void StyleRestart(Button restart, Transform row, Kit kit)
        {
            var label = KeepOnlyLabel(restart);
            restart.transform.SetParent(row, false);
            restart.transform.SetAsLastSibling();

            // Red, for the heavy choice: it throws the run away. Shorter than Retry, which stays the one to
            // press.
            Size(restart.gameObject, -1f, MinTouchHeight);
            restart.GetComponent<LayoutElement>().flexibleWidth = 1f;
            restart.targetGraphic = Layers(restart.transform, kit, Danger, ButtonCorner, 2.5f);
            label.transform.SetAsLastSibling();
            StyleLabel(label, "Start over", kit.TitleFont, kit.ButtonRed, LeaveTextSize, Color.white);
            Localize(label, LocalizationKeys.GameOver.StartOver);
        }

        // Vermilion, as the settings menu's lighter run action: the lost run is kept, and Continue on the launch
        // screen brings this screen back.
        private static void StyleQuit(Button quit, Kit kit)
        {
            var label = KeepOnlyLabel(quit);
            quit.transform.SetAsLastSibling();
            Size(quit.gameObject, -1f, MinTouchHeight);
            quit.GetComponent<LayoutElement>().flexibleWidth = 1f;
            quit.targetGraphic = Layers(quit.transform, kit, Vermilion, ButtonCorner, 2.5f);
            label.transform.SetAsLastSibling();
            StyleLabel(label, "Quit", kit.TitleFont, kit.Title, LeaveTextSize, Color.white);
            Localize(label, LocalizationKeys.GameOver.Quit);
        }

        // Clears what an earlier layout added under a kept button, keeping its one label.
        private static TMP_Text KeepOnlyLabel(Button button)
        {
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label == null)
            {
                label = Node("Text", button.transform).gameObject.AddComponent<TextMeshProUGUI>();
            }

            label.transform.SetParent(button.transform, false);
            var children = new List<GameObject>();
            foreach (Transform child in button.transform)
            {
                if (child != label.transform)
                {
                    children.Add(child.gameObject);
                }
            }

            foreach (var child in children)
            {
                Object.DestroyImmediate(child);
            }

            foreach (var group in button.GetComponents<LayoutGroup>())
            {
                Object.DestroyImmediate(group);
            }

            // Layers draw the button now; its own Image only takes the taps.
            if (button.TryGetComponent<Image>(out var own))
            {
                own.sprite = null;
                own.color = Color.clear;
            }

            Stretch((RectTransform)label.transform, 0f);
            return label;
        }
    }
}
