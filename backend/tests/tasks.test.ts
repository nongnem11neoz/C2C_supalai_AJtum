import request from 'supertest';
import { beforeEach, describe, expect, it } from 'vitest';
import { createApp } from '../src/app.js';
import { MemoryTaskRepository } from '../src/features/tasks/memory-task.repository.js';

describe('Task API', () => {
  let app: ReturnType<typeof createApp>;
  beforeEach(() => { app = createApp({ taskRepository: new MemoryTaskRepository(), webOrigin: 'http://localhost:5173' }); });

  it('starts healthy and lists no tasks', async () => {
    await request(app).get('/api/health').expect(200, { status: 'ok' });
    await request(app).get('/api/tasks').expect(200, []);
  });

  it('creates, updates and deletes a task', async () => {
    const result = await request(app).post('/api/tasks').send({ title: '  Example task  ' }).expect(201);
    expect(result.body).toMatchObject({ title: 'Example task', status: 'TODO' });
    const { id } = result.body;
    const list = await request(app).get('/api/tasks').expect(200);
    expect(list.body).toHaveLength(1);
    const updated = await request(app).patch(`/api/tasks/${id}`).send({ status: 'DONE' }).expect(200);
    expect(updated.body.status).toBe('DONE');
    await request(app).delete(`/api/tasks/${id}`).expect(204);
    await request(app).get('/api/tasks').expect(200, []);
    await request(app).delete(`/api/tasks/${id}`).expect(404);
  });

  it('rejects invalid payloads and IDs', async () => {
    await request(app).post('/api/tasks').send({ title: ' ' }).expect(400);
    await request(app).post('/api/tasks').send({ title: 'Hi', status: 'DONE' }).expect(400);
    await request(app).patch('/api/tasks/not-a-uuid').send({ status: 'DONE' }).expect(400);
    await request(app).post('/api/tasks').set('Content-Type', 'application/json').send('{bad json').expect(400);
  });

  it('returns structured 404 errors', async () => {
    const result = await request(app).get('/api/unknown').expect(404);
    expect(result.body.error.code).toBe('NOT_FOUND');
  });
});
