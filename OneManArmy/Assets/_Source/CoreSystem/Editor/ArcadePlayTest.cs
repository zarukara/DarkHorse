using System;
using EnemySystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;

namespace CoreSystem
{
    [InitializeOnLoad]
    internal static class ArcadePlayTest
    {
        private const string Key = "OneManArmy.ArcadeTest.";
        private const string Combat = "Assets/_Presentation/Scenes/CombatSandbox.unity";

        static ArcadePlayTest() => EditorApplication.playModeStateChanged += Restore;

        public static void Start(int number, int seed, int profile, int archetype)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            SessionState.SetString(Key + "Scene", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetInt(Key + "Number", number);
            SessionState.SetInt(Key + "Seed", seed);
            SessionState.SetInt(Key + "Profile", profile);
            SessionState.SetInt(Key + "Archetype", archetype);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Combat);
            EditorApplication.EnterPlaymode();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Configure()
        {
            int number = SessionState.GetInt(Key + "Number", 0);
            if (number == 0) return;

            var cfg = AssetDatabase.LoadAssetAtPath<ArcadeConfig>(ArcadeBalanceEditor.ConfigPath);
            var source = new ArcadeWaveSource(cfg, SessionState.GetInt(Key + "Seed", 0));
            for (int i = 1; i < number; i++) source.Next();
            source.PreviewProfile = SessionState.GetInt(Key + "Profile", -1);
            source.PreviewArchetype = SessionState.GetInt(Key + "Archetype", -1);

            IDisposable installation = LifetimeScope.Enqueue(builder => builder.RegisterInstance<IWaveSource>(source));
            SceneManager.sceneLoaded += OnLoaded;
            void OnLoaded(Scene scene, LoadSceneMode mode)
            {
                SceneManager.sceneLoaded -= OnLoaded;
                installation.Dispose();
            }
        }

        private static void Restore(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode || SessionState.GetInt(Key + "Number", 0) == 0) return;
            string previous = SessionState.GetString(Key + "Scene", "");
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous)
                ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
            SessionState.EraseString(Key + "Scene");
            SessionState.EraseInt(Key + "Number");
            SessionState.EraseInt(Key + "Seed");
            SessionState.EraseInt(Key + "Profile");
            SessionState.EraseInt(Key + "Archetype");
        }
    }
}
