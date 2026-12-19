using System;
using System.Collections.Generic;
using CombatSystem;
using UnityEngine;
using WeaponSystem;
using Random = UnityEngine.Random;

namespace EnemySystem
{
    public sealed class EnemySpawner : IEnemyTargets, IDisposable
    {
        private readonly WaveSchedule _schedule;
        private readonly EnemyFactory _melee;
        private readonly EnemyFactory _ranged;
        private readonly List<Enemy> _active;
        private float _extent;
        private WaveParameters _wave;

        public event Action<Vector3, EnemyConfig> EnemyKilled;
        public int Count => _active.Count;
        public Combatant this[int index] => _active[index].Actor;

        public EnemySpawner(WaveSchedule schedule, ProjectilePool shots)
        {
            _schedule = schedule;
            _active = new List<Enemy>();
            _melee = new EnemyFactory(schedule.Melee, shots, _active);
            _ranged = new EnemyFactory(schedule.Ranged, shots, _active);
        }

        public void Reset(float halfSize, WaveParameters wave)
        {
            Clear();
            _extent = Mathf.Max(0f, halfSize - _schedule.EdgeInset);
            _wave = wave;
            if (_active.Capacity < wave.EnemyLimit)
                _active.Capacity = wave.EnemyLimit;
            _schedule.Restart(wave.SpawnRate);
        }

        public void Tick(float deltaTime, Combatant player)
        {
            _schedule.Advance(deltaTime);
            while (_schedule.TryTakeGroup(out EnemyWave wave))
                SpawnGroup(wave, player.Position);

            for (int i = 0; i < _active.Count; i++)
            {
                Enemy enemy = _active[i];
                if (!enemy.Actor.Health.IsAlive)
                {
                    RecycleKill(i--);
                    continue;
                }
                enemy.NextPosition = enemy.Actor.Position + enemy.Behaviour.Step(enemy.Actor, player, deltaTime);
                if (!player.Health.IsAlive)
                    return;
            }

            Separate(deltaTime);
            for (int i = 0; i < _active.Count; i++)
            {
                Vector3 position = _active[i].NextPosition;
                position.x = Mathf.Clamp(position.x, -_extent, _extent);
                position.z = Mathf.Clamp(position.z, -_extent, _extent);
                var actor = _active[i].Actor;
                actor.transform.position = position;
                if (actor.Pose)
                    actor.Pose.Face(player.Position - position);
            }
        }

        private void SpawnGroup(EnemyWave wave, Vector3 player)
        {
            float rangedChance = _wave.RangedChance(wave.RangedPercent);
            for (int i = 0; i < wave.GroupSize && Count < _wave.EnemyLimit; i++)
            {
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    float edge = Random.value < 0.5f ? -_extent : _extent;
                    float along = Random.Range(-_extent, _extent);
                    Vector3 point = Random.value < 0.5f
                        ? new Vector3(edge, 0f, along)
                        : new Vector3(along, 0f, edge);
                    if ((point - player).sqrMagnitude < _schedule.SafeDistance * _schedule.SafeDistance)
                        continue;

                    EnemyFactory factory = rangedChance >= 1f || Random.value < rangedChance ? _ranged : _melee;
                    _active.Add(factory.Spawn(point, _extent, _wave));
                    break;
                }
            }
        }

        private void Separate(float deltaTime)
        {
            float spacing = _schedule.Separation;
            float maxShift = _schedule.SeparationSpeed * deltaTime;
            for (int i = 0; i < _active.Count; i++)
            {
                Enemy a = _active[i];
                for (int j = i + 1; j < _active.Count; j++)
                {
                    Enemy b = _active[j];
                    Vector3 offset = a.NextPosition - b.NextPosition;
                    if (offset.sqrMagnitude >= spacing * spacing)
                        continue;

                    float distance = offset.magnitude;
                    Vector3 axis = distance > 0.0001f ? offset / distance : Vector3.right;
                    Vector3 shift = axis * Mathf.Min(maxShift, (spacing - distance) * 0.5f);
                    a.NextPosition += shift;
                    b.NextPosition -= shift;
                }
            }
        }

        // Recycle only after attacks have finished iterating over the targets.
        public void RecycleDead()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                if (!_active[i].Actor.Health.IsAlive)
                    RecycleKill(i);
        }

        private void RecycleKill(int index)
        {
            Enemy enemy = _active[index];
            EnemyKilled?.Invoke(enemy.Actor.Position, enemy.Factory.Config);
            Release(index);
        }

        private void Release(int index)
        {
            Enemy enemy = _active[index];
            _active[index] = _active[_active.Count - 1];
            _active.RemoveAt(_active.Count - 1);
            if (enemy.Actor)
                enemy.Factory.Release(enemy);
            else
                enemy.Destroy();
        }

        public void Clear()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                Release(i);
        }

        public void Dispose()
        {
            Clear();
            _melee.Dispose();
            _ranged.Dispose();
        }
    }
}
