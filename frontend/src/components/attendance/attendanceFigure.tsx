import type { AttendanceSummary } from '../../types';
import StatusBadge from './statusBadge';

interface AttendanceFigureProps {
  summary: AttendanceSummary;
}

const AttendanceFigure = ({ summary }: AttendanceFigureProps) => {
  return (
    <div className="summary__figure">
      <span className="summary__percent">{summary.percentage}%</span>
      <StatusBadge kind={summary.isCompliant ? 'Compliant' : 'NonCompliant'} />
    </div>
  );
};

export default AttendanceFigure;
