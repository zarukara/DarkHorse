using UISystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;

namespace CoreSystem
{
    [DisallowMultipleComponent]
    public sealed class MainMenuActions : MonoBehaviour
    {
        [SerializeField, Tooltip("Name or build path of the Arcade scene.")]
        private string _arcadeScene;

        [SerializeField] private LoadoutView _loadout;

        private bool _loading;

        public async void StartArcade()
        {
            if (_loading || !_loadout.TryGetLoadout(out var weapons))
                return;

            if (!Application.CanStreamedLevelBeLoaded(_arcadeScene))
            {
                Debug.LogError($"Arcade scene '{_arcadeScene}' is missing from the build.", this);
                return;
            }

            _loading = true;
            // The registration only lives while the new scene builds its combat scope.
            using (LifetimeScope.Enqueue(builder => builder.RegisterInstance(weapons)))
            {
                await SceneManager.LoadSceneAsync(_arcadeScene, LoadSceneMode.Single);
            }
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
