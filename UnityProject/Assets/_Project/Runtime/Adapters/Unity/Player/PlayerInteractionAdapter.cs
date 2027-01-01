using STL.Adapters.Unity.Harvesting;
using STL.Adapters.Unity.Inventory;
using STL.Adapters.Unity.Survival;
using STL.Gameplay.Harvesting;
using UnityEngine;

namespace STL.Adapters.Unity.Player
{
    public sealed class PlayerInteractionAdapter : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private PlayerInputAdapter playerInput;
        [SerializeField] private InventoryRuntimeAdapter inventory;
        [SerializeField] private SurvivalRuntimeAdapter survival;
        [SerializeField] private LayerMask interactableLayers = -1;
        [SerializeField, Min(0.5f)] private float interactionRange = 4f;
        [SerializeField] private string berriesItemId = "stl:item:berries";
        [SerializeField, Min(1)] private int berryHungerRestore = 18;


        private void Awake()
        {
            if (viewCamera == null) viewCamera = Camera.main;
        }

        private void Update()
        {
            if (survival == null || !survival.IsAlive) return;

            if (playerInput != null && playerInput.RestPressed)
            {
                if (survival.IsResting) survival.StopResting();
                else if (!survival.TryBeginResting())
                    Debug.Log("[Survival] Resting requires shelter and missing health.", this);
                return;
            }

            if (survival.IsResting) return;
            if (playerInput != null && playerInput.InteractPressed) TryInteract();
            if (playerInput != null && playerInput.EatPressed) TryEat();
        }

        private void TryInteract()
        {
            if (viewCamera == null || inventory == null) return;
            Ray ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
            if (!Physics.Raycast(ray, out RaycastHit hit, interactionRange, interactableLayers,
                QueryTriggerInteraction.Ignore)) return;

            ResourceNodeViewAdapter node = hit.collider.GetComponentInParent<ResourceNodeViewAdapter>();
            if (node == null) return;
            HarvestResult result = node.TryHarvest(inventory);
            if (result.Outcome == HarvestOutcome.InventoryFull)
                Debug.Log("[Inventory] Not enough space for the full resource yield.", this);
            else if (result.Outcome == HarvestOutcome.Harvested)
                Debug.Log($"[Harvesting] Collected {result.YieldQuantity} {result.ItemId}.", this);
        }

        private void TryEat()
        {
            if (inventory == null || survival == null || survival.Vitals == null
                || survival.Vitals.Hunger >= 100.0) return;
            if (!inventory.TryRemove(berriesItemId, 1))
            {
                Debug.Log("[Survival] No berries available.", this);
                return;
            }
            survival.RestoreHunger(berryHungerRestore);
        }

        private void OnValidate()
        {
            interactionRange = Mathf.Max(0.5f, interactionRange);
            berryHungerRestore = Mathf.Max(1, berryHungerRestore);
        }
    }
}
