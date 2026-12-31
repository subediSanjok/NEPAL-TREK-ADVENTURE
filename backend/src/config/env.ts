export interface BackendEnv {
  port: number;
  databaseUrl: string | null;
  databaseSsl: boolean;
  supabaseUrl: string | null;
  supabaseAnonKey: string | null;
  supabaseServiceRoleKey: string | null;
  corsAllowedOrigins: string[];
}

export function loadEnv(): BackendEnv {
  try {
    // Node 20.12+ can load backend/.env without an extra package.
    (process as unknown as { loadEnvFile?: (path?: string) => void }).loadEnvFile?.();
  } catch {
    // No .env file. Use the process environment.
  }

  const databaseUrl = (process.env.DATABASE_URL ?? '').trim() || null;
  const supabaseUrl = (process.env.SUPABASE_URL ?? '').trim() || null;
  const supabaseAnonKey = (process.env.SUPABASE_ANON_KEY ?? '').trim() || null;
  const supabaseServiceRoleKey = (process.env.SUPABASE_SERVICE_ROLE_KEY ?? '').trim() || null;

  const hasPostgres = databaseUrl !== null;
  const hasSupabase = supabaseUrl !== null && supabaseAnonKey !== null && supabaseServiceRoleKey !== null;

  if (!hasPostgres && !hasSupabase) {
    throw new Error(
      'Set DATABASE_URL (PostgreSQL / pgAdmin) in backend/.env. ' +
        'The old Supabase mode needs SUPABASE_URL, SUPABASE_ANON_KEY and SUPABASE_SERVICE_ROLE_KEY. ' +
        'See backend/.env.example.',
    );
  }

  const origins = (process.env.CORS_ALLOWED_ORIGINS ?? 'http://localhost:5173,http://127.0.0.1:5173')
    .split(',')
    .map((s) => s.trim())
    .filter(Boolean);

  // Some shells export PORT=0. Use 4000 when PORT is empty, 0 or not a number.
  const rawPort = Number(process.env.PORT ?? '');
  const port = Number.isInteger(rawPort) && rawPort > 0 ? rawPort : 4000;

  return {
    port,
    databaseUrl,
    databaseSsl: (process.env.DATABASE_SSL ?? '').toLowerCase() === 'true',
    supabaseUrl,
    supabaseAnonKey,
    supabaseServiceRoleKey,
    corsAllowedOrigins: origins,
  };
}
