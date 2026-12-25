import type { BerryBushes } from './bushes';
import { GAME_CONFIG } from './config';
import type { BuildMode } from './buildMode';
import type { DebugOverlay } from './debugOverlay';
import type { Inventory } from './inventory';
import type { PlayerController } from './player';
import type { PlayerStats } from './stats';
import type { WorldObjects } from './worldObjects';

export interface GameSessionState {
  isDead: boolean;
  isResting: boolean;
}

export interface GameInput {
  readonly keys: Set<string>;
  attach(): void;
  dispose(): void;
}

interface GameInputOptions {
  state: GameSessionState;
  player: PlayerController;
  buildMode: BuildMode;
  inventory: Inventory;
  stats: PlayerStats;
  bushes: BerryBushes;
  worldObjects: WorldObjects;
  debugOverlay: DebugOverlay;
  notify(message: string): void;
}

export function createGameInput(options: GameInputOptions): GameInput {
  const keys = new Set<string>();
  const movementKeys = new Set([
    'KeyW', 'KeyA', 'KeyS', 'KeyD', 'ArrowUp', 'ArrowLeft', 'ArrowDown', 'ArrowRight',
  ]);

  const handleKeyDown = (event: KeyboardEvent): void => {
    if (event.code === 'F3') {
      event.preventDefault();
      if (!event.repeat) options.debugOverlay.toggle();
      return;
    }
    if (options.state.isDead) { event.preventDefault(); return; }
    if (options.state.isResting) {
      event.preventDefault();
      if (event.code === 'KeyZ' && !event.repeat) {
        options.state.isResting = false;
        options.notify('Resting stopped.');
      }
      return;
    }
    if (options.buildMode.handleKeyDown(event, options.notify)) return;

    if (event.code === 'KeyZ') {
      event.preventDefault();
      if (event.repeat) return;
      if (options.buildMode.active) {
        options.notify('Exit build mode before resting.');
        return;
      }
      if (!options.buildMode.isInShelter(options.player.object.position)) {
        options.notify('You must be inside a shelter to rest.');
        return;
      }
      if (options.stats.getState().health >= 100) {
        options.notify('Your health is already full.');
        return;
      }
      keys.clear();
      options.state.isResting = true;
      options.notify('Resting...');
      return;
    }

    if (event.code === 'KeyE') {
      event.preventDefault();
      if (event.repeat) return;
      const bush = options.bushes.getNearest(options.player.object.position);
      const object = options.worldObjects.getNearestHarvestable(options.player.object.position);
      if (bush && (!object || bush.distance <= object.distance)) {
        const result = options.bushes.harvestNearest(options.player.object.position,
          amount => options.inventory.add('berries', amount));
        if (result?.inventoryFull) {
          options.notify('Berry inventory full (' + options.inventory.getCount('berries')
            + '/' + options.inventory.stackLimit + ').');
        } else if (result) options.notify('+ ' + result.amount + ' berries');
        return;
      }
      const result = options.worldObjects.harvestNearest(options.player.object.position,
        resource => options.inventory.add(resource));
      if (!result) return;
      if (result.inventoryFull) {
        const name = result.resource === 'wood' ? 'Wood' : 'Stone';
        options.notify(name + ' full (' + options.inventory.getCount(result.resource)
          + '/' + options.inventory.stackLimit + ').');
      } else if (result.removed) {
        options.notify('+1 ' + (result.resource === 'wood' ? 'Wood' : 'Stone'));
      } else {
        options.notify((result.kind === 'tree' ? 'Tree' : 'Rock') + ' hit · '
          + (3 - result.hitsRemaining) + '/3');
      }
      return;
    }

    if (event.code === 'KeyF') {
      event.preventDefault();
      if (event.repeat) return;
      if (options.inventory.getCount('berries') < 1) {
        options.notify('No berries to eat. Harvest a berry bush first.');
        return;
      }
      if (options.inventory.remove('berries')) {
        const restored = options.stats.restoreHunger(GAME_CONFIG.berryHungerRestore);
        options.notify('Ate 1 berry · hunger +' + GAME_CONFIG.berryHungerRestore
          + ' (' + Math.round(restored.hunger) + '/100)');
      }
      return;
    }
    if (movementKeys.has(event.code)) { event.preventDefault(); keys.add(event.code); }
  };

  const handleKeyUp = (event: KeyboardEvent): void => { keys.delete(event.code); };
  const clearKeys = (): void => {
    keys.clear();
    options.state.isResting = false;
  };
  const handleVisibilityChange = (): void => { if (document.hidden) clearKeys(); };

  return {
    keys,
    attach(): void {
      window.addEventListener('keydown', handleKeyDown);
      window.addEventListener('keyup', handleKeyUp);
      window.addEventListener('blur', clearKeys);
      document.addEventListener('visibilitychange', handleVisibilityChange);
    },
    dispose(): void {
      window.removeEventListener('keydown', handleKeyDown);
      window.removeEventListener('keyup', handleKeyUp);
      window.removeEventListener('blur', clearKeys);
      document.removeEventListener('visibilitychange', handleVisibilityChange);
      clearKeys();
    },
  };
}
