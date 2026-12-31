import { REWARD_API_URL } from '../services/RewardApi';

export interface ServerPlace {
  name: string;
  lat: number;
  lon: number;
  elevationMeters: number;
}

export interface ServerMission {
  id: string;
  title: string;
  rewardXp: number;
  rewardNpr: number;
  target: { x: number; z: number } | null;
  radius: number;
  requiresMounted: boolean;
}

export interface ServerGameConfig {
  ui: Record<string, string>;
  places: ServerPlace[];
  missions: ServerMission[];
  trip: { rewardXp: number; rewardNpr: number; maxTripsPerHour: number };
  vehicles: { id: string; label: string; maxSpeedKmh: number }[];
}

const CSS_VAR_KEYS: Record<string, string> = {
  accent: '--accent',
  accentText: '--accent-text',
  panel: '--panel',
  panelBorder: '--panel-border',
  text: '--text',
  textMuted: '--text-muted',
  danger: '--danger',
  success: '--success',
  fontFamily: '--font',
};

/**
 * Reads the dynamic game config from the backend (places, missions, rewards
 * and the UI theme). In PostgreSQL mode the rows live in `places`, `missions`
 * and `game_config`, so changes in pgAdmin reach the game within seconds.
 */
export async function loadGameConfig(): Promise<ServerGameConfig | null> {
  const badge = document.getElementById('lobby-server');
  try {
    const res = await fetch(`${REWARD_API_URL}/api/v1/game-config`);
    if (!res.ok) throw new Error(`HTTP ${res.status}`);
    const data = (await res.json()) as { catalog?: ServerGameConfig };
    if (!data.catalog) throw new Error('Missing catalog');
    if (badge) badge.textContent = 'SERVER: ONLINE · DYNAMIC CONFIG';
    return data.catalog;
  } catch {
    if (badge) badge.textContent = 'SERVER: OFFLINE · LOCAL DATA';
    return null;
  }
}

/** Applies theme colours and text tokens from the server to the page. */
export function applyUiConfig(ui: Record<string, string> | undefined): void {
  if (!ui) return;
  const root = document.documentElement;
  for (const [key, cssVar] of Object.entries(CSS_VAR_KEYS)) {
    const value = ui[key];
    if (typeof value === 'string' && value.trim()) root.style.setProperty(cssVar, value.trim());
  }

  const setText = (id: string, value: string | undefined) => {
    if (!value) return;
    const el = document.getElementById(id);
    if (el) el.textContent = value;
  };

  if (ui.title) {
    // Title uses a two-line layout: main words / accent second line.
    const words = ui.title.trim().split(/\s+/);
    const el = document.getElementById('menu-title');
    if (el) {
      if (words.length >= 3) {
        const mid = Math.ceil(words.length / 2);
        el.innerHTML = `${words.slice(0, mid).join(' ')}<br /><span>${words.slice(mid).join(' ')}</span>`;
      } else {
        el.textContent = ui.title;
      }
    }
    document.title = ui.title;
  }
  setText('menu-tagline', ui.tagline);
  setText('btn-play-label', ui.playLabel);
  setText('sb-status', undefined);
}
