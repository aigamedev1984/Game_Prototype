export interface HudTarget {
  kind: 'tree' | 'rock';
  hitsRemaining: number;
}

export interface GameHud {
  update(
    frameTimeMs: number,
    woodCount: number,
    stoneCount: number,
    target: HudTarget | null,
  ): void;
  showMessage(message: string): void;
  dispose(): void;
}

export function createHud(
  mount: HTMLElement,
  worldSeed: number,
  stackLimit: number,
): GameHud {
  const root = document.createElement('section');
  root.className = 'game-hud';
  root.setAttribute('aria-label', 'Game performance, inventory, and world information');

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

  const inventoryPanel = document.createElement('div');
  inventoryPanel.className = 'game-hud-panel game-hud-inventory';
  const inventoryTitle = document.createElement('span');
  inventoryTitle.className = 'game-hud-label';
  inventoryTitle.textContent = 'INVENTORY';
  const woodRow = document.createElement('div');
  woodRow.className = 'game-inventory-row';
  const woodLabel = document.createElement('span');
  woodLabel.textContent = 'Wood';
  const woodValue = document.createElement('strong');
  woodValue.textContent = '0/' + stackLimit;
  const stoneRow = document.createElement('div');
  stoneRow.className = 'game-inventory-row';
  const stoneLabel = document.createElement('span');
  stoneLabel.textContent = 'Stone';
  const stoneValue = document.createElement('strong');
  stoneValue.textContent = '0/' + stackLimit;
  woodRow.append(woodLabel, woodValue);
  stoneRow.append(stoneLabel, stoneValue);
  inventoryPanel.append(inventoryTitle, woodRow, stoneRow);

  root.append(fpsPanel, seedPanel, inventoryPanel);
  mount.appendChild(root);

  const interaction = document.createElement('div');
  interaction.className = 'game-interaction';
  interaction.hidden = true;
  interaction.setAttribute('role', 'status');
  interaction.setAttribute('aria-live', 'polite');
  mount.appendChild(interaction);

  let sampleStart: number | null = null;
  let frameCount = 0;
  let activeMessage = '';
  let messageUntil = 0;

  return {
    update(frameTimeMs, woodCount, stoneCount, target): void {
      if (sampleStart === null) sampleStart = frameTimeMs;
      frameCount += 1;
      const elapsed = frameTimeMs - sampleStart;

      if (elapsed >= 500) {
        fpsValue.textContent = String(Math.round((frameCount * 1000) / elapsed));
        frameCount = 0;
        sampleStart = frameTimeMs;
      }

      const woodText = woodCount + '/' + stackLimit;
      const stoneText = stoneCount + '/' + stackLimit;
      if (woodValue.textContent !== woodText) woodValue.textContent = woodText;
      if (stoneValue.textContent !== stoneText) stoneValue.textContent = stoneText;

      if (activeMessage && frameTimeMs < messageUntil) {
        interaction.textContent = activeMessage;
        interaction.classList.add('is-message');
        interaction.hidden = false;
        return;
      }

      activeMessage = '';
      interaction.classList.remove('is-message');

      if (target) {
        const action = target.kind === 'tree' ? 'chop' : 'mine';
        const objectName = target.kind === 'tree' ? 'Tree' : 'Rock';
        const prompt = 'Press E to ' + action + ' ' + objectName.toLowerCase()
          + ' · ' + target.hitsRemaining + '/3 hits left';
        interaction.textContent = prompt;
        interaction.hidden = false;
      } else {
        interaction.hidden = true;
      }
    },

    showMessage(message): void {
      activeMessage = message;
      messageUntil = performance.now() + 1800;
      interaction.textContent = message;
      interaction.classList.add('is-message');
      interaction.hidden = false;
    },

    dispose(): void {
      root.remove();
      interaction.remove();
    },
  };
}
