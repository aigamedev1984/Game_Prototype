import type { GameClockState } from './clock';
import type { PlayerStatsState } from './stats';
import type { EventBus, GameEvents } from './events';

export interface HudTarget {
  kind: 'tree' | 'rock' | 'bush';
  hitsRemaining?: number;
}

export interface GameHud {
  update(frameTimeMs: number, woodCount: number, stoneCount: number, berryCount: number,
    target: HudTarget | null, stats: PlayerStatsState, clock: GameClockState,
    resting: boolean, sheltered: boolean): void;
  showMessage(message: string): void;
  dispose(): void;
}

function createBar(label: string): { panel: HTMLDivElement; fill: HTMLDivElement; value: HTMLElement } {
  const panel = document.createElement('div');
  panel.className = 'game-hud-panel game-stat-panel';
  const heading = document.createElement('div');
  heading.className = 'game-stat-heading';
  const name = document.createElement('span');
  name.className = 'game-hud-label';
  name.textContent = label;
  const value = document.createElement('strong');
  value.className = 'game-stat-value';
  value.textContent = '100';
  heading.append(name, value);
  const track = document.createElement('div');
  track.className = 'game-stat-track';
  const fill = document.createElement('div');
  fill.className = 'game-stat-fill';
  track.appendChild(fill);
  panel.append(heading, track);
  return { panel, fill, value };
}

function setBar(bar: ReturnType<typeof createBar>, amount: number, precision = 0): void {
  const value = amount.toFixed(precision);
  if (bar.value.textContent === value) return;
  bar.fill.style.width = Math.max(0, Math.min(100, amount)) + '%';
  bar.value.textContent = value;
}

export function createHud(mount: HTMLElement, worldSeed: number, stackLimit: number): GameHud {
  const root = document.createElement('section');
  root.className = 'game-hud';
  root.setAttribute('aria-label', 'Game status and inventory');

  const makePanel = (label: string, value: string): { panel: HTMLDivElement; value: HTMLElement } => {
    const panel = document.createElement('div');
    panel.className = 'game-hud-panel';
    const title = document.createElement('span');
    title.className = 'game-hud-label';
    title.textContent = label;
    const output = document.createElement('strong');
    output.className = 'game-hud-value';
    output.textContent = value;
    panel.append(title, output);
    return { panel, value: output };
  };
  const fps = makePanel('FPS', '—');
  const seed = makePanel('WORLD SEED', String(worldSeed));
  seed.panel.classList.add('game-hud-seed');
  const time = makePanel('TIME', '');
  const health = createBar('HEALTH');
  const hunger = createBar('HUNGER');

  const inventory = document.createElement('div');
  inventory.className = 'game-hud-panel game-hud-inventory';
  const inventoryTitle = document.createElement('span');
  inventoryTitle.className = 'game-hud-label';
  inventoryTitle.textContent = 'INVENTORY';
  inventory.appendChild(inventoryTitle);
  const rows = (['Wood', 'Stone', 'Berries'] as const).map((label) => {
    const row = document.createElement('div');
    row.className = 'game-inventory-row';
    const name = document.createElement('span');
    name.textContent = label;
    const value = document.createElement('strong');
    value.textContent = '0/' + stackLimit;
    row.append(name, value);
    inventory.appendChild(row);
    return value;
  });

  root.append(fps.panel, seed.panel, time.panel, health.panel, hunger.panel, inventory);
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
    update(frameTime, wood, stone, berries, target, stats, clock, resting, sheltered): void {
      if (sampleStart === null) sampleStart = frameTime;
      frameCount += 1;
      const elapsed = frameTime - sampleStart;
      if (elapsed >= 500) {
        fps.value.textContent = String(Math.round(frameCount * 1000 / elapsed));
        frameCount = 0;
        sampleStart = frameTime;
      }
      [wood, stone, berries].forEach((count, index) => {
        const value = count + '/' + stackLimit;
        if (rows[index].textContent !== value) rows[index].textContent = value;
      });
      setBar(health, stats.health, 1);
      setBar(hunger, stats.hunger);
      const timeLabel = 'Day ' + clock.dayNumber + ' · ' + clock.phase.toUpperCase();
      if (time.value.textContent !== timeLabel) time.value.textContent = timeLabel;

      if (resting) {
        interaction.textContent = 'Resting...';
        interaction.classList.remove('is-message', 'is-sheltered');
        interaction.classList.add('is-resting');
        interaction.hidden = false;
        return;
      }
      interaction.classList.remove('is-resting');
      if (activeMessage && frameTime < messageUntil) {
        interaction.textContent = activeMessage;
        interaction.classList.add('is-message');
        interaction.classList.remove('is-sheltered');
        interaction.hidden = false;
        return;
      }
      activeMessage = '';
      interaction.classList.remove('is-message');
      if (sheltered) {
        interaction.textContent = 'Press Z to start resting';
        interaction.classList.add('is-sheltered');
      } else {
        interaction.classList.remove('is-sheltered');
        if (target?.kind === 'bush') interaction.textContent = 'Press E to harvest berries';
        else if (target) interaction.textContent = 'Press E to '
          + (target.kind === 'tree' ? 'chop tree' : 'mine rock')
          + ' · ' + target.hitsRemaining + '/3 hits left';
      }
      interaction.hidden = !sheltered && !target;
    },
    showMessage(message): void {
      activeMessage = message;
      messageUntil = performance.now() + 1800;
      interaction.textContent = message;
      interaction.classList.add('is-message');
      interaction.hidden = false;
    },
    dispose(): void { root.remove(); interaction.remove(); },
  };
}

export function connectHudEvents(hud: GameHud, events: EventBus<GameEvents>): () => void {
  return events.on('messageRequested', ({ message }) => hud.showMessage(message));
}
