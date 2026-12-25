// Simulation and diagnostic budgets shared by the runtime.
export const PERFORMANCE_CONFIG = {
  fixedUpdatesPerSecond: 60, // Authoritative simulation frequency.
  maxFrameDeltaSeconds: 0.25, // Ignore long stalls to prevent a catch-up spiral.
  maxUpdatesPerFrame: 8, // Limit catch-up work on slow frames.
  debugRefreshMilliseconds: 250, // Limit diagnostic DOM updates.
  fpsSampleMilliseconds: 500, // FPS measurement window.
} as const;
