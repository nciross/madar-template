export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
  ) {
    super(message);
  }
}

type Problem = { title?: string; errors?: Record<string, string[]> };

export async function request<T>(
  path: string,
  getToken: () => Promise<string>,
  init: { method?: string; body?: unknown } = {},
): Promise<T> {
  const response = await fetch(path, {
    method: init.method ?? "GET",
    headers: {
      Authorization: `Bearer ${await getToken()}`,
      ...(init.body === undefined ? {} : { "Content-Type": "application/json" }),
    },
    body: init.body === undefined ? undefined : JSON.stringify(init.body),
  });

  if (!response.ok) {
    const problem = (await response.json().catch(() => ({}))) as Problem;
    const details = Object.values(problem.errors ?? {}).flat();
    throw new ApiError(response.status, details[0] ?? problem.title ?? "The request failed.");
  }

  return (await response.json()) as T;
}
