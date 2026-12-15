import { icons } from '../assets'
import type { AttendanceStatus } from '../api/attendance'

export type BadgeKind = AttendanceStatus | 'InProgress' | 'Compliant' | 'NonCompliant'

const badges: Record<BadgeKind, { text: string; icon: string; tone: string }> = {
  Present: { text: 'Present', icon: icons.check, tone: 'present' },
  LateArrival: { text: 'Late arrival', icon: icons.clock, tone: 'late' },
  LeftEarly: { text: 'Left early', icon: icons.exit, tone: 'late' },
  AuthorisedAbsence: { text: 'Authorised absence', icon: icons.infoBadge, tone: 'authorised' },
  Absent: { text: 'Absent', icon: icons.cross, tone: 'absent' },
  NotRecorded: { text: 'Not recorded', icon: icons.dash, tone: 'not-recorded' },
  InProgress: { text: 'In progress', icon: icons.dot, tone: 'in-progress' },
  Compliant: { text: 'Compliant', icon: icons.check, tone: 'present' },
  NonCompliant: { text: 'Non-compliant', icon: icons.cross, tone: 'absent' },
}

/** Status shown by icon and text, never by colour alone (BR22). */
function StatusBadge({ kind }: { kind: BadgeKind }) {
  const badge = badges[kind]
  return (
    <span className={`badge badge--${badge.tone}`}>
      <img src={badge.icon} alt="" width={16} height={16} />
      {badge.text}
    </span>
  )
}

export default StatusBadge
