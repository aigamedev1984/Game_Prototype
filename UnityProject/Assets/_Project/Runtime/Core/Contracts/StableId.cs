using System;
#nullable enable

namespace STL.Core
{
    /// <summary>Stable, engine-neutral identity. Never derive persistent identity from a tile, mesh, or GameObject.</summary>
    public readonly struct StableId : IEquatable<StableId>
    {
        public string Value { get; }
        public bool IsValid => !string.IsNullOrWhiteSpace(Value);

        private StableId(string value) { Value = value; }

        public static StableId Create(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > 192)
                throw new ArgumentException("Stable ID must be a non-empty string of at most 192 characters.", nameof(value));
            return new StableId(value.Trim());
        }

        public bool Equals(StableId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);
        public override bool Equals(object? obj) => obj is StableId other && Equals(other);
        public override int GetHashCode() => Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
        public override string ToString() => Value ?? string.Empty;
        public static bool operator ==(StableId left, StableId right) => left.Equals(right);
        public static bool operator !=(StableId left, StableId right) => !left.Equals(right);
    }
}
