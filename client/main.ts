import { Game } from './game/Game';

const canvas = document.getElementById('game') as HTMLCanvasElement;
const game = new Game(canvas);
const nameEl = document.getElementById('name') as HTMLInputElement;
const colorEl = document.getElementById('color') as HTMLInputElement;
const startBtn = document.getElementById('start') as HTMLButtonElement;
const statusEl = document.getElementById('status')!;

nameEl.value = localStorage.getItem('ntaName') ?? '';
startBtn.addEventListener('click', async () => {
  startBtn.disabled = true;
  const name = nameEl.value.trim() || 'Trekker';
  localStorage.setItem('ntaName', name);
  try {
    await game.start(name, colorEl.value, (s) => (statusEl.textContent = s));
  } catch (e) {
    console.error(e);
    statusEl.textContent = 'Failed to start: ' + (e as Error).message;
    startBtn.disabled = false;
  }
});
nameEl.addEventListener('keydown', (e) => { if (e.key === 'Enter') startBtn.click(); });
document.getElementById('again')!.addEventListener('click', () => location.reload());
