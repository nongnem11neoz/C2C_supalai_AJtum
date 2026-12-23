import pg from 'pg';
import { createApp } from './app.js';
import { env } from './config/env.js';
import { MemoryTaskRepository } from './features/tasks/memory-task.repository.js';
import { PostgresTaskRepository } from './features/tasks/postgres-task.repository.js';

const pool = env.DATABASE_MODE === 'postgres'
  ? new pg.Pool({ connectionString: env.DATABASE_URL, connectionTimeoutMillis: 5000 })
  : null;
if (pool) {
  pool.on('error', error => console.error('PostgreSQL idle connection error:', error));
  try { await pool.query('SELECT 1'); }
  catch (error) { await pool.end(); throw error; }
}
const taskRepository = pool ? new PostgresTaskRepository(pool) : new MemoryTaskRepository();
const app = createApp({ taskRepository, webOrigin: env.WEB_ORIGIN });
const server = app.listen(env.PORT, env.HOST, () => console.log(`API listening at http://${env.HOST}:${env.PORT} (${env.DATABASE_MODE})`));

let shuttingDown = false;
function shutdown() {
  if (shuttingDown) return;
  shuttingDown = true;
  const timeout = setTimeout(() => process.exit(1), 10_000);
  timeout.unref();
  server.close(async (error) => {
    try { await pool?.end(); }
    catch (disconnectError) { console.error(disconnectError); process.exit(1); }
    process.exit(error ? 1 : 0);
  });
}
process.on('SIGINT', shutdown);
process.on('SIGTERM', shutdown);
