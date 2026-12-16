import { useEffect, useRef, useState } from 'react';
import { icons, moduleArt } from '../assets';
import { getCodeDisplay, getCurrentTeachingSession } from '../api/attendance';
import type { CodeDisplay, SessionWithModule } from '../types';
import Button from '../components/common/button';
import CoverCard from '../components/common/coverCard';
import Meta from '../components/common/meta';
import StatusBadge from '../components/attendance/statusBadge';
import { LoadingState, ProblemState } from '../components/common/states';
import { formatCode, formatDayDate, formatTime, sessionName } from '../utils/attendanceUtils';

const POLL_MS = 5000;

const Tutor = () => {
  const [current, setCurrent] = useState<SessionWithModule | null | undefined>(undefined);
  const [display, setDisplay] = useState<CodeDisplay | null>(null);
  const [secondsLeft, setSecondsLeft] = useState(0);
  const [problem, setProblem] = useState<'unavailable' | 'no-access' | 'preparing' | null>(null);
  const panelRef = useRef<HTMLElement>(null);

  useEffect(() => {
    void getCurrentTeachingSession().then(res => {
      if (res.status === 200) setCurrent(res.data);
      else if (res.status === 204) setCurrent(null);
      else setProblem(res.status === 403 ? 'no-access' : 'unavailable');
    });
  }, []);

  // update the code and registered count every 5 seconds
  useEffect(() => {
    if (!current) return;
    let timer = 0;
    let cancelled = false;

    const fetchCode = async () => {
      const res = await getCodeDisplay(current.session.id);
      if (cancelled) return;

      if (res.status === 200 && res.data) {
        setProblem(null);
        setDisplay(res.data);
        setSecondsLeft(res.data.secondsLeft);
      } else {
        setProblem(res.status === 409 ? 'preparing' : res.status === 403 ? 'no-access' : 'unavailable');
      }
      timer = window.setTimeout(fetchCode, POLL_MS);
    };

    void fetchCode();

    return () => {
      cancelled = true;
      window.clearTimeout(timer);
    };
  }, [current]);

  // keep the countdown running between updates
  useEffect(() => {
    const tick = window.setInterval(() => setSecondsLeft(s => Math.max(0, s - 1)), 1000);
    return () => window.clearInterval(tick);
  }, []);

  if (problem === 'no-access') return <ProblemState title="Attendance code" kind="no-access" />;
  if (problem === 'unavailable' && !display)
    return (
      <ProblemState
        title="Attendance code"
        kind="unavailable"
        onRetry={() => window.location.reload()}
      />
    );
  if (current === undefined) return <LoadingState title="Attendance code" />;
  if (current === null) {
    return (
      <div className="page">
        <h1>No class in progress</h1>
        <p>The attendance code appears here while one of your classes is in progress.</p>
      </div>
    );
  }

  const { session, moduleTitle } = current;

  // only announce changes to the count
  const countText = display ? `${display.registered} of ${display.expected} students registered` : '';
  const handleFullScreen = () => void panelRef.current?.requestFullscreen?.();

  return (
    <div className="tutor">
      <div className="tutor__main">
        <p className="tutor__module">{moduleTitle}</p>
        <h1 className="tutor__session">{sessionName(session)}</h1>
        <div className="tutor__meta">
          <StatusBadge kind="InProgress" />
          <span>
            <Meta
              parts={[
                formatDayDate(session.startsAt),
                `${formatTime(session.startsAt)} to ${formatTime(session.endsAt)}`,
                session.room,
              ]}
            />
          </span>
        </div>

        {/* rotating code */}
        <section ref={panelRef} className="code-panel" aria-labelledby="code-label">
          <h2 id="code-label" className="code-panel__label">
            Attendance code
          </h2>
          {display && problem !== 'preparing' ? (
            <>
              <p className="code-panel__code">{formatCode(display.code)}</p>
              <p className="code-panel__countdown">
                <img src={icons.clock22} alt="" />
                New code in {secondsLeft} {secondsLeft === 1 ? 'second' : 'seconds'}
              </p>
              <div className="progress" aria-hidden="true">
                <div className="progress__fill" style={{ width: `${(secondsLeft / 30) * 100}%` }} />
              </div>
            </>
          ) : (
            <p className="code-panel__countdown" role="status">
              {problem === 'preparing'
                ? 'The code is being prepared. It appears in a few seconds.'
                : 'Loading…'}
            </p>
          )}
          <p className="code-panel__help">
            Students enter this code in the Attendance app. A new code appears every 30 seconds.
          </p>
          {problem === 'unavailable' && (
            <p className="code-field__error" role="alert">
              <img src={icons.alert} alt="" />
              Connection lost. Trying again…
            </p>
          )}
        </section>
      </div>

      {/* live count */}
      <aside className="tutor__side" aria-label="Registered count">
        <CoverCard
          cover={moduleArt(current.moduleCode).side}
          className="count-card"
          aria-labelledby="count-title"
        >
          <h2 id="count-title" className="summary__label">
            Registered so far
          </h2>
          {display && (
            <>
              <p className="count-card__figure">
                <span className="count-card__number">{display.registered}</span>
                <span className="count-card__of">of {display.expected} students</span>
              </p>
              <div className="progress" aria-hidden="true">
                <div
                  className="progress__fill"
                  style={{
                    width: `${display.expected ? (display.registered / display.expected) * 100 : 0}%`,
                  }}
                />
              </div>
            </>
          )}
          <p className="count-card__note">Updates as students register.</p>
        </CoverCard>

        <Button variant="secondary" full onClick={handleFullScreen}>
          Show full screen
        </Button>
        <p className="visually-hidden" role="status" aria-live="polite">
          {countText}
        </p>
      </aside>
    </div>
  );
};

export default Tutor;
