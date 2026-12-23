import { useEffect, useState, type FormEvent } from 'react';
import { createTaskSchema, type Task, type TaskStatus } from './task.schemas';
import { Button } from '../../components/button';
import { taskApi } from './task.api';

type Filter = 'ALL' | TaskStatus;
const filters: Array<{ value: Filter; label: string }> = [{ value: 'ALL', label: 'All' }, { value: 'TODO', label: 'Open' }, { value: 'DONE', label: 'Completed' }];
const getError = (error: unknown) => error instanceof Error ? error.message : 'Something went wrong.';

export function TasksPage() {
  const [tasks, setTasks] = useState<Task[]>([]);
  const [title, setTitle] = useState('');
  const [filter, setFilter] = useState<Filter>('ALL');
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [loadVersion, setLoadVersion] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError('');
    taskApi.list(controller.signal).then((items) => {
      if (!controller.signal.aborted) setTasks(items);
    }).catch((err: unknown) => {
      if (!controller.signal.aborted) setError(getError(err));
    }).finally(() => {
      if (!controller.signal.aborted) setLoading(false);
    });
    return () => controller.abort();
  }, [loadVersion]);

  async function create(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy || loading) return;
    const input = createTaskSchema.safeParse({ title });
    if (!input.success) { setError('Enter a task title between 1 and 120 characters.'); return; }
    setBusy(true);
    setError('');
    try {
      const created = await taskApi.create(input.data);
      setTasks(current => [created, ...current]);
      setTitle('');
      setFilter('ALL');
    } catch (err) { setError(getError(err)); }
    finally { setBusy(false); }
  }

  async function toggle(task: Task) {
    setBusy(true);
    setError('');
    try {
      const updated = await taskApi.update(task.id, { status: task.status === 'DONE' ? 'TODO' : 'DONE' });
      setTasks(current => current.map(item => item.id === updated.id ? updated : item));
    } catch (err) { setError(getError(err)); }
    finally { setBusy(false); }
  }

  async function remove(task: Task) {
    setBusy(true);
    setError('');
    try { await taskApi.remove(task.id); setTasks(current => current.filter(item => item.id !== task.id)); }
    catch (err) { setError(getError(err)); }
    finally { setBusy(false); }
  }

  const completed = tasks.filter(task => task.status === 'DONE').length;
  const filtered = tasks.filter(task => filter === 'ALL' || task.status === filter);

  return (
    <section aria-labelledby="tasks-heading">
      <div className="mb-7 flex flex-wrap items-end justify-between gap-4">
        <div><p className="mb-2 text-sm font-medium text-accent">Example feature</p><h1 id="tasks-heading" className="text-4xl font-semibold tracking-tight">Tasks</h1><p className="mt-2 text-base text-slate-600">Create, complete and manage your team's tasks.</p></div>
        <Button variant="secondary" disabled={loading || busy} onClick={() => setLoadVersion(v => v + 1)}>Refresh</Button>
      </div>
      <div className="mb-5 grid grid-cols-3 gap-3 sm:gap-4" aria-label="Task overview">
        {[{label: 'Total', number: tasks.length}, {label: 'Open', number: tasks.length - completed}, {label: 'Completed', number: completed}].map(item => <div className="panel px-4 py-5 sm:px-6" key={item.label}><p className="text-xs font-medium text-slate-600 sm:text-sm">{item.label}</p><p className="mt-2 text-3xl font-semibold tabular-nums">{item.number}</p></div>)}
      </div>
      <div className="panel overflow-hidden">
        <form onSubmit={create} className="border-b border-slate-200 p-5 sm:p-6">
          <label htmlFor="task-title" className="mb-2 block text-sm font-semibold">New task</label>
          <div className="flex flex-col gap-3 sm:flex-row"><input className="input flex-1" id="task-title" value={title} onChange={event => setTitle(event.target.value)} required maxLength={120} placeholder="What needs to be done?" disabled={loading || busy}/><Button type="submit" disabled={loading || busy || !title.trim()}>Add task</Button></div>
        </form>
        {error && <div role="alert" className="mx-5 mt-4 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-800">{error}</div>}
        <div className="flex flex-wrap items-center justify-between gap-3 px-5 py-4 sm:px-6">
          <h2 className="text-lg font-semibold">Task list</h2>
          <div className="flex gap-1 rounded-lg bg-slate-100 p-1" aria-label="Filter tasks">{filters.map(item => <button key={item.value} type="button" aria-pressed={filter === item.value} onClick={() => setFilter(item.value)} className={`rounded-md px-3 py-1.5 text-xs font-medium sm:text-sm ${filter === item.value ? 'bg-white text-ink shadow-sm' : 'text-slate-600 hover:text-ink'}`}>{item.label}</button>)}</div>
        </div>
        {loading ? <p role="status" className="border-t border-slate-100 px-6 py-10 text-center text-slate-600">Loading tasks…</p> : filtered.length === 0 ? (
          <div className="border-t border-slate-100 px-6 py-12 text-center"><p className="font-semibold">{filter === 'ALL' ? 'No tasks yet' : 'No matching tasks'}</p><p className="mt-1 text-sm text-slate-600">{filter === 'ALL' ? 'Add your first task above.' : 'Choose another filter to see other tasks.'}</p></div>
        ) : <ul className="divide-y divide-slate-100 border-t border-slate-100">{filtered.map(task => (
          <li key={task.id} className="flex flex-wrap items-center gap-3 px-5 py-4 sm:flex-nowrap sm:gap-4 sm:px-6">
            <input type="checkbox" aria-label={`Mark ${task.title} ${task.status === 'DONE' ? 'open' : 'complete'}`} className="h-5 w-5 shrink-0 accent-accent" checked={task.status === 'DONE'} disabled={busy} onChange={() => void toggle(task)} />
            <div className="min-w-0 flex-1"><p className={`break-words font-medium ${task.status === 'DONE' ? 'text-slate-500 line-through' : ''}`}>{task.title}</p><p className="mt-1 text-xs text-slate-500">{new Date(task.createdAt).toLocaleString()}</p></div>
            <Button variant="danger" disabled={busy} onClick={() => void remove(task)} aria-label={`Delete ${task.title}`}>Delete</Button>
          </li>
        ))}</ul>}
      </div>
    </section>
  );
}
