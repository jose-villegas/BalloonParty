using BalloonParty.Shared.Diagnostics;
using BalloonParty.Shared.Extensions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BalloonParty.Game
{
    /// <summary>
    ///     The way back from the game to the launch screen (Quit, in the settings menu). The game scene stays loaded:
    ///     its scope owns objects that outlive scenes (the pools' root, the sky's quad), so it is hidden rather than
    ///     unloaded. Its canvases, listeners and event system go off at once, and the launch scene loads over it;
    ///     the launch scene's <c>SceneTransition</c> takes the game as already loaded, and shows it again on the
    ///     launch screen's way out.
    /// </summary>
    public class LaunchReturnView : MonoBehaviour, ILaunchReturn
    {
        [SerializeField] private string _sceneName = "Launcher";

        private bool _returning;

        bool ILaunchReturn.Return()
        {
            if (_returning)
            {
                return true;
            }

            _returning = true;
            var hidden = gameObject.scene.SuppressRendering();
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (SceneManager.LoadSceneAsync(_sceneName, LoadSceneMode.Additive) != null)
            {
                return true;
            }

            SceneManager.sceneLoaded -= OnSceneLoaded;
            hidden.Restore();
            _returning = false;
            Log.Error("LaunchReturn", $"Failed to load scene \"{_sceneName}\".", this);
            return false;
        }

        // The launch screen is the active scene while it shows, as it is at boot: what it makes goes there.
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != _sceneName)
            {
                return;
            }

            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.SetActiveScene(scene);
            _returning = false;
        }
    }
}
