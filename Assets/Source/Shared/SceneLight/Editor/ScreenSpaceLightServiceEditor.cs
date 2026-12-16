using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BalloonParty.Shared.SceneLight.Editor
{
    /// <summary>
    ///     Live play-mode preview of the screen-space light buffer: RGB is bounce color, A is shadow amount.
    /// </summary>
    [CustomEditor(typeof(ScreenSpaceLightService))]
    internal sealed class ScreenSpaceLightServiceEditor : UnityEditor.Editor
    {
        private const string SortingLayerField = "_sortingLayerName";

        public override void OnInspectorGUI()
        {
            DrawSettings();

            var service = (ScreenSpaceLightService)target;
            var texture = service.LightTexture;

            EditorGUILayout.Space();

            if (texture == null)
            {
                EditorGUILayout.HelpBox(
                    Application.isPlaying
                        ? "No light buffer yet — it builds on the first rendered frame."
                        : "Light buffer preview is available in play mode.",
                    MessageType.Info);
                return;
            }

            var aspect = (float)texture.width / texture.height;

            EditorGUILayout.LabelField(
                $"Bounce color (RGB)  {texture.width} × {texture.height}", EditorStyles.boldLabel);
            EditorGUI.DrawPreviewTexture(GUILayoutUtility.GetAspectRect(aspect), texture);

            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Shadow amount (A)", EditorStyles.boldLabel);
            EditorGUI.DrawTextureAlpha(GUILayoutUtility.GetAspectRect(aspect), texture);

            Repaint();
        }

        private void DrawSettings()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script", SortingLayerField);

            var layer = serializedObject.FindProperty(SortingLayerField);
            var names = SortingLayer.layers.Select(sortingLayer => sortingLayer.name).ToArray();
            var selected = EditorGUILayout.Popup(
                new GUIContent(layer.displayName, layer.tooltip), Array.IndexOf(names, layer.stringValue), names);
            if (selected >= 0)
            {
                layer.stringValue = names[selected];
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
