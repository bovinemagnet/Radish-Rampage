using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>
    /// What has happened since a friend was last told. A run takes more steps than there are messages, and without
    /// this whatever happened in between would never be seen or heard on the other phone.
    /// </summary>
    public sealed class RunNews
    {
        internal const int MostSplats = 60;

        internal sealed class OfOne
        {
            public RunEvents Events;
            public RabbitEvents Moves;
            public int Fired;
            public readonly List<float2> Pops = new List<float2>();
            public readonly List<float2> Bursts = new List<float2>();
        }

        internal RunEvents Events;
        internal readonly List<Splat> Splats = new List<Splat>();
        internal readonly OfOne[] Players;

        public RunNews(int players)
        {
            Players = new OfOne[players];
            for (int i = 0; i < players; i++) Players[i] = new OfOne();
        }

        /// <summary>Adds what the last step brought. Call this after every step.</summary>
        public void Gather(Run run) => run.GatherInto(this);

        internal bool Any
        {
            get
            {
                if (Events != RunEvents.None || Splats.Count > 0) return true;
                foreach (OfOne player in Players)
                    if (player.Events != RunEvents.None || player.Moves != RabbitEvents.None || player.Fired != 0 || player.Pops.Count + player.Bursts.Count > 0) return true;
                return false;
            }
        }

        public void Clear()
        {
            Events = RunEvents.None;
            Splats.Clear();
            foreach (OfOne player in Players)
            {
                player.Events = RunEvents.None;
                player.Moves = RabbitEvents.None;
                player.Fired = 0;
                player.Pops.Clear();
                player.Bursts.Clear();
            }
        }
    }
}
