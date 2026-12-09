import { toast } from "sonner";

const BASE_URL = import.meta.env.VITE_API_BASE_URL ?? "";

const TOKEN_KEY = "access_key";

export function setAccessToken(token: string | null) {
  if (token) {
    localStorage.setItem(TOKEN_KEY, token);
  } else {
    localStorage.removeItem(TOKEN_KEY);
  }
}

export function getAccessToken(): string | null {
  return localStorage.getItem(TOKEN_KEY);
}

export class ApiError extends Error {
  status: number;
  statusText: string;
  body: unknown;

  constructor(status: number, statusText: string, body: unknown) {
    super(`${status} ${statusText}`);
    this.name = "ApiError";
    this.status = status;
    this.statusText = statusText;
    this.body = body;
  }
}

type RequestOptions = {
  method: "GET" | "POST" | "PUT" | "PATCH" | "DELETE";
  path: string;
  body?: unknown;
  headers?: Record<string, string>;
};

async function apiRequest<T>(options: RequestOptions): Promise<T> {
  const { method, path, body, headers: extraHeaders } = options;

  const headers: Record<string, string> = {
    "Content-Type": "application/json",
    ...extraHeaders,
  };

  const token = getAccessToken();
  if (token) {
    headers["Authorization"] = `Bearer ${token}`;
  }

  const response = await fetch(`${BASE_URL}${path}`, {
    method,
    headers,
    body: body ? JSON.stringify(body) : undefined,
  });

  if (response.status === 401 && token) {
    setAccessToken(null);
    window.location.href = "/auth?expired=true";
  }

  if (!response.ok) {
    const errorBody = await response.json().catch(() => null);
    if (response.status === 503) {
      const message =
        (errorBody as { error?: string } | null)?.error ??
        "Service is temporarily unavailable, please try again later.";
      toast.error(message);
    } else if (response.status !== 401) {
      toast.error("Something went wrong, please try again.");
    }
    throw new ApiError(response.status, response.statusText, errorBody);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return response.json() as Promise<T>;
}

export function get<T>(path: string) {
  return apiRequest<T>({ method: "GET", path });
}

export function post<T>(path: string, body?: unknown) {
  return apiRequest<T>({ method: "POST", path, body });
}

export function remove<T>(path: string, body?: unknown) {
  return apiRequest<T>({ method: "DELETE", path, body });
}

export function patch<T>(path: string, body?: unknown) {
  return apiRequest<T>({ method: "PATCH", path, body });
}
