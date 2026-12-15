import StatusBadge from './StatusBadge'
import type { AttendanceStatus } from '../api/attendance'
import Meta from './Meta'

/** Figma Session row: title and meta on the left, status badge on the right. */
function SessionRow({ title, meta, status }: { title: string; meta: string[]; status: AttendanceStatus }) {
  return (
    <div className="session-row">
      <div className="session-row__text">
        <span className="session-row__title">{title}</span>
        <span className="session-row__meta"><Meta parts={meta} /></span>
      </div>
      <StatusBadge kind={status} />
    </div>
  )
}

export default SessionRow
