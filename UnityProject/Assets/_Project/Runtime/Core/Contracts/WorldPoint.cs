using System;

namespace STL.Core
{
    /// <summary>Double-precision position in a declared local world frame, in metres.</summary>
    public readonly struct WorldPoint
    {
        public double East { get; }
        public double North { get; }
        public double Up { get; }

        public WorldPoint(double east, double north, double up)
        {
            if (!IsFinite(east) || !IsFinite(north) || !IsFinite(up))
                throw new ArgumentOutOfRangeException(nameof(east), "World coordinates must be finite.");
            East = east; North = north; Up = up;
        }

        public double HorizontalDistanceSquared(WorldPoint other)
        {
            double east = East - other.East;
            double north = North - other.North;
            return east * east + north * north;
        }

        public static WorldPoint operator +(WorldPoint point, WorldPoint offset) =>
            new WorldPoint(point.East + offset.East, point.North + offset.North, point.Up + offset.Up);

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
