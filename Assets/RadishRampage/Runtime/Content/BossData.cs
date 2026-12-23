using System;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>The tricks a boss can put together. A new boss that uses only these needs no code.</summary>
    public enum BossTrick
    {
        /// <summary>Jumps to where Radish is, and lands with a ring to jump over.</summary>
        Leap,
        /// <summary>Runs in a straight line, to be stepped out of.</summary>
        Rush,
        /// <summary>Sends out a ring from where it stands.</summary>
        Bark,
        /// <summary>Digs after Radish, even through a tunnel of hers, then stops and comes up with a ring to jump over.</summary>
        Burrow
    }

    [Serializable]
    public struct BossMove
    {
        public BossTrick Trick;
        [Tooltip("The warning before it. Every move must have one.")] public float WindUpSeconds;
        [Tooltip("How long the leap, the rush, the bark or the burrow takes. A burrow stands still for the last 0.6.")] public float Seconds;
        [Tooltip("How fast a rush or a burrow is, in metres a second.")] public float Speed;
        [Tooltip("Degrees to one side of Radish that a rush goes, and then to the other. The last always goes straight at her. 0 to go straight every time.")] public float Zigzag;
        [Tooltip("The furthest it can leap, in metres.")] public float Reach;
        [Tooltip("How many times in a row.")] public int Times;
        [Tooltip("The shorter warning before the second time, and any after it.")] public float AgainSeconds;
        [Tooltip("How long it slides on after a rush.")] public float SkidSeconds;
        [Tooltip("Rest afterwards: the player's chance.")] public float DizzySeconds;
        [Tooltip("How it looks during the warning. Empty to stand as usual.")] public Mesh Ready;
        [Tooltip("How it looks during the move. Empty to stand or run as usual.")] public Mesh Doing;
    }

    [Serializable]
    public struct BossStats
    {
        public float Health;
        public float Radius;
        public float Speed;
        [Tooltip("The most degrees it can turn in a second. While it is still turning, it goes the way it is facing. 0 to turn at once.")] public float TurnSpeed;
        [Tooltip("How long it only follows, between moves.")] public float StalkSeconds;
        public float RingSpeed;
        public float RingReach;
        public int Crumbs;
        [Tooltip("What it does, in turn, over and over.")] public BossMove[] Moves;
    }

    [CreateAssetMenu(menuName = "Radish Rampage/Boss")]
    public sealed class BossData : ScriptableObject
    {
        public string Title;
        [Tooltip("Said when it wakes. It should hint at how to dodge.")] public string Hello;
        [Tooltip("Said on the last screen when it is beaten.")] public string Ending;
        [Tooltip("Only behind the gate for players who have the full game. Not needed on a map that comes with it.")] public bool FullGame;
        [Tooltip("One metre in radius, looking along +Z.")] public Mesh Mesh;
        [Tooltip("Two steps, shown in turn as it goes. Empty for something that rolls.")] public Mesh[] Steps;
        [Tooltip("How it lies when it has had enough. Empty for a vegetable, which bursts into salad.")] public Mesh Nap;
        [Tooltip("The colour of the bits when it is beaten.")] public Color Salad = Color.green;
        public BossStats Stats;
    }
}
