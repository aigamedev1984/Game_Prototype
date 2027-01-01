using NUnit.Framework;
using STL.Adapters.Unity.Building;
using UnityEngine;

namespace STL.Tests
{
    public sealed class ShelterMembershipTests
    {
        [Test]
        public void OverlappingSheltersKeepPlayerProtectedUntilLastExit()
        {
            var player = new GameObject("Shelter membership test player");
            try
            {
                ShelterMembershipAdapter membership = player.AddComponent<ShelterMembershipAdapter>();
                membership.SetShelterMembership("stl:shelter:a", true);
                membership.SetShelterMembership("stl:shelter:b", true);
                membership.SetShelterMembership("stl:shelter:a", false);
                Assert.That(membership.IsSheltered, Is.True);

                membership.SetShelterMembership("stl:shelter:b", false);
                Assert.That(membership.IsSheltered, Is.False);
            }
            finally { Object.DestroyImmediate(player); }
        }

        [Test]
        public void DuplicateEnterDoesNotRequireDuplicateExit()
        {
            var player = new GameObject("Shelter membership duplicate test player");
            try
            {
                ShelterMembershipAdapter membership = player.AddComponent<ShelterMembershipAdapter>();
                membership.SetShelterMembership("stl:shelter:a", true);
                membership.SetShelterMembership("stl:shelter:a", true);
                membership.SetShelterMembership("stl:shelter:a", false);
                Assert.That(membership.IsSheltered, Is.False);
            }
            finally { Object.DestroyImmediate(player); }
        }
    }
}
