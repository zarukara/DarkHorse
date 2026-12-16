using System;
using EnemySystem;
using PlayerSystem;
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
        private readonly Vector3 _start;

        private enum RunState { Ready, Running, Dead, Leaving }
        private RunState _state;

        public CombatRun(Arena arena, PlayerMotor player, FollowCamera camera, PlayerControls controls,
            EnemySpawner enemies, ProjectilePool shots, WeaponInventory inventory, ArsenalView arsenal)
        {
            _arena = arena;
            _player = player;
            _camera = camera;
            _controls = controls;
            _enemies = enemies;
            _shots = shots;
            _inventory = inventory;
            _arsenal = arsenal;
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
            _state = RunState.Running;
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

            Step(Time.deltaTime, _controls.Movement, _controls.Cursor);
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

            _inventory.Tick(deltaTime, origin, manualAim);
            _shots.Tick(deltaTime, _player.Actor.Health);
            _enemies.RecycleDead();
        }

        private void OnDeath()
        {
            _state = RunState.Dead;
            _arsenal.ResetView();
            _player.gameObject.SetActive(false);
            Debug.Log("Player died. Press R to restart.");
        }

        public void Dispose() => _player.Actor.Health.Died -= OnDeath;
    }
}
