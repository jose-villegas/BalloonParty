using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace BalloonParty.Editor
{
    /// <summary>
    ///     Keeps Google's Android Resolver from resolving by itself and from asking first. Its question, opened from
    ///     inside a build, hangs the Editor, and it copies its per-machine preferences back over
    ///     <c>ProjectSettings/GvhProjectSettings.xml</c> when scripts reload, so the project file alone doesn't hold.
    ///     Resolve by hand (Assets &gt; External Dependency Manager &gt; Android Resolver &gt; Resolve) when a
    ///     package's Android libraries change.
    /// </summary>
    [InitializeOnLoad]
    internal sealed class AndroidResolverManual : IPreprocessBuildWithReport
    {
        private const string SettingsType = "GooglePlayServices.SettingsDialog";

        private static readonly string[] Switches = { "EnableAutoResolution", "PromptBeforeAutoResolution" };

        // Ahead of the resolver's own build hook.
        public int callbackOrder => int.MinValue;

        static AndroidResolverManual()
        {
            EditorApplication.delayCall += TurnOff;
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            TurnOff();
        }

        // Every loaded copy of the resolver: a package can bring its own beside Unity's. Their own setters write both
        // the project file and the preferences.
        private static void TurnOff()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType(SettingsType);
                if (type != null)
                {
                    TurnOff(type);
                }
            }
        }

        private static void TurnOff(Type type)
        {
            foreach (var name in Switches)
            {
                var property = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (property != null && property.CanWrite && property.GetValue(null) is true)
                {
                    property.SetValue(null, false);
                }
            }
        }
    }
}
