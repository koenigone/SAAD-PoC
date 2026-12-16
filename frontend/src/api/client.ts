import { userManager } from '../auth/auth';

const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5227';

// status 0 means the server could not be reached
export interface ApiResult<T> {
  status: number;
  ok: boolean;
  data: T | null;
}

export const apiCall = async <T>(path: string, init: RequestInit = {}): Promise<ApiResult<T>> => {
  const user = await userManager.getUser();
  const headers = new Headers(init.headers);

  if (user?.access_token) headers.set('Authorization', `Bearer ${user.access_token}`);
  if (init.body) headers.set('Content-Type', 'application/json');

  try {
    const response = await fetch(apiBaseUrl + path, { ...init, headers });
    const text = await response.text();
    let body: unknown = null;

    try {
      body = text ? JSON.parse(text) : null;
    } catch {
      body = null;
    }

    return { status: response.status, ok: response.ok, data: body as T | null };
  } catch {
    return { status: 0, ok: false, data: null };
  }
};
