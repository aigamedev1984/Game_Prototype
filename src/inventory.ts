export type ItemType = 'wood' | 'stone';

export interface Inventory {
  readonly stackLimit: number;
  getCount(item: ItemType): number;
  add(item: ItemType): boolean;
}

export function createInventory(stackLimit = 20): Inventory {
  const counts: Record<ItemType, number> = {
    wood: 0,
    stone: 0,
  };

  return {
    stackLimit,

    getCount(item): number {
      return counts[item];
    },

    add(item): boolean {
      if (counts[item] >= stackLimit) return false;
      counts[item] += 1;
      return true;
    },
  };
}
