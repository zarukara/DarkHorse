using System;
using System.Collections.Generic;
using CombatSystem;
using UnityEngine;
using UnityEngine.Pool;
using WeaponSystem;
using Object = UnityEngine.Object;

namespace EnemySystem
{
    internal sealed class Enemy
    {
        public readonly Combatant Actor;
        public readonly IEnemyBehaviour Behaviour;
        public readonly EnemyFactory Factory;
        public Vector3 NextPosition;

        public Enemy(Combatant actor, IEnemyBehaviour behaviour, EnemyFactory factory)
        {
            Actor = actor;
            Behaviour = behaviour;
            Factory = factory;
            Actor.Health.Died += Hide;
        }

        public void Hide() => Actor.gameObject.SetActive(false);

        public void Destroy()
        {
            Actor.Health.Died -= Hide;
            if (Actor)
                Object.Destroy(Actor.gameObject);
        }
    }

    internal sealed class EnemyFactory : IDisposable
    {
        private readonly EnemyConfig _config;
        private readonly ObjectPool<Enemy> _pool;

        public EnemyFactory(EnemyConfig config, ProjectilePool shots, IReadOnlyList<Enemy> enemies)
        {
            _config = config;
            _pool = new ObjectPool<Enemy>(() =>
            {
                IEnemyBehaviour behaviour = config.Type == EnemyType.Melee
                    ? new MeleeBehaviour(config)
                    : new RangedBehaviour(config, shots, enemies);
                return new Enemy(Object.Instantiate(config.Prefab), behaviour, this);
            }, actionOnRelease: enemy => enemy.Hide(), actionOnDestroy: enemy => enemy.Destroy());
        }

        public Enemy Spawn(Vector3 position, float extent)
        {
            Enemy enemy = _pool.Get();
            enemy.Behaviour.Reset(extent);
            enemy.Actor.Respawn(_config.Health, position);
            enemy.Actor.gameObject.SetActive(true);
            return enemy;
        }

        public void Release(Enemy enemy) => _pool.Release(enemy);
        public void Dispose() => _pool.Dispose();
    }
}
