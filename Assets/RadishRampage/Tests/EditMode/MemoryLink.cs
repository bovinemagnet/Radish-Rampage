using System;
using System.Collections.Generic;

namespace RadishRampage.Tests
{
    /// <summary>A link with nothing but memory in between, and a network's delays when a test asks for them.</summary>
    internal sealed class MemoryLink : ILink
    {
        private readonly Queue<(int due, byte[] message)> _coming = new Queue<(int, byte[])>();
        private MemoryLink _other;
        private int _now;

        /// <summary>How many <see cref="Tick"/>s a message takes.</summary>
        public int Delay;
        /// <summary>While this is true, what is sent stays on this side.</summary>
        public bool IsStuck;
        public int Sent { get; private set; }
        public byte[] Last { get; private set; }
        /// <summary>What goes out in place of anything sealed, given the way to seal it.</summary>
        public Func<Func<byte[], byte[]>, byte[]> Instead;

        private Func<byte[], byte[]> _seal;

        private readonly Queue<byte[]> _stuck = new Queue<byte[]>();

        public static (MemoryLink, MemoryLink) Pair(int delay = 0)
        {
            var one = new MemoryLink { Delay = delay };
            var two = new MemoryLink { Delay = delay, _other = one };
            one._other = two;
            return (one, two);
        }

        public bool IsOpen { get; private set; } = true;
        public int Waiting => _stuck.Count;

        public void Send(byte[] message, Func<byte[], byte[]> onTheWay = null)
        {
            if (!IsOpen) return;
            if (onTheWay != null)
            {
                _seal = onTheWay;
                message = Instead != null ? Instead(onTheWay) : onTheWay(message);
            }
            Sent++;
            Last = message;
            if (IsStuck) _stuck.Enqueue(message);
            else _other._coming.Enqueue((_other._now + Delay, message));
        }

        /// <summary>Sends something that the phone on this side never would, but sealed as if it had.</summary>
        public void SendAsIfMeant(byte[] message) => Send(message, _seal);

        public void Unstick()
        {
            IsStuck = false;
            while (_stuck.Count > 0) _other._coming.Enqueue((_other._now + Delay, _stuck.Dequeue()));
        }

        public void Tick() => _now++;

        public bool TryReceive(out byte[] message)
        {
            message = null;
            if (_coming.Count == 0 || _coming.Peek().due > _now) return false;
            message = _coming.Dequeue().message;
            return true;
        }

        public void Dispose() => IsOpen = _other.IsOpen = false;

        /// <summary>Nobody has hung up, but the link is gone, and so is everything that was on its way.</summary>
        public void Break()
        {
            _coming.Clear();
            _other._coming.Clear();
            Dispose();
        }
    }
}
