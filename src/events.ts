import type { DamageSource } from './health';

export type GamePhase = 'dawn' | 'day' | 'dusk' | 'night';
export type BuiltPieceType = 'floor' | 'wall' | 'roof';

export interface GameEvents {
  enemySpawned: { enemyId: string; spawnId: number };
  enemyKilled: { enemyId: string; killerId: string };
  playerDamaged: { amount: number; remainingHealth: number; source: DamageSource };
  playerDied: { source: DamageSource };
  itemDropped: { itemId: string; quantity: number; x: number; y: number; z: number };
  itemCollected: { itemId: string; quantity: number };
  phaseChanged: { previous: GamePhase; current: GamePhase; dayNumber: number };
  pieceBuilt: { pieceType: BuiltPieceType; quantity: number };
  scenarioEnded: { result: 'won' | 'lost'; elapsedSeconds: number };
  messageRequested: { message: string };
}

export interface EventBus<TEvents extends object> {
  on<K extends keyof TEvents>(event: K, listener: (payload: TEvents[K]) => void): () => void;
  emit<K extends keyof TEvents>(event: K, payload: TEvents[K]): void;
  clear(): void;
}

export function createEventBus<TEvents extends object>(): EventBus<TEvents> {
  const listeners = new Map<keyof TEvents, Set<(payload: unknown) => void>>();

  return {
    on(event, listener): () => void {
      let group = listeners.get(event);
      if (!group) {
        group = new Set();
        listeners.set(event, group);
      }
      group.add(listener as (payload: unknown) => void);
      return () => {
        group?.delete(listener as (payload: unknown) => void);
        if (group?.size === 0) listeners.delete(event);
      };
    },
    emit(event, payload): void {
      const group = listeners.get(event);
      if (!group) return;
      for (const listener of group) {
        try {
          (listener as (value: typeof payload) => void)(payload);
        } catch (error) {
          console.error('[Events] Listener failed for event "' + String(event) + '".', error);
        }
      }
    },
    clear(): void {
      listeners.clear();
    },
  };
}
