import { isSupabaseConfigured, supabase } from './supabaseClient';
import { RewardApi, RewardApiError, type ServerProfile } from './RewardApi';
import { AUTH_MODE, getStoredToken, setStoredToken } from './Session';

export type PlayerCloudProfile = ServerProfile;

/**
 * Handles account sign up / sign in / sign out and reads the authoritative
 * profile from the backend reward server. Progress is never written from the
 * browser. The backend grants and saves XP, NPR, missions and trips.
 *
 * Default mode: email + password accounts on the backend (PostgreSQL).
 * VITE_AUTH_MODE=supabase keeps the old Supabase Auth mode.
 */
export class PlayerDataService {
  public readonly rewards = new RewardApi();
  private currentUserId: string | null = null;
  private currentEmail: string | null = null;

  public isConfigured(): boolean {
    if (AUTH_MODE === 'backend') return true;
    return isSupabaseConfigured && supabase !== null;
  }

  public isSignedIn(): boolean {
    return this.currentUserId !== null;
  }

  public getEmail(): string | null {
    return this.currentEmail;
  }

  public async restoreSession(): Promise<PlayerCloudProfile | null> {
    if (AUTH_MODE === 'backend') {
      const token = getStoredToken();
      if (!token) return null;
      try {
        const res = await this.rewards.restoreSession(token);
        this.currentUserId = res.user.id;
        this.currentEmail = res.user.email;
        return res.profile;
      } catch (err) {
        if (err instanceof RewardApiError && (err.status === 401 || err.status === 404)) {
          setStoredToken(null);
        }
        return null;
      }
    }

    if (!supabase) return null;
    const { data } = await supabase.auth.getSession();
    const user = data.session?.user;
    if (!user) return null;
    this.currentUserId = user.id;
    this.currentEmail = user.email ?? null;
    try {
      return await this.loadProfile();
    } catch {
      return null;
    }
  }

  public async signUp(
    email: string,
    password: string,
    username: string,
  ): Promise<{ ok: boolean; message: string; profile?: PlayerCloudProfile | null }> {
    if (AUTH_MODE === 'backend') {
      try {
        const res = await this.rewards.signUp(email, password, username);
        if (!res.token) return { ok: false, message: 'The server did not return a login token.' };
        setStoredToken(res.token);
        this.currentUserId = res.user.id;
        this.currentEmail = res.user.email;
        return { ok: true, message: 'Account created on the server. Progress saves automatically.', profile: res.profile };
      } catch (err) {
        return { ok: false, message: err instanceof Error ? err.message : 'Sign up failed.' };
      }
    }

    if (!supabase) return { ok: false, message: 'Add VITE_SUPABASE_ANON_KEY to babylon-game/.env first.' };
    const { data, error } = await supabase.auth.signUp({
      email,
      password,
      options: { data: { username: username.trim() || 'Himalayan Trekker' } },
    });
    if (error) return { ok: false, message: error.message };
    if (data.user) {
      this.currentUserId = data.user.id;
      this.currentEmail = data.user.email ?? email;
      let profile: PlayerCloudProfile | null = null;
      try {
        profile = await this.loadProfile();
      } catch {
        // The account exists, but the reward server may be down. Play continues; rewards stay off until it is reachable.
      }
      return { ok: true, message: 'Account created & connected to Supabase!', profile };
    }
    return { ok: true, message: 'Check your email to confirm your Supabase account.' };
  }

  public async signIn(
    email: string,
    password: string,
  ): Promise<{ ok: boolean; message: string; profile?: PlayerCloudProfile | null }> {
    if (AUTH_MODE === 'backend') {
      try {
        const res = await this.rewards.signIn(email, password);
        if (!res.token) return { ok: false, message: 'The server did not return a login token.' };
        setStoredToken(res.token);
        this.currentUserId = res.user.id;
        this.currentEmail = res.user.email;
        return { ok: true, message: `Welcome back, ${res.user.username || res.user.email}!`, profile: res.profile };
      } catch (err) {
        return { ok: false, message: err instanceof Error ? err.message : 'Sign in failed.' };
      }
    }

    if (!supabase) return { ok: false, message: 'Add VITE_SUPABASE_ANON_KEY to babylon-game/.env first.' };
    const { data, error } = await supabase.auth.signInWithPassword({ email, password });
    if (error) return { ok: false, message: error.message };
    if (data.user) {
      this.currentUserId = data.user.id;
      this.currentEmail = data.user.email ?? email;
      let profile: PlayerCloudProfile | null = null;
      try {
        profile = await this.loadProfile();
      } catch {
        // Signed in, but rewards cannot be loaded right now.
      }
      return { ok: true, message: `Welcome back, ${this.currentEmail ?? email}!`, profile };
    }
    return { ok: false, message: 'Sign-in failed.' };
  }

  public async signOut(): Promise<void> {
    if (AUTH_MODE === 'backend') {
      const token = getStoredToken();
      if (token) {
        try {
          await this.rewards.logout(token);
        } catch {
          // Server unreachable: still clear the local token.
        }
      }
      setStoredToken(null);
    } else if (supabase) {
      await supabase.auth.signOut();
    }
    this.currentUserId = null;
    this.currentEmail = null;
  }

  /** Reads the server-authoritative profile. Throws RewardApiError on failure. */
  public async loadProfile(): Promise<PlayerCloudProfile | null> {
    if (!this.currentUserId) return null;
    const res = await this.rewards.getMe();
    return res.profile;
  }
}
