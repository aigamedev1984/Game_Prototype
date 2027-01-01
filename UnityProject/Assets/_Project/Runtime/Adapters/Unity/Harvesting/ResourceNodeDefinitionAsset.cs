using STL.Core;
using STL.Gameplay.Harvesting;
using UnityEngine;

namespace STL.Adapters.Unity.Harvesting
{
    [CreateAssetMenu(fileName = "ResourceNodeDefinition", menuName = "STL/Gameplay/Resource Node Definition")]
    public sealed class ResourceNodeDefinitionAsset : ScriptableObject
    {
        [SerializeField] private string definitionId = "stl:resource:tree";
        [SerializeField] private string yieldItemId = "stl:item:wood";
        [SerializeField, Min(1)] private int hitsToHarvest = 3;
        [SerializeField, Min(1)] private int yieldQuantity = 1;
        [SerializeField, Min(1)] private int maximumStackSize = 20;

        public ResourceNodeDefinition ToDomain()
        {
            return new ResourceNodeDefinition(
                StableId.Create(definitionId),
                StableId.Create(yieldItemId),
                hitsToHarvest,
                yieldQuantity,
                maximumStackSize);
        }

        private void OnValidate()
        {
            hitsToHarvest = Mathf.Max(1, hitsToHarvest);
            yieldQuantity = Mathf.Max(1, yieldQuantity);
            maximumStackSize = Mathf.Max(1, maximumStackSize);
        }
    }
}
