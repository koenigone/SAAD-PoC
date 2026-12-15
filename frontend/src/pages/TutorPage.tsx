import { useEffect, useState } from 'react'
import type { ApiResult } from '../api/client'
import { getCodeDisplay, type CodeDisplay } from '../api/attendance'
import ApiStatus from '../components/ApiStatus'

// TEMPORARY until there is a timetable view: the seeded session that is always in progress.
const seededOpenSessionId = '00000000-0000-0000-0000-000000000506'

function TutorPage() {
  const [sessionId, setSessionId] = useState(seededOpenSessionId)
  const [display, setDisplay] = useState<ApiResult<CodeDisplay> | null>(null)
  const [secondsLeft, setSecondsLeft] = useState(0)

  // Ask the server again when the code changes, and every 5 seconds for the live count.
  useEffect(() => {
    let cancelled = false
    async function load() {
      const result = await getCodeDisplay(sessionId)
      if (cancelled) return
      setDisplay(result)
      if (result.data) setSecondsLeft(result.data.secondsLeft)
    }
    void load()
    const poll = setInterval(load, 5000)
    return () => { cancelled = true; clearInterval(poll) }
  }, [sessionId])

  useEffect(() => {
    if (secondsLeft <= 0) return
    const tick = setTimeout(() => setSecondsLeft((s) => s - 1), 1000)
    return () => clearTimeout(tick)
  }, [secondsLeft])

  return (
    <>
      <h2>Attendance code</h2>
      <label htmlFor="session">Session ID</label>{' '}
      <input id="session" size={40} value={sessionId} onChange={(e) => setSessionId(e.target.value)} />
      <ApiStatus label="GET /attendance/sessions/{id}/code" result={display} />
      {display?.data && (
        <>
          <p>Code: <strong style={{ fontSize: '2rem', letterSpacing: '0.2em' }}>{display.data.code}</strong></p>
          <p>Changes in {secondsLeft} s (the previous code still works for another 30 s).</p>
          <p>Registered: {display.data.registered} of {display.data.expected}</p>
        </>
      )}
    </>
  )
}

export default TutorPage
