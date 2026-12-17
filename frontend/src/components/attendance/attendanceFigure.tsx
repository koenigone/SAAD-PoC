import type { AttendanceSummary } from '../../types';
import StatusBadge from './statusBadge';

interface AttendanceFigureProps {
  summary: AttendanceSummary;
}

const AttendanceFigure = ({ summary }: AttendanceFigureProps) => {
  // UC003 AF2: nothing counted yet, so no percentage or compliance is invented
  if (summary.percentage === null) {
    return (
      <div className="summary__figure">
        <span className="summary__label">No sessions counted yet</span>
      </div>
    );
  }

  return (
    <div className="summary__figure">
      <span className="summary__percent">{summary.percentage}%</span>
      <StatusBadge kind={summary.isCompliant ? 'Compliant' : 'NonCompliant'} />
    </div>
  );
};

export default AttendanceFigure;
