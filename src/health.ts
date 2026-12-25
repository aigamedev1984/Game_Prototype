export type DamageType = 'melee' | 'environmental' | 'cold' | 'unknown';

export interface DamageSource {
  id: string;
  kind: 'player' | 'enemy' | 'environment';
  damageType: DamageType;
}

export interface HealthComponent {
  readonly maximum: number;
  readonly current: number;
  readonly alive: boolean;
  restore(amount: number): number;
  damage(amount: number): number;
}

export interface Damageable {
  health: HealthComponent;
}

export interface DamageResult {
  appliedDamage: number;
  remainingHealth: number;
  defeated: boolean;
  source: DamageSource;
}

export function createHealth(maximum: number, initial = maximum): HealthComponent {
  if (!Number.isFinite(maximum) || maximum <= 0) {
    throw new Error('[Health] Maximum health must be a positive number.');
  }
  let current = Math.max(0, Math.min(maximum, initial));

  return {
    maximum,
    get current(): number { return current; },
    get alive(): boolean { return current > 0; },
    restore(amount): number {
      if (!Number.isFinite(amount) || amount <= 0) return 0;
      const before = current;
      current = Math.min(maximum, current + amount);
      return current - before;
    },
    damage(amount): number {
      if (!Number.isFinite(amount) || amount <= 0) return 0;
      const before = current;
      current = Math.max(0, current - amount);
      return before - current;
    },
  };
}

export function applyDamage(
  target: Damageable, amount: number, source: DamageSource,
): DamageResult {
  const appliedDamage = target.health.damage(amount);
  return {
    appliedDamage,
    remainingHealth: target.health.current,
    defeated: !target.health.alive,
    source,
  };
}
