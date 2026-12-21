export interface DeathScreen {
  show(): void;
  dispose(): void;
}

export function createDeathScreen(mount: HTMLElement, restart: () => void): DeathScreen {
  const overlay = document.createElement('section');
  overlay.className = 'death-screen';
  overlay.setAttribute('role', 'alertdialog');
  overlay.setAttribute('aria-modal', 'true');
  overlay.setAttribute('aria-labelledby', 'death-title');
  overlay.hidden = true;

  const panel = document.createElement('div');
  panel.className = 'death-screen-panel';
  const title = document.createElement('h1');
  title.id = 'death-title';
  title.textContent = 'You died';
  const message = document.createElement('p');
  message.textContent = 'Your journey has ended. Restart to return to the same world seed.';
  const button = document.createElement('button');
  button.type = 'button';
  button.className = 'death-restart';
  button.textContent = 'Restart';
  button.addEventListener('click', restart);
  panel.append(title, message, button);
  overlay.appendChild(panel);
  mount.appendChild(overlay);

  return {
    show(): void { overlay.hidden = false; button.focus(); },
    dispose(): void { button.removeEventListener('click', restart); overlay.remove(); },
  };
}
