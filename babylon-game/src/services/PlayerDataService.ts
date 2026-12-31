import { isSupabaseConfigured, supabase } from './supabaseClient';

export interface PlayerCloudProfile {
  id: string;
  username: string;
  level: number;
  xp: number;
  npr_balance: number;
  last_location: string;
}

/**
 * Handles Supabase Auth (Sign Up / Sign In / Sign Out) and PostgreSQL persistence
 * for player progression (Level, XP, NPR) and completed Bus/Bike/Trek trips.
 */
export class PlayerDataService {
  private currentUserId: string | null = null;
  private currentEmail: string | null = null;

  public isConfigured(): boolean {
    return isSupabaseConfigured && supabase !== null;
  }

  public isSignedIn(): boolean {
    return this.currentUserId !== null;
  }

  public getEmail(): string | null {
    return this.currentEmail;
  }

  public async restoreSession(): Promise<PlayerCloudProfile | null> {
    if (!supabase) return null;
    const { data } = await supabase.auth.getSession();
    const user = data.session?.user;
    if (!user) return null;
    this.currentUserId = user.id;
    this.currentEmail = user.email ?? null;
    return this.loadProfile();
  }

  public async signUp(email: string, password: string, username: string): Promise<{ ok: boolean; message: string; profile?: PlayerCloudProfile | null }> {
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
      const profile = await this.loadProfile();
      return { ok: true, message: 'Account created & connected to Supabase!', profile };
    }
    return { ok: true, message: 'Check your email to confirm your Supabase account.' };
  }

  public async signIn(email: string, password: string): Promise<{ ok: boolean; message: string; profile?: PlayerCloudProfile | null }> {
    if (!supabase) return { ok: false, message: 'Add VITE_SUPABASE_ANON_KEY to babylon-game/.env first.' };
    const { data, error } = await supabase.auth.signInWithPassword({ email, password });
    if (error) return { ok: false, message: error.message };
    if (data.user) {
      this.currentUserId = data.user.id;
      this.currentEmail = data.user.email ?? email;
      const profile = await this.loadProfile();
      return { ok: true, message: `Welcome back, ${profile?.username ?? email}!`, profile };
    }
    return { ok: false, message: 'Sign-in failed.' };
  }

  public async signOut(): Promise<void> {
    if (supabase) await supabase.auth.signOut();
    this.currentUserId = null;
    this.currentEmail = null;
  }

  public async loadProfile(): Promise<PlayerCloudProfile | null> {
    if (!supabase || !this.currentUserId) return null;
    const { data, error } = await supabase
      .from('profiles')
      .select('id, username, level, xp, npr_balance, last_location')
      .eq('id', this.currentUserId)
      .single();
    if (error || !data) return null;
    return data as PlayerCloudProfile;
  }

  public async saveProgress(level: number, xp: number, nprBalance: number, lastLocation: string): Promise<void> {
    if (!supabase || !this.currentUserId) return;
    await supabase
      .from('profiles')
      .update({
        level,
        xp,
        npr_balance: nprBalance,
        last_location: lastLocation,
        updated_at: new Date().toISOString(),
      })
      .eq('id', this.currentUserId);
  }

  public async logCompletedTrip(fromPlace: string, toPlace: string, vehicle: 'bike' | 'bus' | 'trek', rewardXp: number, rewardNpr: number): Promise<void> {
    if (!supabase || !this.currentUserId) return;
    await supabase.from('trip_logs').insert({
      user_id: this.currentUserId,
      from_place: fromPlace,
      to_place: toPlace,
      vehicle,
      reward_xp: rewardXp,
      reward_npr: rewardNpr,
    });
  }
}
