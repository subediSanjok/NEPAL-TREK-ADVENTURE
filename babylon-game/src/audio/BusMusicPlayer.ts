interface BuiltInTrack {
  title: string;
  tempoMs: number;
  notesHz: number[]; // Himalayan pentatonic folk scale frequencies
}

const BUILT_IN_TRACKS: BuiltInTrack[] = [
  {
    title: 'Himalayan Folk Breeze (Pentatonic Flute)',
    tempoMs: 360,
    notesHz: [523.25, 587.33, 659.25, 783.99, 659.25, 587.33, 523.25, 440.0, 523.25, 659.25, 587.33, 523.25],
  },
  {
    title: 'Pokhara Sunset Highway (Warm Acoustic)',
    tempoMs: 440,
    notesHz: [392.0, 440.0, 523.25, 587.33, 659.25, 587.33, 523.25, 440.0, 392.0, 329.63, 392.0, 440.0],
  },
  {
    title: 'Mustang Mountain Road (Chill Lo-Fi)',
    tempoMs: 520,
    notesHz: [293.66, 329.63, 392.0, 440.0, 523.25, 440.0, 392.0, 329.63],
  },
];

/**
 * In-Bus Music Player supporting 3 built-in Nepali pentatonic road-trip melodies
 * AND loading your own local MP3/WAV/OGG audio files directly into the bus stereo.
 */
export class BusMusicPlayer {
  private audioCtx: AudioContext | null = null;
  private masterGain: GainNode | null = null;
  private timerId: number | null = null;
  private customAudio: HTMLAudioElement | null = null;

  private trackIndex = 0;
  private noteIndex = 0;
  private isPlaying = false;
  private volume = 0.55;
  private customTitle: string | null = null;

  public getTrackLabel(): string {
    if (this.customTitle) return `♪ ${this.customTitle}`;
    return `♪ ${BUILT_IN_TRACKS[this.trackIndex].title}`;
  }

  public getIsPlaying(): boolean {
    return this.isPlaying;
  }

  public setVolume(vol01: number): void {
    this.volume = Math.max(0, Math.min(1, vol01));
    if (this.masterGain && this.audioCtx) {
      this.masterGain.gain.setTargetAtTime(this.volume * 0.25, this.audioCtx.currentTime, 0.05);
    }
    if (this.customAudio) {
      this.customAudio.volume = this.volume;
    }
  }

  public loadCustomFile(file: File): void {
    this.stop();
    const url = URL.createObjectURL(file);
    this.customAudio = new Audio(url);
    this.customAudio.loop = true;
    this.customAudio.volume = this.volume;
    this.customTitle = file.name.replace(/\.[^.]+$/, '');
    this.play();
  }

  public togglePlay(): boolean {
    if (this.isPlaying) this.pause();
    else this.play();
    return this.isPlaying;
  }

  public nextTrack(): void {
    this.customTitle = null;
    if (this.customAudio) {
      this.customAudio.pause();
      this.customAudio = null;
    }
    this.trackIndex = (this.trackIndex + 1) % BUILT_IN_TRACKS.length;
    this.noteIndex = 0;
    if (this.isPlaying) {
      this.stopTimer();
      this.startSynthLoop();
    }
  }

  public prevTrack(): void {
    this.customTitle = null;
    if (this.customAudio) {
      this.customAudio.pause();
      this.customAudio = null;
    }
    this.trackIndex = (this.trackIndex - 1 + BUILT_IN_TRACKS.length) % BUILT_IN_TRACKS.length;
    this.noteIndex = 0;
    if (this.isPlaying) {
      this.stopTimer();
      this.startSynthLoop();
    }
  }

  public play(): void {
    if (this.isPlaying) return;
    this.isPlaying = true;
    if (this.customAudio) {
      void this.customAudio.play();
      return;
    }
    this.startSynthLoop();
  }

  public pause(): void {
    this.isPlaying = false;
    this.stopTimer();
    if (this.customAudio) this.customAudio.pause();
  }

  public stop(): void {
    this.pause();
    this.noteIndex = 0;
  }

  private startSynthLoop(): void {
    try {
      if (!this.audioCtx) {
        this.audioCtx = new AudioContext();
        this.masterGain = this.audioCtx.createGain();
        this.masterGain.gain.value = this.volume * 0.25;
        this.masterGain.connect(this.audioCtx.destination);
      }
      void this.audioCtx.resume();
    } catch {
      return;
    }

    const track = BUILT_IN_TRACKS[this.trackIndex];
    const playStep = () => {
      if (!this.isPlaying || !this.audioCtx || !this.masterGain) return;
      const hz = track.notesHz[this.noteIndex % track.notesHz.length];
      this.noteIndex++;

      const now = this.audioCtx.currentTime;
      const osc = this.audioCtx.createOscillator();
      const env = this.audioCtx.createGain();
      osc.type = this.trackIndex === 0 ? 'sine' : 'triangle';
      osc.frequency.setValueAtTime(hz, now);

      env.gain.setValueAtTime(0.001, now);
      env.gain.exponentialRampToValueAtTime(0.9, now + 0.04);
      env.gain.exponentialRampToValueAtTime(0.001, now + track.tempoMs / 1000 * 0.92);

      osc.connect(env).connect(this.masterGain);
      osc.start(now);
      osc.stop(now + track.tempoMs / 1000);
    };

    playStep();
    this.timerId = window.setInterval(playStep, track.tempoMs);
  }

  private stopTimer(): void {
    if (this.timerId !== null) {
      clearInterval(this.timerId);
      this.timerId = null;
    }
  }
}
