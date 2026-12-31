import { createHash, randomBytes, scrypt, timingSafeEqual } from 'node:crypto';
import { promisify } from 'node:util';
import type { Pool } from 'pg';
import type { AuthResult, AuthService, AuthUser } from '../types/domain';

const scryptAsync = promisify(scrypt) as (password: string, salt: string, keylen: number) => Promise<Buffer>;
const SESSION_DAYS = 30;

export class AuthError extends Error {
  constructor(public code: string, public status: number, message: string) {
    super(message);
    this.name = 'AuthError';
  }
}

async function hashPassword(password: string): Promise<string> {
  const salt = randomBytes(16).toString('hex');
  const hash = await scryptAsync(password, salt, 64);
  return `s1$${salt}$${hash.toString('hex')}`;
}

async function checkPassword(password: string, stored: string | null): Promise<boolean> {
  if (!stored) return false;
  const parts = stored.split('$');
  if (parts.length !== 3 || parts[0] !== 's1') return false;
  const expected = Buffer.from(parts[2], 'hex');
  const actual = await scryptAsync(password, parts[1], expected.length);
  return expected.length === actual.length && timingSafeEqual(expected, actual);
}

function tokenHash(token: string): string {
  return createHash('sha256').update(token).digest('hex');
}

/**
 * Email + password accounts stored in plain PostgreSQL (the database you open
 * in pgAdmin). Passwords are salted scrypt hashes. Session tokens are random
 * and only their SHA-256 hash is saved.
 */
export class PostgresAuthService implements AuthService {
  constructor(private pool: Pool) {}

  private async createSession(userId: string): Promise<string> {
    const token = randomBytes(32).toString('hex');
    await this.pool.query(
      `insert into player_sessions (token_hash, user_id, expires_at)
       values ($1, $2, now() + ($3 || ' days')::interval)`,
      [tokenHash(token), userId, String(SESSION_DAYS)],
    );
    return token;
  }

  async signUp(email: string, password: string, username?: string): Promise<AuthResult> {
    const cleanEmail = email.trim().toLowerCase();
    const cleanName = (username ?? '').trim() || cleanEmail.split('@')[0] || 'Himalayan Trekker';
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(cleanEmail)) {
      throw new AuthError('invalid_email', 400, 'Enter a valid email address.');
    }
    if (password.length < 6) {
      throw new AuthError('weak_password', 400, 'Password must have at least 6 characters.');
    }

    const hash = await hashPassword(password);
    let row: { id: string };
    try {
      const res = await this.pool.query(
        `insert into players (email, username, password_hash)
         values ($1, $2, $3)
         returning id`,
        [cleanEmail, cleanName.slice(0, 60), hash],
      );
      row = res.rows[0] as { id: string };
    } catch (err) {
      if ((err as { code?: string }).code === '23505') {
        throw new AuthError('email_taken', 409, 'An account already uses this email. Sign in instead.');
      }
      throw err;
    }

    const token = await this.createSession(row.id);
    return { token, user: { id: row.id, email: cleanEmail, username: cleanName.slice(0, 60) } };
  }

  async signIn(email: string, password: string): Promise<AuthResult> {
    const cleanEmail = email.trim().toLowerCase();
    const res = await this.pool.query(
      'select id, email, username, password_hash from players where lower(email) = $1',
      [cleanEmail],
    );
    const row = res.rows[0] as { id: string; email: string; username: string; password_hash: string | null } | undefined;
    const ok = row ? await checkPassword(password, row.password_hash) : false;
    if (!row || !ok) {
      throw new AuthError('invalid_credentials', 401, 'Email or password is not correct.');
    }
    const token = await this.createSession(row.id);
    return { token, user: { id: row.id, email: row.email, username: row.username } };
  }

  async signOut(token: string): Promise<void> {
    await this.pool.query('delete from player_sessions where token_hash = $1', [tokenHash(token)]);
  }

  async authenticate(token: string): Promise<AuthUser | null> {
    if (!token) return null;
    const res = await this.pool.query(
      `select p.id, coalesce(p.email, '') as email, p.username
         from player_sessions s
         join players p on p.id = s.user_id
        where s.token_hash = $1 and s.expires_at > now()`,
      [tokenHash(token)],
    );
    const row = res.rows[0] as { id: string; email: string; username: string } | undefined;
    if (!row) return null;
    return { id: row.id, email: row.email, username: row.username };
  }
}
