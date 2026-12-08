using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace BalloonParty.Shared.Extensions
{
    internal static class SceneExtensions
    {
        // A scene hidden twice keeps the first handle: the second would find everything off already and restore
        // nothing. The game leaving for the launch screen hides itself, and the launch screen takes that handle.
        private static readonly Dictionary<Scene, SceneRenderingHandle> Suppressed = new();

        /// <summary>
        ///     Disables all enabled Cameras, Canvases, AudioListeners and EventSystems; returns a handle to restore them.
        ///     A scene already suppressed hands back the handle that holds it.
        /// </summary>
        public static SceneRenderingHandle SuppressRendering(this Scene scene)
        {
            if (Suppressed.TryGetValue(scene, out var held))
            {
                return held;
            }

            var handle = new SceneRenderingHandle(scene);
            Suppressed[scene] = handle;

            foreach (var root in scene.GetRootGameObjects())
            {
                Collect(root, handle.Cameras);
                Collect(root, handle.Canvases);
                Collect(root, handle.Listeners);
                Collect(root, handle.EventSystems);
            }

            return handle;
        }

        internal static void Release(SceneRenderingHandle handle)
        {
            if (Suppressed.TryGetValue(handle.Scene, out var held) && held == handle)
            {
                Suppressed.Remove(handle.Scene);
            }
        }

        // Enter Play Mode Options can keep statics between play sessions; scenes from the last one are gone.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearOnPlay()
        {
            Suppressed.Clear();
        }

        private static void Collect<T>(GameObject root, List<T> targets)
            where T : Behaviour
        {
            foreach (var component in root.GetComponentsInChildren<T>(true))
            {
                if (component.enabled)
                {
                    component.enabled = false;
                    targets.Add(component);
                }
            }
        }
    }

    internal class SceneRenderingHandle
    {
        internal readonly Scene Scene;
        internal readonly List<Camera> Cameras = new();
        internal readonly List<Canvas> Canvases = new();
        internal readonly List<AudioListener> Listeners = new();
        internal readonly List<EventSystem> EventSystems = new();

        internal SceneRenderingHandle(Scene scene)
        {
            Scene = scene;
        }

        public void Restore()
        {
            SceneExtensions.Release(this);
            Restore(Cameras);
            Restore(Canvases);
            Restore(Listeners);
            Restore(EventSystems);
        }

        private static void Restore<T>(List<T> targets)
            where T : Behaviour
        {
            foreach (var component in targets)
            {
                if (component != null)
                {
                    component.enabled = true;
                }
            }

            targets.Clear();
        }
    }
}
