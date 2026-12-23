// Task contract. Keep in sync with the API specification in docs/API.md.
import { z } from 'zod';

export const taskStatusSchema = z.enum(['TODO', 'DONE']);
export type TaskStatus = z.infer<typeof taskStatusSchema>;

export const createTaskSchema = z.object({
  title: z.string().trim().min(1).max(120),
}).strict();
export type CreateTaskInput = z.infer<typeof createTaskSchema>;

export const updateTaskSchema = z.object({
  status: taskStatusSchema,
}).strict();
export type UpdateTaskInput = z.infer<typeof updateTaskSchema>;

export const taskSchema = z.object({
  id: z.string().uuid(),
  title: z.string(),
  status: taskStatusSchema,
  createdAt: z.string().datetime(),
});
export type Task = z.infer<typeof taskSchema>;

export const taskListSchema = z.array(taskSchema);
