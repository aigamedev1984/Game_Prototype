using System;
using System.Collections.Generic;
using STL.Core;
#nullable enable

namespace STL.Persistence
{
    /// <summary>Immutable opaque payload owned and versioned by one gameplay module.</summary>
    public sealed class SaveModuleSnapshot
    {
        private readonly byte[] _payload;
        public StableId ModuleId { get; }
        public int SchemaVersion { get; }
        public int PayloadLength => _payload.Length;
        public SaveModuleSnapshot(StableId moduleId, int schemaVersion, byte[] payload)
        {
            if (!moduleId.IsValid) throw new ArgumentException("Save module identity is required.", nameof(moduleId));
            if (schemaVersion <= 0) throw new ArgumentOutOfRangeException(nameof(schemaVersion));
            if (payload == null) throw new ArgumentNullException(nameof(payload));
            ModuleId = moduleId; SchemaVersion = schemaVersion; _payload = (byte[])payload.Clone();
        }
        public byte[] CopyPayload() => (byte[])_payload.Clone();
    }

    /// <summary>Versioned save boundary. It stores module snapshots, never a Unity object graph.</summary>
    public sealed class SaveGameSnapshot
    {
        public const int CurrentSchemaVersion = 1;
        public StableId SaveId { get; }
        public int SchemaVersion { get; }
        public ulong WorldSeed { get; }
        public string WorldContentBuildId { get; }
        public DateTimeOffset CreatedUtc { get; }
        public IReadOnlyList<SaveModuleSnapshot> Modules { get; }
        public SaveGameSnapshot(StableId saveId, ulong worldSeed, string worldContentBuildId,
            DateTimeOffset createdUtc, SaveModuleSnapshot[] modules, int schemaVersion = CurrentSchemaVersion)
        {
            if (!saveId.IsValid) throw new ArgumentException("Save identity is required.", nameof(saveId));
            if (schemaVersion <= 0) throw new ArgumentOutOfRangeException(nameof(schemaVersion));
            if (string.IsNullOrWhiteSpace(worldContentBuildId))
                throw new ArgumentException("World content build identity is required.", nameof(worldContentBuildId));
            if (modules == null) throw new ArgumentNullException(nameof(modules));
            var copy = (SaveModuleSnapshot[])modules.Clone();
            var ids = new HashSet<StableId>();
            for (int i = 0; i < copy.Length; i++)
            {
                if (copy[i] == null) throw new ArgumentException("Save module snapshots cannot be null.", nameof(modules));
                if (!ids.Add(copy[i].ModuleId))
                    throw new ArgumentException("Save module identities must be unique.", nameof(modules));
            }
            SaveId = saveId; SchemaVersion = schemaVersion; WorldSeed = worldSeed;
            WorldContentBuildId = worldContentBuildId.Trim(); CreatedUtc = createdUtc.ToUniversalTime();
            Modules = Array.AsReadOnly(copy);
        }
    }

    public interface ISaveModule
    {
        StableId ModuleId { get; }
        int CurrentSchemaVersion { get; }
        SaveModuleSnapshot CaptureSnapshot();
        bool TryRestoreSnapshot(SaveModuleSnapshot snapshot, out string error);
    }

    /// <summary>Storage adapter contract. Implementations must atomically replace a save or leave the prior save intact.</summary>
    public interface ISaveStore
    {
        bool TryWriteAtomically(SaveGameSnapshot snapshot, out string error);
        bool TryRead(StableId saveId, out SaveGameSnapshot? snapshot, out string error);
        bool TryDelete(StableId saveId, out string error);
    }
}
