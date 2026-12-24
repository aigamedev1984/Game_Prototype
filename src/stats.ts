export interface PlayerStatsState {
  health: number;
  hunger: number;
}

export function createPlayerStats(
  hungerDrainPerSecond: number,
  starvationHealthDrainPerSecond: number,
  nightColdHealthDrainPerSecond: number,
  restHealthRestorePerSecond = 0,
) {
  if ([hungerDrainPerSecond, starvationHealthDrainPerSecond,
    nightColdHealthDrainPerSecond, restHealthRestorePerSecond].some(rate => rate < 0 || !Number.isFinite(rate))) {
    throw new Error('Player stats setup failed: rates cannot be negative or non-finite.');
  }
  const state: PlayerStatsState = { health: 100, hunger: 100 };

  function update(elapsedSeconds: number, exposedToNightCold = false, resting = false): PlayerStatsState {
    const elapsed = Math.max(0, Number.isFinite(elapsedSeconds) ? elapsedSeconds : 0);
    state.hunger = Math.max(0, state.hunger - hungerDrainPerSecond * elapsed);
    const starvationDamage = state.hunger === 0 ? starvationHealthDrainPerSecond : 0;
    const coldDamage = exposedToNightCold ? nightColdHealthDrainPerSecond : 0;
    const healing = resting ? restHealthRestorePerSecond : 0;
    state.health = Math.min(100, Math.max(0,
      state.health + (healing - starvationDamage - coldDamage) * elapsed));
    return getState();
  }

  function restoreHunger(amount: number): PlayerStatsState {
    if (Number.isFinite(amount) && amount > 0) {
      state.hunger = Math.min(100, state.hunger + amount);
    }
    return getState();
  }

  function getState(): PlayerStatsState {
    return { health: state.health, hunger: state.hunger };
  }
  return { update, getState, restoreHunger };
}
