import StatusBadge from './statusBadge';
import type { AttendanceStatus } from '../../types';
import Meta from '../common/meta';

interface SessionRowProps {
  title: string;
  meta: string[];
  status: AttendanceStatus;
}

const SessionRow = ({ title, meta, status }: SessionRowProps) => {
  return (
    <div className="session-row">
      <div className="session-row__text">
        <span className="session-row__title">{title}</span>
        <span className="session-row__meta">
          <Meta parts={meta} />
        </span>
      </div>
      <StatusBadge kind={status} />
    </div>
  );
};

export default SessionRow;
