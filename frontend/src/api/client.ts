import { toast } from "sonner";

const BASE_URL = import.meta.env.VITE_API_BASE_URL ?? "";

const TOKEN_KEY = "access_key";

// The API may live on another origin, so paths it returns for <img> need its base URL.
export function apiUrl(path: string) {
  return `${BASE_URL}${path}`;
}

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

  // Files are sent as raw bytes; everything else as JSON.
  const isFile = body instanceof Blob;
  const headers: Record<string, string> = {
    ...(body !== undefined && !isFile && { "Content-Type": "application/json" }),
    ...extraHeaders,
  };

  const token = getAccessToken();
  if (token) {
    headers["Authorization"] = `Bearer ${token}`;
  }

  let response: Response;
  try {
    response = await fetch(apiUrl(path), {
      method,
      headers,
      body: isFile || body === undefined ? body : JSON.stringify(body),
    });
  } catch (error) {
    // While offline the offline banner already says so.
    if (navigator.onLine) {
      toast.error("Unable to connect, please check your connection.");
    }
    throw error;
  }

  // A 401 from the login endpoint means bad credentials, not an expired session.
  if (response.status === 401 && token && path !== "/api/users/login") {
    setAccessToken(null);
    window.location.href = "/auth?expired=true";
  }

  if (!response.ok) {
    const errorBody = await response.json().catch(() => null);
    const backendMessage = (errorBody as { error?: string } | null)?.error;
    if (response.status === 503) {
      toast.error(
        backendMessage ??
          "Service is temporarily unavailable, please try again later.",
      );
    } else if (response.status !== 401) {
      // A 500 body only says "Internal server error", so only 4xx messages are shown.
      toast.error(
        (response.status < 500 && backendMessage) ||
          "Something went wrong, please try again.",
      );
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
