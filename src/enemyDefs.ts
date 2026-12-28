export interface EnemyDropDefinition {
  itemId: string;
  chance: number;
  minimumQuantity: number;
  maximumQuantity: number;
}

export interface EnemySpawnRules {
  allowedPhases: readonly ('dawn' | 'day' | 'dusk' | 'night')[];
  allowedBiomes: readonly string[];
  minimumDistance: number;
  maximumDistance: number;
}

export interface EnemyDefinition {
  id: string;
  displayName: string;
  meshKey: string;
  color: number;
  maximumHealth: number;
  speed: number;
  chaseRange: number;
  attackRange: number;
  attackDamage: number;
  attackCooldown: number;
  drops: readonly EnemyDropDefinition[];
  spawnRules: EnemySpawnRules;
}

export const ENEMY_DEFINITIONS: readonly EnemyDefinition[] = [
  {
    id: 'forest_stalker',
    displayName: 'Forest Stalker',
    meshKey: 'capsule',
    color: 0x59483b,
    maximumHealth: 40,
    speed: 2.4,
    chaseRange: 34,
    attackRange: 2.2,
    attackDamage: 8,
    attackCooldown: 1.5,
    drops: [{ itemId: 'berries', chance: 0.25, minimumQuantity: 1, maximumQuantity: 2 }],
    spawnRules: {
      allowedPhases: ['night'],
      allowedBiomes: ['temperate-forest'],
      minimumDistance: 28,
      maximumDistance: 48,
    },
  },
];

export function getEnemyDefinition(id: string): EnemyDefinition | undefined {
  return ENEMY_DEFINITIONS.find(definition => definition.id === id);
}
