import { icons, photos } from '../assets'
import type { AttendanceSummary } from '../api/attendance'
import CoverCard from './CoverCard'
import Dialog from './Dialog'
import StatusBadge from './StatusBadge'
import { attendedText, plural } from '../format'


/** The percentage and the Compliant / Non-compliant badge, exactly as the API returns them. */
export function Figure({ summary }: { summary: AttendanceSummary }) {
  return (
    <div className="summary__figure">
      <span className="summary__percent">{summary.percentage}%</span>
      <StatusBadge kind={summary.isCompliant ? 'Compliant' : 'NonCompliant'} />
    </div>
  )
}

/** Desktop side card on Register: "This module so far". */
export function ModuleSummaryCard({ summary, onView }: { summary: AttendanceSummary; onView: () => void }) {
  return (
    <CoverCard cover={photos.coverMountainLake} className="module-summary" aria-labelledby="module-summary-title">
      <h2 id="module-summary-title" className="summary__label">This module so far</h2>
      <Figure summary={summary} />
      <p className="summary__text">{attendedText(summary)}</p>
      <button type="button" className="link" onClick={onView}>View my attendance</button>
    </CoverCard>
  )
}

/** Figma 6 (bottom sheet) and 13 (dialog): how the figure is calculated, with the student's own numbers. */
export function HelpDialog({ open, onClose, summary, sheet }: {
  open: boolean
  onClose: () => void
  summary: AttendanceSummary
  sheet: boolean
}) {
  const points = [
    'Present, Late arrival and Left early count as attended.',
    'Absent counts as a missed session.',
    'Authorised absences are left out of the total.',
    `${summary.threshold}% or above is Compliant.`,
  ]
  return (
    <Dialog title="How your attendance is calculated" open={open} onClose={onClose} sheet={sheet}>
      <ul>
        {points.map((p) => (
          <li key={p}><img src={icons.bullet} alt="" />{p}</li>
        ))}
      </ul>
      <p className="dialog__example">
        Your figure: {summary.attended} attended out of {plural(summary.counted, 'counted session', 'counted sessions')} = {summary.percentage}%
      </p>
    </Dialog>
  )
}

