import { PERFORMANCE_CONFIG } from './config/performance';

export interface FixedStepResult {
  updates: number;
  interpolationAlpha: number;
  updateMilliseconds: number;
  droppedSeconds: number;
}

export interface FixedStepLoop {
  advance(
    frameDeltaSeconds: number,
    update: (fixedDeltaSeconds: number) => void,
    onError?: (error: unknown) => void,
  ): FixedStepResult;
  reset(): void;
}

export function createFixedStepLoop(): FixedStepLoop {
  const stepSeconds = 1 / PERFORMANCE_CONFIG.fixedUpdatesPerSecond;
  const maxAccumulator = stepSeconds * PERFORMANCE_CONFIG.maxUpdatesPerFrame;
  let accumulator = 0;

  return {
    advance(frameDeltaSeconds, update, onError): FixedStepResult {
      const safeFrameDelta = Number.isFinite(frameDeltaSeconds)
        ? Math.max(0, Math.min(frameDeltaSeconds, PERFORMANCE_CONFIG.maxFrameDeltaSeconds))
        : 0;
      const previousAccumulator = accumulator;
      const requestedAccumulator = accumulator + safeFrameDelta;
      accumulator = Math.min(requestedAccumulator, maxAccumulator);
      const droppedSeconds = Math.max(0, requestedAccumulator - accumulator);
      let updates = 0;
      const startedAt = performance.now();

      while (accumulator + 1e-10 >= stepSeconds
        && updates < PERFORMANCE_CONFIG.maxUpdatesPerFrame) {
        try {
          update(stepSeconds);
        } catch (error) {
          if (onError) onError(error);
          else console.error('[Simulation] Fixed update failed; rendering will continue.', error);
        }
        accumulator -= stepSeconds;
        updates += 1;
      }

      const updateMilliseconds = performance.now() - startedAt;
      if (accumulator < 0) accumulator = 0;
      return {
        updates,
        interpolationAlpha: accumulator / stepSeconds,
        updateMilliseconds,
        droppedSeconds: droppedSeconds + Math.max(0, previousAccumulator - accumulator - updates * stepSeconds),
      };
    },
    reset(): void {
      accumulator = 0;
    },
  };
}
