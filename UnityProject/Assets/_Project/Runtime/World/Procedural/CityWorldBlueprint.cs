using System;
using STL.Core;

namespace STL.World.Procedural
{
    public enum BuildingHeightBasis { Unknown, Authored, Estimated, ValidatedSource, AcceptedMeasurement }

    /// <summary>Local road centreline. Points are already in the blueprint's local metre frame.</summary>
    public sealed class CityRoadDefinition
    {
        public StableId Id { get; }
        public string RoadClass { get; }
        public WorldPoint[] Centreline { get; }

        public CityRoadDefinition(StableId id, string roadClass, WorldPoint[] centreline)
        {
            if (!id.IsValid) throw new ArgumentException("Road identity is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(roadClass)) throw new ArgumentException("Road class is required.", nameof(roadClass));
            if (centreline == null || centreline.Length < 2) throw new ArgumentException("A road needs at least two points.", nameof(centreline));
            Id = id; RoadClass = roadClass; Centreline = (WorldPoint[])centreline.Clone();
        }
    }

    /// <summary>Footprint and optional visual height hint. This is not enterability or occupancy.</summary>
    public sealed class CityBuildingDefinition
    {
        public StableId Id { get; }
        public string ArchetypeId { get; }
        public WorldPoint[] Footprint { get; }
        public BuildingHeightBasis HeightBasis { get; }
        public double? HeightMetres { get; }

        public CityBuildingDefinition(StableId id, string archetypeId, WorldPoint[] footprint,
            BuildingHeightBasis heightBasis, double? heightMetres)
        {
            if (!id.IsValid) throw new ArgumentException("Building identity is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(archetypeId)) throw new ArgumentException("Building archetype is required.", nameof(archetypeId));
            if (footprint == null || footprint.Length < 3) throw new ArgumentException("A building footprint needs at least three points.", nameof(footprint));
            if (heightMetres.HasValue && (double.IsNaN(heightMetres.Value) || double.IsInfinity(heightMetres.Value) || heightMetres.Value <= 0))
                throw new ArgumentOutOfRangeException(nameof(heightMetres));
            if (heightBasis == BuildingHeightBasis.Unknown && heightMetres.HasValue)
                throw new ArgumentException("Unknown height basis cannot carry a numeric height.", nameof(heightMetres));
            Id = id; ArchetypeId = archetypeId; Footprint = (WorldPoint[])footprint.Clone();
            HeightBasis = heightBasis; HeightMetres = heightMetres;
        }
    }

    /// <summary>
    /// Offline, versioned city input. Unity builds terrain, roads, blocks, and building presentation
    /// from local assets; this contract performs no network access and contains no address lookup.
    /// </summary>
    public sealed class CityWorldBlueprint
    {
        public const string CurrentSchema = "1.0.0";
        public string SchemaVersion { get; }
        public string ReleaseId { get; }
        public StableId CoordinateFrameId { get; }
        public ulong WorldSeed { get; }
        public CityRoadDefinition[] Roads { get; }
        public CityBuildingDefinition[] Buildings { get; }

        public CityWorldBlueprint(string releaseId, StableId coordinateFrameId, ulong worldSeed,
            CityRoadDefinition[] roads, CityBuildingDefinition[] buildings, string schemaVersion = CurrentSchema)
        {
            if (string.IsNullOrWhiteSpace(releaseId)) throw new ArgumentException("A local city release ID is required.", nameof(releaseId));
            if (!coordinateFrameId.IsValid) throw new ArgumentException("A coordinate frame ID is required.", nameof(coordinateFrameId));
            if (!string.Equals(schemaVersion, CurrentSchema, StringComparison.Ordinal))
                throw new ArgumentException("Unsupported city blueprint schema version.", nameof(schemaVersion));
            Roads = roads == null ? Array.Empty<CityRoadDefinition>() : (CityRoadDefinition[])roads.Clone();
            Buildings = buildings == null ? Array.Empty<CityBuildingDefinition>() : (CityBuildingDefinition[])buildings.Clone();
            ReleaseId = releaseId; CoordinateFrameId = coordinateFrameId; WorldSeed = worldSeed; SchemaVersion = schemaVersion;
            EnsureUniqueIds();
        }

        private void EnsureUniqueIds()
        {
            var ids = new System.Collections.Generic.HashSet<StableId>();
            for (int i = 0; i < Roads.Length; i++)
                if (Roads[i] == null || !ids.Add(Roads[i].Id)) throw new ArgumentException("City blueprint contains a null or duplicate road identity.");
            for (int i = 0; i < Buildings.Length; i++)
                if (Buildings[i] == null || !ids.Add(Buildings[i].Id)) throw new ArgumentException("City blueprint contains a null or duplicate building identity.");
        }
    }

    /// <summary>Stable, reproducible visual variation; never changes geographic geometry or identity.</summary>
    public static class ProceduralVariation
    {
        public static int SelectVariant(ulong worldSeed, StableId featureId, string contentVersion, int variantCount)
        {
            if (!featureId.IsValid) throw new ArgumentException("A stable feature ID is required.", nameof(featureId));
            if (string.IsNullOrWhiteSpace(contentVersion)) throw new ArgumentException("A content version is required.", nameof(contentVersion));
            if (variantCount <= 0) throw new ArgumentOutOfRangeException(nameof(variantCount));
            ulong seed = DeterministicRandom.DeriveSeed(worldSeed, featureId.Value + "|" + contentVersion);
            var random = new DeterministicRandom(seed);
            return random.Range(0, variantCount);
        }
    }
}
