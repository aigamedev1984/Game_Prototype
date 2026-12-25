import { GAME_CONFIG } from './config';
import type { BuildMode } from './buildMode';
import type { GameClockState } from './clock';
import type { EventBus, GameEvents } from './events';
import type { GameSessionState } from './gameInput';
import type { PlayerController } from './player';
import type { PlayerStats, PlayerStatsState } from './stats';

interface GameClock {
  update(elapsedSeconds: number, timeMultiplier?: number): GameClockState;
}

export interface GameSimulation {
  readonly clockState: GameClockState;
  readonly statsState: PlayerStatsState;
  readonly sheltered: boolean;
  update(stepDeltaSeconds: number): void;
}

interface GameSimulationOptions {
  state: GameSessionState;
  player: PlayerController;
  buildMode: BuildMode;
  stats: PlayerStats;
  clock: GameClock;
  keys: ReadonlySet<string>;
  cameraYaw(): number;
  events: EventBus<GameEvents>;
  notify(message: string): void;
}

export function createGameSimulation(options: GameSimulationOptions): GameSimulation {
  let clockState = options.clock.update(0);
  let statsState = options.stats.getState();
  let sheltered = false;
  let previousPhase = clockState.phase;
  const damageSource = {
    id: 'survival', kind: 'environment' as const, damageType: 'environmental' as const,
  };

  function update(stepDelta: number): void {
    if (options.state.isDead) return;
    if (!options.state.isResting) {
      options.player.update(stepDelta, options.keys, options.cameraYaw());
    }

    sheltered = options.buildMode.isInShelter(options.player.object.position);
    options.buildMode.setShelterView(sheltered);
    if (options.state.isResting && !sheltered) {
      options.state.isResting = false;
      options.notify('Resting stopped because you left the shelter.');
    }

    clockState = options.clock.update(stepDelta,
      options.state.isResting ? GAME_CONFIG.restTimeMultiplier : 1);
    if (clockState.phase !== previousPhase) {
      options.events.emit('phaseChanged', {
        previous: previousPhase, current: clockState.phase, dayNumber: clockState.dayNumber,
      });
      previousPhase = clockState.phase;
    }

    const healthBefore = statsState.health;
    statsState = options.stats.update(stepDelta,
      clockState.phase === 'night' && !sheltered, options.state.isResting);
    if (statsState.health < healthBefore) {
      options.events.emit('playerDamaged', {
        amount: healthBefore - statsState.health,
        remainingHealth: statsState.health,
        source: damageSource,
      });
    }
    if (options.state.isResting && statsState.health >= 100) {
      options.state.isResting = false;
      options.notify('Health fully restored.');
    }
    if (statsState.health <= 0) {
      options.state.isDead = true;
      options.state.isResting = false;
      options.events.emit('playerDied', { source: damageSource });
    }
  }

  return {
    get clockState(): GameClockState { return clockState; },
    get statsState(): PlayerStatsState { return statsState; },
    get sheltered(): boolean { return sheltered; },
    update,
  };
}
