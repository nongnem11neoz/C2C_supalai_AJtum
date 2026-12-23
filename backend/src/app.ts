import cors from 'cors';
import express from 'express';
import helmet from 'helmet';
import { taskRoutes } from './features/tasks/task.routes.js';
import { TaskService } from './features/tasks/task.service.js';
import type { TaskRepository } from './features/tasks/task.repository.js';
import { errorHandler, notFound } from './lib/http.js';

// Keep Express construction separate from server startup so tests can inject dependencies.
export function createApp(options: { taskRepository: TaskRepository; webOrigin: string }) {
  const app = express();
  app.disable('x-powered-by');
  app.use(helmet());
  app.use(cors({ origin: options.webOrigin }));
  app.use(express.json({ limit: '100kb' }));
  app.get('/api/health', (_req, res) => { res.json({ status: 'ok' }); });
  app.use('/api/tasks', taskRoutes(new TaskService(options.taskRepository)));
  app.use(notFound);
  app.use(errorHandler);
  return app;
}
