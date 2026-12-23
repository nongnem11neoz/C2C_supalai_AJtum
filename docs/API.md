# API contract

Base URL in development: `http://127.0.0.1:4000/api`.
The web app uses a Vite proxy at `/api`, so normally no base URL is required in the browser.

| Method | Path | Request body | Success |
| --- | --- | --- | --- |
| GET | `/health` | — | `200 { "status": "ok" }` |
| GET | `/tasks` | — | `200 Task[]` |
| POST | `/tasks` | `{ "title": "Example task" }` | `201 Task` |
| PATCH | `/tasks/:id` | `{ "status": "DONE" }` | `200 Task` |
| DELETE | `/tasks/:id` | — | `204` (no body) |

```json
{
  "id": "fefc4075-d586-4b7c-8e8b-0629c4b1159f",
  "title": "Example task",
  "status": "TODO",
  "createdAt": "2026-01-01T12:00:00.000Z"
}
```

`title`: trimmed, 1–120 characters. `status`: `TODO` or `DONE`. IDs are UUIDs; timestamps are ISO 8601 strings in UTC.

All API errors use the same structure, e.g.:

```json
{
  "error": {
    "code": "TASK_NOT_FOUND",
    "message": "Task not found."
  }
}
```

Common statuses: 400 invalid input, 404 missing route/resource, 413 oversized body, 500 unexpected error.

## Adding endpoints

Agree on the request/response shape with the frontend owner. Add request validation schemas in `backend/src/features/<feature>/` and corresponding response schemas/types in `frontend/src/features/<feature>/`. Keep both contracts synchronized with this document. Add success, invalid-input, and error tests. The server-side validation is authoritative.
