import { Link, NavLink, Outlet } from 'react-router-dom';

export function AppLayout() {
  return (
    <div className="min-h-screen bg-surface text-ink">
      <header className="border-b border-slate-200 bg-white">
        <div className="mx-auto flex max-w-5xl flex-wrap items-center justify-between gap-4 px-5 py-4 sm:px-8">
          <Link to="/" className="flex items-center gap-3 font-semibold tracking-tight">
            <span aria-hidden="true" className="grid h-8 w-8 grid-cols-2 gap-1 rounded-lg bg-accent p-2"><span className="rounded-sm bg-white"/><span className="rounded-sm bg-white/60"/><span className="rounded-sm bg-white/60"/><span className="rounded-sm bg-white"/></span>
            Team Workspace
          </Link>
          <nav aria-label="Main navigation">
            <NavLink to="/tasks" className={({ isActive }) => `rounded-lg px-4 py-2 text-sm font-medium ${isActive ? 'bg-emerald-50 text-accent' : 'text-slate-600 hover:bg-slate-100'}`}>
              Tasks
            </NavLink>
          </nav>
        </div>
      </header>
      <main className="mx-auto max-w-5xl px-5 py-9 sm:px-8 sm:py-14"><Outlet /></main>
    </div>
  );
}
