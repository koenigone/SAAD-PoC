import type { AttendanceSummary } from '../../types';
import { attendedText } from '../../utils/attendanceUtils';
import CoverCard from '../common/coverCard';
import AttendanceFigure from './attendanceFigure';

interface ModuleSummaryCardProps {
  summary: AttendanceSummary;
  cover: string;
  onView: () => void;
}

const ModuleSummaryCard = ({ summary, cover, onView }: ModuleSummaryCardProps) => {
  return (
    <CoverCard cover={cover} className="module-summary" aria-labelledby="module-summary-title">
      <h2 id="module-summary-title" className="summary__label">
        This module so far
      </h2>
      <AttendanceFigure summary={summary} />
      <p className="summary__text">{attendedText(summary)}</p>
      <button type="button" className="link" onClick={onView}>
        View my attendance
      </button>
    </CoverCard>
  );
};

export default ModuleSummaryCard;
