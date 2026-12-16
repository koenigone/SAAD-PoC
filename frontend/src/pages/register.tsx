import { useEffect, useRef, useState, type FormEvent } from 'react';
import { icons, moduleArt, photos } from '../assets';
import {
  getModuleAttendance,
  getMyModules,
  getNextSession,
  getOpenRegistration,
  register,
} from '../api/attendance';
import type { AttendanceStatus, AttendanceSummary, OpenRegistration, SessionWithModule } from '../types';
import Button from '../components/common/button';
import CoverCard from '../components/common/coverCard';
import InfoDialog, { type InfoTopic } from '../components/modals/infoDialog';
import Meta from '../components/common/meta';
import StatusBadge from '../components/attendance/statusBadge';
import ModuleSummaryCard from '../components/attendance/moduleSummaryCard';
import { formatCode, formatDayDate, formatTime, sessionName } from '../utils/attendanceUtils';
import useIsDesktop from '../hooks/useIsDesktop';
import { navigate } from '../hooks/useRoute';
import { LoadingState, ProblemState } from '../components/common/states';

interface SessionDetails {
  open: OpenRegistration;
  moduleTitle: string;
  moduleCode?: string;
}

type View =
  | { kind: 'loading' }
  | { kind: 'unavailable' }
  | ({ kind: 'form' } & SessionDetails)
  | ({ kind: 'recorded'; status: AttendanceStatus; recordedAt: string | null } & SessionDetails)
  | { kind: 'nothing'; next: SessionWithModule | null }
  | { kind: 'closed' };

const errors = {
  CodeNotAccepted: 'That code has expired or is not correct. Enter the code now on screen.',
  TooMany: 'Too many attempts. Wait a minute, then enter the code now on screen.',
  Unavailable: 'The attendance service is not available. Try again in a moment.',
};

const Register = () => {
  const isDesktop = useIsDesktop();
  const [view, setView] = useState<View>({ kind: 'loading' });
  const [summary, setSummary] = useState<AttendanceSummary | null>(null);
  const [summaryCode, setSummaryCode] = useState<string | undefined>(undefined);
  const [summaryModuleId, setSummaryModuleId] = useState<string | undefined>(undefined);
  const [code, setCode] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [sending, setSending] = useState(false);
  const [topic, setTopic] = useState<InfoTopic | null>(null);
  const [announcement, setAnnouncement] = useState('');
  const inputRef = useRef<HTMLInputElement>(null);
  const resultRef = useRef<HTMLHeadingElement>(null);

  const loadSummary = async (moduleId: string) => {
    const { ok, data } = await getModuleAttendance(moduleId);
    setSummary(ok && data ? data.summary : null);
  };

  // load the current class and the student's modules together
  useEffect(() => {
    if (view.kind !== 'loading') return;

    void Promise.all([getOpenRegistration(), getMyModules()]).then(async ([registration, modules]) => {
      const open = registration.status === 200 ? registration.data : null;
      const moduleId = open ? open.session.moduleOccurrenceId : modules.data?.[0]?.id;
      const currentModule = modules.data?.find(item => item.id === moduleId);

      setSummaryCode(currentModule?.moduleCode);
      setSummaryModuleId(moduleId);
      if (moduleId) void loadSummary(moduleId);

      if (open) {
        const details = {
          open,
          moduleTitle: currentModule?.title ?? '',
          moduleCode: currentModule?.moduleCode,
        };

        if (open.status === 'NotRecorded') {
          setView({ kind: 'form', ...details });
        } else {
          setView({ kind: 'recorded', ...details, status: open.status, recordedAt: null });
        }
      } else if (registration.status === 204) {
        const next = await getNextSession();
        setView({ kind: 'nothing', next: next.status === 200 ? next.data : null });
      } else {
        setView({ kind: 'unavailable' });
      }
    });
  }, [view.kind]);

  // move keyboard focus to the result after submitting
  useEffect(() => {
    if (view.kind === 'recorded' || view.kind === 'closed') resultRef.current?.focus();
  }, [view.kind]);

  const handleRetry = () => setView({ kind: 'loading' });

  // open My attendance on the module this page is about, not the first in the list
  const handleViewAttendance = () => navigate('/attendance', false, summaryModuleId);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (sending || view.kind !== 'form') return;

    const digits = code.replace(/\D/g, '');
    if (digits.length !== 6) {
      setError('Enter the 6-digit code shown on the screen in the room.');
      inputRef.current?.focus();
      return;
    }

    setSending(true);
    setError(null);

    const result = await register(view.open.session.id, digits);
    setSending(false);

    const outcome = result.data?.outcome;

    if (result.status === 200 || outcome === 'AlreadyRegistered') {
      const record = result.data?.record;
      setView({
        ...view,
        kind: 'recorded',
        status: record?.status ?? 'Present',
        recordedAt: record?.recordedAt ?? null,
      });
      setAnnouncement(
        outcome === 'AlreadyRegistered'
          ? 'You are already registered for this session.'
          : 'Attendance recorded.'
      );
      void loadSummary(view.open.session.moduleOccurrenceId);
      return;
    }

    if (result.status === 422) setError(errors.CodeNotAccepted);
    else if (result.status === 429) setError(errors.TooMany);
    else if (result.status === 403 || outcome === 'SessionNotOpen' || outcome === 'NotInSession') {
      setView({ kind: 'closed' });
      return;
    } else {
      setError(errors.Unavailable);
    }

    inputRef.current?.focus();
  };

  if (view.kind === 'loading') return <LoadingState title="Register attendance" />;
  if (view.kind === 'unavailable')
    return <ProblemState title="Register attendance" kind="unavailable" onRetry={handleRetry} />;

  let content;

  // current session and code entry
  if (view.kind === 'form') {
    const { session, hasExtraTime, status } = view.open;
    content = (
      <>
        <CoverCard
          cover={isDesktop ? moduleArt(view.moduleCode).coverDesktop : moduleArt(view.moduleCode).cover}
          className="session-card"
          aria-labelledby="session-title"
        >
          <div className="session-card__status">
            <StatusBadge kind="InProgress" />
            <span className="your-attendance">
              Your attendance: <StatusBadge kind={status} />
            </span>
          </div>
          <h2 id="session-title" className="session-card__title">
            {view.moduleTitle}
          </h2>
          <p className="session-card__meta">
            <Meta
              parts={[
                sessionName(session),
                `${formatTime(session.startsAt)} to ${formatTime(session.endsAt)}`,
                session.room,
              ]}
            />
          </p>
        </CoverCard>

        {hasExtraTime && (
          <p className="notice">
            <img src={icons.infoNotice} alt="" />
            You have extra time to enter the code.
          </p>
        )}

        {/* attendance code */}
        <form className="code-form" onSubmit={handleSubmit} noValidate>
          <div className="code-field">
            <label htmlFor="code">Attendance code</label>
            <p id="code-hint" className="code-field__hint">
              Enter the 6-digit code shown on the screen in the room
            </p>
            {error && (
              <p id="code-error" className="code-field__error" role="alert">
                <img src={icons.alert} alt="" />
                {error}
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
              onChange={e => setCode(formatCode(e.target.value))}
              aria-describedby={error ? 'code-hint code-error' : 'code-hint'}
              aria-invalid={error ? true : undefined}
            />
          </div>

          <Button type="submit" full={!isDesktop} aria-disabled={sending}>
            {sending ? 'Registering…' : 'Register attendance'}
          </Button>
        </form>
        <button type="button" className="link" onClick={() => setTopic('manual')}>
          Problem registering? Your tutor can record you manually.
        </button>
      </>
    );
  } else if (view.kind === 'recorded') {
    const { session } = view.open;
    content = (
      <>
        <CoverCard
          cover={isDesktop ? photos.coverFlowersDesktop : photos.coverFlowersMobile}
          className="result-card result-card--success"
          aria-labelledby="result-title"
        >
          <img className="result-card__icon" src={icons.checkCircle} alt="" />
          <h2 id="result-title" ref={resultRef} tabIndex={-1}>
            Attendance recorded
          </h2>
          <StatusBadge kind={view.status} />
          <p className="result-card__text">
            {view.moduleTitle}
            {isDesktop ? ', ' : <br />}
            {sessionName(session)}
          </p>
          {view.recordedAt ? (
            <p className="result-card__small">
              Recorded at {formatTime(view.recordedAt)} on {formatDayDate(view.recordedAt)}
            </p>
          ) : (
            <p className="result-card__small">You are already registered for this session.</p>
          )}
        </CoverCard>
        <Button full={!isDesktop} onClick={handleViewAttendance}>
          View my attendance
        </Button>
      </>
    );
  } else {
    const closed = view.kind === 'closed';
    const next = view.kind === 'nothing' ? view.next : null;
    content = (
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
              Next class: {next.session.type}, {formatDayDate(next.session.startsAt)},{' '}
              {formatTime(next.session.startsAt)}
            </p>
          )}
        </CoverCard>
        <Button full={!isDesktop} onClick={handleViewAttendance}>
          View my attendance
        </Button>
        <button type="button" className="link" onClick={() => setTopic('manual')}>
          In class now? Your tutor can record you manually.
        </button>
      </>
    );
  }

  return (
    <div className="page page--register">
      <div className="columns">
        <div className="main-column">
          <h1>Register attendance</h1>
          {content}
        </div>

        {/* desktop module summary */}
        {isDesktop && summary && (
          <aside className="side-column" aria-label="Module summary">
            <ModuleSummaryCard
              summary={summary}
              cover={moduleArt(summaryCode).side}
              onView={handleViewAttendance}
            />
          </aside>
        )}
      </div>

      <p className="visually-hidden" role="status">
        {announcement}
      </p>
      <InfoDialog topic={topic} onClose={() => setTopic(null)} sheet={!isDesktop} />
    </div>
  );
};

export default Register;
