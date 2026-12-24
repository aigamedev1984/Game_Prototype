export type TimeOfDayPhase = 'dawn' | 'day' | 'dusk' | 'night';

export interface GameClockState {
  progress: number;
  dayNumber: number;
  secondsIntoDay: number;
  phase: TimeOfDayPhase;
}

export function createGameClock(dayLengthSeconds: number) {
  if (!Number.isFinite(dayLengthSeconds) || dayLengthSeconds <= 0) {
    throw new Error('Game clock setup failed: day length must be greater than zero.');
  }

  let lastUpdate = performance.now();
  let elapsedGameSeconds = 0;

  function update(nowMilliseconds: number, timeMultiplier = 1): GameClockState {
    const elapsedRealSeconds = Math.max(0, (nowMilliseconds - lastUpdate) / 1000);
    lastUpdate = nowMilliseconds;
    const multiplier = Number.isFinite(timeMultiplier) ? Math.max(0, timeMultiplier) : 1;
    elapsedGameSeconds += elapsedRealSeconds * multiplier;

    const secondsIntoDay = elapsedGameSeconds % dayLengthSeconds;
    const progress = secondsIntoDay / dayLengthSeconds;
    let phase: TimeOfDayPhase;
    if (progress < 0.2) phase = 'dawn';
    else if (progress < 0.55) phase = 'day';
    else if (progress < 0.7) phase = 'dusk';
    else phase = 'night';

    return {
      progress,
      dayNumber: Math.floor(elapsedGameSeconds / dayLengthSeconds) + 1,
      secondsIntoDay,
      phase,
    };
  }

  return { update };
}
