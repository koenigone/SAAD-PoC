import { useEffect, useState, type ChangeEvent } from 'react';
import { icons, moduleArt } from '../assets';
import { getModuleAttendance, getMyModules } from '../api/attendance';
import type { ModuleAttendanceView, ModuleInfo } from '../types';
import CoverCard from '../components/common/coverCard';
import SessionRow from '../components/attendance/sessionRow';
import { LoadingState, ProblemState } from '../components/common/states';
import AttendanceFigure from '../components/attendance/attendanceFigure';
import HelpDialog from '../components/modals/helpDialog';
import { attendedText, plural, formatDate, formatDayDate, formatTime } from '../utils/attendanceUtils';
import useIsDesktop from '../hooks/useIsDesktop';

const MyAttendance = () => {
  const isDesktop = useIsDesktop();
  const [modules, setModules] = useState<ModuleInfo[] | null>(null);
  const [moduleId, setModuleId] = useState('');
  const [view, setView] = useState<ModuleAttendanceView | null>(null);
  const [problem, setProblem] = useState(false);
  const [help, setHelp] = useState(false);

  // select the module named in the address (?module=...), otherwise the first one
  useEffect(() => {
    const loadModules = async () => {
      const { ok, data } = await getMyModules();
      if (!ok || !data) return setProblem(true);

      const requested = new URLSearchParams(window.location.search).get('module');
      const selected = data.find(m => m.id === requested) ?? data[0];

      setModules(data);
      if (selected) setModuleId(selected.id);
    };

    void loadModules();
  }, []);

  useEffect(() => {
    if (!moduleId) return;

    const loadAttendance = async () => {
      const { ok, data } = await getModuleAttendance(moduleId);
      if (!ok || !data) return setProblem(true);

      setView(data);
    };

    void loadAttendance();
  }, [moduleId]);

  const handleModuleChange = (e: ChangeEvent<HTMLSelectElement>) => {
    if (e.target.value === moduleId) return;

    setView(null);
    setModuleId(e.target.value);
    window.history.replaceState({}, '', `/attendance?module=${encodeURIComponent(e.target.value)}`);
  };

  if (problem)
    return (
      <ProblemState title="My attendance" kind="unavailable" onRetry={() => window.location.reload()} />
    );
  if (!modules) return <LoadingState title="My attendance" />;
  if (modules.length === 0) {
    return (
      <div className="page page--attendance">
        <h1>My attendance</h1>
        <p>You are not enrolled on any modules yet.</p>
      </div>
    );
  }

  const summary = view?.summary;
  const art = moduleArt(modules.find(m => m.id === moduleId)?.moduleCode);
  const sessions = view ? [...view.sessions].reverse() : [];

  return (
    <div className="page page--attendance">
      <h1>My attendance</h1>

      {/* module selection */}
      <div className="module-select">
        <label htmlFor="module">Module</label>
        <div className="module-select__box">
          <img className="module-select__thumb" src={art.thumbnail} alt="" />
          <select id="module" value={moduleId} onChange={handleModuleChange}>
            {modules.map(m => (
              <option key={m.id} value={m.id}>
                {m.title}
              </option>
            ))}
          </select>
          <img className="module-select__chev" src={icons.chevron} alt="" />
        </div>
      </div>

      {!summary ? (
        <p role="status" className="summary__label">
          Loading…
        </p>
      ) : (
        <div className="attendance-columns">
          {/* semester summary */}
          <CoverCard cover={art.side} className="summary" aria-labelledby="summary-title">
            <h2 id="summary-title" className="summary__label">
              Attendance this semester
            </h2>
            <AttendanceFigure summary={summary} />
            <div className="progress" aria-hidden="true">
              <div
                className="progress__fill"
                style={{
                  width: `${Math.min(100, summary.percentage ?? 0)}%`,
                  background: summary.isCompliant === false ? 'var(--color-danger)' : undefined,
                }}
              />
            </div>
            <p className="summary__text">
              {attendedText(summary)} ({summary.threshold}% needed).
              {summary.authorisedAbsences > 0 &&
                ` ${plural(summary.authorisedAbsences, 'authorised absence is', 'authorised absences are')} not counted.`}
            </p>
            <button type="button" className="link help-link" onClick={() => setHelp(true)}>
              <img src={icons.help} alt="" />
              How is this calculated?
            </button>
          </CoverCard>

          {/* session history */}
          <h2 className="sessions-heading sessions-heading--mobile">Sessions</h2>
          <section
            className="session-list"
            aria-labelledby={isDesktop ? 'sessions-title' : undefined}
            aria-label={isDesktop ? undefined : 'Sessions'}
          >
            <h2 id="sessions-title" className="session-list__header">
              Sessions
            </h2>
            {sessions.length === 0 ? (
              <p className="session-row">No sessions have taken place yet.</p>
            ) : (
              <ul>
                {sessions.map(row => (
                  <li key={row.sessionId}>
                    <SessionRow
                      title={row.title}
                      meta={[
                        `Week ${row.teachingWeek}`,
                        isDesktop
                          ? `${formatDayDate(row.startsAt)}, ${formatTime(row.startsAt)}`
                          : formatDate(row.startsAt),
                      ]}
                      status={row.status}
                    />
                  </li>
                ))}
              </ul>
            )}
          </section>

          <HelpDialog open={help} onClose={() => setHelp(false)} summary={summary} sheet={!isDesktop} />
        </div>
      )}
    </div>
  );
};

export default MyAttendance;
