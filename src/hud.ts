export interface GameHud {
  update(frameTimeMs: number): void;
  dispose(): void;
}

export function createHud(mount: HTMLElement, worldSeed: number): GameHud {
  const root = document.createElement('section');
  root.className = 'game-hud';
  root.setAttribute('aria-label', 'Game performance and world information');

  const fpsPanel = document.createElement('div');
  fpsPanel.className = 'game-hud-panel';
  const fpsLabel = document.createElement('span');
  fpsLabel.className = 'game-hud-label';
  fpsLabel.textContent = 'FPS';
  const fpsValue = document.createElement('strong');
  fpsValue.className = 'game-hud-value';
  fpsValue.textContent = '—';
  fpsPanel.append(fpsLabel, fpsValue);

  const seedPanel = document.createElement('div');
  seedPanel.className = 'game-hud-panel game-hud-seed';
  const seedLabel = document.createElement('span');
  seedLabel.className = 'game-hud-label';
  seedLabel.textContent = 'WORLD SEED';
  const seedValue = document.createElement('strong');
  seedValue.className = 'game-hud-value';
  seedValue.textContent = String(worldSeed);
  seedPanel.append(seedLabel, seedValue);

  root.append(fpsPanel, seedPanel);
  mount.appendChild(root);

  let sampleStart: number | null = null;
  let frameCount = 0;

  return {
    update(frameTimeMs): void {
      if (sampleStart === null) sampleStart = frameTimeMs;
      frameCount += 1;
      const elapsed = frameTimeMs - sampleStart;

      if (elapsed >= 500) {
        fpsValue.textContent = String(Math.round((frameCount * 1000) / elapsed));
        frameCount = 0;
        sampleStart = frameTimeMs;
      }
    },

    dispose(): void {
      root.remove();
    },
  };
}
