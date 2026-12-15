using System.Collections.Generic;
using BalloonParty.Audio;
using BalloonParty.Audio.View;
using BalloonParty.UI;
using Shared.Localization;
using BalloonParty.Localization;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BalloonParty.Editor
{
    /// <summary>
    ///     The UI theme, "glossy balloon" (see <c>UI/GameOver/README.md</c>, Theme), for the builders that make
    ///     screens in it: its sprites, fonts and text materials (<see cref="Kit" />), its colours, and the pieces
    ///     every themed screen is made of. A card sized to its content with its title on a plaque across its top
    ///     edge, a cream well, and panels and buttons as a stack of soft layers (drop shadow, glow outline, lip,
    ///     gradient face, sheen and the balloons' specular along the rim). The game-over screen
    ///     (<see cref="GameOverLayoutBuilder" />) and the launch screen's settings menu
    ///     (<see cref="SettingsMenuBuilder" />) are built from it.
    /// </summary>
    internal static class UiTheme
    {
        // Canvas units, on the 225x400 reference resolution. Corners are an Image's Pixels Per Unit
        // Multiplier on the sprites' shared 64 px corner: 4 gives a 16-unit radius.
        internal const float PanelWidth = 186f;
        internal const float PanelCorner = 4f;
        internal const float WellCorner = 6f;
        internal const float ButtonCorner = 5.5f;
        internal const float TileCorner = 7f;
        internal const float ShadowPad = 8f;
        internal const float MinTouchHeight = 27f;

        // The one button to press on a card is this tall, its label this large.
        internal const float PrimaryButtonHeight = 36f;
        internal const float PrimaryLabelSize = 15f;

        // Text in a well, below its headline.
        internal const float WellTextSize = 12f;

        private const string SpriteFolder = "Assets/Sprites/UI/";
        private const string HeartSpritePath = "Assets/Sprites/Heart/heart.png";
        private const string FontFolder = "Assets/Fonts";
        private const string MaterialFolderName = "Materials";
        private const string TitleFontPath = FontFolder + "/Rounds Black SDF.asset";
        private const string HandFontPath = FontFolder + "/PatrickHand-Regular SDF.asset";
        internal const string PanelName = "Panel";
        internal const string FitName = "Fit";
        private const string PopupFloatPath = "Assets/Configuration/PopupFloatTuning.asset";
        private const float ShadowDrop = 5f;
        private const float SpriteCornerPixels = 64f;

        // The glow sprite's room for its falloff, in pixels on each side.
        private const float GlowPad = 16f;
        private const float FaceTint = 0.25f;

        // The card's body is mostly see-through, so the card reads over what is behind it (the board the loss
        // happened on); what's information or an action (plaque, well, buttons) stays solid.
        private const float BodyAlpha = 0.4f;

        internal static readonly Color ShadowColor = Hex(0x0B2A4A, 0.4f);
        internal static readonly Color PanelStroke = Hex(0x0B4F8A);
        internal static readonly Color Cream = Hex(0xFFF7E8);
        internal static readonly Color Graphite = Hex(0x4A4A52);

        internal static readonly Color Blue = Hex(0x1A86DA);

        // A well's edge, the card's blue let through.
        internal static readonly Color WellEdge = new(PanelStroke.r, PanelStroke.g, PanelStroke.b, 0.45f);

        // What is behind a card recedes under this.
        internal static readonly Color Dim = Hex(0x10233A, 0.6f);
        internal static readonly Palette Green = new(Hex(0x6BD94A), Hex(0x1F8A16), Hex(0x155C10));
        internal static readonly Palette Vermilion = new(Hex(0xE2611C), Hex(0x8E3A0A), Hex(0x6E2A00));
        internal static readonly Palette Plum = new(Hex(0xB565B5), Hex(0x5E215E), Hex(0x4A1A4A));
        internal static readonly Palette Danger = new(Hex(0xE5484D), Hex(0xA3262A), Hex(0x6B1215));

        private static readonly Color PanelBody = Hex(0x3BB6F4, BodyAlpha);

        // The layers that take the time-of-day tint: the coloured faces, not the shadows, glows or text.
        private static readonly HashSet<string> LitLayers = new() { "Face", "Body", "Lip", "Sheen" };

        // The card: a soft shadow, a dark blurred edge that smears into what is behind it, the blue gradient body,
        // its sheen and the specular. It sizes to its content, so nothing it holds can spill out. The body is
        // see-through, so the layers behind it are hollow; the shadow's sprite is drawn for this corner and
        // drop. It sits in a Fit over the whole screen that shrinks it when the screen is too short for it.
        internal static Transform Card(Transform root, Kit kit)
        {
            var fit = Node(FitName, root);
            Stretch((RectTransform)fit, 0f);
            var panel = Node(PanelName, fit);
            var rect = (RectTransform)panel;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, 4f);
            rect.sizeDelta = new Vector2(PanelWidth, 0f);

            Layer(panel, "Body", kit.Gradient, PanelBody, PanelCorner, 0f);
            Layer(panel, "Smear", kit.Smear, PanelStroke, PanelCorner, -ShadowPad).fillCenter = false;
            var shadow = Layer(panel, "Shadow", kit.DropShadow, ShadowColor, PanelCorner, -ShadowPad);
            shadow.fillCenter = false;
            ((RectTransform)shadow.transform).offsetMin -= new Vector2(0f, ShadowDrop);
            Sheen(panel, kit, 1.5f, 0.8f, 0.2f, PanelCorner);
            Specular(panel, PanelCorner, 0f, 70f, 3.5f, 0.6f);

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 25, 16);
            layout.spacing = 8f;
            Column(layout, TextAnchor.UpperCenter);
            layout.childForceExpandWidth = true;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var fitter = new SerializedObject(fit.gameObject.AddComponent<CardFit>());
            fitter.FindProperty("_card").objectReferenceValue = panel;
            fitter.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        /// <summary>Makes a pop-up whose card is built float in and away, its backdrop fading with it.</summary>
        internal static PopupFloat Floats(GameObject popup)
        {
            var fit = popup.transform.Find(FitName);
            return Floats(popup, fit, fit.Find(PanelName));
        }

        /// <summary>The same for a pop-up with a panel of its own making: what moves, and what grows.</summary>
        internal static PopupFloat Floats(GameObject popup, Transform carrier, Transform panel)
        {
            if (!popup.TryGetComponent<CanvasGroup>(out var group))
            {
                group = popup.AddComponent<CanvasGroup>();
            }

            if (!popup.TryGetComponent<PopupFloat>(out var floats))
            {
                floats = popup.AddComponent<PopupFloat>();
            }

            var fields = new SerializedObject(floats);
            fields.FindProperty("_group").objectReferenceValue = group;
            fields.FindProperty("_carrier").objectReferenceValue = carrier;
            fields.FindProperty("_panel").objectReferenceValue = panel;
            fields.FindProperty("_tuning").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<PopupFloatTuning>(PopupFloatPath);
            fields.ApplyModifiedPropertiesWithoutUndo();
            return floats;
        }

        // The card's title in white on a vermilion plaque across its top edge.
        internal static void Plaque(Transform panel, Kit kit, string text, string key)
        {
            var plaque = Node("Plaque", panel);
            plaque.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var rect = (RectTransform)plaque;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, 3f);
            rect.sizeDelta = new Vector2(132f, 28f);
            Layers(plaque, kit, Vermilion, ButtonCorner, 2.5f);
            var title = Label(plaque, "Title", text, kit.TitleFont, kit.Title, 17f, Color.white);
            Stretch((RectTransform)title.transform, 0f);
            Localize(title, key);
        }

        // A cream well on the card, edged in the card's blue, for what is read or set at a glance (white on the
        // bare blue is too faint): a column of its children.
        internal static Transform Well(Transform panel, Kit kit, string name)
        {
            var well = Node(name, panel);
            Layer(well, "Face", kit.Flat, Cream, WellCorner, 0f, default, 1.5f);
            Layer(well, "Edge", kit.Flat, WellEdge, WellCorner, 0f);
            var layout = well.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 9, 8);
            layout.spacing = 0f;
            Column(layout, TextAnchor.MiddleCenter);
            return well;
        }

        // A button's or plaque's layers, back to front: soft shadow, outline (reaching down around the
        // lip), lip, gradient face, sheen and specular. Returns the face, the graphic a button tints.
        internal static Image Layers(Transform target, Kit kit, Palette palette, float corner, float lip)
        {
            var face = Layer(target, "Face", kit.Gradient, palette.Face, corner, 0f);
            Layer(target, "Lip", kit.Flat, palette.Lip, corner, 0f, new Vector2(0f, -lip));
            var outline = Layer(target, "Outline", kit.Glow, palette.Outline, corner, GlowInset(corner, 1.2f));
            ((RectTransform)outline.transform).offsetMin += new Vector2(0f, -lip);
            Layer(target, "Shadow", kit.Shadow, ShadowColor, corner, -ShadowPad * 0.6f, new Vector2(0f, -lip - 2f));
            var sheen = Sheen(target, kit, 1.5f, 0.55f, 0.35f, corner);
            sheen.transform.SetSiblingIndex(face.transform.GetSiblingIndex() + 1);
            var specular = Specular(target, corner, 0f, 30f, 2.5f, 0.75f);
            specular.transform.SetSiblingIndex(sheen.transform.GetSiblingIndex() + 1);
            return face;
        }

        // The card's one button to press, green and the largest; returns its face, the graphic a button tints.
        internal static Image PrimaryButton(Transform button, Kit kit)
        {
            Size(button.gameObject, -1f, PrimaryButtonHeight);
            return Layers(button, kit, Green, ButtonCorner, 3f);
        }

        internal static void StylePrimaryLabel(TMP_Text label, string text, Kit kit)
        {
            StyleLabel(label, text, kit.TitleFont, kit.ButtonGreen, PrimaryLabelSize, Color.white);
        }

        // The corner multiplier that rounds a sprite's corner to this radius, in canvas units.
        internal static float CornerFor(float radius)
        {
            return SpriteCornerPixels / radius;
        }

        // Grows a glow layer past its parent by its blur room, then by the visible width.
        internal static float GlowInset(float corner, float width)
        {
            return -(GlowPad / corner) - width;
        }

        // A little of the time-of-day light's colour on the faces, so the card sits in the scene's light.
        internal static void TintFaces(Transform panel)
        {
            var lit = new List<Graphic>();
            foreach (var graphic in panel.GetComponentsInChildren<Graphic>(true))
            {
                if (LitLayers.Contains(graphic.name))
                {
                    lit.Add(graphic);
                }
            }

            var tint = new SerializedObject(panel.gameObject.AddComponent<TimeOfDayTint>());
            var graphics = tint.FindProperty("_graphics");
            graphics.arraySize = lit.Count;
            for (var i = 0; i < lit.Count; i++)
            {
                graphics.GetArrayElementAtIndex(i).objectReferenceValue = lit[i];
            }

            tint.FindProperty("_intensity").floatValue = FaceTint;
            tint.ApplyModifiedPropertiesWithoutUndo();
        }

        // A layer behind the content: stretched over its parent, inset (negative grows it), shifted, its top
        // lowered by topInset. Each goes to the back, so call them front to back.
        internal static Image Layer(Transform parent, string name, Sprite sprite, Color color, float corner,
            float inset, Vector2 shift = default, float topInset = 0f)
        {
            var node = Node(name, parent);
            node.SetAsFirstSibling();
            var rect = (RectTransform)node;
            Stretch(rect, inset);
            rect.offsetMin += shift;
            rect.offsetMax += shift - new Vector2(0f, topInset);
            node.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var image = node.gameObject.AddComponent<Image>();
            Rounded(image, sprite, color, corner);
            image.raycastTarget = false;
            return image;
        }

        // The face's sheen over its top part, white fading downward, in front of everything so far.
        internal static Image Sheen(Transform parent, Kit kit, float inset, float from, float alpha, float corner)
        {
            var image = Layer(parent, "Sheen", kit.Gloss, new Color(1f, 1f, 1f, alpha), corner, inset);
            var rect = (RectTransform)image.transform;
            rect.anchorMin = new Vector2(0f, from);
            rect.SetAsLastSibling();
            return image;
        }

        // The balloons' specular, along the rim of the shape inset by the given amount from the parent, whose
        // corner is the given multiplier on the sprites' corner.
        internal static TimeOfDaySpecular Specular(Transform parent, float corner, float inset, float length,
            float width, float alpha)
        {
            var node = Node("Specular", parent);
            Stretch((RectTransform)node, inset);
            node.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            // A Graphic added from code doesn't bring its renderer along.
            node.gameObject.AddComponent<CanvasRenderer>();
            var specular = node.gameObject.AddComponent<TimeOfDaySpecular>();
            specular.color = new Color(1f, 1f, 1f, alpha);
            specular.raycastTarget = false;
            var fields = new SerializedObject(specular);
            fields.FindProperty("_cornerRadius").floatValue = SpriteCornerPixels / corner;
            fields.FindProperty("_inset").floatValue = Mathf.Max(2f, width);
            fields.FindProperty("_length").floatValue = length;
            fields.FindProperty("_width").floatValue = width;
            fields.ApplyModifiedPropertiesWithoutUndo();
            return specular;
        }

        internal static Image Icon(Transform parent, string name, Sprite sprite, Color color, float size)
        {
            var image = Node(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = true;
            image.raycastTarget = false;
            ((RectTransform)image.transform).sizeDelta = new Vector2(size, size);
            return image;
        }

        internal static void Column(VerticalLayoutGroup layout, TextAnchor alignment)
        {
            layout.childAlignment = alignment;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        // A white pill with the play mark and "AD" in the given ink: the one picture for "this plays an ad".
        internal static Transform AdPill(Transform parent, Kit kit, Color ink)
        {
            var pill = Node("Pill", parent);
            var pillFace = pill.gameObject.AddComponent<Image>();
            Rounded(pillFace, kit.Flat, Color.white, 10f);
            pillFace.raycastTarget = false;
            ((RectTransform)pill).sizeDelta = new Vector2(42f, 16f);
            Size(pill.gameObject, 42f, 16f);
            var play = Icon(pill, "Play", kit.Play, ink, 11f);
            var playRect = (RectTransform)play.transform;
            playRect.anchorMin = playRect.anchorMax = new Vector2(0f, 0.5f);
            playRect.anchoredPosition = new Vector2(10f, 0f);

            var label = Label(pill, "Text", "AD", kit.TitleFont, kit.Plain, 10.5f, ink);
            Localize(label, LocalizationKeys.GameOver.Ad);
            var labelRect = (RectTransform)label.transform;
            Stretch(labelRect, 0f);
            labelRect.offsetMin = new Vector2(14f, 0f);
            return pill;
        }

        internal static Transform Node(string name, Transform parent)
        {
            var node = new GameObject(name, typeof(RectTransform));
            node.layer = parent.gameObject.layer;
            node.transform.SetParent(parent, false);
            return node.transform;
        }

        internal static TMP_Text Label(Transform parent, string name, string text, TMP_FontAsset font,
            Material material, float size, Color color)
        {
            var label = Node(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            StyleLabel(label, text, font, material, size, color);
            return label;
        }

        internal static void StyleLabel(TMP_Text label, string text, TMP_FontAsset font, Material material,
            float size, Color color)
        {
            label.text = text;
            label.font = font;
            label.fontSharedMaterial = material != null ? material : font.material;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = false;
            label.fontStyle = FontStyles.Normal;
            label.margin = Vector4.zero;
            label.raycastTarget = false;
        }

        // At run time the label shows this key's text in the player's language; the authored text is the English
        // one, which the Editor shows. Every label a builder makes says where its text comes from (LocalizedText).
        internal static void Localize(TMP_Text label, string key)
        {
            SetSource(label, LabelSource.Key, key);
        }

        // A label a script writes from the string tables. One whose size a script sets doesn't shrink to fit.
        internal static void WrittenByCode(TMP_Text label, bool shrinkToFit = true)
        {
            SetSource(label, LabelSource.Code, string.Empty);
            if (!shrinkToFit)
            {
                var fields = new SerializedObject(label.GetComponent<LocalizedText>());
                fields.FindProperty("shrinkToFit").boolValue = false;
                fields.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // A label with no words to translate: a number, a mark.
        internal static void Verbatim(TMP_Text label)
        {
            SetSource(label, LabelSource.Verbatim, string.Empty);
        }

        // A kept label keeps its one LocalizedText.
        private static void SetSource(TMP_Text label, LabelSource source, string key)
        {
            if (!label.TryGetComponent<LocalizedText>(out var localized))
            {
                localized = label.gameObject.AddComponent<LocalizedText>();
            }

            var fields = new SerializedObject(localized);
            fields.FindProperty("source").enumValueIndex = (int)source;
            fields.FindProperty("key").stringValue = key;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The sound a press of this button makes, the same for all of them.</summary>
        internal static void PressSound(GameObject button)
        {
            if (!button.TryGetComponent<UiSfxEmitter>(out var emitter))
            {
                emitter = button.AddComponent<UiSfxEmitter>();
            }

            var fields = new SerializedObject(emitter);
            fields.FindProperty("_soundId").intValue = (int)GameSoundId.UiConfirm;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void Size(GameObject target, float width, float height)
        {
            if (!target.TryGetComponent<LayoutElement>(out var element))
            {
                element = target.AddComponent<LayoutElement>();
            }

            element.preferredWidth = width;
            element.preferredHeight = height;
            element.minHeight = height;
        }

        internal static void Rounded(Image image, Sprite sprite, Color color, float corner)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = corner;
            image.color = color;
        }

        internal static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        internal static Color Hex(int rgb, float alpha = 1f)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
        }

        internal readonly struct Palette
        {
            public readonly Color Face;
            public readonly Color Lip;
            public readonly Color Outline;

            public Palette(Color face, Color lip, Color outline)
            {
                Face = face;
                Lip = lip;
                Outline = outline;
            }
        }

        // The sprites, fonts and text materials the theme uses. The materials are the theme's text roles,
        // one each so labels batch: white with a dark outline and a soft drop under it, or plain.
        internal sealed class Kit
        {
            public Sprite Flat;
            public Sprite Gradient;
            public Sprite Shadow;
            public Sprite Glow;
            public Sprite Smear;
            public Sprite DropShadow;
            public Sprite Gloss;
            public Sprite CardPlus;
            public Sprite Play;
            public Sprite Heart;
            public TMP_FontAsset TitleFont;
            public TMP_FontAsset HandFont;
            public Material Title;
            public Material Number;
            public Material ButtonGreen;
            public Material ButtonRed;
            public Material ButtonPlum;
            public Material Plain;

            /// <summary>The theme's assets, or null when one is missing.</summary>
            public static Kit Load()
            {
                var kit = new Kit
                {
                    Flat = SpriteAt("rounded_panel"),
                    Gradient = SpriteAt("rounded_gradient"),
                    Shadow = SpriteAt("rounded_shadow"),
                    Glow = SpriteAt("rounded_glow"),
                    Smear = SpriteAt("rounded_smear"),
                    DropShadow = SpriteAt("rounded_drop_shadow"),
                    Gloss = SpriteAt("gloss"),
                    CardPlus = SpriteAt("card_plus"),
                    Play = SpriteAt("play"),
                    Heart = AssetDatabase.LoadAssetAtPath<Sprite>(HeartSpritePath),
                    TitleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath),
                    HandFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HandFontPath),
                };
                if (kit.Flat == null || kit.Gradient == null || kit.Shadow == null || kit.Glow == null
                    || kit.Smear == null || kit.DropShadow == null || kit.Gloss == null || kit.CardPlus == null
                    || kit.Play == null || kit.Heart == null
                    || kit.TitleFont == null || kit.HandFont == null)
                {
                    return null;
                }

                kit.Title = TextMaterial(kit.TitleFont, "Title", Vermilion.Outline, 0.25f, true);
                kit.Number = TextMaterial(kit.TitleFont, "Number", PanelStroke, 0.22f, true);
                kit.ButtonGreen = TextMaterial(kit.TitleFont, "Button Green", Green.Outline, 0.25f, true);
                kit.ButtonRed = TextMaterial(kit.TitleFont, "Button Red", Danger.Outline, 0.25f, true);
                kit.ButtonPlum = TextMaterial(kit.TitleFont, "Button Plum", Plum.Outline, 0.25f, true);
                kit.Plain = TextMaterial(kit.TitleFont, "Plain", Color.clear, 0f, false);
                return kit;
            }

            private static Sprite SpriteAt(string name)
            {
                return AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + name + ".png");
            }

            // One material per text role, kept as an asset beside the font and updated in place, so labels
            // keep their reference across rebuilds.
            private static Material TextMaterial(TMP_FontAsset font, string role, Color outline, float width,
                bool underlay)
            {
                var folder = $"{FontFolder}/{MaterialFolderName}";
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    AssetDatabase.CreateFolder(FontFolder, MaterialFolderName);
                }

                var path = $"{folder}/{font.name} {role}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(font.material);
                    AssetDatabase.CreateAsset(material, path);
                }
                else
                {
                    material.CopyPropertiesFromMaterial(font.material);
                }

                material.shaderKeywords = font.material.shaderKeywords;
                material.SetColor(ShaderUtilities.ID_OutlineColor, outline);
                material.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
                if (underlay)
                {
                    material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                    material.SetColor(ShaderUtilities.ID_UnderlayColor, ShadowColor);
                    material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
                    material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.2f);
                }
                else
                {
                    material.DisableKeyword(ShaderUtilities.Keyword_Underlay);
                }

                EditorUtility.SetDirty(material);
                return material;
            }
        }
    }
}
