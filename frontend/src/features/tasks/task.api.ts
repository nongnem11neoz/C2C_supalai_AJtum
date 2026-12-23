import { taskListSchema, taskSchema, type CreateTaskInput, type UpdateTaskInput } from './task.schemas';
import { apiRequest } from '../../lib/api';

export const taskApi = {
  async list(signal?: AbortSignal) { return taskListSchema.parse(await apiRequest('/tasks', { signal })); },
  async create(input: CreateTaskInput) { return taskSchema.parse(await apiRequest('/tasks', { method: 'POST', body: JSON.stringify(input) })); },
  async update(id: string, input: UpdateTaskInput) { return taskSchema.parse(await apiRequest(`/tasks/${encodeURIComponent(id)}`, { method: 'PATCH', body: JSON.stringify(input) })); },
  async remove(id: string) { await apiRequest(`/tasks/${encodeURIComponent(id)}`, { method: 'DELETE' }); },
};
