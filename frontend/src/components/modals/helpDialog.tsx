import { icons } from '../../assets';
import type { AttendanceSummary } from '../../types';
import { plural } from '../../utils/attendanceUtils';
import Dialog from './dialog';

interface HelpDialogProps {
  open: boolean;
  onClose: () => void;
  summary: AttendanceSummary;
  sheet: boolean;
}

const HelpDialog = ({ open, onClose, summary, sheet }: HelpDialogProps) => {
  const points = [
    'Present, Late arrival and Left early count as attended.',
    'Absent counts as a missed session.',
    'Authorised absences are left out of the total.',
    `${summary.threshold}% or above is Compliant.`,
  ];

  return (
    <Dialog title="How your attendance is calculated" open={open} onClose={onClose} sheet={sheet}>
      <ul>
        {points.map(p => (
          <li key={p}>
            <img src={icons.bullet} alt="" />
            {p}
          </li>
        ))}
      </ul>
      <p className="dialog__example">
        Your figure: {summary.attended} attended out of{' '}
        {plural(summary.counted, 'counted session', 'counted sessions')} = {summary.percentage === null ? 'not worked out yet' : `${summary.percentage}%`}
      </p>
    </Dialog>
  );
};

export default HelpDialog;
