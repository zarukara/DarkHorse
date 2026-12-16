using CombatSystem;
using EnemySystem;
using PlayerSystem;
using UISystem;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using WeaponSystem;

namespace CoreSystem
{
    public sealed class CombatScope : LifetimeScope
    {
        [SerializeField] private Arena _arena;
        [SerializeField] private PlayerMotor _player;
        [SerializeField] private FollowCamera _camera;
        [SerializeField] private ArsenalView _arsenal;
        [SerializeField] private LoadoutConfig _loadout;
        [SerializeField] private WaveSchedule _waves;
        [SerializeField] private Projectile _projectile;
        [SerializeField] private WaveHud _waveHud;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterInstance(_arena);
            builder.RegisterInstance(_player);
            builder.RegisterInstance(_camera);
            builder.RegisterInstance(_arsenal);
            builder.RegisterInstance(_waves);
            builder.RegisterInstance(_projectile);
            builder.RegisterInstance(_waveHud);

            builder.Register<PlayerControls>(Lifetime.Singleton);
            builder.Register<ProjectilePool>(Lifetime.Singleton);
            builder.Register<EnemySpawner>(Lifetime.Singleton).AsSelf().As<IEnemyTargets>();

            // Opening CombatSandbox directly keeps the prototype loadout.
            builder.Register<WeaponInventory>(Lifetime.Singleton)
                .WithParameter<WeaponConfig[]>(resolver =>
                    resolver.TryResolve<WeaponConfig[]>(out var selected) ? selected : _loadout.Weapons);
            builder.RegisterEntryPoint<CombatRun>().AsSelf();
        }
    }
}
