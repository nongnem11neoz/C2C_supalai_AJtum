import 'dotenv/config';
import { z } from 'zod';

const schema = z.object({
  NODE_ENV: z.enum(['development', 'test', 'production']).default('development'),
  HOST: z.string().min(1).default('127.0.0.1'),
  PORT: z.coerce.number().int().min(1).max(65535).default(4000),
  WEB_ORIGIN: z.string().url().default('http://localhost:5173'),
  DATABASE_MODE: z.enum(['memory', 'postgres']).default('memory'),
  DATABASE_URL: z.string().url().optional(),
}).superRefine((env, ctx) => {
  if (env.DATABASE_MODE === 'postgres' && !env.DATABASE_URL) {
    ctx.addIssue({ code: 'custom', path: ['DATABASE_URL'], message: 'Required with postgres mode' });
  }
  if (env.NODE_ENV === 'production' && env.DATABASE_MODE !== 'postgres') {
    ctx.addIssue({ code: 'custom', path: ['DATABASE_MODE'], message: 'Production requires postgres mode' });
  }
});

export const env = schema.parse(process.env);
