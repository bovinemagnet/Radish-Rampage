using System;
using System.Collections.Generic;
using System.Linq;
using RadishRampage.Rules;
using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>Something a vegetable left on the ground: see <see cref="EnemyData.Leaves"/>.</summary>
    public struct Patch
    {
        public float2 Place;
        /// <summary>Where the vegetable was that left it, or threw it.</summary>
        public float2 From;
        public float Age;
        /// <summary>Which vegetable left it.</summary>
        public int Kind;
    }

    // What the vegetables leave behind, and what it does to Radish. It is gone within seconds, so it is never saved.
    public sealed partial class Run
    {
        public const int MostPatches = 60;
        /// <summary>However many are throwing, there is always somewhere to go.</summary>
        public const int MostInTheAir = 3;
        /// <summary>Seconds in which a patch grows and does nothing yet.</summary>
        public const float PatchWarning = 0.4f;
        private const float PatchFade = 0.3f;
        // Nobody sees or meets a trail that is further from Radish than this.
        private const float PatchesNear = 20f;
        // A little hop is enough.
        private const float OverAPatch = 0.35f;

        private readonly List<Patch> _patches = new List<Patch>();
        // By vegetable, as everything about the crowd is.
        private PatchStats[] _leaves;
        private bool _anyTrails;
        private float _slowed;

        public IReadOnlyList<Patch> Patches => _patches;
        /// <summary>True while Radish's eyes are watering.</summary>
        public bool IsSlowed => _slowed > 0f;

        public PatchStats WhatIs(in Patch patch) => _leaves[patch.Kind];

        /// <summary>How much of its size a patch has. It counts only at 1.</summary>
        public float Grown(in Patch patch)
        {
            PatchStats leaves = _leaves[patch.Kind];
            return math.saturate(math.min(patch.Age / (leaves.Flight > 0f ? leaves.Flight : PatchWarning), (leaves.Flight + leaves.Seconds - patch.Age) / PatchFade));
        }

        /// <summary>How far through the air a patch has come. 1 if it is lying on the ground.</summary>
        public float Flown(in Patch patch) => _leaves[patch.Kind].Flight > patch.Age ? patch.Age / _leaves[patch.Kind].Flight : 1f;

        private void LearnWhatTheyLeave()
        {
            _leaves = Array.ConvertAll(_content.Enemies, enemy => enemy.Leaves);
            _anyTrails = _leaves.Any(leaves => leaves.Every > 0f);
        }

        private void StepPatches()
        {
            bool wept = IsSlowed, burnt = false;
            _slowed = 0f;
            for (int i = _patches.Count - 1; i >= 0; i--)
            {
                Patch patch = _patches[i];
                PatchStats leaves = _leaves[patch.Kind];
                bool flying = Flown(patch) < 1f;
                patch.Age += _dt;
                _patches[i] = patch;
                if (flying && Flown(patch) >= 1f && FromRadish(patch.Place) < PatchesNear * PatchesNear) Events |= RunEvents.Splat;
                if (patch.Age >= leaves.Flight + leaves.Seconds) _patches.RemoveAt(i);
                else if (Grown(patch) >= 1f && !IsUnder && RadishAir < OverAPatch && math.distance(patch.Place, _radish.Position.xz) < leaves.Radius)
                {
                    _slowed = math.max(_slowed, leaves.Slows);
                    burnt |= leaves.Hurts;
                }
            }
            if (IsSlowed && !wept) Events |= RunEvents.Sniff;
            if (burnt) Hurt();

            if (!_anyTrails) return;
            for (int i = 0; i < _swarm.Count; i++)
            {
                PatchStats leaves = _leaves[_swarm.Kinds[i]];
                float every = leaves.Every;
                if (every <= 0f) continue;
                // Out of step with each other, without anybody having to remember when it last left something.
                float turn = Clock / every + i * 0.37f;
                if (math.floor(turn) > math.floor(turn - _dt / every) && math.distance(_swarm.Positions[i], _radish.Position.xz) < (leaves.Throws > 0f ? leaves.Throws : PatchesNear))
                    Leave(_swarm.Kinds[i], leaves.Throws > 0f ? LastSeen.xz : _swarm.Positions[i], _swarm.Positions[i]);
            }
        }

        private float FromRadish(float2 place) => math.distancesq(place, _radish.Position.xz);

        private void Leave(int kind, float2 place, float2 from)
        {
            if (_leaves[kind].Flight > 0f)
            {
                int flying = 0;
                foreach (Patch patch in _patches)
                    if (Flown(patch) < 1f) flying++;
                if (flying == MostInTheAir) return;
            }
            foreach (Patch patch in _patches)
                if (patch.Kind == kind && math.distance(patch.Place, place) <= _leaves[kind].Radius) return;
            if (_patches.Count == MostPatches)
            {
                // The furthest from Radish makes way, so that nothing beside her is gone before its time.
                int furthest = 0;
                for (int i = 1; i < _patches.Count; i++)
                    if (FromRadish(_patches[i].Place) > FromRadish(_patches[furthest].Place)) furthest = i;
                if (FromRadish(place) >= FromRadish(_patches[furthest].Place)) return;
                _patches.RemoveAt(furthest);
            }
            _patches.Add(new Patch { Place = place, From = from, Kind = kind });
        }
    }
}
