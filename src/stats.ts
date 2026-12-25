import { applyDamage, createHealth, type DamageSource, type HealthComponent } from './health';

export interface PlayerStats {
  health: HealthComponent;
  update(elapsedSeconds: number, exposedToNightCold?: boolean, resting?: boolean): PlayerStatsState;
  getState(): PlayerStatsState;
  restoreHunger(amount: number): PlayerStatsState;
}

export interface PlayerStatsState {
  health: number;
  hunger: number;
}

export function createPlayerStats(
  hungerDrainPerSecond: number,
  starvationHealthDrainPerSecond: number,
  nightColdHealthDrainPerSecond: number,
  restHealthRestorePerSecond = 0,
): PlayerStats {
  if ([hungerDrainPerSecond, starvationHealthDrainPerSecond,
    nightColdHealthDrainPerSecond, restHealthRestorePerSecond].some(rate => rate < 0 || !Number.isFinite(rate))) {
    throw new Error('Player stats setup failed: rates cannot be negative or non-finite.');
  }
  const health: HealthComponent = createHealth(100);
  let hunger = 100;
  const survivalDamageSource: DamageSource = {
    id: 'survival', kind: 'environment', damageType: 'environmental',
  };

  function update(elapsedSeconds: number, exposedToNightCold = false, resting = false): PlayerStatsState {
    const elapsed = Math.max(0, Number.isFinite(elapsedSeconds) ? elapsedSeconds : 0);
    hunger = Math.max(0, hunger - hungerDrainPerSecond * elapsed);
    const starvationDamage = hunger === 0 ? starvationHealthDrainPerSecond : 0;
    const coldDamage = exposedToNightCold ? nightColdHealthDrainPerSecond : 0;
    const healing = resting ? restHealthRestorePerSecond : 0;
    const healthChange = (healing - starvationDamage - coldDamage) * elapsed;
    if (healthChange > 0) health.restore(healthChange);
    else if (healthChange < 0) applyDamage({ health }, -healthChange, survivalDamageSource);
    return getState();
  }

  function restoreHunger(amount: number): PlayerStatsState {
    if (Number.isFinite(amount) && amount > 0) hunger = Math.min(100, hunger + amount);
    return getState();
  }

  function getState(): PlayerStatsState {
    return { health: health.current, hunger };
  }
  return { update, getState, restoreHunger, health };
}
