using System;
using EnemySystem;
using PlayerSystem;
using UISystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer.Unity;
using WeaponSystem;

namespace CoreSystem
{
    public sealed class CombatRun : IStartable, ITickable, IDisposable
    {
        private const int MainMenuBuildIndex = 0;

        private readonly Arena _arena;
        private readonly PlayerMotor _player;
        private readonly FollowCamera _camera;
        private readonly PlayerControls _controls;
        private readonly EnemySpawner _enemies;
        private readonly ProjectilePool _shots;
        private readonly WeaponInventory _inventory;
        private readonly ArsenalView _arsenal;
        private readonly WaveSchedule _waves;
        private readonly WaveHud _hud;
        private readonly Vector3 _start;

        private enum RunState { Ready, Running, Completed, Dead, Leaving }
        private RunState _state;
        private double _remainingSeconds;

        public event Action WaveStarted;
        public event Action WaveCompleted;

        public CombatRun(Arena arena, PlayerMotor player, FollowCamera camera, PlayerControls controls,
            EnemySpawner enemies, ProjectilePool shots, WeaponInventory inventory, ArsenalView arsenal,
            WaveSchedule waves, WaveHud hud)
        {
            _arena = arena;
            _player = player;
            _camera = camera;
            _controls = controls;
            _enemies = enemies;
            _shots = shots;
            _inventory = inventory;
            _arsenal = arsenal;
            _waves = waves;
            _hud = hud;
            _start = player.transform.position;
        }

        public void Start()
        {
            _arsenal.Bind(_inventory);
            _player.Actor.Health.Died += OnDeath;
            Restart();
        }

        private void Restart()
        {
            _arena.ApplySize();
            _enemies.Reset(_arena.HalfSize);
            _shots.Clear();
            _inventory.Reset();
            _player.gameObject.SetActive(true);
            _player.Respawn(_start);
            _camera.ResetView();
            _arsenal.ResetView();
            Physics.SyncTransforms();
            if (_state != RunState.Ready)
                Debug.Log("Run restarted.");

            int duration = Mathf.Max(1, _waves.WaveDurationSeconds);
            _remainingSeconds = duration;
            _hud.ResetView(duration);
            _state = RunState.Running;
            WaveStarted?.Invoke();
        }

        public void Tick()
        {
            if (_state == RunState.Leaving)
                return;

            if (_controls.ReturnToMenuPressed)
            {
                _state = RunState.Leaving;
                SceneManager.LoadSceneAsync(MainMenuBuildIndex, LoadSceneMode.Single);
                return;
            }

            if (_controls.RestartPressed)
            {
                Restart();
                return;
            }

            if (_state != RunState.Running)
                return;

            if (_controls.InvulnerabilityPressed)
            {
                var health = _player.Actor.Health;
                health.IsInvulnerable = !health.IsInvulnerable;
                Debug.Log($"Invulnerability: {health.IsInvulnerable}");
            }

            // Resolve hits in the final slice of combat before awarding the wave.
            double deltaTime = Math.Min(Time.deltaTime, _remainingSeconds);
            Step((float)deltaTime, _controls.Movement, _controls.Cursor);
            if (_state != RunState.Running)
                return;

            _remainingSeconds -= deltaTime;
            _hud.SetTime((int)Math.Ceiling(_remainingSeconds));
            if (_remainingSeconds <= 0)
                CompleteWave();
        }

        private void Step(float deltaTime, Vector2 input, Vector2? cursor)
        {
            Vector3 movement = _camera.GetMovement(input);
            _player.Move(movement, deltaTime);
            Vector3 origin = _player.Actor.Position;
            Vector3? manualAim = cursor.HasValue
                ? _camera.GetAim(cursor.Value, origin, _player.transform.forward)
                : null;
            _player.Face(manualAim ?? movement, deltaTime);

            _enemies.Tick(deltaTime, _player.Actor);
            if (_state != RunState.Running)
                return;

            Vector3? primaryAim = _inventory.Tick(deltaTime, origin, manualAim);
            if (primaryAim.HasValue)
                _arsenal.AimPrimary(primaryAim.Value, manualAim.HasValue, deltaTime);
            _shots.Tick(deltaTime, _player.Actor.Health);
            _enemies.RecycleDead();
        }

        private void CompleteWave()
        {
            _state = RunState.Completed;
            _enemies.Clear();
            _shots.Clear();
            _arsenal.ClearAttackEffects();
            var health = _player.Actor.Health;
            health.Heal(health.Maximum);
            _hud.ShowCompletion();
            WaveCompleted?.Invoke();
        }

        private void OnDeath()
        {
            _state = RunState.Dead;
            _arsenal.ClearAttackEffects();
            _player.gameObject.SetActive(false);
            Debug.Log("Player died. Press R to restart.");
        }

        public void Dispose() => _player.Actor.Health.Died -= OnDeath;
    }
}
