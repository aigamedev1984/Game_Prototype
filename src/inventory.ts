export type ItemType = 'wood' | 'stone' | 'berries';

export interface Inventory {
  readonly stackLimit: number;
  getCount(item: ItemType): number;
  add(item: ItemType, amount?: number): boolean;
  remove(item: ItemType, amount?: number): boolean;
}

export function createInventory(stackLimit = 20): Inventory {
  const counts: Record<ItemType, number> = { wood: 0, stone: 0, berries: 0 };

  return {
    stackLimit,
    getCount(item): number {
      return counts[item];
    },
    add(item, amount = 1): boolean {
      if (!Number.isInteger(amount) || amount < 1) return false;
      if (counts[item] + amount > stackLimit) return false;
      counts[item] += amount;
      return true;
    },
    remove(item, amount = 1): boolean {
      if (!Number.isInteger(amount) || amount < 1 || counts[item] < amount) return false;
      counts[item] -= amount;
      return true;
    },
  };
}
