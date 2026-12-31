import { Pool } from 'pg';
import { PostgresAuthService } from './auth/authService';
import { createApp, type AppDeps } from './app';
import { loadEnv } from './config/env';
import { PostgresCatalog } from './db/postgresCatalog';
import { PostgresPlayerRepository } from './db/postgresRepository';
import { SupabasePlayerRepository } from './db/supabaseRepository';

const env = loadEnv();

async function buildDeps(): Promise<{ deps: AppDeps; mode: string }> {
  // Preferred mode: plain PostgreSQL. Connect with the same details you use in pgAdmin.
  if (env.databaseUrl) {
    const pool = new Pool({
      connectionString: env.databaseUrl,
      ssl: env.databaseSsl ? { rejectUnauthorized: false } : undefined,
      max: 10,
    });
    await pool.query('select 1');
    const auth = new PostgresAuthService(pool);
    return {
      mode: 'PostgreSQL',
      deps: {
        repository: new PostgresPlayerRepository(pool),
        catalog: new PostgresCatalog(pool),
        auth,
        verifyToken: async (token) => {
          const user = await auth.authenticate(token);
          return user ? { userId: user.id } : null;
        },
        allowedOrigins: env.corsAllowedOrigins,
      },
    };
  }

  // Legacy mode: Supabase Auth + service role.
  const { createClient } = await import('@supabase/supabase-js');
  const authClient = createClient(env.supabaseUrl!, env.supabaseAnonKey!, {
    auth: { persistSession: false, autoRefreshToken: false },
  });
  const serviceClient = createClient(env.supabaseUrl!, env.supabaseServiceRoleKey!, {
    auth: { persistSession: false, autoRefreshToken: false },
  });
  return {
    mode: 'Supabase',
    deps: {
      repository: new SupabasePlayerRepository(serviceClient),
      verifyToken: async (token) => {
        const { data, error } = await authClient.auth.getUser(token);
        if (error || !data.user) return null;
        return { userId: data.user.id };
      },
      allowedOrigins: env.corsAllowedOrigins,
    },
  };
}

buildDeps()
  .then(({ deps, mode }) => {
    const app = createApp(deps);
    app.listen(env.port, '127.0.0.1', () => {
      console.log(`Nepal Trek Adventure server on http://127.0.0.1:${env.port} (mode: ${mode})`);
      console.log(`Allowed browser origins: ${env.corsAllowedOrigins.join(', ')}`);
    });
  })
  .catch((err) => {
    console.error('Server could not start:', err instanceof Error ? err.message : err);
    process.exit(1);
  });
