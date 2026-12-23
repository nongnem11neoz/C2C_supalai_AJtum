import { Router } from 'express';
import { asyncHandler } from '../../lib/http.js';
import type { TaskService } from './task.service.js';

export function taskRoutes(service: TaskService) {
  const router = Router();
  router.get('/', asyncHandler(async (_req, res) => { res.json(await service.list()); }));
  router.post('/', asyncHandler(async (req, res) => { res.status(201).json(await service.create(req.body)); }));
  router.patch('/:id', asyncHandler(async (req, res) => { res.json(await service.update(req.params.id, req.body)); }));
  router.delete('/:id', asyncHandler(async (req, res) => { await service.remove(req.params.id); res.status(204).end(); }));
  return router;
}
