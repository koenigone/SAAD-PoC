import type { AttendanceStatus } from './api/attendance'

export const statusText: Record<AttendanceStatus, string> = {
  NotRecorded: 'Not recorded',
  Present: 'Present',
  LateArrival: 'Late arrival',
  LeftEarly: 'Left early',
  AuthorisedAbsence: 'Authorised absence',
  Absent: 'Absent',
}

const ukDateTime = new Intl.DateTimeFormat('en-GB', {
  weekday: 'short', day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit', timeZone: 'Europe/London',
})
export const formatUk = (utc: string) => ukDateTime.format(new Date(utc))
