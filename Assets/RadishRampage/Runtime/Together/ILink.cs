using System;

namespace RadishRampage
{
    /// <summary>A way to pass messages to one other phone. They arrive whole, once and in order, or the link closes.</summary>
    public interface ILink : IDisposable
    {
        /// <summary>False once either side has closed it, or it broke. What had already arrived can still be received.</summary>
        bool IsOpen { get; }

        /// <summary>How many messages have not gone out yet, because the other side is slow.</summary>
        int Waiting { get; }

        /// <summary>Never waits. Sending on a closed link does nothing.</summary>
        /// <param name="onTheWay">What to do to it just before it goes out. It may be slow, so the link does it on a thread of its own, one message after the other.</param>
        void Send(byte[] message, Func<byte[], byte[]> onTheWay = null);

        bool TryReceive(out byte[] message);
    }

    /// <summary>An attempt to reach a host.</summary>
    public interface ICall : IDisposable
    {
        /// <summary>Hands over the link once somebody has answered. It belongs to whoever takes it.</summary>
        bool TryTake(out ILink link);
    }

    /// <summary>Where friends come in.</summary>
    public interface IDoor : IDisposable
    {
        /// <summary>A link to the next phone that wants to come in, or null when there is none.</summary>
        ILink Open();
    }
}
