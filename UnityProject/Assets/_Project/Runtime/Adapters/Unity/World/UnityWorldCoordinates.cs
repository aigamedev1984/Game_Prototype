using System;
using STL.Core;
using UnityEngine;

namespace STL.Adapters.Unity.World
{
    /// <summary>
    /// The only conversion boundary between double-precision local world coordinates and Unity floats.
    /// Geographic source coordinates must be origin-shifted in double precision before conversion.
    /// ENU mapping: east -> Unity X, up -> Unity Y, north -> Unity Z.
    /// </summary>
    public static class UnityWorldCoordinates
    {
        public static Vector3 ToUnityPosition(WorldPoint point, WorldPoint localOrigin)
        {
            double east = point.East - localOrigin.East;
            double up = point.Up - localOrigin.Up;
            double north = point.North - localOrigin.North;
            EnsureFloatRange(east, nameof(point));
            EnsureFloatRange(up, nameof(point));
            EnsureFloatRange(north, nameof(point));
            return new Vector3((float)east, (float)up, (float)north);
        }

        public static WorldPoint ToWorldPoint(Vector3 unityPosition, WorldPoint localOrigin)
        {
            return new WorldPoint(
                localOrigin.East + unityPosition.x,
                localOrigin.North + unityPosition.z,
                localOrigin.Up + unityPosition.y);
        }

        private static void EnsureFloatRange(double value, string parameterName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || Math.Abs(value) > float.MaxValue)
                throw new ArgumentOutOfRangeException(parameterName, "World position cannot be represented by a Unity Vector3.");
        }
    }
}
