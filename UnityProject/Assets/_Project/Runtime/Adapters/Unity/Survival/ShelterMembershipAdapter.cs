using System.Collections.Generic;
using STL.Core;
using STL.Adapters.Unity.Survival;
using UnityEngine;

namespace STL.Adapters.Unity.Building
{
    /// <summary>Aggregates shelter volumes so overlapping triggers cannot incorrectly expose the player.</summary>
    public sealed class ShelterMembershipAdapter : MonoBehaviour
    {
        [SerializeField] private SurvivalRuntimeAdapter survival;
        private readonly HashSet<StableId> _shelters = new HashSet<StableId>();

        public bool IsSheltered => _shelters.Count > 0;

        public void SetShelterMembership(string shelterId, bool inside)
        {
            StableId id = StableId.Create(shelterId);
            if (inside) _shelters.Add(id);
            else _shelters.Remove(id);
            if (survival != null) survival.SetSheltered(IsSheltered);
        }

        private void OnDisable()
        {
            _shelters.Clear();
            if (survival != null) survival.SetSheltered(false);
        }
    }
}
