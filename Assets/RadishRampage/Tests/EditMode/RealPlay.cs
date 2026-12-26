using System;
using System.Diagnostics;
using System.Threading;

namespace RadishRampage.Tests
{
    /// <summary>Two parties with a real network in between, which takes real time.</summary>
    internal static class RealPlay
    {
        public static bool Soon(Func<bool> happens, float seconds = 5f)
        {
            var clock = Stopwatch.StartNew();
            while (clock.Elapsed.TotalSeconds < seconds)
            {
                if (happens()) return true;
                Thread.Sleep(2);
            }
            return false;
        }

        /// <summary>Both listen until something happens.</summary>
        public static bool Listen(HostParty host, GuestParty guest, Func<bool> until, float seconds = 5f)
        {
            var clock = Stopwatch.StartNew();
            float last = 0f;
            return Soon(() =>
            {
                float now = (float)clock.Elapsed.TotalSeconds;
                host.Update(now - last);
                guest.Update(now - last);
                last = now;
                return until();
            }, seconds);
        }

        /// <summary>Two bots play, faster than the clock unless they are told not to.</summary>
        public static void Play(HostParty host, GuestParty guest, RunBot hostBot, RunBot guestBot, float seconds, bool hurry = true)
        {
            var clock = Stopwatch.StartNew();
            for (int i = 0; i < seconds / RunBot.Dt; i++)
            {
                foreach ((Party party, RunBot bot) in new[] { ((Party)host, hostBot), (guest, guestBot) })
                {
                    party.Update(RunBot.Dt);
                    if (party.IsMoving) party.Begin(bot.Think(), RunBot.Dt);
                    else if (party.Run.Me.IsChoosing) party.Choose(bot.PickCard());
                    party.Finish();
                }
                Thread.Sleep(hurry ? 1 : Math.Max(1, (int)((i + 1) * RunBot.Dt * 1000f - clock.ElapsedMilliseconds)));
            }
        }
    }
}
