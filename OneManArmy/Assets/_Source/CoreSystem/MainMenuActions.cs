using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoreSystem
{
    [DisallowMultipleComponent]
    public sealed class MainMenuActions : MonoBehaviour
    {
        [SerializeField, Tooltip("Name or build path of the Arcade scene.")]
        private string _arcadeScene;

        private AsyncOperation _loading;

        public void StartArcade()
        {
            if (_loading != null)
                return;

            if (!Application.CanStreamedLevelBeLoaded(_arcadeScene))
            {
                Debug.LogError($"Arcade scene '{_arcadeScene}' is missing from the build.", this);
                return;
            }

            _loading = SceneManager.LoadSceneAsync(_arcadeScene, LoadSceneMode.Single);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
