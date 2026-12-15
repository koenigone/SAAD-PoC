import { useEffect, useState } from 'react'
import { icons, moduleArt } from '../assets'
import { getModuleAttendance, getMyModules, type ModuleAttendanceView, type ModuleInfo } from '../api/attendance'
import CoverCard from '../components/CoverCard'
import SessionRow from '../components/SessionRow'
import { LoadingState, ProblemState } from '../components/States'
import { Figure, HelpDialog } from '../components/Summary'
import { attendedText, plural, formatDate, formatDayDate, formatTime } from '../format'
import { useIsDesktop } from '../hooks/useIsDesktop'

/** Figma 5 (mobile) and 12 (desktop): My attendance, with the help overlay (6 and 13). */
function MyAttendancePage() {
  const desktop = useIsDesktop()
  const [modules, setModules] = useState<ModuleInfo[] | null>(null)
  const [moduleId, setModuleId] = useState('')
  const [view, setView] = useState<ModuleAttendanceView | null>(null)
  const [problem, setProblem] = useState(false)
  const [help, setHelp] = useState(false)

  useEffect(() => {
    void getMyModules().then((r) => {
      if (!r.ok || !r.data) return setProblem(true)
      setModules(r.data)
      if (r.data[0]) setModuleId(r.data[0].id)
    })
  }, [])

  useEffect(() => {
    if (!moduleId) return
    void getModuleAttendance(moduleId).then((r) => (r.ok && r.data ? setView(r.data) : setProblem(true)))
  }, [moduleId])

  if (problem) return <ProblemState title="My attendance" kind="unavailable" onRetry={() => window.location.reload()} />
  if (!modules) return <LoadingState title="My attendance" />
  if (modules.length === 0) {
    return (
      <div className="page page--attendance">
        <h1>My attendance</h1>
        <p>You are not enrolled on any modules yet.</p>
      </div>
    )
  }

  const s = view?.summary
  const art = moduleArt(modules.find((m) => m.id === moduleId)?.moduleCode)
  const sessions = view ? [...view.sessions].reverse() : []

  return (
    <div className="page page--attendance">
      <h1>My attendance</h1>
      <div className="module-select">
        <label htmlFor="module">Module</label>
        <div className="module-select__box">
          <img className="module-select__thumb" src={art.thumbnail} alt="" />
          <select id="module" value={moduleId} onChange={(e) => {
            // Choosing the module already shown changes nothing (otherwise it would wait for a load that never starts).
            if (e.target.value === moduleId) return
            setView(null)
            setModuleId(e.target.value)
          }}>
            {modules.map((m) => <option key={m.id} value={m.id}>{m.title}</option>)}
          </select>
          <img className="module-select__chev" src={icons.chevron} alt="" />
        </div>
      </div>

      {!s ? (
        <p role="status" className="summary__label">Loading…</p>
      ) : (
        <div className="attendance-columns">
          <CoverCard cover={art.side} className="summary" aria-labelledby="summary-title">
            <h2 id="summary-title" className="summary__label">Attendance this semester</h2>
            <Figure summary={s} />
            <div className="progress" aria-hidden="true">
              <div className="progress__fill" style={{ width: `${Math.min(100, s.percentage)}%`, background: s.isCompliant ? undefined : 'var(--color-danger)' }} />
            </div>
            <p className="summary__text">
              {attendedText(s)} ({s.threshold}% needed).
              {s.authorisedAbsences > 0 && ` ${plural(s.authorisedAbsences, 'authorised absence is', 'authorised absences are')} not counted.`}
            </p>
            <button type="button" className="link help-link" onClick={() => setHelp(true)}>
              <img src={icons.help} alt="" />How is this calculated?
            </button>
          </CoverCard>

          <h2 className="sessions-heading sessions-heading--mobile">Sessions</h2>
          <section className="session-list" aria-labelledby={desktop ? 'sessions-title' : undefined} aria-label={desktop ? undefined : 'Sessions'}>
            <h2 id="sessions-title" className="session-list__header">Sessions</h2>
            {sessions.length === 0 ? (
              <p className="session-row">No sessions have taken place yet.</p>
            ) : (
              <ul>
                {sessions.map((row) => (
                  <li key={row.sessionId}>
                    <SessionRow
                      title={row.title}
                      meta={[`Week ${row.teachingWeek}`, desktop ? `${formatDayDate(row.startsAt)}, ${formatTime(row.startsAt)}` : formatDate(row.startsAt)]}
                      status={row.status}
                    />
                  </li>
                ))}
              </ul>
            )}
          </section>
          <HelpDialog open={help} onClose={() => setHelp(false)} summary={s} sheet={!desktop} />
        </div>
      )}
    </div>
  )
}

export default MyAttendancePage
