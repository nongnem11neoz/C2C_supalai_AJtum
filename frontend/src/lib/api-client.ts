type Problem = { title?: string; code?: string; errors?: Record<string, string[]> };

/** error จาก API ข้อความใน message แสดงให้ผู้ใช้เห็นได้เลย */
export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
    readonly code?: string,
    readonly fields?: Record<string, string[]>,
  ) {
    super(message);
  }
}

export async function api<T = void>(path: string, method: "GET" | "POST" | "PUT" | "PATCH" | "DELETE" = "GET", body?: unknown): Promise<T> {
  const response = await fetch(`/api${path}`, {
    method,
    headers: body === undefined ? undefined : { "Content-Type": "application/json" },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  if (!response.ok) {
    const problem: Problem = await response.json().catch(() => ({}));
    throw new ApiError(response.status, problem.title ?? "เกิดข้อผิดพลาด ลองใหม่อีกครั้ง", problem.code, problem.errors);
  }
  return response.status === 204 ? (undefined as T) : ((await response.json()) as T);
}
