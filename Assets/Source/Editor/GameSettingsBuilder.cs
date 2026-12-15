using BalloonParty.Game;
using BalloonParty.UI;
using BalloonParty.UI.GameOver;
using BalloonParty.UI.Score;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using static BalloonParty.Editor.UiTheme;

namespace BalloonParty.Editor
{
    /// <summary>
    ///     Builds the settings menu in play: the cog that opens it on the score bar and the menu it opens. The cog takes
    ///     the place of the next level's badge at the bar's right end, in <c>Progress.prefab</c>: the badge's circle,
    ///     shadow and time-of-day highlight stay, in the Settings balloon's vermilion
    ///     (<see cref="UiTheme.Vermilion" />), and its number gives way to a cream cog of round bubble teeth
    ///     (<c>cog.png</c>, drawn by <c>Tools/art/make_ui_shapes.py</c>), its shine a layer of its own that turns to
    ///     the light's side (<see cref="TimeOfDayTurn" />), and a hit area larger than the circle, for a thumb. Its press plays through a <see cref="ScaleDownButton" /> and calls
    ///     <see cref="SettingsButtonView.Press" />. The menu is the launch screen's (<see cref="SettingsMenuBuilder" />)
    ///     with the run's actions, on a canvas of its own over the game-over and level-up screens in
    ///     <c>GameCanvas.prefab</c>, with the <see cref="LaunchReturnView" /> its Quit goes through. Building again
    ///     replaces both.
    /// </summary>
    internal static class GameSettingsBuilder
    {
        private const string MenuPath = "Tools/BalloonParty/Game/Build Settings";
        private const string ProgressPrefabPath = "Assets/Prefabs/Score/UI/Progress.prefab";
        private const string HostPrefabPath = "Assets/Prefabs/Game/GameCanvas.prefab";
        private const string CogSpritePath = "Assets/Sprites/UI/cog.png";
        private const string ShineSpritePath = "Assets/Sprites/UI/cog_shine.png";
        private const string BadgeName = "Next";
        private const string ButtonName = "Settings";
        private const string MenuName = "SettingsMenu";

        // Canvas units: the badge's circle is 22.5 across.
        private const float CogSize = 14f;
        private const float HitSize = 34f;

        // The badge's shadow is its circle's colour darkened by about this much.
        private const float ShadowShade = 0.85f;

        // Over the game-over and level-up screens (3000), which can't show while the menu can open.
        private const int MenuSortingOrder = 3500;

        private static readonly Vector3 PressedScale = new(0.85f, 0.85f, 1f);

        [MenuItem(MenuPath)]
        internal static void BuildFromMenu()
        {
            var error = Build();
            if (error != null)
            {
                Debug.LogError($"[GameSettingsBuilder] {error}");
            }
        }

        /// <summary>Builds and saves both prefabs; returns an error, or null on success.</summary>
        internal static string Build()
        {
            var kit = Kit.Load();
            var cog = AssetDatabase.LoadAssetAtPath<Sprite>(CogSpritePath);
            var shine = AssetDatabase.LoadAssetAtPath<Sprite>(ShineSpritePath);
            if (kit == null || cog == null || shine == null)
            {
                return $"A sprite or font wasn't found: the UI theme's, {CogSpritePath} or {ShineSpritePath}.";
            }

            var error = BuildButton(cog, shine);
            if (error != null)
            {
                return error;
            }

            BuildMenu(kit);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameSettingsBuilder] Built the settings cog and the in-game settings menu.");
            return null;
        }

        private static string BuildButton(Sprite cog, Sprite shine)
        {
            var root = PrefabUtility.LoadPrefabContents(ProgressPrefabPath);
            try
            {
                var badge = FindBadge(root.transform);
                if (badge == null)
                {
                    return $"Neither the next level's badge ({BadgeName}) nor a settings cog is in {ProgressPrefabPath}.";
                }

                // The cog takes the badge's place; the badge stays the Level prefab's in Current alone.
                if (PrefabUtility.IsAnyPrefabInstanceRoot(badge.gameObject))
                {
                    PrefabUtility.UnpackPrefabInstance(badge.gameObject, PrefabUnpackMode.Completely,
                        InteractionMode.AutomatedAction);
                }

                Dress(badge, cog, shine);

                // The bar's group keeps rays off everything under it; the cog's own canvas still takes only
                // what lands on its hit area.
                root.GetComponent<CanvasGroup>().blocksRaycasts = true;
                PrefabUtility.SaveAsPrefabAsset(root, ProgressPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            return null;
        }

        private static Transform FindBadge(Transform root)
        {
            var built = root.GetComponentInChildren<SettingsButtonView>(true);
            return built != null ? built.transform : root.Find(BadgeName);
        }

        private static void Dress(Transform badge, Sprite cog, Sprite shine)
        {
            badge.name = ButtonName;
            foreach (var label in badge.GetComponentsInChildren<LevelLabel>(true))
            {
                Object.DestroyImmediate(label.gameObject);
            }

            foreach (var name in new[] { "Cog", "BG/Cog", "HitArea" })
            {
                var old = badge.Find(name);
                if (old != null)
                {
                    Object.DestroyImmediate(old.gameObject);
                }
            }

            var face = badge.Find("BG").GetComponent<Image>();
            face.color = Vermilion.Face;
            var shadow = Vermilion.Face * ShadowShade;
            shadow.a = 1f;
            badge.Find("Shadow").GetComponent<Image>().color = shadow;
            // On the circle under its time-of-day highlight, so the highlight goes over the cog and its shine as it
            // goes over the circle, and softens them with it.
            var icon = Icon(face.transform, "Cog", cog, Cream, CogSize);
            icon.transform.SetAsFirstSibling();

            // The shine is the circle's colour showing through the cog, turned to the light's side; it takes the
            // circle's time-of-day tint, so it stays the colour of what is behind it.
            var gleam = Icon(icon.transform, "Shine", shine, Vermilion.Face, CogSize);
            gleam.gameObject.AddComponent<TimeOfDayTurn>();
            TintWith(face.GetComponent<TimeOfDayTint>(), gleam);

            var hit = Node("HitArea", badge).gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            ((RectTransform)hit.transform).sizeDelta = new Vector2(HitSize, HitSize);

            Ensure<GraphicRaycaster>(badge.gameObject);
            var view = Ensure<SettingsButtonView>(badge.gameObject);
            var press = Ensure<ScaleDownButton>(badge.gameObject);
            PressSound(badge.gameObject);
            var fields = new SerializedObject(press);
            fields.FindProperty("_target").objectReferenceValue = badge;
            fields.FindProperty("_targetScale").vector3Value = PressedScale;
            fields.FindProperty("_springBack").boolValue = true;
            fields.FindProperty("_useUnscaledTime").boolValue = true;
            fields.FindProperty("_onScaleComplete").FindPropertyRelative("m_PersistentCalls.m_Calls").arraySize = 0;
            fields.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener((UnityEngine.Events.UnityEvent)press.OnScaleComplete, view.Press);
        }

        // Adds the graphic to what the tint colours, dropping what a build before left (its shine, destroyed with
        // the cog it sat on).
        private static void TintWith(TimeOfDayTint tint, Graphic graphic)
        {
            var fields = new SerializedObject(tint);
            var graphics = fields.FindProperty("_graphics");
            for (var i = graphics.arraySize - 1; i >= 0; i--)
            {
                if (graphics.GetArrayElementAtIndex(i).objectReferenceValue == null)
                {
                    graphics.DeleteArrayElementAtIndex(i);
                }
            }

            graphics.arraySize++;
            graphics.GetArrayElementAtIndex(graphics.arraySize - 1).objectReferenceValue = graphic;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildMenu(Kit kit)
        {
            var host = PrefabUtility.LoadPrefabContents(HostPrefabPath);
            try
            {
                foreach (var old in host.GetComponentsInChildren<SettingsMenuView>(true))
                {
                    Object.DestroyImmediate(old.gameObject);
                }

                var view = SettingsMenuBuilder.Build(host.transform, kit, true);
                view.name = MenuName;
                // Through its fields: the menu is built hidden, and a hidden canvas takes itself for a root one and
                // ignores a sorting override set on it.
                var canvas = new SerializedObject(view.gameObject.AddComponent<Canvas>());
                var gameOver = host.GetComponentInChildren<GameOverScreen>(true);
                if (gameOver != null)
                {
                    canvas.FindProperty("m_SortingLayerID").intValue =
                        gameOver.GetComponentInParent<Canvas>(true).sortingLayerID;
                }

                canvas.FindProperty("m_OverrideSorting").boolValue = true;
                canvas.FindProperty("m_SortingOrder").intValue = MenuSortingOrder;
                canvas.ApplyModifiedPropertiesWithoutUndo();
                view.gameObject.AddComponent<GraphicRaycaster>();
                view.gameObject.AddComponent<LaunchReturnView>();
                PrefabUtility.SaveAsPrefabAsset(host, HostPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(host);
            }
        }

        private static T Ensure<T>(GameObject target)
            where T : Component
        {
            return target.TryGetComponent<T>(out var found) ? found : target.AddComponent<T>();
        }
    }
}
