import { randomUUID } from 'node:crypto';
import type { Task, CreateTaskInput, UpdateTaskInput } from './task.schemas.js';
import type { TaskRepository } from './task.repository.js';

export class MemoryTaskRepository implements TaskRepository {
  private readonly tasks = new Map<string, Task>();

  async list() {
    return [...this.tasks.values()].reverse().sort((a, b) => b.createdAt.localeCompare(a.createdAt));
  }

  async create(input: CreateTaskInput) {
    const task: Task = { id: randomUUID(), title: input.title, status: 'TODO', createdAt: new Date().toISOString() };
    this.tasks.set(task.id, task);
    return task;
  }

  async update(id: string, input: UpdateTaskInput) {
    const task = this.tasks.get(id);
    if (!task) return null;
    const updated = { ...task, status: input.status };
    this.tasks.set(id, updated);
    return updated;
  }

  async remove(id: string) {
    return this.tasks.delete(id);
  }
}
