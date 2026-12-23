import { Link, Navigate, Route, Routes } from 'react-router-dom';
import { AppLayout } from './components/app-layout';
import { TasksPage } from './features/tasks/tasks-page';

export function App() {
  return (
    <Routes>
      <Route element={<AppLayout />}>
        <Route index element={<Navigate to="/tasks" replace />} />
        <Route path="tasks" element={<TasksPage />} />
        {/* Register new feature routes here. */}
        <Route path="*" element={<section className="panel p-8"><h1 className="text-2xl font-semibold">Page not found</h1><Link className="mt-4 inline-block text-accent underline" to="/tasks">Back to tasks</Link></section>} />
      </Route>
    </Routes>
  );
}
