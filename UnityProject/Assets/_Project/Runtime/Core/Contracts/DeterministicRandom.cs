using System;

namespace STL.Core
{
    /// <summary>Small PCG32 stream with explicit seed/sequence; stable and independent of System.Random.</summary>
    public sealed class DeterministicRandom
    {
        private ulong _state;
        private readonly ulong _increment;

        public DeterministicRandom(ulong seed, ulong sequence = 54UL)
        {
            _state = 0UL;
            _increment = (sequence << 1) | 1UL;
            NextUInt();
            _state = unchecked(_state + seed);
            NextUInt();
        }

        public uint NextUInt()
        {
            ulong oldState = _state;
            _state = unchecked(oldState * 6364136223846793005UL + _increment);
            uint xorShifted = (uint)(((oldState >> 18) ^ oldState) >> 27);
            int rotation = (int)(oldState >> 59);
            return (xorShifted >> rotation) | (xorShifted << ((-rotation) & 31));
        }

        public double NextUnit() => NextUInt() / 4294967296.0;

        public int Range(int minimumInclusive, int maximumExclusive)
        {
            if (maximumExclusive <= minimumInclusive)
                throw new ArgumentOutOfRangeException(nameof(maximumExclusive));
            uint range = (uint)(maximumExclusive - minimumInclusive);
            uint threshold = unchecked((uint)(0U - range)) % range;
            uint value;
            do { value = NextUInt(); } while (value < threshold);
            return minimumInclusive + (int)(value % range);
        }

        public static ulong DeriveSeed(ulong worldSeed, string streamName, long scopeA = 0, long scopeB = 0)
        {
            if (string.IsNullOrWhiteSpace(streamName))
                throw new ArgumentException("A named random stream is required.", nameof(streamName));
            ulong hash = 14695981039346656037UL;
            for (int i = 0; i < streamName.Length; i++)
            {
                hash ^= streamName[i];
                hash = unchecked(hash * 1099511628211UL);
            }
            return Mix(worldSeed ^ hash ^ Mix(unchecked((ulong)scopeA)) ^ RotateLeft(Mix(unchecked((ulong)scopeB)), 23));
        }

        private static ulong Mix(ulong value)
        {
            value ^= value >> 30;
            value = unchecked(value * 0xbf58476d1ce4e5b9UL);
            value ^= value >> 27;
            value = unchecked(value * 0x94d049bb133111ebUL);
            return value ^ (value >> 31);
        }

        private static ulong RotateLeft(ulong value, int count) => (value << count) | (value >> (64 - count));
    }
}
