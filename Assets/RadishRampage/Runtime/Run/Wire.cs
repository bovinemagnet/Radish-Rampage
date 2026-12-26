using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>Short ways to write numbers that another phone only has to see, not to work with.</summary>
    internal static class Wire
    {
        /// <summary>Whether this is what reading a message that was cut short, or was never one of ours, can lead to.</summary>
        public static bool IsNonsense(Exception exception) =>
            exception is IOException || exception is InvalidDataException || exception is ArgumentException || exception is FormatException
            || exception is IndexOutOfRangeException || exception is InvalidOperationException;

        /// <summary>Good to a few millimetres anywhere in a garden.</summary>
        public static void WritePlace(this BinaryWriter to, float2 place, float halfSize)
        {
            to.Write((ushort)math.round(math.saturate(place.x / halfSize * 0.5f + 0.5f) * ushort.MaxValue));
            to.Write((ushort)math.round(math.saturate(place.y / halfSize * 0.5f + 0.5f) * ushort.MaxValue));
        }

        public static float2 ReadPlace(this BinaryReader from, float halfSize) =>
            (new float2(from.ReadUInt16(), from.ReadUInt16()) / ushort.MaxValue - 0.5f) * 2f * halfSize;

        public static void WritePlaces(this BinaryWriter to, IReadOnlyList<float2> places, float halfSize)
        {
            int count = math.min(places.Count, byte.MaxValue);
            to.Write((byte)count);
            for (int i = 0; i < count; i++) to.WritePlace(places[i], halfSize);
        }

        /// <summary>Adds them to a list.</summary>
        public static void ReadPlaces(this BinaryReader from, List<float2> places, float halfSize)
        {
            for (int count = from.ReadByte(); count > 0; count--) places.Add(from.ReadPlace(halfSize));
        }

        /// <summary>Good to about one part in a thousand.</summary>
        public static void WriteHalf(this BinaryWriter to, float value) => to.Write((ushort)math.f32tof16(value));

        public static float ReadHalf(this BinaryReader from) => Checked(math.f16tof32(from.ReadUInt16()));

        /// <summary>Not a number, or no end of it, would spread through the whole garden.</summary>
        public static float ReadNumber(this BinaryReader from) => Checked(from.ReadSingle());

        public static float2 ReadPair(this BinaryReader from) => new float2(from.ReadNumber(), from.ReadNumber());

        private static float Checked(float number) => math.isfinite(number) ? number : throw new InvalidDataException();

        /// <summary>For a place that was not written by <see cref="WritePlace"/>, which could be anywhere.</summary>
        public static void MustBeIn(float2 place, float halfSize)
        {
            if (!math.all(math.abs(place) <= halfSize)) throw new InvalidDataException();
        }

        public static void WriteHalf(this BinaryWriter to, float2 value)
        {
            to.WriteHalf(value.x);
            to.WriteHalf(value.y);
        }

        public static float2 ReadHalf2(this BinaryReader from) => new float2(from.ReadHalf(), from.ReadHalf());

        /// <summary>From 0 up to the most it can be, in one byte.</summary>
        public static void WriteShare(this BinaryWriter to, float value, float most) => to.Write((byte)math.round(math.saturate(value / most) * byte.MaxValue));

        public static float ReadShare(this BinaryReader from, float most) => from.ReadByte() * most / byte.MaxValue;

        /// <summary>Every bit of it, for what the other phone has to carry on from.</summary>
        public static void WriteExact<T>(this BinaryWriter to, T value) where T : unmanaged =>
            to.Write(MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref value, 1)));

        public static T ReadExact<T>(this BinaryReader from) where T : unmanaged
        {
            T value = default;
            Span<byte> bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref value, 1));
            if (from.Read(bytes) != bytes.Length) throw new EndOfStreamException();
            return value;
        }
    }
}
