import { useEffect, useRef, useState } from 'react'
import { icons, moduleArt } from '../assets'
import { getCodeDisplay, getCurrentTeachingSession, type CodeDisplay, type SessionWithModule } from '../api/attendance'
import Button from '../components/Button'
import CoverCard from '../components/CoverCard'
import Meta from '../components/Meta'
import StatusBadge from '../components/StatusBadge'
import { LoadingState, ProblemState } from '../components/States'
import { formatCode, formatDayDate, formatTime, sessionName } from '../format'

const POLL_MS = 5000

/** Figma 7: the tutor's code display with the live count, and a full-screen view of the code. */
function TutorPage() {
  const [current, setCurrent] = useState<SessionWithModule | null | undefined>(undefined)
  const [display, setDisplay] = useState<CodeDisplay | null>(null)
  const [secondsLeft, setSecondsLeft] = useState(0)
  const [problem, setProblem] = useState<'unavailable' | 'no-access' | 'preparing' | null>(null)
  const panelRef = useRef<HTMLElement>(null)

  useEffect(() => {
    void getCurrentTeachingSession().then((r) => {
      if (r.status === 200) setCurrent(r.data)
      else if (r.status === 204) setCurrent(null)
      else setProblem(r.status === 403 ? 'no-access' : 'unavailable')
    })
  }, [])

  // Code and count from the server; refetched every 5 s and as soon as the code runs out.
  useEffect(() => {
    if (!current) return
    let timer = 0
    let cancelled = false
    const fetchCode = async () => {
      const r = await getCodeDisplay(current.session.id)
      if (cancelled) return
      if (r.status === 200 && r.data) {
        setProblem(null)
        setDisplay(r.data)
        setSecondsLeft(r.data.secondsLeft)
      } else {
        setProblem(r.status === 409 ? 'preparing' : r.status === 403 ? 'no-access' : 'unavailable')
      }
      timer = window.setTimeout(fetchCode, POLL_MS)
    }
    void fetchCode()
    return () => {
      cancelled = true
      window.clearTimeout(timer)
    }
  }, [current])

  // Local countdown between polls; the next poll corrects it.
  useEffect(() => {
    const tick = window.setInterval(() => setSecondsLeft((s) => Math.max(0, s - 1)), 1000)
    return () => window.clearInterval(tick)
  }, [])

  if (problem === 'no-access') return <ProblemState title="Attendance code" kind="no-access" />
  if (problem === 'unavailable' && !display) return <ProblemState title="Attendance code" kind="unavailable" onRetry={() => window.location.reload()} />
  if (current === undefined) return <LoadingState title="Attendance code" />
  if (current === null) {
    return (
      <div className="page">
        <h1>No class in progress</h1>
        <p>The attendance code appears here while one of your classes is in progress.</p>
      </div>
    )
  }

  const { session, moduleTitle } = current
  // Count changes are announced politely; the code itself is never announced.
  const countText = display ? `${display.registered} of ${display.expected} students registered` : ''
  const fullScreen = () => void panelRef.current?.requestFullscreen?.()

  return (
    <div className="tutor">
      <div className="tutor__main">
        <p className="tutor__module">{moduleTitle}</p>
        <h1 className="tutor__session">{sessionName(session)}</h1>
        <div className="tutor__meta">
          <StatusBadge kind="InProgress" />
          <span><Meta parts={[formatDayDate(session.startsAt), `${formatTime(session.startsAt)} to ${formatTime(session.endsAt)}`, session.room]} /></span>
        </div>
        <section ref={panelRef} className="code-panel" aria-labelledby="code-label">
          <h2 id="code-label" className="code-panel__label">Attendance code</h2>
          {display && problem !== 'preparing' ? (
            <>
              <p className="code-panel__code">{formatCode(display.code)}</p>
              <p className="code-panel__countdown">
                <img src={icons.clock22} alt="" />New code in {secondsLeft} {secondsLeft === 1 ? 'second' : 'seconds'}
              </p>
              <div className="progress" aria-hidden="true">
                <div className="progress__fill" style={{ width: `${(secondsLeft / 30) * 100}%` }} />
              </div>
            </>
          ) : (
            <p className="code-panel__countdown" role="status">
              {problem === 'preparing' ? 'The code is being prepared. It appears in a few seconds.' : 'Loading…'}
            </p>
          )}
          <p className="code-panel__help">Students enter this code in the Attendance app. A new code appears every 30 seconds.</p>
          {problem === 'unavailable' && (
            <p className="code-field__error" role="alert"><img src={icons.alert} alt="" />Connection lost. Trying again…</p>
          )}
        </section>
      </div>
      <aside className="tutor__side" aria-label="Registered count">
        <CoverCard cover={moduleArt(current.moduleCode).side} className="count-card" aria-labelledby="count-title">
          <h2 id="count-title" className="summary__label">Registered so far</h2>
          {display && (
            <>
              <p className="count-card__figure">
                <span className="count-card__number">{display.registered}</span>
                <span className="count-card__of">of {display.expected} students</span>
              </p>
              <div className="progress" aria-hidden="true">
                <div className="progress__fill" style={{ width: `${display.expected ? (display.registered / display.expected) * 100 : 0}%` }} />
              </div>
            </>
          )}
          <p className="count-card__note">Updates as students register.</p>
        </CoverCard>
        <Button variant="secondary" full onClick={fullScreen}>Show full screen</Button>
        <p className="visually-hidden" role="status" aria-live="polite">{countText}</p>
      </aside>
    </div>
  )
}

export default TutorPage
