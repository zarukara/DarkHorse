using System;
using PlayerSystem;
using UnityEngine;

namespace CoreSystem
{
    public enum SkillState { Locked, Available, Learned }

    public sealed class HeroSkills
    {
        private readonly ProgressionConfig _config;
        private readonly RunProgress _progress;
        private readonly PlayerMotor _motor;
        private readonly System.Random _random = new();
        private readonly int[][] _offered;
        private readonly HeroSkill[][] _learned;
        private readonly HeroSkill[][] _checkpoint;
        private int _wave;

        public int Health { get; private set; }
        public float Speed { get; private set; }
        public float Acceleration { get; private set; }
        public float AttractionRadius { get; private set; }
        public int Capacity { get; private set; }
        public int BranchCount => _config.Branches.Length;
        public SkillBranch Branch(int index) => _config.Branches[index];

        public HeroSkills(ProgressionConfig config, RunProgress progress, PlayerMotor motor)
        {
            _config = config;
            _progress = progress;
            _motor = motor;

            _learned = new HeroSkill[BranchCount][];
            _checkpoint = new HeroSkill[BranchCount][];
            _offered = new int[BranchCount][];
            for (int b = 0; b < BranchCount; b++)
            {
                var tiers = Branch(b).Tiers;
                _learned[b] = new HeroSkill[tiers.Length];
                _checkpoint[b] = new HeroSkill[tiers.Length];
                _offered[b] = new int[tiers.Length];
                Array.Fill(_offered[b], -1);
            }
            Recalculate();
        }

        internal void Roll(int wave)
        {
            if (wave == _wave) return;
            _wave = wave;
            for (int b = 0; b < BranchCount; b++)
            for (int t = 0; t < _offered[b].Length; t++)
            {
                if (_learned[b][t] != null) continue;
                int count = Branch(b).Tiers[t].Choices.Length;
                int previous = _offered[b][t];
                // Sample the other options without immediately repeating this tier.
                int next = _random.Next(previous < 0 || count == 1 ? count : count - 1);
                if (count > 1 && previous >= 0 && next >= previous) next++;
                _offered[b][t] = next;
            }
        }

        public HeroSkill Choice(int branch, int tier)
        {
            var learned = _learned[branch][tier];
            if (learned != null) return learned;
            return Branch(branch).Tiers[tier].Choices[Math.Max(0, _offered[branch][tier])];
        }

        public SkillState State(int branch, int tier)
        {
            var path = _learned[branch];
            if (path[tier] != null) return SkillState.Learned;
            return tier == 0 || path[tier - 1] != null ? SkillState.Available : SkillState.Locked;
        }

        internal bool Learn(int branch, int tier)
        {
            if (branch < 0 || branch >= BranchCount || tier < 0 || tier >= _learned[branch].Length ||
                State(branch, tier) != SkillState.Available) return false;
            var skill = Choice(branch, tier);
            if (!_progress.TrySpendPoints(skill.Cost)) return false;
            _learned[branch][tier] = skill;
            Recalculate();
            return true;
        }

        internal void SaveCheckpoint() => Copy(_learned, _checkpoint);

        internal void RestoreCheckpoint()
        {
            Copy(_checkpoint, _learned);
            Recalculate();
        }

        private static void Copy(HeroSkill[][] from, HeroSkill[][] to)
        {
            for (int i = 0; i < from.Length; i++)
                Array.Copy(from[i], to[i], from[i].Length);
        }

        private void Recalculate()
        {
            Health = _motor.BaseHealth;
            Speed = _motor.BaseSpeed;
            Acceleration = _motor.BaseAcceleration;
            AttractionRadius = _config.AttractionRadius;
            Capacity = Mathf.Max(1, _config.InitialCapacity);
            foreach (var branch in _learned)
            foreach (var skill in branch)
            {
                if (skill == null) continue;
                switch (skill.Effect)
                {
                    case SkillEffect.Health: Health += Mathf.RoundToInt(skill.Amount); break;
                    case SkillEffect.Speed: Speed += skill.Amount; break;
                    case SkillEffect.Acceleration: Acceleration += skill.Amount; break;
                    case SkillEffect.Attraction: AttractionRadius += skill.Amount; break;
                    case SkillEffect.Slots: Capacity += Mathf.RoundToInt(skill.Amount); break;
                }
            }
        }
    }
}
