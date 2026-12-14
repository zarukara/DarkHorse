using System;
using System.Collections.Generic;
using CombatSystem;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace WeaponSystem
{
    public sealed class ProjectilePool : IDisposable
    {
        private readonly List<Projectile> _active = new(64);
        private readonly ObjectPool<Projectile> _pool;

        public ProjectilePool(Projectile prefab)
        {
            _pool = new ObjectPool<Projectile>(() => Object.Instantiate(prefab),
                actionOnRelease: shot => shot.gameObject.SetActive(false),
                actionOnDestroy: shot => { if (shot) Object.Destroy(shot.gameObject); });
        }

        public Vector3 Fire(ShotTarget target, Vector3 origin, Vector3 direction, int damage, float speed, float range)
        {
            Projectile shot = _pool.Get();
            shot.Launch(target, origin, direction, damage, speed, range);
            _active.Add(shot);
            return shot.transform.position;
        }

        public void Tick(float deltaTime, Health player)
        {
            if (_active.Count == 0)
                return;

            Physics.SyncTransforms();
            for (int i = _active.Count - 1; i >= 0 && player.IsAlive; i--)
            {
                if (!_active[i].Advance(deltaTime))
                    Release(i);
            }
        }

        public void Clear()
        {
            while (_active.Count > 0)
                Release(_active.Count - 1);
        }

        private void Release(int index)
        {
            Projectile shot = _active[index];
            int last = _active.Count - 1;
            _active[index] = _active[last];
            _active.RemoveAt(last);
            if (shot)
                _pool.Release(shot);
        }

        public void Dispose()
        {
            Clear();
            _pool.Dispose();
        }
    }
}
