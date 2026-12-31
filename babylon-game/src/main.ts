import './styles.css';
import { GameApp } from './game/GameApp';

const canvas = document.getElementById('renderCanvas') as HTMLCanvasElement;
const app = new GameApp();

app.start(canvas).catch((err) => {
  console.error('Failed to start Nepal Trek Adventure:', err);
  const badge = document.getElementById('renderer-badge');
  if (badge) badge.textContent = 'Renderer Error — check browser WebGL support';
});
