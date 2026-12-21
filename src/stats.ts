export interface PlayerStatsState {
  health: number;
  hunger: number;
}

export function createPlayerStats(
  hungerDrainPerSecond: number,
  starvationHealthDrainPerSecond: number,
) {
  if (hungerDrainPerSecond < 0 || starvationHealthDrainPerSecond < 0) {
    throw new Error('Player stats setup failed: drain rates cannot be negative.');
  }

  const state: PlayerStatsState = { health: 100, hunger: 100 };

  function update(elapsedSeconds: number): PlayerStatsState {
    const elapsed = Math.max(0, Number.isFinite(elapsedSeconds) ? elapsedSeconds : 0);
    state.hunger = Math.max(0, state.hunger - hungerDrainPerSecond * elapsed);

    if (state.hunger === 0) {
      state.health = Math.max(0, state.health - starvationHealthDrainPerSecond * elapsed);
    }

    return { health: state.health, hunger: state.hunger };
  }

  function getState(): PlayerStatsState {
    return { health: state.health, hunger: state.hunger };
  }

  return { update, getState };
}
