using System;
using NUnit.Framework;
using STL.Core;
using STL.Gameplay.Interaction;
using STL.Persistence;

namespace STL.Tests
{
    public sealed class InteractionAndSaveContractTests
    {
        private sealed class TargetResolver : IInteractionTargetResolver
        {
            private readonly InteractionTargetSnapshot _target;
            public TargetResolver(InteractionTargetSnapshot target) { _target = target; }
            public bool TryResolve(StableId targetId, out InteractionTargetSnapshot target)
            {
                target = _target;
                return targetId == _target.Id;
            }
        }

        private sealed class AcceptHandler : IInteractionHandler
        {
            public StableId ActionId { get; }
            public AcceptHandler(StableId actionId) { ActionId = actionId; }
            public InteractionResult Execute(in InteractionContext context) =>
                new InteractionResult(InteractionOutcome.Succeeded);
        }

        [Test]
        public void InteractionServiceRejectsOccludedAndOutOfRangeRequests()
        {
            StableId actor = StableId.Create("game:player:test");
            StableId target = StableId.Create("game:resource:test");
            StableId action = StableId.Create("stl:interaction:harvest");
            var resolver = new TargetResolver(new InteractionTargetSnapshot(
                target, new WorldPoint(3, 4, 0), true));
            var service = new InteractionService(resolver);
            service.RegisterHandler(new AcceptHandler(action));

            var outOfRange = new InteractionRequest(actor, target, action,
                new WorldPoint(0, 0, 0), 4.9, true);
            var occluded = new InteractionRequest(actor, target, action,
                new WorldPoint(0, 0, 0), 5.0, false);

            Assert.That(service.Execute(outOfRange).Outcome, Is.EqualTo(InteractionOutcome.OutOfRange));
            Assert.That(service.Execute(occluded).Outcome, Is.EqualTo(InteractionOutcome.Occluded));
        }

        [Test]
        public void InteractionServiceDispatchesAValidRequest()
        {
            StableId actor = StableId.Create("game:player:test");
            StableId target = StableId.Create("game:resource:test");
            StableId action = StableId.Create("stl:interaction:harvest");
            var resolver = new TargetResolver(new InteractionTargetSnapshot(
                target, new WorldPoint(3, 4, 0), true));
            var service = new InteractionService(resolver);
            service.RegisterHandler(new AcceptHandler(action));

            var request = new InteractionRequest(actor, target, action,
                new WorldPoint(0, 0, 0), 5.0, true);
            Assert.That(service.Execute(request).Succeeded, Is.True);
        }

        [Test]
        public void SaveSnapshotDefensivelyCopiesPayloadAndRejectsDuplicateModules()
        {
            StableId moduleId = StableId.Create("stl:save-module:inventory");
            var source = new byte[] { 1, 2, 3 };
            var module = new SaveModuleSnapshot(moduleId, 1, source);
            source[0] = 9;
            byte[] copy = module.CopyPayload();
            Assert.That(copy[0], Is.EqualTo(1));
            copy[0] = 8;
            Assert.That(module.CopyPayload()[0], Is.EqualTo(1));

            Assert.Throws<ArgumentException>(() => new SaveGameSnapshot(
                StableId.Create("game:save:duplicate"), 42, "sha256:test",
                DateTimeOffset.UtcNow, new[] { module, module }));
        }
    }
}
