export class GameAudio {
  private ctx: AudioContext | null = null;
  private windGain!: GainNode;
  private noise!: AudioBuffer;
  private stepT = 0;

  start(): void {
    if (this.ctx) { void this.ctx.resume(); return; }
    try {
      this.ctx = new AudioContext();
    } catch { return; }
    const ctx = this.ctx;
    const len = ctx.sampleRate * 2;
    this.noise = ctx.createBuffer(1, len, ctx.sampleRate);
    const d = this.noise.getChannelData(0);
    let last = 0;
    for (let i = 0; i < len; i++) { last = (last + (Math.random() * 2 - 1) * 0.1) * 0.98; d[i] = last * 3; }
    const src = ctx.createBufferSource();
    src.buffer = this.noise; src.loop = true;
    const lp = ctx.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 600;
    this.windGain = ctx.createGain(); this.windGain.gain.value = 0.05;
    src.connect(lp).connect(this.windGain).connect(ctx.destination);
    src.start();
  }

  setAltitude(alt: number): void {
    if (!this.ctx) return;
    const v = 0.04 + Math.min(1, Math.max(0, (alt - 2800) / 2600)) * 0.35;
    this.windGain.gain.setTargetAtTime(v, this.ctx.currentTime, 0.5);
  }

  footstep(dt: number, moving: boolean, sprint: boolean): void {
    if (!this.ctx || !moving) { this.stepT = 0; return; }
    this.stepT -= dt;
    if (this.stepT > 0) return;
    this.stepT = sprint ? 0.28 : 0.43;
    const ctx = this.ctx;
    const s = ctx.createBufferSource(); s.buffer = this.noise;
    const g = ctx.createGain();
    const f = ctx.createBiquadFilter(); f.type = 'bandpass'; f.frequency.value = 300 + Math.random() * 200;
    g.gain.setValueAtTime(0.25, ctx.currentTime);
    g.gain.exponentialRampToValueAtTime(0.001, ctx.currentTime + 0.1);
    s.connect(f).connect(g).connect(ctx.destination);
    s.start(ctx.currentTime, Math.random());
    s.stop(ctx.currentTime + 0.12);
  }

  chime(notes = [523, 659, 784]): void {
    if (!this.ctx) return;
    const ctx = this.ctx;
    notes.forEach((hz, i) => {
      const o = ctx.createOscillator(); o.type = 'sine'; o.frequency.value = hz;
      const g = ctx.createGain();
      const t0 = ctx.currentTime + i * 0.14;
      g.gain.setValueAtTime(0.0001, t0);
      g.gain.exponentialRampToValueAtTime(0.25, t0 + 0.02);
      g.gain.exponentialRampToValueAtTime(0.0001, t0 + 0.9);
      o.connect(g).connect(ctx.destination);
      o.start(t0); o.stop(t0 + 1);
    });
  }
}
