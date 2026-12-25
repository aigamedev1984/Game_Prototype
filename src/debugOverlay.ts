import './debugOverlay.css';
import { PERFORMANCE_CONFIG } from './config/performance';

export interface DebugOverlay {
  toggle(): boolean;
  setVisible(visible: boolean): void;
  update(frameTimeMs: number, activeEnemies: number,
    drawCalls: number, updateMilliseconds: number): void;
  dispose(): void;
}

export function createDebugOverlay(mount: HTMLElement): DebugOverlay {
  const root = document.createElement('section');
  root.className = 'debug-overlay';
  root.hidden = true;
  root.setAttribute('aria-label', 'Performance diagnostics');
  const heading = document.createElement('strong');
  heading.textContent = 'DEBUG · F3';
  const rows = ['FPS', 'ACTIVE ENEMIES', 'DRAW CALLS', 'UPDATE TIME'];
  const values = rows.map(label => {
    const row = document.createElement('div');
    row.className = 'debug-overlay-row';
    const name = document.createElement('span');
    name.textContent = label;
    const value = document.createElement('b');
    value.textContent = '—';
    row.append(name, value);
    root.appendChild(row);
    return value;
  });
  root.prepend(heading);
  mount.appendChild(root);

  let visible = false;
  let sampleStart = 0;
  let refreshStart = 0;
  let frameCount = 0;
  let fps = 0;

  return {
    toggle(): boolean {
      this.setVisible(!visible);
      return visible;
    },
    setVisible(next): void {
      visible = next;
      root.hidden = !visible;
      sampleStart = 0;
      refreshStart = 0;
      frameCount = 0;
    },
    update(frameTime, activeEnemies, drawCalls, updateMilliseconds): void {
      if (!visible) return;
      if (sampleStart === 0) sampleStart = frameTime;
      if (refreshStart === 0) refreshStart = frameTime;
      frameCount += 1;
      const sampleElapsed = frameTime - sampleStart;
      if (sampleElapsed >= PERFORMANCE_CONFIG.fpsSampleMilliseconds) {
        fps = Math.round(frameCount * 1000 / sampleElapsed);
        frameCount = 0;
        sampleStart = frameTime;
      }
      if (frameTime - refreshStart < PERFORMANCE_CONFIG.debugRefreshMilliseconds) return;
      refreshStart = frameTime;
      values[0].textContent = String(fps);
      values[1].textContent = String(activeEnemies);
      values[2].textContent = String(drawCalls);
      values[3].textContent = updateMilliseconds.toFixed(2) + ' ms';
    },
    dispose(): void {
      root.remove();
    },
  };
}
