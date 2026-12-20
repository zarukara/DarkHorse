using UISystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;

namespace CoreSystem
{
    [DisallowMultipleComponent]
    public sealed class MainMenuActions : LifetimeScope
    {
        [SerializeField, Tooltip("Name or build path of the Arcade scene.")]
        private string _arcadeScene;

        [SerializeField] private LoadoutView _loadout;
        [SerializeField] private MenuScreen _home;
        [SerializeField] private MenuScreen _equipment;
        [SerializeField] private GameObject _logo;

        private const int MainMenuBuildIndex = 0;
        private bool _loading;
        private bool _openEquipment;

        private void Start()
        {
            if (!_openEquipment) return;
            _logo.SetActive(false);
            _home.SwitchTo(_equipment);
        }

        // Only the entry screen travels between scenes. The old run stays in the combat scope.
        public static async void Open(bool chooseEquipment)
        {
            if (!chooseEquipment)
            {
                await SceneManager.LoadSceneAsync(MainMenuBuildIndex, LoadSceneMode.Single);
                return;
            }

            using (Enqueue(builder => builder.RegisterBuildCallback(container =>
                       container.Resolve<MainMenuActions>()._openEquipment = true)))
            {
                await SceneManager.LoadSceneAsync(MainMenuBuildIndex, LoadSceneMode.Single);
            }
        }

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
