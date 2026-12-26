using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace CoreSystem
{
    public sealed class GoldPickups : IDisposable
    {
        private sealed class Coin
        {
            public readonly Transform Model;
            public Vector3 Position;
            public int Value;
            public float Speed;

            public Coin(Transform model) => Model = model;
        }

        private readonly ProgressionConfig _config;
        private readonly RunProgress _progress;
        private readonly HeroSkills _skills;
        private readonly ObjectPool<Coin> _pool;
        private readonly List<Coin> _active = new(128);
        private readonly float _height;

        public GoldPickups(ProgressionConfig config, RunProgress progress, HeroSkills skills)
        {
            _config = config;
            _progress = progress;
            _skills = skills;
            _height = config.CoinPrefab.localScale.y;
            _pool = new ObjectPool<Coin>(() => new Coin(Object.Instantiate(config.CoinPrefab)),
                actionOnRelease: coin => coin.Model.gameObject.SetActive(false),
                actionOnDestroy: coin => { if (coin.Model) Object.Destroy(coin.Model.gameObject); });
        }

        public void Drop(Vector3 position, int value)
        {
            if (value <= 0)
                return;

            var coin = _pool.Get();
            position.y = _height;
            coin.Position = position;
            coin.Value = value;
            coin.Speed = 0f;
            coin.Model.position = position;
            coin.Model.gameObject.SetActive(true);
            _active.Add(coin);
        }

        public void Tick(float deltaTime, Vector3 player)
        {
            player.y = _height;
            float radius = Mathf.Max(_skills.AttractionRadius, _config.PickupRadius);
            float pickupSquared = _config.PickupRadius * _config.PickupRadius;
            long collected = 0;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Coin coin = _active[i];
                float squared = (player - coin.Position).sqrMagnitude;
                if (coin.Speed == 0f && squared > radius * radius)
                    continue;

                coin.Speed = Mathf.Max(coin.Speed, _config.AttractionSpeed) + _config.Acceleration * deltaTime;
                coin.Position = Vector3.MoveTowards(coin.Position, player, coin.Speed * deltaTime);
                if ((player - coin.Position).sqrMagnitude > pickupSquared)
                {
                    coin.Model.position = coin.Position;
                    continue;
                }

                collected += coin.Value;
                Release(i);
            }
            _progress.AddGold(collected);
        }

        private void Release(int index)
        {
            Coin coin = _active[index];
            int last = _active.Count - 1;
            _active[index] = _active[last];
            _active.RemoveAt(last);
            if (coin.Model)
                _pool.Release(coin);
        }

        public void Clear(bool collect = false)
        {
            long total = 0;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (collect) total += _active[i].Value;
                Release(i);
            }
            _progress.AddGold(total);
        }

        public void Dispose()
        {
            Clear();
            _pool.Dispose();
        }
    }
}
