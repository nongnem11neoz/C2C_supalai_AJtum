import { randomUUID } from 'node:crypto';
import type { Pool, QueryResultRow } from 'pg';
import type { Task, TaskStatus, CreateTaskInput, UpdateTaskInput } from './task.schemas.js';
import type { TaskRepository } from './task.repository.js';

interface TaskRow extends QueryResultRow {
  id: string;
  title: string;
  status: TaskStatus;
  created_at: Date;
}

function serialize(row: TaskRow): Task {
  return { id: row.id, title: row.title, status: row.status, createdAt: row.created_at.toISOString() };
}

export class PostgresTaskRepository implements TaskRepository {
  constructor(private readonly pool: Pool) {}

  async list() {
    const { rows } = await this.pool.query<TaskRow>('SELECT id, title, status, created_at FROM tasks ORDER BY created_at DESC, id DESC');
    return rows.map(serialize);
  }

  async create(input: CreateTaskInput) {
    const { rows } = await this.pool.query<TaskRow>(
      'INSERT INTO tasks (id, title) VALUES ($1, $2) RETURNING id, title, status, created_at',
      [randomUUID(), input.title],
    );
    return serialize(rows[0]);
  }

  async update(id: string, input: UpdateTaskInput) {
    const { rows } = await this.pool.query<TaskRow>(
      'UPDATE tasks SET status = $1 WHERE id = $2 RETURNING id, title, status, created_at',
      [input.status, id],
    );
    return rows[0] ? serialize(rows[0]) : null;
  }

  async remove(id: string) {
    const result = await this.pool.query('DELETE FROM tasks WHERE id = $1', [id]);
    return (result.rowCount ?? 0) > 0;
  }
}
