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
        private readonly IWaveSource _waves;
        private readonly WaveHud _hud;
        private readonly RunProgress _progress;
        private readonly GoldPickups _coins;
        private readonly Vector3 _start;

        private enum RunState { Ready, Running, Completed, Dead, Leaving }
        private RunState _state;
        private double _remainingSeconds;

        public WaveParameters Wave { get; private set; }
        public int WaveNumber => Wave.Number;

        public event Action WaveStarted;
        public event Action WaveCompleted;

        public CombatRun(Arena arena, PlayerMotor player, FollowCamera camera, PlayerControls controls,
            EnemySpawner enemies, ProjectilePool shots, WeaponInventory inventory, ArsenalView arsenal,
            IWaveSource waves, WaveHud hud, RunProgress progress, GoldPickups coins)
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
            _progress = progress;
            _coins = coins;
            _start = player.transform.position;
        }

        public void Start()
        {
            _arsenal.Bind(_inventory);
            _player.Actor.Health.Died += OnDeath;
            _enemies.EnemyKilled += OnKill;
            _progress.GoldChanged += OnGoldChanged;
            _progress.ExperienceChanged += OnExperienceChanged;
            NextWave();
        }

        private void NextWave()
        {
            Wave = _waves.Next();
            _progress.SaveCheckpoint();
            Restart();
        }

        private void Restart()
        {
            _coins.Clear();
            _progress.RestoreCheckpoint();
            _arena.ApplySize();
            _enemies.Reset(_arena.HalfSize, Wave);
            _shots.Clear();
            _inventory.Reset();
            _player.gameObject.SetActive(true);
            _player.Respawn(_start);
            _camera.ResetView();
            _arsenal.ResetView();
            Physics.SyncTransforms();

            _remainingSeconds = Wave.Duration;
            _hud.ResetView(Wave.Duration);
            OnGoldChanged(_progress.Gold);
            OnExperienceChanged(_progress.Experience, _progress.RequiredExperience);
#if UNITY_EDITOR
            _hud.SetDebugWave(Wave.Profile, Wave.Archetype, Wave.EnemyLimit);
#endif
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
                _coins.Clear();
                SceneManager.LoadSceneAsync(MainMenuBuildIndex, LoadSceneMode.Single);
                return;
            }

            if (_controls.RestartPressed)
            {
                Restart();
                return;
            }

            if (_state == RunState.Completed && _controls.NextWavePressed)
            {
                NextWave();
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
            if (_state != RunState.Running)
                return;

            _enemies.RecycleDead();
            _coins.Tick(deltaTime, origin);
#if UNITY_EDITOR
            _hud.SetEnemyCount(_enemies.Count);
#endif
        }

        private void CompleteWave()
        {
            _state = RunState.Completed;
            _coins.Clear(collect: true);
            _enemies.Clear();
            _shots.Clear();
            _arsenal.ClearAttackEffects();
            var health = _player.Actor.Health;
            health.Heal(health.Maximum);
#if UNITY_EDITOR
            _hud.SetEnemyCount(0);
#endif
            _hud.ShowCompletion(WaveNumber, _progress.Kills, _progress.WaveGold, _progress.WaveExperience);
            WaveCompleted?.Invoke();
        }

        private void OnGoldChanged(long value) => _hud.SetGold(WaveNumber, value);

        private void OnExperienceChanged(int current, int required) =>
            _hud.SetProgress(_progress.Level, current, required, _progress.SkillPoints);

        private void OnKill(Vector3 position, EnemyConfig enemy)
        {
            _progress.RecordKill();
            _progress.AddExperience(Mathf.RoundToInt(enemy.Experience * Wave.Experience));
            _coins.Drop(position, Mathf.RoundToInt(enemy.Gold * Wave.Gold));
        }

        private void OnDeath()
        {
            _state = RunState.Dead;
            _coins.Clear();
            _arsenal.ClearAttackEffects();
            _player.gameObject.SetActive(false);
            Debug.Log("Player died. Press R to restart.");
        }

        public void Dispose()
        {
            _player.Actor.Health.Died -= OnDeath;
            _enemies.EnemyKilled -= OnKill;
            _progress.GoldChanged -= OnGoldChanged;
            _progress.ExperienceChanged -= OnExperienceChanged;
        }
    }
}
