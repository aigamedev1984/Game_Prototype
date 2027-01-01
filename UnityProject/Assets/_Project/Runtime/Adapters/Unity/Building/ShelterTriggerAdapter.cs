using System.Collections.Generic;
using STL.Adapters.Unity.Survival;
using UnityEngine;

namespace STL.Adapters.Unity.Building
{
    [RequireComponent(typeof(Collider))]
    public sealed class ShelterTriggerAdapter : MonoBehaviour
    {
        [SerializeField] private string persistentShelterId;
        [SerializeField] private Renderer[] roofRenderers;

        private readonly HashSet<Collider> _occupantColliders = new HashSet<Collider>();
        private readonly Dictionary<ShelterMembershipAdapter, int> _occupants =
            new Dictionary<ShelterMembershipAdapter, int>();
        private Collider _trigger;

        private void Awake()
        {
            _trigger = GetComponent<Collider>();
            if (!_trigger.isTrigger)
            {
                Debug.LogError("[Shelter] Shelter volume collider must have Is Trigger enabled.", this);
                enabled = false;
                return;
            }
            if (string.IsNullOrWhiteSpace(persistentShelterId))
            {
                Debug.LogError("[Shelter] A persistent shelter ID is required.", this);
                enabled = false;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            ShelterMembershipAdapter membership = other.GetComponentInParent<ShelterMembershipAdapter>();
            if (membership == null || !_occupantColliders.Add(other)) return;

            bool firstOccupant = _occupants.Count == 0;
            if (_occupants.TryGetValue(membership, out int count))
                _occupants[membership] = count + 1;
            else
            {
                _occupants.Add(membership, 1);
                membership.SetShelterMembership(persistentShelterId, true);
            }

            if (firstOccupant) SetRoofVisible(false);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!_occupantColliders.Remove(other)) return;
            ShelterMembershipAdapter membership = other.GetComponentInParent<ShelterMembershipAdapter>();
            if (membership == null || !_occupants.TryGetValue(membership, out int count)) return;

            if (count <= 1)
            {
                _occupants.Remove(membership);
                membership.SetShelterMembership(persistentShelterId, false);
            }
            else _occupants[membership] = count - 1;

            if (_occupants.Count == 0) SetRoofVisible(true);
        }

        private void SetRoofVisible(bool visible)
        {
            if (roofRenderers == null) return;
            for (int i = 0; i < roofRenderers.Length; i++)
                if (roofRenderers[i] != null) roofRenderers[i].enabled = visible;
        }

        private void OnDisable()
        {
            foreach (ShelterMembershipAdapter membership in _occupants.Keys)
                if (membership != null) membership.SetShelterMembership(persistentShelterId, false);
            _occupants.Clear();
            _occupantColliders.Clear();
            SetRoofVisible(true);
        }
    }
}
