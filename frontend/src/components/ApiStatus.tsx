import type { ApiResult } from '../api/client'

/** Shows the API's HTTP status and message for the last call (temporary, for testing). */
function ApiStatus({ label, result }: { label: string; result: ApiResult<unknown> | null }) {
  if (!result) return null
  return (
    <p>
      <small>
        {label}: HTTP {result.status} – {result.message}
      </small>
    </p>
  )
}

export default ApiStatus
