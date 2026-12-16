using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

namespace BalloonParty.Editor
{
    /// <summary>
    ///     Makes a TextMeshPro sprite asset from an atlas of square cells side by side, one named sprite a cell, for a
    ///     line of text to draw its icons from. Building it again rebuilds the tables in the same asset, so the asset
    ///     keeps its GUID.
    /// </summary>
    internal static class SpriteAssetAtlas
    {
        private const string ShaderName = "TextMeshPro/Sprite";
        private const string Version = "1.1.0";

        /// <param name="assetPath">
        ///     TMP finds a sprite asset named in a sprite tag under Resources/(its sprite asset path), so the folder must
        ///     end in that.
        /// </param>
        /// <param name="names">The atlas's cells, left to right.</param>
        /// <param name="aboveBaseline">How far an icon's top rises above the baseline, of its height.</param>
        /// <param name="mipmaps">For an icon drawn much smaller than its cell.</param>
        internal static void Build(
            string atlasPath, string assetPath, string[] names, float aboveBaseline, bool mipmaps)
        {
            var atlas = ImportAtlas(atlasPath, mipmaps);
            if (atlas == null)
            {
                Debug.LogWarning($"[SpriteAssetAtlas] No {atlasPath}; run its script in Tools/art.");
                return;
            }

            var cell = atlas.height;
            if (atlas.width != cell * names.Length)
            {
                Debug.LogWarning(
                    $"[SpriteAssetAtlas] {atlasPath} is {atlas.width}x{cell}, not {names.Length} square cells.");
                return;
            }

            var asset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(assetPath);
            if (asset == null)
            {
                EnsureFolder(assetPath.Substring(0, assetPath.LastIndexOf('/')));
                asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            // Set before the material: an asset with a material and no version is taken for a legacy one and
            // "upgraded", which rebuilds its tables from the old sprite list.
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("m_Version").stringValue = Version;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            asset.hashCode = TMP_TextUtilities.GetSimpleHashCode(asset.name);
            asset.spriteSheet = atlas;
            FillTables(asset, names, cell, aboveBaseline);
            asset.material = Material(asset, atlas);
            asset.UpdateLookupTables();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            Debug.Log($"[SpriteAssetAtlas] {assetPath}: {names.Length} icons from {atlasPath}.");
        }

        // Pointsize left at 0, so TMP sizes each icon to the font's ascent: it stands as tall as a capital.
        private static void FillTables(TMP_SpriteAsset asset, string[] names, int cell, float aboveBaseline)
        {
            var glyphs = asset.spriteGlyphTable;
            var characters = asset.spriteCharacterTable;
            glyphs.Clear();
            characters.Clear();
            for (var i = 0; i < names.Length; i++)
            {
                var metrics = new GlyphMetrics(cell, cell, 0f, cell * aboveBaseline, cell);
                var glyph = new TMP_SpriteGlyph((uint)i, metrics, new GlyphRect(i * cell, 0, cell, cell), 1f, 0);
                glyphs.Add(glyph);
                characters.Add(new TMP_SpriteCharacter(0xFFFE, asset, glyph) { name = names[i] });
            }
        }

        private static Material Material(TMP_SpriteAsset asset, Texture2D atlas)
        {
            var material = asset.material;
            if (material == null)
            {
                material = new Material(Shader.Find(ShaderName)) { name = $"{asset.name} Material" };
                AssetDatabase.AddObjectToAsset(material, asset);
            }

            material.SetTexture(ShaderUtilities.ID_MainTex, atlas);
            return material;
        }

        // A plain texture, sampled whole by the sprite material.
        private static Texture2D ImportAtlas(string path, bool mipmaps)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
            {
                return null;
            }

            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = mipmaps;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = mipmaps ? FilterMode.Trilinear : FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            if (EditorUtility.IsDirty(importer))
            {
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var slash = path.LastIndexOf('/');
            var parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
