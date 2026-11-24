export class ApiError extends Error {
  constructor(
    message: string,
    public status: number,
  ) {
    super(message);
  }
}
export async function api<T>(
  path: string,
  options: RequestInit = {},
): Promise<T> {
  let response: Response;
  try {
    response = await fetch(`/api${path}`, {
      ...options,
      credentials: "same-origin",
      cache: "no-store",
      headers: {
        "Content-Type": "application/json",
        "X-TradeSphere-Client": "web",
        ...options.headers,
      },
    });
  } catch {
    throw new ApiError(
      "Cannot reach TradeSphere. Start the backend and SQL Server, then try again.",
      503,
    );
  }
  if (!response.ok) {
    let message =
      response.status === 502 || response.status === 500
        ? "The API is unavailable. Check that the backend and SQL Server are running."
        : response.status === 429
          ? "Too many requests. Please wait a minute and try again."
          : "The request could not be completed.";
    try {
      const body = await response.json();
      message = body.errors
        ? Object.values(body.errors).flat().join(" ")
        : body.title || message;
    } catch {}
    if (
      response.status === 401 &&
      path !== "/auth/login" &&
      path !== "/auth/me"
    )
      window.dispatchEvent(new Event("session-expired"));
    throw new ApiError(message, response.status);
  }
  if (response.status === 204) return undefined as T;
  return response.json();
}
export function params(values: Record<string, string | number | undefined>) {
  const query = new URLSearchParams();
  Object.entries(values).forEach(([k, v]) => {
    if (v !== undefined && v !== "") query.set(k, String(v));
  });
  return query.toString();
}
