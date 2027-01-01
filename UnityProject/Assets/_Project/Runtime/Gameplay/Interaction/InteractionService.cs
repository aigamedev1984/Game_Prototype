using System;
using System.Collections.Generic;
using STL.Core;
#nullable enable

namespace STL.Gameplay.Interaction
{
    public enum InteractionOutcome { Succeeded, InvalidRequest, TargetMissing, TargetUnavailable, OutOfRange, Occluded, UnsupportedAction, HandlerRejected }

    public readonly struct InteractionRequest
    {
        public StableId ActorId { get; }
        public StableId TargetId { get; }
        public StableId ActionId { get; }
        public WorldPoint ActorPosition { get; }
        public double MaximumRangeMetres { get; }
        public bool HasLineOfSight { get; }
        public InteractionRequest(StableId actorId, StableId targetId, StableId actionId, WorldPoint actorPosition, double maximumRangeMetres, bool hasLineOfSight)
        {
            ActorId = actorId; TargetId = targetId; ActionId = actionId; ActorPosition = actorPosition;
            MaximumRangeMetres = maximumRangeMetres; HasLineOfSight = hasLineOfSight;
        }
    }

    public readonly struct InteractionTargetSnapshot
    {
        public StableId Id { get; }
        public WorldPoint Position { get; }
        public bool IsAvailable { get; }
        public InteractionTargetSnapshot(StableId id, WorldPoint position, bool isAvailable)
        { Id = id; Position = position; IsAvailable = isAvailable; }
    }

    public readonly struct InteractionContext
    {
        public StableId ActorId { get; }
        public InteractionTargetSnapshot Target { get; }
        public StableId ActionId { get; }
        public double DistanceMetres { get; }
        public InteractionContext(StableId actorId, InteractionTargetSnapshot target, StableId actionId, double distanceMetres)
        { ActorId = actorId; Target = target; ActionId = actionId; DistanceMetres = distanceMetres; }
    }

    public readonly struct InteractionResult
    {
        public InteractionOutcome Outcome { get; }
        public string Message { get; }
        public bool Succeeded => Outcome == InteractionOutcome.Succeeded;
        public InteractionResult(InteractionOutcome outcome, string message = "")
        { Outcome = outcome; Message = message ?? string.Empty; }
    }

    public interface IInteractionTargetResolver
    { bool TryResolve(StableId targetId, out InteractionTargetSnapshot target); }

    public interface IInteractionHandler
    {
        StableId ActionId { get; }
        InteractionResult Execute(in InteractionContext context);
    }

    /// <summary>Validates identity, availability, range and visibility before dispatching a capability handler.</summary>
    public sealed class InteractionService
    {
        private readonly IInteractionTargetResolver _targets;
        private readonly Dictionary<StableId, IInteractionHandler> _handlers = new Dictionary<StableId, IInteractionHandler>();
        public InteractionService(IInteractionTargetResolver targets)
        { _targets = targets ?? throw new ArgumentNullException(nameof(targets)); }

        public void RegisterHandler(IInteractionHandler handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (!handler.ActionId.IsValid) throw new ArgumentException("Interaction handler requires a stable action ID.", nameof(handler));
            if (!_handlers.TryAdd(handler.ActionId, handler))
                throw new InvalidOperationException("An interaction handler is already registered for this action ID.");
        }

        public InteractionResult Execute(in InteractionRequest request)
        {
            if (!request.ActorId.IsValid || !request.TargetId.IsValid || !request.ActionId.IsValid
                || double.IsNaN(request.MaximumRangeMetres) || double.IsInfinity(request.MaximumRangeMetres)
                || request.MaximumRangeMetres <= 0.0)
                return new InteractionResult(InteractionOutcome.InvalidRequest, "Actor, target, action and positive range are required.");
            if (!request.HasLineOfSight)
                return new InteractionResult(InteractionOutcome.Occluded, "Target is not visible.");
            if (!_targets.TryResolve(request.TargetId, out InteractionTargetSnapshot target)
                || !target.Id.IsValid || target.Id != request.TargetId)
                return new InteractionResult(InteractionOutcome.TargetMissing, "Interaction target is unavailable.");
            if (!target.IsAvailable)
                return new InteractionResult(InteractionOutcome.TargetUnavailable, "Interaction target cannot be used.");
            double distanceSquared = request.ActorPosition.HorizontalDistanceSquared(target.Position);
            if (distanceSquared > request.MaximumRangeMetres * request.MaximumRangeMetres)
                return new InteractionResult(InteractionOutcome.OutOfRange, "Target is outside interaction range.");
            if (!_handlers.TryGetValue(request.ActionId, out IInteractionHandler? handler) || handler == null)
                return new InteractionResult(InteractionOutcome.UnsupportedAction, "No handler is registered for this action.");
            InteractionResult result = handler.Execute(new InteractionContext(
                request.ActorId, target, request.ActionId, Math.Sqrt(distanceSquared)));
            return result.Outcome == InteractionOutcome.Succeeded
                ? result : new InteractionResult(InteractionOutcome.HandlerRejected, result.Message);
        }
    }
}
