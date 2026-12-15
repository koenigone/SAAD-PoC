import { useEffect, useState } from 'react'

type AttendanceStatus = 'NotRecorded' | 'Present' | 'LateArrival' | 'LeftEarly' | 'AuthorisedAbsence' | 'Absent'

interface ModuleAttendanceView {
  summary: {
    attended: number
    counted: number
    authorisedAbsences: number
    threshold: number
    percentage: number
    isCompliant: boolean
  }
  sessions: {
    sessionId: string
    title: string
    teachingWeek: number
    startsAt: string
    status: AttendanceStatus
  }[]
}

const statusText: Record<AttendanceStatus, string> = {
  NotRecorded: 'Not recorded',
  Present: 'Present',
  LateArrival: 'Late arrival',
  LeftEarly: 'Left early',
  AuthorisedAbsence: 'Authorised absence',
  Absent: 'Absent',
}

const ukDateTime = new Intl.DateTimeFormat('en-GB', {
  weekday: 'short',
  day: 'numeric',
  month: 'short',
  hour: '2-digit',
  minute: '2-digit',
  timeZone: 'Europe/London',
})

interface Props {
  apiBaseUrl: string
  moduleOccurrenceId: string
  moduleName: string
}

/** FR03: a student views their own attendance for one module. */
function MyAttendancePage({ apiBaseUrl, moduleOccurrenceId, moduleName }: Props) {
  const [view, setView] = useState<ModuleAttendanceView | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    fetch(`${apiBaseUrl}/api/my-attendance/${moduleOccurrenceId}`)
      .then((response) => {
        if (!response.ok) throw new Error(`The server answered ${response.status}.`)
        return response.json() as Promise<ModuleAttendanceView>
      })
      .then(setView)
      .catch((e: Error) => setError(e.message))
  }, [apiBaseUrl, moduleOccurrenceId])

  if (error) return <p role="alert">Your attendance could not be loaded. {error}</p>
  if (!view) return <p>Loading your attendance…</p>

  const { summary } = view
  return (
    <>
      <h1>My attendance</h1>
      <h2>{moduleName}</h2>

      {summary.counted === 0 ? (
        <p>No sessions have been counted yet.</p>
      ) : (
        <p>
          You attended <strong>{summary.attended} of {summary.counted}</strong> counted sessions ={' '}
          <strong>{summary.percentage}%</strong>.{' '}
          {summary.isCompliant
            ? `This meets the ${summary.threshold}% attendance requirement.`
            : `This is below the ${summary.threshold}% attendance requirement.`}
        </p>
      )}
      <p>
        Authorised absences ({summary.authorisedAbsences}) and sessions not recorded yet are not counted.
      </p>

      <table>
        <caption>Sessions held so far</caption>
        <thead>
          <tr>
            <th scope="col">Week</th>
            <th scope="col">Session</th>
            <th scope="col">Date and time</th>
            <th scope="col">Status</th>
          </tr>
        </thead>
        <tbody>
          {view.sessions.map((s) => (
            <tr key={s.sessionId}>
              <td>{s.teachingWeek}</td>
              <td>{s.title}</td>
              <td>{ukDateTime.format(new Date(s.startsAt))}</td>
              <td>{statusText[s.status]}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </>
  )
}

export default MyAttendancePage
