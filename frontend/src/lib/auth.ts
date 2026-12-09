import { getAccessToken } from "@/api/client";

type TokenPayload = { sub: string; username: string; exp: number };

function getTokenPayload(): TokenPayload | null {
  const token = getAccessToken();
  if (!token) return null;

  try {
    // JWTs are base64url-encoded; atob only understands standard base64.
    const base64 = token.split(".")[1].replace(/-/g, "+").replace(/_/g, "/");
    return JSON.parse(atob(base64));
  } catch {
    return null;
  }
}

export function isAuthenticated(): boolean {
  const payload = getTokenPayload();
  return !!payload && payload.exp * 1000 > Date.now();
}

export function isTokenExpired(): boolean {
  const payload = getTokenPayload();
  return !!payload && payload.exp * 1000 <= Date.now();
}

export function getCurrentUserId(): number | null {
  const payload = getTokenPayload();
  return payload ? Number(payload.sub) : null;
}
