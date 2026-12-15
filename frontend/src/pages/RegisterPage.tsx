import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react'
import { icons, moduleArt, photos } from '../assets'
import {
  getModuleAttendance, getMyModules, getNextSession, getOpenRegistration, register,
  type AttendanceStatus, type AttendanceSummary, type OpenRegistration, type SessionWithModule,
} from '../api/attendance'
import Button from '../components/Button'
import CoverCard from '../components/CoverCard'
import InfoDialog, { type InfoTopic } from '../components/InfoDialogs'
import Meta from '../components/Meta'
import StatusBadge from '../components/StatusBadge'
import { ModuleSummaryCard } from '../components/Summary'
import { formatCode, formatDayDate, formatTime, sessionName } from '../format'
import { useIsDesktop } from '../hooks/useIsDesktop'
import { navigate } from '../hooks/useRoute'
import { LoadingState, ProblemState } from '../components/States'

type View =
  | { kind: 'loading' }
  | { kind: 'unavailable' }
  | { kind: 'form'; open: OpenRegistration; moduleTitle: string; moduleCode?: string }
  | { kind: 'recorded'; open: OpenRegistration; moduleTitle: string; moduleCode?: string; status: AttendanceStatus; recordedAt: string | null; already: boolean }
  | { kind: 'nothing'; next: SessionWithModule | null }
  | { kind: 'closed' }

const errors = {
  CodeNotAccepted: 'That code has expired or is not correct. Enter the code now on screen.',
  TooMany: 'Too many attempts. Wait a minute, then enter the code now on screen.',
  Unavailable: 'The attendance service is not available. Try again in a moment.',
}

/** Figma 2, 3, 3b, 4 and 14 (mobile) and 9, 10, 10b, 11 and 15 (desktop). The server decides every outcome. */
function RegisterPage() {
  const desktop = useIsDesktop()
  const [view, setView] = useState<View>({ kind: 'loading' })
  const [summary, setSummary] = useState<AttendanceSummary | null>(null)
  const [summaryCode, setSummaryCode] = useState<string | undefined>(undefined)
  const [code, setCode] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [sending, setSending] = useState(false)
  const [topic, setTopic] = useState<InfoTopic | null>(null)
  const [announcement, setAnnouncement] = useState('')
  const inputRef = useRef<HTMLInputElement>(null)
  const resultRef = useRef<HTMLHeadingElement>(null)

  const loadSummary = useCallback((moduleId: string | undefined) => {
    if (moduleId) void getModuleAttendance(moduleId).then((r) => setSummary(r.ok ? r.data!.summary : null))
  }, [])

  const load = useCallback(async () => {
    const [open, modules] = await Promise.all([getOpenRegistration(), getMyModules()])
    const titleOf = (id: string) => modules.data?.find((m) => m.id === id)?.title ?? ''
    const codeOf = (id: string | undefined) => modules.data?.find((m) => m.id === id)?.moduleCode
    const summaryModule = open.status === 200 && open.data ? open.data.session.moduleOccurrenceId : modules.data?.[0]?.id
    setSummaryCode(codeOf(summaryModule))
    loadSummary(summaryModule)

    if (open.status === 200 && open.data) {
      const moduleTitle = titleOf(open.data.session.moduleOccurrenceId)
      const moduleCode = codeOf(open.data.session.moduleOccurrenceId)
      setView(open.data.status === 'NotRecorded'
        ? { kind: 'form', open: open.data, moduleTitle, moduleCode }
        : { kind: 'recorded', open: open.data, moduleTitle, moduleCode, status: open.data.status, recordedAt: null, already: true })
    } else if (open.status === 204) {
      const next = await getNextSession()
      setView({ kind: 'nothing', next: next.status === 200 ? next.data : null })
    } else {
      setView({ kind: 'unavailable' })
    }
  }, [loadSummary])

  useEffect(() => {
    void load()
  }, [load])

  useEffect(() => {
    if (view.kind === 'recorded' || view.kind === 'closed') resultRef.current?.focus()
  }, [view.kind])

  async function submit(event: FormEvent) {
    event.preventDefault()
    if (sending || view.kind !== 'form') return
    const digits = code.replace(/\D/g, '')
    if (digits.length !== 6) {
      setError('Enter the 6-digit code shown on the screen in the room.')
      inputRef.current?.focus()
      return
    }
    setSending(true)
    setError(null)
    const result = await register(view.open.session.id, digits)
    setSending(false)
    const outcome = result.data?.outcome

    if (result.status === 200 || outcome === 'AlreadyRegistered') {
      const record = result.data?.record
      setView({
        ...view,
        kind: 'recorded',
        status: record?.status ?? 'Present',
        recordedAt: record?.recordedAt ?? null,
        already: outcome === 'AlreadyRegistered',
      })
      setAnnouncement(outcome === 'AlreadyRegistered' ? 'You are already registered for this session.' : 'Attendance recorded.')
      loadSummary(view.open.session.moduleOccurrenceId)
      return
    }
    if (result.status === 422) setError(errors.CodeNotAccepted)
    else if (result.status === 429) setError(errors.TooMany)
    else if (result.status === 403 || outcome === 'SessionNotOpen' || outcome === 'NotInSession') {
      setView({ kind: 'closed' })
      return
    } else setError(errors.Unavailable)
    inputRef.current?.focus()
  }

  if (view.kind === 'loading') return <LoadingState title="Register attendance" />
  if (view.kind === 'unavailable') return <ProblemState title="Register attendance" kind="unavailable" onRetry={() => { setView({ kind: 'loading' }); void load() }} />

  const goAttendance = () => navigate('/attendance')

  let main
  if (view.kind === 'form') {
    const { session, hasExtraTime, status } = view.open
    main = (
      <>
        <CoverCard cover={desktop ? moduleArt(view.moduleCode).coverDesktop : moduleArt(view.moduleCode).cover} className="session-card" aria-labelledby="session-title">
          <div className="session-card__status">
            <StatusBadge kind="InProgress" />
            <span className="your-attendance">Your attendance: <StatusBadge kind={status} /></span>
          </div>
          <h2 id="session-title" className="session-card__title">{view.moduleTitle}</h2>
          <p className="session-card__meta">
            <Meta parts={[sessionName(session), `${formatTime(session.startsAt)} to ${formatTime(session.endsAt)}`, session.room]} />
          </p>
        </CoverCard>
        {hasExtraTime && (
          <p className="notice"><img src={icons.infoNotice} alt="" />You have extra time to enter the code.</p>
        )}
        <form className="code-form" onSubmit={submit} noValidate>
          <div className="code-field">
            <label htmlFor="code">Attendance code</label>
            <p id="code-hint" className="code-field__hint">Enter the 6-digit code shown on the screen in the room</p>
            {error && (
              <p id="code-error" className="code-field__error" role="alert">
                <img src={icons.alert} alt="" />{error}
              </p>
            )}
            <input
              ref={inputRef}
              id="code"
              className="code-input"
              inputMode="numeric"
              autoComplete="one-time-code"
              maxLength={7}
              value={code}
              onChange={(e) => setCode(formatCode(e.target.value))}
              aria-describedby={error ? 'code-hint code-error' : 'code-hint'}
              aria-invalid={error ? true : undefined}
            />
          </div>
          <Button type="submit" full={!desktop} aria-disabled={sending}>
            {sending ? 'Registering…' : 'Register attendance'}
          </Button>
        </form>
        <button type="button" className="link" onClick={() => setTopic('manual')}>
          Problem registering? Your tutor can record you manually.
        </button>
      </>
    )
  } else if (view.kind === 'recorded') {
    const { session } = view.open
    main = (
      <>
        <CoverCard cover={desktop ? photos.coverFlowersDesktop : photos.coverFlowersMobile} className="result-card result-card--success" aria-labelledby="result-title">
          <img className="result-card__icon" src={icons.checkCircle} alt="" />
          <h2 id="result-title" ref={resultRef} tabIndex={-1}>Attendance recorded</h2>
          <StatusBadge kind={view.status} />
          <p className="result-card__text">
            {view.moduleTitle}{desktop ? ', ' : <br />}{sessionName(session)}
          </p>
          {view.recordedAt ? (
            <p className="result-card__small">Recorded at {formatTime(view.recordedAt)} on {formatDayDate(view.recordedAt)}</p>
          ) : (
            <p className="result-card__small">You are already registered for this session.</p>
          )}
        </CoverCard>
        <Button full={!desktop} onClick={goAttendance}>View my attendance</Button>
      </>
    )
  } else {
    const closed = view.kind === 'closed'
    const next = view.kind === 'nothing' ? view.next : null
    main = (
      <>
        <CoverCard cover={photos.coverLake} className="result-card" aria-labelledby="result-title">
          <img className="result-card__icon" src={icons.info48} alt="" />
          <h2 id="result-title" ref={resultRef} tabIndex={-1}>
            {closed ? 'Registration has closed' : 'Nothing to register right now'}
          </h2>
          <p className="result-card__text">
            {closed
              ? 'This class is no longer open for registration.'
              : 'You can register while one of your classes is in progress.'}
          </p>
          {next && (
            <p className="result-card__small">
              Next class: {next.session.type}, {formatDayDate(next.session.startsAt)}, {formatTime(next.session.startsAt)}
            </p>
          )}
        </CoverCard>
        <Button full={!desktop} onClick={goAttendance}>View my attendance</Button>
        <button type="button" className="link" onClick={() => setTopic('manual')}>
          In class now? Your tutor can record you manually.
        </button>
      </>
    )
  }

  return (
    <div className="page page--register">
      <div className="columns">
        <div className="main-column">
          <h1>Register attendance</h1>
          {main}
        </div>
        {desktop && summary && (
          <aside className="side-column" aria-label="Module summary">
            <ModuleSummaryCard summary={summary} cover={moduleArt(summaryCode).side} onView={goAttendance} />
          </aside>
        )}
      </div>
      <p className="visually-hidden" role="status">{announcement}</p>
      <InfoDialog topic={topic} onClose={() => setTopic(null)} sheet={!desktop} />
    </div>
  )
}

export default RegisterPage
