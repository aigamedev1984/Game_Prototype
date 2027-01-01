using System;

namespace STL.Gameplay.Player
{
    public readonly struct PlanarDirection
    {
        public double East { get; }
        public double North { get; }
        public bool IsMoving => East * East + North * North > 1e-12;

        public PlanarDirection(double east, double north) { East = east; North = north; }
    }

    /// <summary>Camera-relative movement rules. Physics, collision, and animation stay in Unity adapters.</summary>
    public static class PlayerMovementRules
    {
        public static PlanarDirection CalculateDirection(double moveRight, double moveForward, double cameraYawRadians)
        {
            if (!Finite(moveRight) || !Finite(moveForward) || !Finite(cameraYawRadians))
                throw new ArgumentOutOfRangeException(nameof(moveRight), "Movement input and camera yaw must be finite.");

            moveRight = Clamp(moveRight, -1.0, 1.0);
            moveForward = Clamp(moveForward, -1.0, 1.0);
            double inputLength = Math.Sqrt(moveRight * moveRight + moveForward * moveForward);
            if (inputLength > 1.0) { moveRight /= inputLength; moveForward /= inputLength; }

            double sin = Math.Sin(cameraYawRadians);
            double cos = Math.Cos(cameraYawRadians);
            double east = -sin * moveForward + cos * moveRight;
            double north = -cos * moveForward - sin * moveRight;
            double length = Math.Sqrt(east * east + north * north);
            if (length > 1.0) { east /= length; north /= length; }
            return new PlanarDirection(east, north);
        }

        private static double Clamp(double value, double min, double max) => Math.Max(min, Math.Min(max, value));
        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
