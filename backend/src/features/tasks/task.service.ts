import { createTaskSchema, updateTaskSchema } from './task.schemas.js';
import { z } from 'zod';
import { HttpError } from '../../lib/http.js';
import type { TaskRepository } from './task.repository.js';

export class TaskService {
  constructor(private readonly repository: TaskRepository) {}

  list() { return this.repository.list(); }

  create(body: unknown) { return this.repository.create(createTaskSchema.parse(body)); }

  async update(rawId: string, body: unknown) {
    const id = z.string().uuid().parse(rawId);
    const task = await this.repository.update(id, updateTaskSchema.parse(body));
    if (!task) throw new HttpError(404, 'TASK_NOT_FOUND', 'Task not found.');
    return task;
  }

  async remove(rawId: string) {
    const id = z.string().uuid().parse(rawId);
    if (!await this.repository.remove(id)) throw new HttpError(404, 'TASK_NOT_FOUND', 'Task not found.');
  }
}
