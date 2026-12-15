import { userManager } from '../auth/auth'

const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5227'

/** Every call returns the HTTP status and a readable message, so the page can show what happened. */
export interface ApiResult<T> {
  status: number
  ok: boolean
  data: T | null
  message: string
}

export async function apiCall<T>(path: string, init: RequestInit = {}): Promise<ApiResult<T>> {
  const user = await userManager.getUser()
  const headers = new Headers(init.headers)
  if (user?.access_token) headers.set('Authorization', `Bearer ${user.access_token}`)
  if (init.body) headers.set('Content-Type', 'application/json')

  let response: Response
  try {
    response = await fetch(apiBaseUrl + path, { ...init, headers })
  } catch {
    return { status: 0, ok: false, data: null, message: 'The server could not be reached.' }
  }

  const text = await response.text()
  const body = text ? JSON.parse(text) : null
  // Error responses are ProblemDetails ({ title, detail }); registration refusals carry an outcome.
  const message = body?.title ?? body?.outcome ?? (response.ok ? 'OK' : response.statusText)
  return { status: response.status, ok: response.ok, data: response.ok || body?.outcome ? body : null, message }
}
