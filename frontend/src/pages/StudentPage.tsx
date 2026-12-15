import { useCallback, useEffect, useState } from 'react'
import type { ApiResult } from '../api/client'
import {
  getModuleAttendance, getOpenRegistration, register,
  type ModuleAttendanceView, type OpenRegistration, type RegistrationResult,
} from '../api/attendance'
import ApiStatus from '../components/ApiStatus'
import { formatUk, statusText } from '../text'

// TEMPORARY until there is a module list: the seeded module occurrence.
const seededModuleId = '00000000-0000-0000-0000-000000000401'

function StudentPage() {
  const [open, setOpen] = useState<ApiResult<OpenRegistration> | null>(null)
  const [code, setCode] = useState('')
  const [registering, setRegistering] = useState(false)
  const [result, setResult] = useState<ApiResult<RegistrationResult> | null>(null)
  const [attendance, setAttendance] = useState<ApiResult<ModuleAttendanceView> | null>(null)

  const refresh = useCallback(async () => {
    const openResult = await getOpenRegistration()
    setOpen(openResult)
    setAttendance(await getModuleAttendance(openResult.data?.session.moduleOccurrenceId ?? seededModuleId))
  }, [])

  useEffect(() => {
    void refresh()
  }, [refresh])

  async function onRegister(event: React.FormEvent) {
    event.preventDefault()
    if (!open?.data) return
    setRegistering(true)
    setResult(await register(open.data.session.id, code))
    setRegistering(false)
    await refresh()
  }

  return (
    <>
      <h2>Register</h2>
      <ApiStatus label="GET /attendance/open" result={open} />
      {open?.status === 204 && <p>Nothing to register: you have no session in progress.</p>}
      {open?.data && (
        <form onSubmit={onRegister}>
          <p>
            {open.data.session.type}, week {open.data.session.teachingWeek}, {formatUk(open.data.session.startsAt)} to{' '}
            {formatUk(open.data.session.endsAt)}, {open.data.session.room}. Status: {statusText[open.data.status]}.
          </p>
          {open.data.hasExtraTime && <p>You have extra time to enter the code.</p>}
          <label htmlFor="code">Code shown by your tutor (6 digits)</label>{' '}
          <input id="code" inputMode="numeric" autoComplete="off" value={code} onChange={(e) => setCode(e.target.value)} />{' '}
          <button type="submit" disabled={registering}>{registering ? 'Registering…' : 'Register'}</button>
        </form>
      )}
      <div aria-live="polite">
        <ApiStatus label="POST /attendance" result={result} />
        {result?.data && (
          <p>
            Outcome: <strong>{result.data.outcome}</strong>
            {result.data.record && <> – status {statusText[result.data.record.status]}
              {result.data.record.recordedAt && <>, recorded at {formatUk(result.data.record.recordedAt)}</>}</>}
          </p>
        )}
      </div>

      <h2>My attendance</h2>
      <ApiStatus label="GET /me/modules/{id}/attendance" result={attendance} />
      {attendance?.data && (
        <>
          <p>
            {attendance.data.summary.attended} of {attendance.data.summary.counted} counted sessions ={' '}
            {attendance.data.summary.percentage}% –{' '}
            {attendance.data.summary.isCompliant ? 'meets' : 'below'} the {attendance.data.summary.threshold}% requirement.
            Authorised absences not counted: {attendance.data.summary.authorisedAbsences}.
          </p>
          <table>
            <caption>Sessions held so far</caption>
            <thead>
              <tr><th scope="col">Week</th><th scope="col">Session</th><th scope="col">Date and time</th><th scope="col">Status</th></tr>
            </thead>
            <tbody>
              {attendance.data.sessions.map((s) => (
                <tr key={s.sessionId}>
                  <td>{s.teachingWeek}</td><td>{s.title}</td><td>{formatUk(s.startsAt)}</td><td>{statusText[s.status]}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </>
      )}
      <p><button type="button" onClick={() => void refresh()}>Refresh</button></p>
    </>
  )
}

export default StudentPage
