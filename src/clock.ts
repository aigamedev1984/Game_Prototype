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

  const startedAt = performance.now();

  function update(nowMilliseconds: number): GameClockState {
    const elapsed = Math.max(0, (nowMilliseconds - startedAt) / 1000);
    const secondsIntoDay = elapsed % dayLengthSeconds;
    const progress = secondsIntoDay / dayLengthSeconds;

    let phase: TimeOfDayPhase;
    if (progress < 0.2) phase = 'dawn';
    else if (progress < 0.55) phase = 'day';
    else if (progress < 0.7) phase = 'dusk';
    else phase = 'night';

    return {
      progress,
      dayNumber: Math.floor(elapsed / dayLengthSeconds) + 1,
      secondsIntoDay,
      phase,
    };
  }

  return { update };
}
