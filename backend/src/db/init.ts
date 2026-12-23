import { readFile } from 'node:fs/promises';
import pg from 'pg';
import { env } from '../config/env.js';

if (!env.DATABASE_URL) throw new Error('Set DATABASE_URL in backend/.env first.');
const pool = new pg.Pool({ connectionString: env.DATABASE_URL, connectionTimeoutMillis: 5000 });
try {
  const sql = await readFile(new URL('../../db/001_init.sql', import.meta.url), 'utf8');
  await pool.query(sql);
  console.log('Initialized tasks table.');
} finally {
  await pool.end();
}
